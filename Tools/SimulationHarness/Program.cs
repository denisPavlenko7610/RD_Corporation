using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using RD.Corporation;

internal static class Program
{
	private static readonly string[] DefaultCommands = { "buy-qa", "accept:1", "priority:1:2" };
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		IncludeFields = true,
		PropertyNameCaseInsensitive = false
	};
	private static readonly JsonSerializerOptions IndentedJsonOptions = new(JsonOptions) { WriteIndented = true };

	private static int Main(string[] args)
	{
		try
		{
			HarnessOptions options = HarnessOptions.Parse(args);
			if (options.ShowHelp)
			{
				Console.WriteLine(HarnessOptions.Usage);
				return 0;
			}

			string projectRoot = FindProjectRoot();
			int secondsPerWeek = ReadSecondsPerWeek(projectRoot);
			RescueRules rescueRules = ReadRescueRules(projectRoot, secondsPerWeek);
			string[] commands = options.Commands.Count == 0 ? DefaultCommands : options.Commands.ToArray();
			List<CaseSummary> cases = RunCases(options.SeedStart, options.CaseCount, options.Weeks, secondsPerWeek, rescueRules, commands);
			string baselinePath = Path.GetFullPath(options.BaselinePath ?? Path.Combine(projectRoot, "Tools", "SimulationHarness", "baseline.json"));
			bool? baselineMatched = null;

			if (options.WriteBaseline)
			{
				BaselineDocument baseline = CreateBaseline(options, secondsPerWeek, rescueRules, commands, cases);
				Directory.CreateDirectory(Path.GetDirectoryName(baselinePath));
				File.WriteAllText(baselinePath, JsonSerializer.Serialize(baseline, IndentedJsonOptions));
				baselineMatched = true;
			}
			else if (options.VerifyBaseline)
			{
				BaselineDocument expected = JsonSerializer.Deserialize<BaselineDocument>(File.ReadAllText(baselinePath), JsonOptions);
				BaselineDocument actual = CreateBaseline(options, secondsPerWeek, rescueRules, commands, cases);
				baselineMatched = BaselinesMatch(expected, actual);
			}

			HarnessSummary summary = new()
			{
				FormatVersion = 2,
				SeedStart = options.SeedStart,
				CaseCount = options.CaseCount,
				Weeks = options.Weeks,
				SecondsPerWeek = secondsPerWeek,
				RestructuringSeconds = rescueRules.RestructuringSeconds,
				RescueCashThreshold = rescueRules.CashThreshold,
				RescueReward = rescueRules.Reward,
				RescueCooldownSeconds = rescueRules.CooldownSeconds,
				RescueMaximumPerCrisis = rescueRules.MaximumPerCrisis,
				Commands = commands,
				BaselineMatched = baselineMatched,
				Cases = cases
			};
			Console.WriteLine(JsonSerializer.Serialize(summary, IndentedJsonOptions));
			return baselineMatched == false ? 1 : 0;
		}
		catch (Exception exception)
		{
			Console.Error.WriteLine($"Simulation harness failed: {exception.Message}");
			return 2;
		}
	}

	private static List<CaseSummary> RunCases(
		int seedStart,
		int caseCount,
		int weeks,
		int secondsPerWeek,
		RescueRules rescueRules,
		string[] commands
	)
	{
		List<CaseSummary> cases = new(caseCount);
		for (int index = 0; index < caseCount; index++)
		{
			int seed = checked(seedStart + index);
			CompanyState state = CompanySimulation.Create(0, seed);
			CompanySimulation simulation = new(state, rescueRules);
			List<CommandSummary> commandResults = new(commands.Length);
			foreach (string commandText in commands)
			{
				CompanyCommand command = ParseCommand(commandText);
				CommandResult result = simulation.ExecuteCommand(command);
				commandResults.Add(new CommandSummary
				{
					Command = commandText,
					Succeeded = result.Succeeded,
					ErrorCode = result.ErrorCode
				});
			}

			for (int week = 0; week < weeks; week++)
				simulation.Advance(secondsPerWeek);

			cases.Add(new CaseSummary
			{
				Seed = seed,
				WeeksAdvanced = weeks,
				GameSeconds = state.GameSeconds,
				Cash = state.Finance.Cash,
				Debt = state.Finance.Debt,
				Reputation = state.Reputation,
				ActiveOrders = state.Orders.Count(order => order.Active),
				ReleasedOrders = state.Orders.Count(order => order.Stage == OrderStage.Released),
				LedgerEntries = state.Finance.Transactions.Count,
				StateHash = ComputeStateHash(state),
				CommandResults = commandResults
			});
		}

		return cases;
	}

	private static CompanyCommand ParseCommand(string commandText)
	{
		string[] parts = commandText.Split(':');
		if (parts.Length == 1 && parts[0] == "buy-qa")
			return new BuyQaStandCommand();

		if (parts.Length == 2 && parts[0] == "accept" && TryParseInt(parts[1], out int orderId))
			return new AcceptOrderCommand(orderId);

		if (parts.Length == 3 && parts[0] == "priority" && TryParseInt(parts[1], out int priorityOrderId)
			&& TryParseInt(parts[2], out int priority))
			return new SetOrderPriorityCommand(priorityOrderId, priority);

		if (parts.Length == 2 && parts[0] == "resolve-event" && parts[1] is "accept" or "decline")
			return new ResolveOfficeEventCommand(parts[1] == "accept");

		throw new ArgumentException($"Unsupported command '{commandText}'. Use buy-qa, accept:<orderId>, priority:<orderId>:<0-2>, or resolve-event:<accept|decline>.");
	}

	private static bool TryParseInt(string value, out int result) =>
		int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result);

	private static string ComputeStateHash(CompanyState state)
	{
		byte[] stateBytes = JsonSerializer.SerializeToUtf8Bytes(state, JsonOptions);
		return Convert.ToHexString(SHA256.HashData(stateBytes)).ToLowerInvariant();
	}

	private static string FindProjectRoot()
	{
		foreach (string startPath in new[] { Environment.CurrentDirectory, AppContext.BaseDirectory })
		{
			DirectoryInfo current = new(startPath);
			while (current != null)
			{
				if (Directory.Exists(Path.Combine(current.FullName, "Assets", "_Project", "Runtime", "Core"))
					&& File.Exists(Path.Combine(current.FullName, "GameData", "balance.csv")))
					return current.FullName;

				current = current.Parent;
			}
		}

		throw new DirectoryNotFoundException("Could not locate the RD Corporation project root or GameData/balance.csv.");
	}

	private static int ReadSecondsPerWeek(string projectRoot)
	{
		int secondsPerWeek = ReadBalanceValue(projectRoot, "seconds_per_week");
		if (secondsPerWeek > 0)
			return secondsPerWeek;

		throw new InvalidDataException("GameData/balance.csv must define a positive seconds_per_week value.");
	}

	private static RescueRules ReadRescueRules(string projectRoot, int secondsPerWeek) => new(
		ReadBalanceValue(projectRoot, "restructure_duration"),
		ReadBalanceValue(projectRoot, "rescue_cash_threshold"),
		ReadBalanceValue(projectRoot, "rescue_reward"),
		ReadBalanceValue(projectRoot, "rescue_cooldown"),
		ReadBalanceValue(projectRoot, "rescue_max_per_crisis"),
		secondsPerWeek
	);

	private static int ReadBalanceValue(string projectRoot, string key)
	{
		string balancePath = Path.Combine(projectRoot, "GameData", "balance.csv");
		foreach (string line in File.ReadLines(balancePath).Skip(1))
		{
			string[] columns = line.Split(',');
			if (columns.Length >= 2 && columns[0] == key &&
				int.TryParse(columns[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
				return value;
		}

		throw new InvalidDataException($"GameData/balance.csv must define a valid {key} value.");
	}

	private static BaselineDocument CreateBaseline(
		HarnessOptions options,
		int secondsPerWeek,
		RescueRules rescueRules,
		string[] commands,
		List<CaseSummary> cases
	) => new()
	{
		FormatVersion = 2,
		SeedStart = options.SeedStart,
		CaseCount = options.CaseCount,
		Weeks = options.Weeks,
		SecondsPerWeek = secondsPerWeek,
		RestructuringSeconds = rescueRules.RestructuringSeconds,
		RescueCashThreshold = rescueRules.CashThreshold,
		RescueReward = rescueRules.Reward,
		RescueCooldownSeconds = rescueRules.CooldownSeconds,
		RescueMaximumPerCrisis = rescueRules.MaximumPerCrisis,
		Commands = commands,
		StateHashes = cases.Select(item => item.StateHash).ToArray()
	};

	private static bool BaselinesMatch(BaselineDocument expected, BaselineDocument actual)
	{
		return expected != null
			&& expected.FormatVersion == actual.FormatVersion
			&& expected.SeedStart == actual.SeedStart
			&& expected.CaseCount == actual.CaseCount
			&& expected.Weeks == actual.Weeks
			&& expected.SecondsPerWeek == actual.SecondsPerWeek
			&& expected.RestructuringSeconds == actual.RestructuringSeconds
			&& expected.RescueCashThreshold == actual.RescueCashThreshold
			&& expected.RescueReward == actual.RescueReward
			&& expected.RescueCooldownSeconds == actual.RescueCooldownSeconds
			&& expected.RescueMaximumPerCrisis == actual.RescueMaximumPerCrisis
			&& expected.Commands.SequenceEqual(actual.Commands)
			&& expected.StateHashes.SequenceEqual(actual.StateHashes, StringComparer.Ordinal);
	}
}

internal sealed class HarnessOptions
{
	public const string Usage = "Usage: dotnet run --project Tools\\SimulationHarness -- [--seed-start N] [--cases N] [--weeks N] [--command COMMAND ...] [--baseline PATH] [--verify-baseline | --write-baseline] [--help]";
	private const int DefaultSeedStart = 1337;
	private const int DefaultCaseCount = 10;
	private const int DefaultWeeks = 48;
	public int SeedStart { get; private set; } = DefaultSeedStart;
	public int CaseCount { get; private set; } = DefaultCaseCount;
	public int Weeks { get; private set; } = DefaultWeeks;
	public string BaselinePath { get; private set; }
	public bool VerifyBaseline { get; private set; }
	public bool WriteBaseline { get; private set; }
	public bool ShowHelp { get; private set; }
	public List<string> Commands { get; } = new();

	public static HarnessOptions Parse(string[] args)
	{
		HarnessOptions options = new();
		for (int index = 0; index < args.Length; index++)
		{
			string argument = args[index];
				switch (argument)
				{
				case "--help":
				case "-h":
					options.ShowHelp = true;
					break;
				case "--seed-start":
					options.SeedStart = ParseInt(NextValue(args, ref index, argument), argument, minimum: 0);
					break;
				case "--cases":
					options.CaseCount = ParseInt(NextValue(args, ref index, argument), argument, minimum: 1);
					break;
				case "--weeks":
					options.Weeks = ParseInt(NextValue(args, ref index, argument), argument, minimum: 0);
					break;
				case "--command":
					options.Commands.Add(NextValue(args, ref index, argument));
					break;
				case "--baseline":
					options.BaselinePath = NextValue(args, ref index, argument);
					break;
				case "--verify-baseline":
					options.VerifyBaseline = true;
					break;
				case "--write-baseline":
					options.WriteBaseline = true;
					break;
				default:
					throw new ArgumentException($"Unknown option '{argument}'. Use --help for usage.");
			}
		}

		if (options.VerifyBaseline && options.WriteBaseline)
			throw new ArgumentException("--verify-baseline and --write-baseline cannot be combined.");

		if (options.CaseCount > 1000)
			throw new ArgumentOutOfRangeException(nameof(options.CaseCount), "The case count cannot exceed 1000.");

		if (options.SeedStart > int.MaxValue - options.CaseCount + 1)
			throw new ArgumentOutOfRangeException(nameof(options.SeedStart), "The seed range exceeds Int32.MaxValue.");

		return options;
	}

	private static string NextValue(string[] args, ref int index, string option)
	{
		if (++index >= args.Length || args[index].StartsWith("--", StringComparison.Ordinal))
			throw new ArgumentException($"Option '{option}' requires a value.");

		return args[index];
	}

	private static int ParseInt(string value, string option, int minimum)
	{
		if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result) || result < minimum)
			throw new ArgumentException($"Option '{option}' must be an integer greater than or equal to {minimum}.");

		return result;
	}
}

internal sealed class HarnessSummary
{
	public int FormatVersion { get; set; }
	public int SeedStart { get; set; }
	public int CaseCount { get; set; }
	public int Weeks { get; set; }
	public int SecondsPerWeek { get; set; }
	public long RestructuringSeconds { get; set; }
	public int RescueCashThreshold { get; set; }
	public int RescueReward { get; set; }
	public long RescueCooldownSeconds { get; set; }
	public int RescueMaximumPerCrisis { get; set; }
	public string[] Commands { get; set; }
	public bool? BaselineMatched { get; set; }
	public List<CaseSummary> Cases { get; set; }
}

internal sealed class CaseSummary
{
	public int Seed { get; set; }
	public int WeeksAdvanced { get; set; }
	public long GameSeconds { get; set; }
	public long Cash { get; set; }
	public long Debt { get; set; }
	public int Reputation { get; set; }
	public int ActiveOrders { get; set; }
	public int ReleasedOrders { get; set; }
	public int LedgerEntries { get; set; }
	public string StateHash { get; set; }
	public List<CommandSummary> CommandResults { get; set; }
}

internal sealed class CommandSummary
{
	public string Command { get; set; }
	public bool Succeeded { get; set; }
	public string ErrorCode { get; set; }
}

internal sealed class BaselineDocument
{
	public int FormatVersion { get; set; }
	public int SeedStart { get; set; }
	public int CaseCount { get; set; }
	public int Weeks { get; set; }
	public int SecondsPerWeek { get; set; }
	public long RestructuringSeconds { get; set; }
	public int RescueCashThreshold { get; set; }
	public int RescueReward { get; set; }
	public long RescueCooldownSeconds { get; set; }
	public int RescueMaximumPerCrisis { get; set; }
	public string[] Commands { get; set; }
	public string[] StateHashes { get; set; }
}