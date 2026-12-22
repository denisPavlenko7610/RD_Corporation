using System;
using System.Collections.Generic;
using System.Linq;
using RD.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace RD.Corporation
{
	internal sealed class OfficeEmployeeMarkers
	{
		private const float MarkerGap = 3f;
		// Work units per shown point; order cards show remaining work in 6000-unit steps.
		private const int WorkPerPoint = 500;
		private const int PopThreshold = 1500;
		private const float PopSeconds = 0.9f;
		private readonly VisualElement _layer;
		private readonly VisualElement _tools;
		private readonly VisualElement _header;
		private readonly Camera _camera;
		private readonly OfficeLayoutView _layout;
		private readonly ILocalizationService _text;
		private readonly Action<int> _openEmployee;
		private readonly Dictionary<int, Button> _markers = new();
		private readonly Dictionary<int, MarkerParts> _parts = new();
		private readonly Dictionary<int, (int OrderId, OrderStage Stage, int Remaining)> _lastWork = new();
		private readonly Dictionary<int, int> _pendingWork = new();
		private readonly Dictionary<int, float> _lastPop = new();
		private readonly VisualElement _root;
		private readonly List<Rect> _occupied = new();

		public OfficeEmployeeMarkers(VisualElement root, Camera camera, OfficeLayoutView layout,
			ILocalizationService text, Action<int> openEmployee)
		{
			_root = root;
			_layer = root.Q("officeEmployees");
			_tools = root.Q("officeTools");
			_header = root.Q("officeHeader");
			_camera = camera;
			_layout = layout;
			_text = text;
			_openEmployee = openEmployee;
		}

		public void Render(CompanyQuerySnapshot state, CompanyAdvanceSnapshot report)
		{
			foreach (int missing in _markers.Keys.Where(id => !state.Employees.Any(worker => worker.Id == id)).ToArray())
			{
				_markers[missing].RemoveFromHierarchy();
				_markers.Remove(missing);
				_parts.Remove(missing);
				_lastWork.Remove(missing);
				_pendingWork.Remove(missing);
			}

			foreach (CompanyEmployeeSnapshot worker in state.Employees)
			{
				if (!_markers.TryGetValue(worker.Id, out Button marker))
				{
					int id = worker.Id;
					marker = new Button(() => _openEmployee(id)) { name = "office-employee-" + id };
					marker.AddToClassList("employee-marker");
					_parts.Add(id, MarkerParts.Create(marker));
					_markers.Add(id, marker);
					_layer.Add(marker);
				}

				WorkerActivity activity = report.Workers.FirstOrDefault(item => item.EmployeeId == worker.Id);
				bool training = worker.TrainingEndsAt > state.GameSeconds;
				bool busy = activity.EmployeeId != 0;
				bool waiting = !busy && !training && (worker.SupportDuty || worker.OrderId != 0);
				string status = training ? "officeWorkerTraining" : busy ? "officeWorker-" + activity.Stage :
					worker.SupportDuty ? "officeWorkerSupportReady" : waiting ? "officeWorkerWaiting" : "officeWorkerIdle";
				string name = _text.Get("employee-" + worker.Id);
				string label = _text.Get(status);
				marker.text = label;
				_parts[worker.Id].SetLabel(label);
				marker.tooltip = _text.Get("officeWorkerLabel", name, label);
				marker.EnableInClassList("employee-marker-busy", busy);
				marker.EnableInClassList("employee-marker-training", training);
				marker.EnableInClassList("employee-marker-waiting", waiting);
				marker.EnableInClassList("employee-marker-idle", !busy && !training && !waiting && !worker.SupportDuty);

				MarkerParts parts = _parts[worker.Id];
				string stage = training ? "training" : busy ? activity.Stage.ToString() : worker.SupportDuty ? "on-call" :
					waiting ? "waiting" : "idle";
				parts.SetStage(stage, StageIcon(stage));
				CompanyOrderSnapshot order = busy ? state.Orders.FirstOrDefault(item => item.Id == activity.OrderId) : default;
				parts.SetProgress(busy && order.Id != 0 ? Progress(order) : (float?)null);
				TrackWork(worker.Id, busy && order.Id != 0 ? order : default, stage);
			}
		}

		private static float Progress(CompanyOrderSnapshot order)
		{
			int total = OrderCatalog.StageWork(order.TemplateId, order.Stage, order.Rush, order.ReusedModules);
			return total <= 0 ? 1f : Mathf.Clamp01(1f - order.RemainingWork / (float)total);
		}

		// Shows finished work as small "+N" pops that rise from the bubble; pure presentation, never fed back to the simulation.
		private void TrackWork(int employeeId, CompanyOrderSnapshot order, string stage)
		{
			if (order.Id == 0)
			{
				_lastWork.Remove(employeeId);
				_pendingWork.Remove(employeeId);
				return;
			}

			if (_lastWork.TryGetValue(employeeId, out (int OrderId, OrderStage Stage, int Remaining) last) &&
				last.OrderId == order.Id && last.Stage == order.Stage && order.RemainingWork < last.Remaining)
			{
				int pending = (_pendingWork.TryGetValue(employeeId, out int value) ? value : 0) + last.Remaining - order.RemainingWork;
				float now = Time.realtimeSinceStartup;
				bool rested = !_lastPop.TryGetValue(employeeId, out float previous) || now - previous >= PopSeconds;
				if (pending >= PopThreshold && rested)
				{
					if (!_root.ClassListContains("reduce-motion"))
					{
						_parts[employeeId].Pop(Mathf.RoundToInt(pending / (float)WorkPerPoint), stage, PopSeconds);
					}

					_lastPop[employeeId] = now;
					pending = 0;
				}

				_pendingWork[employeeId] = pending;
			}

			_lastWork[employeeId] = (order.Id, order.Stage, order.RemainingWork);
		}

		private static string StageIcon(string stage) => stage switch
		{
			"Research" => "icon-flask",
			"Development" => "icon-bolt",
			"Verification" => "icon-check-circle",
			"Rework" => "icon-recycle",
			"Support" or "on-call" => "icon-headset",
			"Maintenance" => "icon-platform",
			"training" => "icon-trend",
			"waiting" => "icon-clock",
			_ => "icon-check"
		};

		private sealed class MarkerParts
		{
			private VisualElement _icon;
			private Label _label;
			private VisualElement _meter;
			private VisualElement _fill;
			private Button _marker;
			private string _stage;
			private string _iconClass;

			public static MarkerParts Create(Button marker)
			{
				MarkerParts parts = new() { _marker = marker };
				parts._icon = Part("marker-icon");
				// A button with children stops sizing to its own text, so a child label carries the visible text.
				parts._label = new Label { pickingMode = PickingMode.Ignore };
				parts._label.AddToClassList("marker-label");
				marker.Add(parts._label);
				parts._meter = Part("marker-meter");
				parts._fill = new VisualElement { pickingMode = PickingMode.Ignore };
				parts._fill.AddToClassList("marker-meter-fill");
				parts._meter.Add(parts._fill);
				Part("marker-tail");
				return parts;

				VisualElement Part(string className)
				{
					VisualElement part = new() { pickingMode = PickingMode.Ignore };
					part.AddToClassList(className);
					marker.Add(part);
					return part;
				}
			}

			public void SetLabel(string text)
			{
				if (_label.text != text)
				{
					_label.text = text;
				}
			}

			public void SetStage(string stage, string icon)
			{
				if (_stage != stage)
				{
					if (_stage != null)
					{
						_marker.RemoveFromClassList("stage-" + _stage);
					}
					_stage = stage;
					_marker.AddToClassList("stage-" + stage);
				}

				if (_iconClass != icon)
				{
					if (_iconClass != null)
					{
						_icon.RemoveFromClassList(_iconClass);
					}
					_iconClass = icon;
					_icon.AddToClassList(icon);
				}
			}

			public void SetProgress(float? progress)
			{
				_marker.EnableInClassList("employee-marker-progress", progress.HasValue);
				_fill.style.width = Length.Percent((progress ?? 0f) * 100f);
			}

			public void Pop(int points, string stage, float seconds)
			{
				Label pop = new("+" + Math.Max(1, points)) { pickingMode = PickingMode.Ignore };
				pop.AddToClassList("work-pop");
				pop.AddToClassList("stage-" + stage);
				_marker.Add(pop);
				pop.schedule.Execute(() => pop.AddToClassList("work-pop-rise")).StartingIn(16);
				pop.schedule.Execute(pop.RemoveFromHierarchy).StartingIn((long)(seconds * 1000));
			}
		}

		public void UpdatePositions()
		{
			float width = _layer.layout.width;
			float height = _layer.layout.height;
			if (!(width > 0f && height > 0f))
			{
				return;
			}

			_occupied.Clear();
			Reserve(_tools);
			foreach (VisualElement card in _header.Children())
				Reserve(card);

			foreach ((int id, Button marker) in _markers)
			{
				Vector3 anchor = _layout.EmployeeStatusAnchor(id);
				Vector3 point = _camera.WorldToViewportPoint(anchor);
				bool visible = point.z > 0 && point.x is >= 0.04f and <= 0.96f && point.y is >= 0.05f and <= 0.96f;
				marker.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
				if (!visible)
				{
					continue;
				}

				// The label layer occupies the camera viewport, including when the UI renders into a separate texture.
				float x = point.x * width;
				float y = (1f - point.y) * height;
				float markerWidth = marker.layout.width;
				float markerHeight = marker.layout.height;
				if (markerWidth > 0f && markerHeight > 0f && markerWidth <= width)
				{
					Rect bounds = new(Mathf.Clamp(x - markerWidth * 0.5f, 0f, width - markerWidth),
						Mathf.Max(0f, y - markerHeight), markerWidth, markerHeight);
					bounds = AvoidOverlap(bounds, width);
					_occupied.Add(bounds);
					x = bounds.center.x;
					y = bounds.yMax;
				}

				marker.style.left = x;
				marker.style.top = y;
			}
		}

		private void Reserve(VisualElement element)
		{
			Rect bounds = element.worldBound;
			bounds.position -= _layer.worldBound.position;
			_occupied.Add(bounds);
		}

		private Rect AvoidOverlap(Rect bounds, float layerWidth)
		{
			if (!OverlapsMarker(bounds))
			{
				return bounds;
			}

			float upperEdge = float.PositiveInfinity;
			float leftEdge = float.PositiveInfinity;
			float rightEdge = float.NegativeInfinity;
			foreach (Rect placed in _occupied)
			{
				if (bounds.Overlaps(placed))
				{
					upperEdge = Mathf.Min(upperEdge, placed.yMin);
					leftEdge = Mathf.Min(leftEdge, placed.xMin);
					rightEdge = Mathf.Max(rightEdge, placed.xMax);
				}
			}

			Rect upwards = bounds;
			upwards.y = upperEdge - bounds.height - MarkerGap;
			if (upwards.yMin >= 0f && !OverlapsMarker(upwards))
			{
				return upwards;
			}

			Rect right = bounds;
			right.x = rightEdge + MarkerGap;
			Rect left = bounds;
			left.x = leftEdge - bounds.width - MarkerGap;
			bool canPlaceRight = right.xMax <= layerWidth && !OverlapsMarker(right);
			bool canPlaceLeft = left.xMin >= 0f && !OverlapsMarker(left);
			if (canPlaceRight && (!canPlaceLeft || right.x - bounds.x <= bounds.x - left.x))
			{
				return right;
			}

			return canPlaceLeft ? left : bounds;
		}

		private bool OverlapsMarker(Rect bounds)
		{
			foreach (Rect placed in _occupied)
			{
				if (bounds.Overlaps(placed))
				{
					return true;
				}
			}

			return false;
		}
	}
}
