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
				throw new ArgumentException("A rejected command requires a stable error code.", nameof(errorCode));

			object[] copy = arguments == null ? Array.Empty<object>() : (object[])arguments.Clone();
			return new CommandResult(false, errorCode, Array.AsReadOnly(copy));
		}
	}

	public abstract class CompanyCommand
	{
		internal abstract CommandResult Execute(CompanySimulation simulation, CompanyState state);
	}

	public sealed class BuyQaStandCommand : CompanyCommand
	{
		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			if (state.HasQaStand)
				return CommandResult.Rejected("office.qa_already_owned");

			PlacementIssue issue = simulation.PreviewPlacement(FurnitureKind.QaStand, 7, 2, 0);
			if (issue != PlacementIssue.Valid)
				return CommandResult.Rejected("office.placement_invalid", issue);

			return simulation.BuyQaStand()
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
				return CommandResult.Rejected("order.not_found", OrderId);

			if (order.Stage != OrderStage.Offered)
				return CommandResult.Rejected("order.not_available", OrderId);

			if (state.Orders.Count(item => item.Active) >= 3)
				return CommandResult.Rejected("order.active_limit");

			OrderDefinition definition = OrderCatalog.Get(order.TemplateId);
			if (order.TemplateId != OrderCatalog.RescueId &&
				((!order.LegacyOffer && !CompanySimulation.DistrictUnlocked(OrderCatalog.DistrictOf(order.TemplateId), state.Chapter)) ||
				 state.Orders.Any(item => item.Active && OrderCatalog.Get(item.TemplateId).ClientKey == definition.ClientKey)))
				return CommandResult.Rejected("order.unavailable", OrderId);

			RecipePreview recipe = simulation.PreviewRecipe(order.TemplateId, Rush, Reuse);
			if (Rush && (order.TemplateId == OrderCatalog.RescueId || recipe.ExpectedQuality < definition.QualityThreshold))
				return CommandResult.Rejected("order.rush_unavailable", OrderId);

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
				return CommandResult.Rejected("order.not_found", OrderId);

			if (!order.Active || Priority < 0 || Priority > 2)
				return CommandResult.Rejected("order.priority_invalid", OrderId, Priority);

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
				return CommandResult.Rejected("order.not_found", OrderId);

			if (!order.Active || order.TemplateId == OrderCatalog.RescueId)
				return CommandResult.Rejected("order.cannot_cancel", OrderId);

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
				return CommandResult.Rejected("order.not_found", OrderId);

			if (order.Stage != OrderStage.Rework)
				return CommandResult.Rejected("order.not_in_rework", OrderId);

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
				return CommandResult.Rejected("order.not_found", OrderId);

			if (order.Stage != OrderStage.Rework || order.ReusedModules == Capability.None)
				return CommandResult.Rejected("order.recipe_cannot_rebuild", OrderId);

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
				return CommandResult.Rejected("district.locked", District);

			return simulation.SelectDistrict(District)
				? CommandResult.Success()
				: CommandResult.Rejected("district.selection_rejected", District);
		}
	}

	public sealed class BuildFurnitureCommand : CompanyCommand
	{
		public BuildFurnitureCommand(FurnitureKind kind, int x, int z, int rotation)
		{
			Kind = kind;
			X = x;
			Z = z;
			Rotation = rotation;
		}

		public FurnitureKind Kind { get; }
		public int X { get; }
		public int Z { get; }
		public int Rotation { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			PlacementIssue issue = simulation.PreviewPlacement(Kind, X, Z, Rotation);
			if (issue != PlacementIssue.Valid)
				return CommandResult.Rejected("office.placement_invalid", issue);

			return simulation.Build(Kind, X, Z, Rotation)
				? CommandResult.Success()
				: CommandResult.Rejected("office.build_rejected", Kind);
		}
	}

	public sealed class MoveFurnitureCommand : CompanyCommand
	{
		public MoveFurnitureCommand(int furnitureId, int x, int z, int rotation)
		{
			FurnitureId = furnitureId;
			X = x;
			Z = z;
			Rotation = rotation;
		}

		public int FurnitureId { get; }
		public int X { get; }
		public int Z { get; }
		public int Rotation { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			FurnitureState item = state.Furniture.Find(value => value.Id == FurnitureId);
			if (item == null)
				return CommandResult.Rejected("office.furniture_not_found", FurnitureId);

			PlacementIssue issue = simulation.PreviewPlacement(item.Kind, X, Z, Rotation, FurnitureId);
			if (issue != PlacementIssue.Valid)
				return CommandResult.Rejected("office.placement_invalid", issue);

			return simulation.MoveFurniture(FurnitureId, X, Z, Rotation)
				? CommandResult.Success()
				: CommandResult.Rejected("office.move_rejected", FurnitureId);
		}
	}

	public sealed class SellFurnitureCommand : CompanyCommand
	{
		public SellFurnitureCommand(int furnitureId) => FurnitureId = furnitureId;
		public int FurnitureId { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			if (state.Furniture.Find(item => item.Id == FurnitureId) == null)
				return CommandResult.Rejected("office.furniture_not_found", FurnitureId);

			if (state.Employees.Any(worker => worker.DeskId == FurnitureId))
				return CommandResult.Rejected("office.furniture_assigned", FurnitureId);

			return simulation.SellFurniture(FurnitureId)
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
				return CommandResult.Rejected("employee.definition_not_found", DefinitionId);

			if (state.Employees.Any(worker => worker.DefinitionId == DefinitionId))
				return CommandResult.Rejected("employee.already_hired", DefinitionId);

			EmployeeDefinition candidate = EmployeeCatalog.Get(DefinitionId);
			if (!EmployeeCatalog.CanRecruit(candidate, state.Chapter))
				return CommandResult.Rejected("employee.locked", DefinitionId);

			if (!state.Furniture.Any(item => item.Kind == FurnitureKind.Desk &&
				!state.Employees.Any(worker => worker.DeskId == item.Id)))
				return CommandResult.Rejected("office.no_free_desk");

			if (!FinanceSystem.CanSpend(state.Finance, candidate.Fee))
				return CommandResult.Rejected("company.insufficient_funds", candidate.Fee);

			if (state.NextEmployeeId <= 0 || state.Employees.Any(worker => worker.Id >= state.NextEmployeeId))
				return CommandResult.Rejected("employee.instance_ids_exhausted");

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

	public sealed class DismissEmployeeCommand : CompanyCommand
	{
		public DismissEmployeeCommand(int employeeId) => EmployeeId = employeeId;
		public int EmployeeId { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			if (!state.Employees.Any(worker => worker.Id == EmployeeId))
				return CommandResult.Rejected("employee.not_found", EmployeeId);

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
				return CommandResult.Rejected("employee.not_found", EmployeeId);

			if (OrderId != 0)
			{
				OrderState order = state.Orders.Find(item => item.Id == OrderId);
				if (order == null || !order.Active)
					return CommandResult.Rejected("order.not_assignable", OrderId);

				if (EmployeeCatalog.Get(worker.DefinitionId).Role == EmployeeRole.SupportSpecialist)
					return CommandResult.Rejected("employee.role_ineligible", EmployeeId);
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
				return CommandResult.Rejected("employee.not_found", EmployeeId);

			if (worker.TrainingEndsAt != 0 || EmployeeCatalog.SkillOf(worker) >= 5)
				return CommandResult.Rejected("employee.training_unavailable", EmployeeId);

			int price = EmployeeCatalog.TrainingPrice(worker);
			if (!FinanceSystem.CanSpend(state.Finance, price))
				return CommandResult.Rejected("company.insufficient_funds", price);

			return simulation.Train(EmployeeId)
				? CommandResult.Success()
				: CommandResult.Rejected("employee.training_rejected", EmployeeId);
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
				return CommandResult.Rejected("employee.not_found", EmployeeId);

			if (!state.Furniture.Any(item => item.Id == DeskId && item.Kind == FurnitureKind.Desk))
				return CommandResult.Rejected("office.desk_not_found", DeskId);

			if (state.Employees.Any(worker => worker.Id != EmployeeId && worker.DeskId == DeskId))
				return CommandResult.Rejected("office.desk_occupied", DeskId);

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
				return CommandResult.Rejected("employee.not_found", EmployeeId);

			if (Enabled && !EmployeeCatalog.CanSupport(EmployeeCatalog.Get(worker.DefinitionId).Role))
				return CommandResult.Rejected("employee.cannot_support", EmployeeId);

			return simulation.SetSupportDuty(EmployeeId, Enabled)
				? CommandResult.Success()
				: CommandResult.Rejected("employee.support_duty_rejected", EmployeeId);
		}
	}

	public sealed class ExpandOfficeCommand : CompanyCommand
	{
		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			if (state.Expanded)
				return CommandResult.Rejected("office.already_expanded");

			if (!FinanceSystem.CanSpend(state.Finance, simulation.ExpansionCost))
				return CommandResult.Rejected("company.insufficient_funds", simulation.ExpansionCost);

			if (state.Reputation < simulation.ExpansionReputationRequired)
				return CommandResult.Rejected("office.reputation_too_low", simulation.ExpansionReputationRequired);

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
				return CommandResult.Rejected("module.not_found", Capability);

			if (module.Debt == 0 && state.Chapter < CampaignChapter.DistrictPlatform)
				return CommandResult.Rejected("module.stabilization_unavailable", Capability);

			if (state.Operations.Any(job => job.Capability == Capability && job.ClientId == 0))
				return CommandResult.Rejected("module.stabilization_pending", Capability);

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
				return CommandResult.Rejected("module.migration_unavailable", OrderId, Capability);

			if (state.Operations.Any(job => job.ClientId == OrderId && job.Capability == Capability))
				return CommandResult.Rejected("module.migration_pending", OrderId, Capability);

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
				return CommandResult.Rejected("event.not_available");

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
				return CommandResult.Rejected("company.rescue_decline_unavailable");

			return simulation.DeclineRescue()
				? CommandResult.Success()
				: CommandResult.Rejected("company.rescue_decline_rejected");
		}
	}
}