using System;
using System.Collections.Generic;
using RD.Audio;
using UnityEngine;

namespace RD.Corporation
{
	internal sealed class OfficeAudio : IDisposable
	{
		private readonly AudioService _service;
		private readonly AudioCue _click;
		private readonly AudioCue _confirm;
		private readonly AudioCue _release;
		private readonly AudioVoiceHandle _room;
		private readonly List<AudioVoiceHandle> _effects = new();
		private float _gain;

		public OfficeAudio(Transform owner, int volume)
		{
			_service = new AudioService(owner, new AudioServiceOptions(maxVoiceCount: 8, prewarmVoiceCount: 4));
			_click = Load("Click");
			_confirm = Load("Confirm");
			_release = Load("Release");
			AudioCue room = Load("RoomTone");
			if (room != null)
			{
				_room = _service.Play(room);
			}
			SetVolume(volume);
		}

		public void SetVolume(int volume)
		{
			_gain = Mathf.Clamp01(volume / 100f);
			_room.FadeTo(_gain, 0f);
			_effects.RemoveAll(handle => !handle.IsValid);
			foreach (AudioVoiceHandle effect in _effects)
				effect.FadeTo(_gain, 0f);
		}

		public void SetPaused(bool paused) => _service.SetPaused(paused);
		public void Click() => Play(_click);
		public void Confirm() => Play(_confirm);
		public void Release() => Play(_release);

		private void Play(AudioCue cue)
		{
			if (cue == null || _gain <= 0f || !_service.TryPlay(cue, out AudioVoiceHandle handle))
			{
				return;
			}

			_effects.RemoveAll(effect => !effect.IsValid);
			handle.FadeTo(_gain, 0f);
			_effects.Add(handle);
		}

		private static AudioCue Load(string name) => Resources.Load<AudioCue>("OfficeAudio/" + name + "Cue");

		public void Dispose() => _service.Dispose();
	}
}
