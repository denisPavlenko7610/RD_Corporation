using System;
using UnityEngine.UIElements;

namespace RD.Corporation
{
	public enum OfficeButtonVariant
	{
		Secondary,
		Primary,
		Destructive
	}

	public sealed class OfficeActionButton : Button, IDisposable
	{
		private Action _action;
		private string _label;
		private string _tooltip;
		private string _eligibilityReason;
		private string _busyDescription;
		private bool _eligible = true;
		private bool _busy;
		private bool _invoking;
		private bool _clickSubscribed;
		private bool _disposed;

		public OfficeActionButton(
			string name,
			string label,
			Action action,
			OfficeButtonVariant variant = OfficeButtonVariant.Secondary,
			string tooltip = null,
			string icon = null,
			bool compact = false
		)
		{
			if (string.IsNullOrWhiteSpace(name))
			{
				throw new ArgumentException("A stable control name is required.", nameof(name));
			}
			if (action == null)
			{
				throw new ArgumentNullException(nameof(action));
			}
			if (icon != null && (string.IsNullOrWhiteSpace(label) || string.IsNullOrWhiteSpace(tooltip)))
			{
				throw new ArgumentException("Icon buttons require an accessible name and tooltip.", nameof(icon));
			}

			this.name = name;
			_label = label ?? string.Empty;
			text = _label;
			_action = action;
			_tooltip = tooltip ?? string.Empty;
			this.tooltip = _tooltip;
			focusable = true;
			tabIndex = 0;
			AddToClassList("rd-button");

			switch (variant)
			{
				case OfficeButtonVariant.Secondary:
					break;
				case OfficeButtonVariant.Primary:
					AddToClassList("rd-button--primary");
					break;
				case OfficeButtonVariant.Destructive:
					AddToClassList("rd-button--destructive");
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(variant), variant, null);
			}

			if (compact)
			{
				AddToClassList("rd-button--compact");
			}

			if (icon != null)
			{
				AddToClassList("rd-icon-button");
				VisualElement glyph = OfficeUi.Icon(icon, "rd-icon-button__icon");
				glyph.name = name + "-icon";
				Insert(0, glyph);
			}

			clicked += HandleClick;
			_clickSubscribed = true;
			RegisterCallback<AttachToPanelEvent>(HandleAttach);
			RegisterCallback<DetachFromPanelEvent>(HandleDetach);
			RefreshState();
		}

		public bool IsBusy => _busy;

		public bool IsEligible => _eligible;

		public void SetLabel(string label)
		{
			ThrowIfDisposed();
			_label = label ?? string.Empty;
			text = _busy ? _label + "…" : _label;
		}

		public void Bind(Action action)
		{
			ThrowIfDisposed();
			_action = action;
			RefreshState();
		}

		public void SetEligibility(bool eligible, string reason = null)
		{
			ThrowIfDisposed();
			if (!eligible && string.IsNullOrWhiteSpace(reason))
			{
				throw new ArgumentException("Disabled actions require an explanatory reason.", nameof(reason));
			}

			_eligible = eligible;
			_eligibilityReason = eligible ? null : reason;
			RefreshState();
		}

		public void SetBusy(bool busy, string description = null)
		{
			ThrowIfDisposed();
			_busy = busy;
			_busyDescription = busy ? description : null;
			text = _busy ? _label + "…" : _label;
			RefreshState();
		}

		public void SetTooltip(string tooltip)
		{
			ThrowIfDisposed();
			_tooltip = tooltip ?? string.Empty;
			RefreshTooltip();
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			UnsubscribeClick();
			UnregisterCallback<AttachToPanelEvent>(HandleAttach);
			UnregisterCallback<DetachFromPanelEvent>(HandleDetach);
			_action = null;
			_disposed = true;
			SetEnabled(false);
		}

		private void HandleClick()
		{
			if (_disposed || !_eligible || _busy || _invoking || !enabledSelf || _action == null)
			{
				return;
			}

			Action action = _action;
			_invoking = true;
			try
			{
				action();
			}
			finally
			{
				_invoking = false;
			}
		}

		private void HandleAttach(AttachToPanelEvent evt)
		{
			SubscribeClick();
		}

		private void HandleDetach(DetachFromPanelEvent evt)
		{
			UnsubscribeClick();
		}

		private void SubscribeClick()
		{
			if (_disposed || _clickSubscribed)
			{
				return;
			}

			clicked += HandleClick;
			_clickSubscribed = true;
		}

		private void UnsubscribeClick()
		{
			if (!_clickSubscribed)
			{
				return;
			}

			clicked -= HandleClick;
			_clickSubscribed = false;
		}

		private void RefreshState()
		{
			SetEnabled(!_disposed && _eligible && !_busy && _action != null);
			EnableInClassList("rd-button--busy", _busy);
			RefreshTooltip();
		}

		private void RefreshTooltip()
		{
			tooltip = _busy && !string.IsNullOrWhiteSpace(_busyDescription)
				? _busyDescription
				: !_eligible
					? _eligibilityReason
					: _tooltip;
		}

		private void ThrowIfDisposed()
		{
			if (_disposed)
			{
				throw new ObjectDisposedException(nameof(OfficeActionButton));
			}
		}
	}
}