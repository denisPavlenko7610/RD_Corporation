using System;
using UnityEngine.UIElements;

namespace RD.Corporation
{
	public enum OfficeStatusTone
	{
		Neutral,
		Success,
		Warning,
		Danger,
		Info
	}

	public sealed class OfficeKpi : VisualElement
	{
		private readonly Label _value;
		private readonly Label _unit;
		private readonly Label _delta;
		private readonly Label _period;
		private readonly VisualElement _details;

		public OfficeKpi(
			string label,
			string value,
			string unit = null,
			string delta = null,
			string period = null,
			string sourceTooltip = null
		)
		{
			AddToClassList("rd-kpi");
			Add(OfficeUi.Text(label, "rd-kpi__label"));

			VisualElement valueRow = new() { name = "kpi-value-row" };
			valueRow.AddToClassList("rd-kpi__value-row");
			_value = OfficeUi.Text(string.Empty, "rd-kpi__value");
			_value.name = "kpi-value";
			_unit = OfficeUi.Text(string.Empty, "rd-kpi__unit");
			_unit.name = "kpi-unit";
			valueRow.Add(_value);
			valueRow.Add(_unit);
			Add(valueRow);

			_details = new VisualElement { name = "kpi-details" };
			_details.AddToClassList("rd-kpi__details");
			_delta = OfficeUi.Text(string.Empty, "rd-kpi__delta");
			_delta.name = "kpi-delta";
			_period = OfficeUi.Text(string.Empty, "rd-kpi__period");
			_period.name = "kpi-period";
			_details.Add(_delta);
			_details.Add(_period);
			Add(_details);

			SetValue(value, unit);
			SetTrend(delta, period);
			tooltip = sourceTooltip ?? string.Empty;
		}

		public void SetValue(string value, string unit = null)
		{
			bool known = !string.IsNullOrEmpty(value);
			_value.text = known ? value : "—";
			_unit.text = known ? unit ?? string.Empty : string.Empty;
			_unit.style.display = known && !string.IsNullOrEmpty(unit) ? DisplayStyle.Flex : DisplayStyle.None;
			EnableInClassList("rd-kpi--unknown", !known);
			_value.EnableInClassList("rd-kpi__value--unknown", !known);
		}

		public void SetTrend(string delta, string period)
		{
			bool hasDelta = !string.IsNullOrEmpty(delta);
			bool hasPeriod = !string.IsNullOrEmpty(period);
			_delta.text = delta ?? string.Empty;
			_period.text = period ?? string.Empty;
			_delta.style.display = hasDelta ? DisplayStyle.Flex : DisplayStyle.None;
			_period.style.display = hasPeriod ? DisplayStyle.Flex : DisplayStyle.None;
			_details.style.display = hasDelta || hasPeriod ? DisplayStyle.Flex : DisplayStyle.None;
		}
	}

	public sealed class OfficeStatusChip : VisualElement
	{
		public OfficeStatusChip(
			string text,
			string icon,
			OfficeStatusTone tone,
			Action linkAction = null,
			string linkTooltip = null
		)
		{
			AddToClassList("rd-status-chip");
			AddToClassList("rd-status-chip--" + ToneName(tone));
			if (linkAction == null)
			{
				pickingMode = PickingMode.Ignore;
				AddContent(this, text, icon);
				return;
			}

			Button link = new(linkAction)
			{
				name = "status-chip-link",
				text = text,
				tooltip = linkTooltip ?? string.Empty
			};
			link.AddToClassList("rd-status-chip__link");
			AddContent(link, text, icon);
			Add(link);
		}

		private static void AddContent(VisualElement parent, string text, string icon)
		{
			VisualElement glyph = OfficeUi.Icon(icon, "rd-status-chip__icon");
			glyph.name = "status-chip-icon";
			Label label = OfficeUi.Text(text, "rd-status-chip__text");
			label.name = "status-chip-text";
			parent.Add(glyph);
			parent.Add(label);
		}

		private static string ToneName(OfficeStatusTone tone) => tone switch
		{
			OfficeStatusTone.Success => "success",
			OfficeStatusTone.Warning => "warning",
			OfficeStatusTone.Danger => "danger",
			OfficeStatusTone.Info => "info",
			_ => "neutral"
		};
	}
}