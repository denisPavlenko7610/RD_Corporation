using System;
using System.Collections.Generic;
using RD.MapCamera;
using UnityEngine;
using UnityEngine.UIElements;

namespace RD.Corporation
{
	internal sealed class OfficeCameraControls
	{
		private const float PortraitZoom = 0.76f;
		private readonly Camera _camera;
		private readonly StrategyCamera _rig;
		private readonly VisualElement _viewport;
		private readonly VisualElement _root;
		private readonly Dictionary<int, Vector2> _pointers = new();
		private readonly float _initialSize;
		private Vector2 _tapStart;
		private bool _canPick;
		private bool _portrait;

		private float ZoomScale => _portrait ? PortraitZoom : 1f;

		public event Action<int, int> CellPicked;

		public OfficeCameraControls(
			Camera camera,
			VisualElement root,
			string zoomInLabel,
			string zoomOutLabel,
			string resetLabel
		)
		{
			_camera = camera;
			_root = root;
			_rig = camera.gameObject.AddComponent<StrategyCamera>();
			Vector3 viewAngles = camera.transform.eulerAngles;
			_rig.Move(Vector2.zero, new Vector2(viewAngles.y, viewAngles.x - _rig.Pitch), 0);
			_initialSize = camera.orthographicSize;
			_viewport = root.Q("officeViewport");
			_camera.backgroundColor = new Color32(211, 226, 238, 255);
			_root.RegisterCallback<GeometryChangedEvent>(_ => UpdateLayout());
			_viewport.RegisterCallback<GeometryChangedEvent>(_ => UpdateViewport());
			// A taller HUD moves the overlay without changing the viewport's own layout.
			_root.Q("officeOverlay").RegisterCallback<GeometryChangedEvent>(_ => UpdateViewport());
			_root.schedule.Execute(UpdateLayout);
			_viewport.RegisterCallback<PointerDownEvent>(Down);
			_viewport.RegisterCallback<PointerMoveEvent>(Move);
			_viewport.RegisterCallback<PointerUpEvent>(Up);
			_viewport.RegisterCallback<PointerCancelEvent>(evt => End(evt.pointerId));
			_viewport.RegisterCallback<PointerCaptureOutEvent>(evt => _pointers.Remove(evt.pointerId));
			_viewport.RegisterCallback<WheelEvent>(evt =>
				{
					Zoom(evt.delta.y * 0.06f);
					evt.StopPropagation();
				}
			);
			VisualElement tools = root.Q("officeTools");
			OfficeActionButton zoomIn = OfficeUi.IconButton(
				"zoomIn",
				"plus",
				zoomInLabel,
				zoomInLabel,
				() => Zoom(-0.6f)
			);
			OfficeActionButton zoomOut = OfficeUi.IconButton(
				"zoomOut",
				"minus",
				zoomOutLabel,
				zoomOutLabel,
				() => Zoom(0.6f)
			);
			OfficeActionButton reset = OfficeUi.IconButton("resetCamera", "recenter", resetLabel, resetLabel, () =>
			{
				Vector3 shift = Quaternion.Euler(0, -viewAngles.y, 0) * -_rig.Focus;
				_rig.Move(new Vector2(shift.x, shift.z), Vector2.zero, 0);
				_camera.orthographicSize = _initialSize * ZoomScale;
			});
			zoomIn.AddToClassList("tool-button");
			zoomOut.AddToClassList("tool-button");
			reset.AddToClassList("tool-button");
			tools.Add(zoomIn);
			tools.Add(zoomOut);
			tools.Add(reset);
		}

		private void UpdateLayout()
		{
			Rect bounds = _root.worldBound;
			if (bounds.width <= 0 || bounds.height <= 0)
			{
				return;
			}

			bool portrait = bounds.height > bounds.width;
			SetOfficeOrientation(portrait);
			_root.Q("officeDock").EnableInClassList("dock-portrait", portrait);
			_root.Q("officeShell").EnableInClassList("compact", bounds.width < 1020 || bounds.height < 560);
			MatchBackdrop();
			UpdateViewport();
		}

		// The camera clears to the theme backdrop (--backdrop, painted by the dock bar) so the office and panels share one background.
		private void MatchBackdrop()
		{
			VisualElement dockBar = _root.Q("dockBar");
			Color backdrop = dockBar?.resolvedStyle.backgroundColor ?? Color.clear;
			if (backdrop.a > 0.99f)
			{
				_camera.backgroundColor = backdrop;
			}
		}

		private void SetOfficeOrientation(bool portrait)
		{
			if (_portrait == portrait)
			{
				return;
			}

			float previousScale = ZoomScale;
			_portrait = portrait;
			_camera.orthographicSize *= ZoomScale / previousScale;

			VisualElement layout = _root.Q("officeLayout");
			layout.EnableInClassList("portrait", portrait);
			VisualElement office = _root.Q("officeOverlay");
			VisualElement header = _root.Q("officeHeader");
			VisualElement inbox = _root.Q("officeInbox");
			if (portrait)
			{
				layout.Insert(0, header);
				layout.Insert(2, inbox);
			}
			else
			{
				office.Add(header);
				office.Add(inbox);
			}
		}

		private void UpdateViewport()
		{
			Rect display = _root.worldBound;
			Rect viewport = _viewport.worldBound;
			if (display.width <= 0 || display.height <= 0 || viewport.width <= 0 || viewport.height <= 0)
			{
				return;
			}

			float x = (viewport.xMin - display.xMin) / display.width;
			float y = (display.yMax - viewport.yMax) / display.height;
			_camera.rect = new Rect(x, y, viewport.width / display.width, viewport.height / display.height);
		}

		private void Down(PointerDownEvent evt)
		{
			if (evt.button != 0 || _pointers.Count >= 2)
			{
				return;
			}

			_pointers[evt.pointerId] = evt.position;
			_canPick = _pointers.Count == 1;
			_tapStart = evt.position;
			_viewport.CapturePointer(evt.pointerId);
		}

		private void Move(PointerMoveEvent evt)
		{
			if (!_pointers.TryGetValue(evt.pointerId, out Vector2 previous))
			{
				return;
			}

			Vector2 next = evt.position;
			if (_canPick && (next - _tapStart).sqrMagnitude < 16)
			{
				return;
			}

			_canPick = false;
			if (_pointers.Count == 2)
			{
				foreach (KeyValuePair<int, Vector2> pointer in _pointers)
				{
					if (pointer.Key != evt.pointerId)
					{
						Zoom(
							(Vector2.Distance(previous, pointer.Value) - Vector2.Distance(next, pointer.Value)) * 0.01f
						);
					}
				}
			}
			else
			{
				Vector2 delta = next - previous;
				float scale = 2 * _camera.orthographicSize / Mathf.Max(1, _viewport.resolvedStyle.height);
				_rig.Move(new Vector2(-delta.x * scale, delta.y * scale), Vector2.zero, 0);
			}

			_pointers[evt.pointerId] = next;
		}

		private void Up(PointerUpEvent evt)
		{
			if (_canPick && _pointers.ContainsKey(evt.pointerId) && _viewport.worldBound.Contains(evt.position))
			{
				Vector2 normalized = Rect.PointToNormalized(_viewport.worldBound, evt.position);
				Ray ray = _camera.ViewportPointToRay(new Vector3(normalized.x, 1 - normalized.y, 0));
				Plane floor = new(Vector3.up, Vector3.zero);
				if (floor.Raycast(ray, out float distance))
				{
					Vector3 point = ray.GetPoint(distance);
					CellPicked?.Invoke(Mathf.FloorToInt(point.x + 4.5f), Mathf.FloorToInt(point.z + 3));
				}
			}

			_canPick = false;
			End(evt.pointerId);
		}

		private void End(int id)
		{
			_pointers.Remove(id);
			if (_viewport.HasPointerCapture(id))
			{
				_viewport.ReleasePointer(id);
			}
		}

		private void Zoom(float delta) =>
			_camera.orthographicSize = Mathf.Clamp(_camera.orthographicSize + delta * ZoomScale, 3.5f * ZoomScale, 8.5f * ZoomScale);
	}
}