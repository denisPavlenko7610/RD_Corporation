using System;
using System.Collections.Generic;
using System.Linq;
using RD.Localization;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace RD.Corporation
{
	/// <summary>HUD date and era, plus pause and speed controls for sessions that run on active time.</summary>
	public sealed class OfficeTimeControls
	{
		private readonly Label _date;
		private readonly Label _shortDate;
		private readonly Label _era;
		private readonly Button _pause;
		private readonly List<(int Speed, Button Button)> _speeds = new();
		private readonly ILocalizationService _text;
		private readonly CompanySession _session;
		private readonly GameCalendar _calendar;
		private readonly IReadOnlyList<EraContentDefinition> _eras;
		private readonly int _secondsPerWeek;
		private long _gameSeconds;

		public OfficeTimeControls(VisualElement root, ILocalizationService text, CompanySession session,
			CompanyBalance balance, int maximumEraCount)
		{
			_text = text;
			_session = session;
			_calendar = balance.Calendar;
			_eras = balance.Content.Eras.Take(maximumEraCount).ToArray();
			_secondsPerWeek = balance.SecondsPerWeek;
			_date = root.Q<Label>("clock");
			_shortDate = root.Q<Label>("clockShort");
			_era = root.Q<Label>("era");
			if (!session.UsesSimulationRunner)
			{
				return;
			}

			VisualElement controls = root.Q("speedControls");
			controls.parent.AddToClassList("hud-time-live");
			controls.AddToClassList("speed-controls-shown");
			_pause = CreateButton("speed-pause", TogglePause);
			for (int index = 0; index < 2; index++)
			{
				VisualElement bar = new() { pickingMode = PickingMode.Ignore };
				bar.AddToClassList("pause-bar");
				_pause.Add(bar);
			}

			_pause.AddToClassList("speed-pause");
			controls.Add(_pause);
			foreach (int speed in balance.SpeedMultipliers)
			{
				Button button = CreateButton("speed-" + speed, () => SetSpeed(speed));
				button.text = speed + "×";
				controls.Add(button);
				_speeds.Add((speed, button));
			}
		}

		private bool UserPaused => (_session.PauseReasons & SimulationPauseReason.User) != 0;

		public void Render(long gameSeconds)
		{
			_gameSeconds = gameSeconds;
			long completedWeeks = gameSeconds / _secondsPerWeek;
			GameDate date = _calendar.GetDate(completedWeeks);
			_date.text = _text.Get("date", date.Year, date.WeekOfYear);
			_shortDate.text = _text.Get("dateShort", date.WeekOfYear);

			EraContentDefinition era = _eras.LastOrDefault(item => item.StartWeek <= completedWeeks + 1);
			_era.text = era == null ? string.Empty : _text.Get("era-" + era.Id);
			RenderButtons();
		}

		/// <summary>An open menu stops time without forgetting the speed the player chose.</summary>
		public void SetMenuOpen(bool open)
		{
			if (_session.UsesSimulationRunner)
			{
				_session.SetPauseReason(SimulationPauseReason.Menu, open);
			}
		}

		public void ReadHotkeys(bool menuOpen)
		{
			Keyboard keyboard = Keyboard.current;
			if (menuOpen || keyboard == null || !_session.UsesSimulationRunner)
			{
				return;
			}

			if (keyboard.spaceKey.wasPressedThisFrame)
			{
				TogglePause();
			}
			else if (keyboard.digit1Key.wasPressedThisFrame)
			{
				SelectSpeed(0);
			}
			else if (keyboard.digit2Key.wasPressedThisFrame)
			{
				SelectSpeed(1);
			}
			else if (keyboard.digit3Key.wasPressedThisFrame)
			{
				SelectSpeed(2);
			}
		}

		private static Button CreateButton(string name, Action clicked)
		{
			// Not focusable: a focused button would also react to the Space hotkey.
			Button button = new(clicked) { name = name, focusable = false };
			button.AddToClassList("speed-button");
			return button;
		}

		private void TogglePause() => SetSpeed(UserPaused ? _session.SelectedSpeedMultiplier : 0);

		private void SelectSpeed(int index)
		{
			if (index < _speeds.Count)
			{
				SetSpeed(_speeds[index].Speed);
			}
		}

		private void SetSpeed(int speed)
		{
			_session.SetSpeed(speed);
			Render(_gameSeconds);
		}

		private void RenderButtons()
		{
			if (_pause == null)
			{
				return;
			}

			bool paused = UserPaused;
			_pause.tooltip = _text.Get(paused ? "speedResume" : "speedPause");
			_pause.EnableInClassList("speed-selected", paused);
			for (int index = 0; index < _speeds.Count; index++)
			{
				(int speed, Button button) = _speeds[index];
				button.tooltip = _text.Get("speedSet", speed, index + 1);
				button.EnableInClassList("speed-selected", !paused && speed == _session.SelectedSpeedMultiplier);
			}
		}
	}
}
