using System;
using System.Collections.Generic;
using System.Linq;

namespace RD.Corporation
{
	public sealed class CommandResult
	{
		private static readonly IReadOnlyList<object> EmptyArguments = Array.AsReadOnly(Array.Empty<object>());

		private CommandResult(bool succeeded, string errorCode, IReadOnlyList<object> arguments)
		{
			Succeeded = succeeded;
			ErrorCode = errorCode;
			Arguments = arguments;
		}

		public bool Succeeded { get; }
		public string ErrorCode { get; }
		public IReadOnlyList<object> Arguments { get; }

		public static CommandResult Success() => new(true, null, EmptyArguments);

		public static CommandResult Rejected(string errorCode, params object[] arguments)
		{
			if (string.IsNullOrWhiteSpace(errorCode))
			{
				throw new ArgumentException("A rejected command requires a stable error code.", nameof(errorCode));
			}

			object[] copy = arguments == null ? Array.Empty<object>() : (object[])arguments.Clone();
			return new CommandResult(false, errorCode, Array.AsReadOnly(copy));
		}
	}

	public abstract class CompanyCommand
	{
		public virtual long? ExpectedRevision => null;
		internal abstract CommandResult Execute(CompanySimulation simulation, CompanyState state);
	}

	public sealed class BuyQaStandCommand : CompanyCommand
	{
		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			if (state.HasQaStand)
			{
				return CommandResult.Rejected("office.qa_already_owned");
			}

			PlacementIssue issue = simulation.PreviewPlacement(FurnitureKind.QaStand, 7, 2, 0);
			if (issue != PlacementIssue.Valid)
			{
				return CommandResult.Rejected("office.placement_invalid", issue);
			}

			return simulation.BuildForCommand(FurnitureKind.QaStand, 7, 2, 0)
				? CommandResult.Success()
				: CommandResult.Rejected("office.qa_purchase_rejected");
		}
	}

	public sealed class AcceptOrderCommand : CompanyCommand
	{
		public AcceptOrderCommand(int orderId, bool rush = false, bool reuse = true)
		{
			OrderId = orderId;
			Rush = rush;
			Reuse = reuse;
		}

		public int OrderId { get; }
		public bool Rush { get; }
		public bool Reuse { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			OrderState order = state.Orders.Find(item => item.Id == OrderId);
			if (order == null)
			{
				return CommandResult.Rejected("order.not_found", OrderId);
			}

			if (order.Stage != OrderStage.Offered)
			{
				return CommandResult.Rejected("order.not_available", OrderId);
			}

			if (state.Orders.Count(item => item.Active) >= 3)
			{
				return CommandResult.Rejected("order.active_limit");
			}

			OrderDefinition definition = OrderCatalog.Get(order.TemplateId);
			if (order.TemplateId != OrderCatalog.RescueId &&
				((!order.LegacyOffer && !CompanySimulation.DistrictUnlocked(OrderCatalog.DistrictOf(order.TemplateId), state.Chapter)) ||
				 state.Orders.Any(item => item.Active && OrderCatalog.Get(item.TemplateId).ClientKey == definition.ClientKey)))
			{
				return CommandResult.Rejected("order.unavailable", OrderId);
			}

			RecipePreview recipe = simulation.PreviewRecipe(order.TemplateId, Rush, Reuse);
			if (Rush && (order.TemplateId == OrderCatalog.RescueId || recipe.ExpectedQuality < definition.QualityThreshold))
			{
				return CommandResult.Rejected("order.rush_unavailable", OrderId);
			}

			return simulation.Accept(OrderId, Rush, Reuse)
				? CommandResult.Success()
				: CommandResult.Rejected("order.accept_rejected", OrderId);
		}
	}

	public sealed class SetOrderPriorityCommand : CompanyCommand
	{
		public SetOrderPriorityCommand(int orderId, int priority)
		{
			OrderId = orderId;
			Priority = priority;
		}

		public int OrderId { get; }
		public int Priority { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			OrderState order = state.Orders.Find(item => item.Id == OrderId);
			if (order == null)
			{
				return CommandResult.Rejected("order.not_found", OrderId);
			}

			if (!order.Active || Priority < 0 || Priority > 2)
			{
				return CommandResult.Rejected("order.priority_invalid", OrderId, Priority);
			}

			return simulation.SetPriority(OrderId, Priority)
				? CommandResult.Success()
				: CommandResult.Rejected("order.priority_rejected", OrderId);
		}
	}

	public sealed class CancelOrderCommand : CompanyCommand
	{
		public CancelOrderCommand(int orderId) => OrderId = orderId;
		public int OrderId { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			OrderState order = state.Orders.Find(item => item.Id == OrderId);
			if (order == null)
			{
				return CommandResult.Rejected("order.not_found", OrderId);
			}

			if (!order.Active || order.TemplateId == OrderCatalog.RescueId)
			{
				return CommandResult.Rejected("order.cannot_cancel", OrderId);
			}

			return simulation.Cancel(OrderId)
				? CommandResult.Success()
				: CommandResult.Rejected("order.cancel_rejected", OrderId);
		}
	}

	public sealed class RetryVerificationCommand : CompanyCommand
	{
		public RetryVerificationCommand(int orderId) => OrderId = orderId;
		public int OrderId { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			OrderState order = state.Orders.Find(item => item.Id == OrderId);
			if (order == null)
			{
				return CommandResult.Rejected("order.not_found", OrderId);
			}

			if (order.Stage != OrderStage.Rework)
			{
				return CommandResult.Rejected("order.not_in_rework", OrderId);
			}

			return simulation.RetryVerification(OrderId)
				? CommandResult.Success()
				: CommandResult.Rejected("order.retry_rejected", OrderId);
		}
	}

	public sealed class RebuildRecipeCommand : CompanyCommand
	{
		public RebuildRecipeCommand(int orderId) => OrderId = orderId;
		public int OrderId { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			OrderState order = state.Orders.Find(item => item.Id == OrderId);
			if (order == null)
			{
				return CommandResult.Rejected("order.not_found", OrderId);
			}

			if (order.Stage != OrderStage.Rework || order.ReusedModules == Capability.None)
			{
				return CommandResult.Rejected("order.recipe_cannot_rebuild", OrderId);
			}

			return simulation.RebuildRecipe(OrderId)
				? CommandResult.Success()
				: CommandResult.Rejected("order.recipe_rebuild_rejected", OrderId);
		}
	}

	public sealed class SelectDistrictCommand : CompanyCommand
	{
		public SelectDistrictCommand(District district) => District = district;
		public District District { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			if (!CompanySimulation.DistrictUnlocked(District, state.Chapter))
			{
				return CommandResult.Rejected("district.locked", District);
			}

			return simulation.SelectDistrict(District)
				? CommandResult.Success()
				: CommandResult.Rejected("district.selection_rejected", District);
		}
	}

	public sealed class BuildFurnitureCommand : CompanyCommand
	{
		private readonly long? _expectedRevision;

		public BuildFurnitureCommand(FurnitureKind kind, int x, int z, int rotation, long? expectedRevision = null)
		{
			Kind = kind;
			X = x;
			Z = z;
			Rotation = rotation;
			_expectedRevision = expectedRevision;
		}

		public FurnitureKind Kind { get; }
		public int X { get; }
		public int Z { get; }
		public int Rotation { get; }
		public override long? ExpectedRevision => _expectedRevision;

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			PlacementIssue issue = simulation.PreviewPlacement(Kind, X, Z, Rotation);
			if (issue != PlacementIssue.Valid)
			{
				return CommandResult.Rejected("office.placement_invalid", issue);
			}

			return simulation.BuildForCommand(Kind, X, Z, Rotation)
				? CommandResult.Success()
				: CommandResult.Rejected("office.build_rejected", Kind);
		}
	}

	public sealed class MoveFurnitureCommand : CompanyCommand
	{
		private readonly long? _expectedRevision;

		public MoveFurnitureCommand(int furnitureId, int x, int z, int rotation, long? expectedRevision = null)
		{
			FurnitureId = furnitureId;
			X = x;
			Z = z;
			Rotation = rotation;
			_expectedRevision = expectedRevision;
		}

		public int FurnitureId { get; }
		public int X { get; }
		public int Z { get; }
		public int Rotation { get; }
		public override long? ExpectedRevision => _expectedRevision;

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			FurnitureState item = state.Furniture.Find(value => value.Id == FurnitureId);
			if (item == null)
			{
				return CommandResult.Rejected("office.furniture_not_found", FurnitureId);
			}

			PlacementIssue issue = simulation.PreviewPlacement(item.Kind, X, Z, Rotation, FurnitureId);
			if (issue != PlacementIssue.Valid)
			{
				return CommandResult.Rejected("office.placement_invalid", issue);
			}

			return simulation.MoveFurnitureForCommand(FurnitureId, X, Z, Rotation)
				? CommandResult.Success()
				: CommandResult.Rejected("office.move_rejected", FurnitureId);
		}
	}

	public sealed class StoreFurnitureCommand : CompanyCommand
	{
		public StoreFurnitureCommand(int furnitureId, bool confirmActiveResourceShutdown = false)
		{
			FurnitureId = furnitureId;
			ConfirmActiveResourceShutdown = confirmActiveResourceShutdown;
		}
		public int FurnitureId { get; }
		public bool ConfirmActiveResourceShutdown { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			PlacementIssue issue = simulation.StoreFurniture(FurnitureId, ConfirmActiveResourceShutdown);
			return issue == PlacementIssue.Valid
				? CommandResult.Success()
				: CommandResult.Rejected(issue == PlacementIssue.AssignedDesk
					? "office.furniture_assigned"
					: "office.store_rejected", FurnitureId, issue);
		}
	}

	public sealed class PlaceStoredFurnitureCommand : CompanyCommand
	{
		private readonly long? _expectedRevision;

		public PlaceStoredFurnitureCommand(int furnitureId, int x, int z, int rotation, long? expectedRevision = null)
		{
			FurnitureId = furnitureId;
			X = x;
			Z = z;
			Rotation = rotation;
			_expectedRevision = expectedRevision;
		}

		public int FurnitureId { get; }
		public int X { get; }
		public int Z { get; }
		public int Rotation { get; }
		public override long? ExpectedRevision => _expectedRevision;

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			PlacementIssue issue = simulation.PreviewStoredPlacement(FurnitureId, X, Z, Rotation);
			if (issue != PlacementIssue.Valid)
			{
				return CommandResult.Rejected("office.placement_invalid", issue);
			}

			return simulation.PlaceStoredFurnitureForCommand(FurnitureId, X, Z, Rotation)
				? CommandResult.Success()
				: CommandResult.Rejected("office.place_rejected", FurnitureId);
		}
	}

	public sealed class UndoFurnitureCommand : CompanyCommand
	{
		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state) =>
			simulation.UndoFurniture()
				? CommandResult.Success()
				: CommandResult.Rejected("office.undo_unavailable");
	}

	public sealed class SellFurnitureCommand : CompanyCommand
	{
		public SellFurnitureCommand(int furnitureId, bool confirmed = false)
		{
			FurnitureId = furnitureId;
			Confirmed = confirmed;
		}
		public int FurnitureId { get; }
		public bool Confirmed { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			if (!Confirmed)
			{
				return CommandResult.Rejected("office.sale_confirmation_required", FurnitureId);
			}

			if (state.Furniture.Find(item => item.Id == FurnitureId) == null)
			{
				return CommandResult.Rejected("office.furniture_not_found", FurnitureId);
			}

			if (state.Employees.Any(worker => worker.DeskId == FurnitureId))
			{
				return CommandResult.Rejected("office.furniture_assigned", FurnitureId);
			}

			return simulation.SellFurniture(FurnitureId, confirmActiveResourceShutdown: true)
				? CommandResult.Success()
				: CommandResult.Rejected("office.sale_rejected", FurnitureId);
		}
	}

	public sealed class HireEmployeeCommand : CompanyCommand
	{
		public HireEmployeeCommand(int definitionId) => DefinitionId = definitionId;
		public int DefinitionId { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			if (!EmployeeCatalog.IsKnown(DefinitionId))
			{
				return CommandResult.Rejected("employee.definition_not_found", DefinitionId);
			}

			if (state.Employees.Any(worker => worker.DefinitionId == DefinitionId))
			{
				return CommandResult.Rejected("employee.already_hired", DefinitionId);
			}

			EmployeeDefinition candidate = EmployeeCatalog.Get(DefinitionId);
			if (!EmployeeCatalog.CanRecruit(candidate, state.Chapter))
			{
				return CommandResult.Rejected("employee.locked", DefinitionId);
			}

			if (!state.Furniture.Any(item => OfficeGrid.IsWorkplace(item.Kind) &&
				!state.Employees.Any(worker => worker.DeskId == item.Id)))
			{
				return CommandResult.Rejected("office.no_free_desk");
			}

			if (!FinanceSystem.CanSpend(state.Finance, candidate.Fee))
			{
				return CommandResult.Rejected("company.insufficient_funds", candidate.Fee);
			}

			if (state.NextEmployeeId <= 0 || state.Employees.Any(worker => worker.Id >= state.NextEmployeeId))
			{
				return CommandResult.Rejected("employee.instance_ids_exhausted");
			}

			try
			{
				checked
				{
					_ = state.NextEmployeeId + 1;
				}
			}
			catch (OverflowException)
			{
				return CommandResult.Rejected("employee.instance_ids_exhausted");
			}

			return simulation.Hire(DefinitionId)
				? CommandResult.Success()
				: CommandResult.Rejected("employee.hire_rejected", DefinitionId);
		}
	}

	public sealed class HireCandidateCommand : CompanyCommand
	{
		public HireCandidateCommand(int candidateId) => CandidateId = candidateId;
		public int CandidateId { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			EmployeeCandidateState candidate = state.Candidates.Find(item => item.Id == CandidateId);
			if (candidate == null)
			{
				return CommandResult.Rejected("employee.candidate_not_found", CandidateId);
			}

			if (!EmployeeCatalog.CanRecruit(candidate.Role, state.Chapter))
			{
				return CommandResult.Rejected("employee.locked", CandidateId);
			}

			if (!state.Furniture.Any(item => OfficeGrid.IsWorkplace(item.Kind) &&
				!state.Employees.Any(worker => worker.DeskId == item.Id)))
			{
				return CommandResult.Rejected("office.no_free_desk");
			}

			if (!FinanceSystem.CanSpend(state.Finance, candidate.Fee))
			{
				return CommandResult.Rejected("company.insufficient_funds", candidate.Fee);
			}

			if (state.NextEmployeeId <= 0 || state.Employees.Any(worker => worker.Id >= state.NextEmployeeId))
			{
				return CommandResult.Rejected("employee.instance_ids_exhausted");
			}

			try
			{
				checked
				{
					_ = state.NextEmployeeId + 1;
				}
			}
			catch (OverflowException)
			{
				return CommandResult.Rejected("employee.instance_ids_exhausted");
			}

			return simulation.HireCandidate(CandidateId)
				? CommandResult.Success()
				: CommandResult.Rejected("employee.hire_rejected", CandidateId);
		}
	}

	public sealed class DismissEmployeeCommand : CompanyCommand
	{
		public DismissEmployeeCommand(int employeeId) => EmployeeId = employeeId;
		public int EmployeeId { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			if (!state.Employees.Any(worker => worker.Id == EmployeeId))
			{
				return CommandResult.Rejected("employee.not_found", EmployeeId);
			}

			return simulation.Dismiss(EmployeeId)
				? CommandResult.Success()
				: CommandResult.Rejected("employee.dismiss_rejected", EmployeeId);
		}
	}

	public sealed class AssignEmployeeCommand : CompanyCommand
	{
		public AssignEmployeeCommand(int employeeId, int orderId)
		{
			EmployeeId = employeeId;
			OrderId = orderId;
		}

		public int EmployeeId { get; }
		public int OrderId { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			EmployeeState worker = state.Employees.Find(item => item.Id == EmployeeId);
			if (worker == null)
			{
				return CommandResult.Rejected("employee.not_found", EmployeeId);
			}

			if (OrderId != 0)
			{
				OrderState order = state.Orders.Find(item => item.Id == OrderId);
				if (order == null || !order.Active)
				{
					return CommandResult.Rejected("order.not_assignable", OrderId);
				}

				if (EmployeeCatalog.RoleOf(worker) == EmployeeRole.SupportSpecialist)
				{
					return CommandResult.Rejected("employee.role_ineligible", EmployeeId);
				}
			}

			return simulation.Assign(EmployeeId, OrderId)
				? CommandResult.Success()
				: CommandResult.Rejected("employee.assignment_rejected", EmployeeId, OrderId);
		}
	}

	public sealed class TrainEmployeeCommand : CompanyCommand
	{
		public TrainEmployeeCommand(int employeeId) => EmployeeId = employeeId;
		public int EmployeeId { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			EmployeeState worker = state.Employees.Find(item => item.Id == EmployeeId);
			if (worker == null)
			{
				return CommandResult.Rejected("employee.not_found", EmployeeId);
			}

			if (worker.TrainingEndsAt != 0 || worker.Resting || EmployeeCatalog.SkillOf(worker) >= 5)
			{
				return CommandResult.Rejected("employee.training_unavailable", EmployeeId);
			}

			int price = EmployeeCatalog.TrainingPrice(worker);
			if (!FinanceSystem.CanSpend(state.Finance, price))
			{
				return CommandResult.Rejected("company.insufficient_funds", price);
			}

			return simulation.Train(EmployeeId)
				? CommandResult.Success()
				: CommandResult.Rejected("employee.training_rejected", EmployeeId);
		}
	}

	public sealed class SetEmployeeRestingCommand : CompanyCommand
	{
		public SetEmployeeRestingCommand(int employeeId, bool resting)
		{
			EmployeeId = employeeId;
			Resting = resting;
		}

		public int EmployeeId { get; }
		public bool Resting { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			EmployeeState worker = state.Employees.Find(item => item.Id == EmployeeId);
			if (worker == null)
			{
				return CommandResult.Rejected("employee.not_found", EmployeeId);
			}

			if ((Resting && worker.Fatigue <= 0) || worker.TrainingEndsAt != 0 || worker.Resting == Resting)
			{
				return CommandResult.Rejected("employee.rest_unavailable", EmployeeId);
			}

			return simulation.SetEmployeeResting(EmployeeId, Resting)
				? CommandResult.Success()
				: CommandResult.Rejected("employee.rest_rejected", EmployeeId);
		}
	}

	public sealed class SetTeamCrunchCommand : CompanyCommand
	{
		public SetTeamCrunchCommand(bool enabled) => Enabled = enabled;
		public bool Enabled { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			if (Enabled && !simulation.CanStartTeamCrunch)
			{
				return CommandResult.Rejected("company.crunch_unavailable");
			}

			if (!Enabled && !simulation.IsCrunchActive)
			{
				return CommandResult.Rejected("company.crunch_inactive");
			}

			return simulation.SetTeamCrunch(Enabled)
				? CommandResult.Success()
				: CommandResult.Rejected("company.crunch_rejected");
		}
	}

	public sealed class ChangeEmployeeDeskCommand : CompanyCommand
	{
		public ChangeEmployeeDeskCommand(int employeeId, int deskId)
		{
			EmployeeId = employeeId;
			DeskId = deskId;
		}

		public int EmployeeId { get; }
		public int DeskId { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			if (!state.Employees.Any(worker => worker.Id == EmployeeId))
			{
				return CommandResult.Rejected("employee.not_found", EmployeeId);
			}

			if (!state.Furniture.Any(item => item.Id == DeskId && OfficeGrid.IsWorkplace(item.Kind)))
			{
				return CommandResult.Rejected("office.desk_not_found", DeskId);
			}

			if (state.Employees.Any(worker => worker.Id != EmployeeId && worker.DeskId == DeskId))
			{
				return CommandResult.Rejected("office.desk_occupied", DeskId);
			}

			return simulation.ChangeDesk(EmployeeId, DeskId)
				? CommandResult.Success()
				: CommandResult.Rejected("employee.desk_change_rejected", EmployeeId, DeskId);
		}
	}

	public sealed class SetSupportDutyCommand : CompanyCommand
	{
		public SetSupportDutyCommand(int employeeId, bool enabled)
		{
			EmployeeId = employeeId;
			Enabled = enabled;
		}

		public int EmployeeId { get; }
		public bool Enabled { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			EmployeeState worker = state.Employees.Find(item => item.Id == EmployeeId);
			if (worker == null)
			{
				return CommandResult.Rejected("employee.not_found", EmployeeId);
			}

			if (Enabled && !simulation.CanSupport(EmployeeCatalog.RoleOf(worker)))
			{
				return CommandResult.Rejected("employee.cannot_support", EmployeeId);
			}

			return simulation.SetSupportDuty(EmployeeId, Enabled)
				? CommandResult.Success()
				: CommandResult.Rejected("employee.support_duty_rejected", EmployeeId);
		}
	}

	public sealed class OfficeRelocationFurniture
	{
		internal OfficeRelocationFurniture(int furnitureId, bool isPlaced, int x, int z, int rotation)
		{
			FurnitureId = furnitureId;
			IsPlaced = isPlaced;
			X = x;
			Z = z;
			Rotation = rotation;
		}

		public int FurnitureId { get; }
		public bool IsPlaced { get; internal set; }
		public int X { get; internal set; }
		public int Z { get; internal set; }
		public int Rotation { get; internal set; }

		internal OfficeRelocationFurniture Copy() => new(FurnitureId, IsPlaced, X, Z, Rotation);
	}

	public sealed class OfficeRelocationDraft
	{
		private readonly List<OfficeRelocationFurniture> _furniture;
		private readonly IReadOnlyList<OfficeRelocationFurniture> _furnitureView;

		internal OfficeRelocationDraft(string targetOfficeId, long expectedRevision, IEnumerable<OfficeRelocationFurniture> furniture)
		{
			TargetOfficeId = targetOfficeId;
			ExpectedRevision = expectedRevision;
			_furniture = furniture.Select(item => item.Copy()).ToList();
			_furnitureView = Array.AsReadOnly(_furniture.ToArray());
		}

		public string TargetOfficeId { get; }
		public long ExpectedRevision { get; }
		public IReadOnlyList<OfficeRelocationFurniture> Furniture => _furnitureView;

		public bool MoveFurniture(int furnitureId, int x, int z, int rotation)
		{
			OfficeRelocationFurniture item = _furniture.Find(value => value.FurnitureId == furnitureId);
			if (item == null || rotation < 0 || rotation > 3)
			{
				return false;
			}

			item.IsPlaced = true;
			item.X = x;
			item.Z = z;
			item.Rotation = rotation;
			return true;
		}

		public bool StoreFurniture(int furnitureId)
		{
			OfficeRelocationFurniture item = _furniture.Find(value => value.FurnitureId == furnitureId);
			if (item == null)
			{
				return false;
			}

			item.IsPlaced = false;
			return true;
		}

		internal IReadOnlyList<OfficeRelocationFurniture> Items => _furniture;

		internal OfficeRelocationDraft Copy() => new(TargetOfficeId, ExpectedRevision, _furniture);
	}

	public sealed class OfficeRelocationPreview
	{
		public OfficeRelocationPreview(
			bool isValid,
			string errorCode,
			int moveCost,
			int currentMonthlyRent,
			int targetMonthlyRent,
			int employeeCount,
			int targetCapacity,
			PlacementIssue layoutIssue,
			int currentCapacity = 0,
			int currentPowerCapacity = 0,
			int placedFurnitureCount = 0,
			int inventoryCount = 0,
			long powerDraw = 0,
			int targetPowerCapacity = 0,
			string actionTarget = null,
			string currentOfficeId = null,
			string targetOfficeId = null,
			IReadOnlyList<int> employeesWithoutDesk = null
		)
		{
			IsValid = isValid;
			ErrorCode = errorCode;
			MoveCost = moveCost;
			CurrentMonthlyRent = currentMonthlyRent;
			TargetMonthlyRent = targetMonthlyRent;
			EmployeeCount = employeeCount;
			TargetCapacity = targetCapacity;
			LayoutIssue = layoutIssue;
			CurrentCapacity = currentCapacity;
			CurrentPowerCapacity = currentPowerCapacity;
			PlacedFurnitureCount = placedFurnitureCount;
			InventoryCount = inventoryCount;
			PowerDraw = powerDraw;
			TargetPowerCapacity = targetPowerCapacity;
			ActionTarget = actionTarget;
			CurrentOfficeId = currentOfficeId;
			TargetOfficeId = targetOfficeId;
			EmployeesWithoutDesk = Array.AsReadOnly((employeesWithoutDesk ?? Array.Empty<int>()).ToArray());
		}

		public bool IsValid { get; }
		public string ErrorCode { get; }
		public int MoveCost { get; }
		public int CurrentMonthlyRent { get; }
		public int TargetMonthlyRent { get; }
		public int EmployeeCount { get; }
		public int TargetCapacity { get; }
		public PlacementIssue LayoutIssue { get; }
		public int CurrentCapacity { get; }
		public int CurrentPowerCapacity { get; }
		public int PlacedFurnitureCount { get; }
		public int InventoryCount { get; }
		public long PowerDraw { get; }
		public int TargetPowerCapacity { get; }
		public string ActionTarget { get; }
		public string CurrentOfficeId { get; }
		public string TargetOfficeId { get; }
		public IReadOnlyList<int> EmployeesWithoutDesk { get; }
	}

	public sealed class RelocateOfficeCommand : CompanyCommand
	{
		private readonly OfficeRelocationDraft _draft;

		public RelocateOfficeCommand(OfficeRelocationDraft draft)
		{
			_draft = (draft ?? throw new ArgumentNullException(nameof(draft))).Copy();
		}

		public override long? ExpectedRevision => _draft.ExpectedRevision;

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state) =>
			simulation.RelocateOfficeForCommand(_draft);
	}

	public sealed class ExpandOfficeCommand : CompanyCommand
	{
		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			if (state.Expanded)
			{
				return CommandResult.Rejected("office.already_expanded");
			}

			if (!FinanceSystem.CanSpend(state.Finance, simulation.ExpansionCost))
			{
				return CommandResult.Rejected("company.insufficient_funds", simulation.ExpansionCost);
			}

			if (state.Reputation < simulation.ExpansionReputationRequired)
			{
				return CommandResult.Rejected("office.reputation_too_low", simulation.ExpansionReputationRequired);
			}

			return simulation.Expand()
				? CommandResult.Success()
				: CommandResult.Rejected("office.expansion_rejected");
		}
	}

	public sealed class StabilizeModuleCommand : CompanyCommand
	{
		public StabilizeModuleCommand(Capability capability) => Capability = capability;
		public Capability Capability { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			ModuleState module = simulation.LatestModule(Capability);
			if (module == null)
			{
				return CommandResult.Rejected("module.not_found", Capability);
			}

			if (module.Debt == 0 && state.Chapter < CampaignChapter.DistrictPlatform)
			{
				return CommandResult.Rejected("module.stabilization_unavailable", Capability);
			}

			if (state.Operations.Any(job => job.Capability == Capability && job.ClientId == 0))
			{
				return CommandResult.Rejected("module.stabilization_pending", Capability);
			}

			return simulation.Stabilize(Capability)
				? CommandResult.Success()
				: CommandResult.Rejected("module.stabilization_rejected", Capability);
		}
	}

	public sealed class MigrateClientCommand : CompanyCommand
	{
		public MigrateClientCommand(int orderId, Capability capability)
		{
			OrderId = orderId;
			Capability = capability;
		}

		public int OrderId { get; }
		public Capability Capability { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			OrderState client = state.Orders.Find(item => item.Id == OrderId);
			ModulePin pin = client?.Pins.Find(item => item.Capability == Capability);
			ModuleState target = simulation.LatestModule(Capability);
			if (client == null || !CompanySimulation.IsClient(client) || pin == null || target == null || pin.Version >= target.Version)
			{
				return CommandResult.Rejected("module.migration_unavailable", OrderId, Capability);
			}

			if (state.Operations.Any(job => job.ClientId == OrderId && job.Capability == Capability))
			{
				return CommandResult.Rejected("module.migration_pending", OrderId, Capability);
			}

			return simulation.MigrateClient(OrderId, Capability)
				? CommandResult.Success()
				: CommandResult.Rejected("module.migration_rejected", OrderId, Capability);
		}
	}

	public sealed class ResolveOfficeEventCommand : CompanyCommand
	{
		public ResolveOfficeEventCommand(bool accept) => Accept = accept;
		public bool Accept { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			if (state.Notice == null || state.Notice.ExpiresAt <= state.GameSeconds)
			{
				return CommandResult.Rejected("event.not_available");
			}

			OfficeEventKind kind = state.Notice.Kind;
			return simulation.ResolveEvent(Accept)
				? CommandResult.Success()
				: CommandResult.Rejected("event.resolve_rejected", kind);
		}
	}

	public sealed class CloseCompanyCommand : CompanyCommand
	{
		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state) =>
			simulation.CloseCompany()
				? CommandResult.Success()
				: CommandResult.Rejected("company.already_closed");
	}

	public sealed class DeclineRescueCommand : CompanyCommand
	{
		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			if (!simulation.CanDeclineRescue)
			{
				return CommandResult.Rejected("company.rescue_decline_unavailable");
			}

			return simulation.DeclineRescue()
				? CommandResult.Success()
				: CommandResult.Rejected("company.rescue_decline_rejected");
		}
	}
}