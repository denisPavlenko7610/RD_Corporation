using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace RD.Corporation
{
	// Small building blocks shared by every panel. Styling lives in OfficePreview.uss.
	internal static class OfficeUi
	{
		private static readonly string[] MeterTones = { "good", "warn", "bad" };
		private static readonly (string Button, string Icon)[] ButtonIcons =
		{
			("tab-orders", "orders"), ("tab-team", "team"), ("tab-build", "build"), ("tab-platform", "platform"),
			("tab-operations", "operations"), ("tab-city", "city"), ("zoomIn", "plus"), ("zoomOut", "minus"),
			("resetCamera", "recenter"), ("tutorialHelp", "help"), ("language", "globe"), ("districtBadge", "pin")
		};

		private static readonly string[] IconNames =
		{
			"orders", "team", "build", "platform", "operations", "city"
		};

		public static VisualElement Icon(string icon, string className = "icon")
		{
			VisualElement element = new() { pickingMode = PickingMode.Ignore };
			element.AddToClassList(className);
			element.AddToClassList("icon-" + icon);
			return element;
		}

		public static OfficeActionButton ActionButton(
			string name,
			string text,
			Action action,
			OfficeButtonVariant variant = OfficeButtonVariant.Secondary,
			string tooltip = null,
			bool compact = false
		)
		{
			OfficeActionButton button = new(name, text, action, variant, tooltip, compact: compact);
			button.AddToClassList("action");
			return button;
		}

		public static OfficeActionButton IconButton(
			string name,
			string icon,
			string accessibleName,
			string tooltip,
			Action action,
			OfficeButtonVariant variant = OfficeButtonVariant.Secondary
		) => new(name, accessibleName, action, variant, tooltip, icon);

		// The built-in button image cannot be tinted by USS, so buttons carry their own icon element.
		public static void DecorateButtons(VisualElement root)
		{
			foreach ((string button, string icon) in ButtonIcons)
				root.Q<Button>(button)?.Insert(0, Icon(icon, "btn-icon"));
		}

		public static string FurnitureIcon(FurnitureKind kind) => kind switch
		{
			FurnitureKind.Desk => "furn-desk",
			FurnitureKind.QaStand => "furn-qa",
			FurnitureKind.MeetingTable => "furn-meeting",
			FurnitureKind.Kitchen => "furn-kitchen",
			FurnitureKind.SupportDesk => "furn-support",
			FurnitureKind.Partition => "furn-partition",
			FurnitureKind.PlanningBoard => "furn-board",
			FurnitureKind.QuietBooth => "furn-booth",
			FurnitureKind.AutomationRack => "furn-rack",
			FurnitureKind.Archive => "furn-archive",
			FurnitureKind.CoffeeCart => "furn-coffee",
			FurnitureKind.ClientCounter => "furn-counter",
			FurnitureKind.DevWorkstation => "furn-workstation",
			FurnitureKind.Sofa => "furn-sofa",
			FurnitureKind.Plant => "furn-plant",
			FurnitureKind.TrainingStation => "furn-training",
			_ => throw new ArgumentOutOfRangeException(nameof(kind))
		};

		// Rounded colour plate with the furniture glyph; the colour follows the kind so the catalog, grid and draft agree.
		public static VisualElement FurnitureBadge(FurnitureKind kind, string sizeClass = null)
		{
			VisualElement badge = new() { pickingMode = PickingMode.Ignore };
			badge.AddToClassList("furn-badge");
			badge.AddToClassList("furn-" + kind);
			if (sizeClass != null)
			{
				badge.AddToClassList(sizeClass);
			}

			badge.Add(Icon(FurnitureIcon(kind), "furn-glyph"));
			return badge;
		}

		public static VisualElement Row(string className)
		{
			VisualElement row = new();
			row.AddToClassList(className);
			return row;
		}

		public static Label Text(string text, string className)
		{
			Label label = new(text) { pickingMode = PickingMode.Ignore };
			label.AddToClassList(className);
			return label;
		}

		public static VisualElement Chip(string text, string icon = null, string tone = null)
		{
			VisualElement chip = new() { pickingMode = PickingMode.Ignore };
			chip.AddToClassList("chip");
			if (tone != null)
			{
				chip.AddToClassList("chip-" + tone);
			}

			if (icon != null)
			{
				chip.Add(Icon(icon, "chip-icon"));
			}

			chip.Add(Text(text, "chip-text"));
			return chip;
		}

		public static VisualElement Callout(string text, string icon, string tone)
		{
			VisualElement callout = new() { pickingMode = PickingMode.Ignore };
			callout.AddToClassList("callout");
			callout.AddToClassList("callout-" + tone);
			callout.Add(Icon(icon, "chip-icon"));
			callout.Add(Text(text, "callout-text"));
			return callout;
		}

		public static VisualElement EmptyState(string text, string icon)
		{
			VisualElement empty = new() { pickingMode = PickingMode.Ignore };
			empty.AddToClassList("empty");
			empty.Add(Icon(icon, "empty-icon"));
			empty.Add(Text(text, "empty-text"));
			return empty;
		}

		public static VisualElement Meter(float value, string tone = null, bool tall = false)
		{
			VisualElement meter = new() { pickingMode = PickingMode.Ignore };
			meter.AddToClassList("meter");
			meter.EnableInClassList("meter-tall", tall);
			VisualElement fill = new() { pickingMode = PickingMode.Ignore };
			fill.AddToClassList("meter-fill");
			meter.Add(fill);
			SetMeter(meter, value, tone);
			return meter;
		}

		public static void SetMeter(VisualElement meter, float value, string tone = null)
		{
			meter.Q(className: "meter-fill").style.width = Length.Percent(Mathf.Clamp01(value) * 100f);
			foreach (string candidate in MeterTones)
				meter.EnableInClassList("meter-" + candidate, candidate == tone);
		}

		public static VisualElement Avatar(string text, int colorIndex, bool warm = false)
		{
			Label avatar = Text(text, "avatar");
			avatar.AddToClassList(warm ? "avatar-warm" : "avatar-" + (colorIndex & int.MaxValue) % 6);
			return avatar;
		}

		public static VisualElement IconAvatar(string icon, bool warm = false)
		{
			VisualElement avatar = new() { pickingMode = PickingMode.Ignore };
			avatar.AddToClassList("avatar");
			avatar.AddToClassList("avatar-icon");
			avatar.AddToClassList(warm ? "avatar-warm" : "avatar-0");
			avatar.Add(Icon(icon, "avatar-glyph"));
			return avatar;
		}

		public static VisualElement Pips(int value, int max)
		{
			VisualElement pips = new() { pickingMode = PickingMode.Ignore };
			pips.AddToClassList("pips");
			for (int index = 0; index < max; index++)
			{
				VisualElement pip = new() { pickingMode = PickingMode.Ignore };
				pip.AddToClassList("pip");
				pip.EnableInClassList("pip-on", index < value);
				pips.Add(pip);
			}

			return pips;
		}

		public static string Initials(string name)
		{
			string initials = string.Empty;
			foreach (string part in name.Split(' ', StringSplitOptions.RemoveEmptyEntries))
			{
				foreach (char symbol in part)
				{
					if (!char.IsLetter(symbol))
					{
						continue;
					}

					initials += char.ToUpperInvariant(symbol);
					break;
				}

				if (initials.Length == 2)
				{
					break;
				}
			}

			return initials.Length == 0 ? "?" : initials;
		}

		// Stable across runs so a client keeps its colour.
		public static int ColorOf(string key)
		{
			int hash = 17;
			foreach (char symbol in key)
				hash = hash * 31 + symbol;

			return hash & int.MaxValue;
		}

		public static string IconOf(string tab) => Array.IndexOf(IconNames, tab) >= 0 ? tab : "orders";

		public static VisualElement Steps(string[] names, out VisualElement[] steps)
		{
			VisualElement row = Row("steps");
			steps = new VisualElement[names.Length];
			for (int index = 0; index < names.Length; index++)
			{
				VisualElement step = new() { pickingMode = PickingMode.Ignore };
				step.AddToClassList("step");
				VisualElement bar = new() { pickingMode = PickingMode.Ignore };
				bar.AddToClassList("step-bar");
				step.Add(bar);
				step.Add(Text(names[index], "step-label"));
				row.Add(step);
				steps[index] = step;
			}

			return row;
		}

		public static void SetSteps(VisualElement[] steps, OrderStage stage)
		{
			bool rework = stage == OrderStage.Rework;
			int current = stage switch
			{
				OrderStage.Research => 0,
				OrderStage.Development => 1,
				_ => 2
			};
			for (int index = 0; index < steps.Length; index++)
			{
				steps[index].EnableInClassList("step-done", index < current);
				steps[index].EnableInClassList("step-current", index == current && !rework);
				steps[index].EnableInClassList("step-bad", index == current && rework);
			}
		}

		public static string BlockReasonKey(BlockReason reason) => reason switch
		{
			BlockReason.QaStand => "noQa",
			BlockReason.NoWorker => "noWorker",
			BlockReason.NoDesk => "noDesk",
			BlockReason.Rework => "rework",
			_ => "waiting"
		};

		public static void Pulse(VisualElement element, string className, long milliseconds)
		{
			if (element == null)
			{
				return;
			}

			element.AddToClassList(className);
			element.schedule.Execute(() => element.RemoveFromClassList(className)).ExecuteLater(milliseconds);
		}
	}
}
