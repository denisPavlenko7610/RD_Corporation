using System;
using System.Linq;
using RD.Localization;
using UnityEngine.UIElements;

namespace RD.Corporation
{
	/// <summary>HUD summary of the most urgent order in work; opens that order.</summary>
	public sealed class OfficeProjectCard
	{
		private readonly Button _card;
		private readonly Label _title;
		private readonly Label _sub;
		private readonly VisualElement _stepRow;
		private readonly ILocalizationService _text;
		private VisualElement[] _steps;
		private string _locale;
		private int _orderId;

		public OfficeProjectCard(VisualElement root, ILocalizationService text, Action<int> openOrder)
		{
			_text = text;
			_card = root.Q<Button>("hudProject");
			_title = _card.Q<Label>("hudProjectTitle");
			_sub = _card.Q<Label>("hudProjectSub");
			_stepRow = new VisualElement { pickingMode = PickingMode.Ignore };
			_card.Add(_stepRow);
			_card.clicked += () => openOrder(_orderId);
		}

		public void Render(CompanyQuerySnapshot state, CompanyAdvanceSnapshot report)
		{
			CompanyOrderSnapshot order = state.Orders.Where(item => item.Active && item.Stage != OrderStage.Released)
				.OrderByDescending(item => item.Priority)
				.ThenBy(item => item.DueAt)
				.ThenBy(item => item.Id)
				.FirstOrDefault();
			_orderId = order.Id;
			_card.EnableInClassList("stat-hidden", order.Id == 0);
			if (order.Id == 0)
			{
				return;
			}

			if (_locale != _text.CurrentLocale)
			{
				BuildSteps();
			}

			BlockReason reason = report.Blocked.FirstOrDefault(block => block.OrderId == order.Id).Reason;
			_title.text = _text.Get(OrderCatalog.Get(order.TemplateId).ClientKey);
			_sub.text = reason == BlockReason.None
				? _text.Get("running", (order.RemainingWork + 5999) / 6000)
				: _text.Get(OfficeUi.BlockReasonKey(reason));
			OfficeUi.SetSteps(_steps, order.Stage);
		}

		private void BuildSteps()
		{
			_locale = _text.CurrentLocale;
			_stepRow.Clear();
			_stepRow.Add(OfficeUi.Steps(new[]
			{
				_text.Get("Research"), _text.Get("Development"), _text.Get("Verification"), _text.Get("stageRelease")
			}, out _steps));
		}
	}
}
