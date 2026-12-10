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
		private readonly VisualElement _layer;
		private readonly VisualElement _tools;
		private readonly VisualElement _header;
		private readonly Camera _camera;
		private readonly OfficeLayoutView _layout;
		private readonly ILocalizationService _text;
		private readonly Action<int> _openEmployee;
		private readonly Dictionary<int, Button> _markers = new();
		private readonly List<Rect> _occupied = new();

		public OfficeEmployeeMarkers(VisualElement root, Camera camera, OfficeLayoutView layout,
			ILocalizationService text, Action<int> openEmployee)
		{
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
			}

			foreach (CompanyEmployeeSnapshot worker in state.Employees)
			{
				if (!_markers.TryGetValue(worker.Id, out Button marker))
				{
					int id = worker.Id;
					marker = new Button(() => _openEmployee(id)) { name = "office-employee-" + id };
					marker.AddToClassList("employee-marker");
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
				marker.tooltip = _text.Get("officeWorkerLabel", name, label);
				marker.EnableInClassList("employee-marker-busy", busy);
				marker.EnableInClassList("employee-marker-training", training);
				marker.EnableInClassList("employee-marker-waiting", waiting);
			}
		}

		public void UpdatePositions()
		{
			float width = _layer.layout.width;
			float height = _layer.layout.height;
			if (!(width > 0f && height > 0f))
				return;

			_occupied.Clear();
			Reserve(_tools);
			Reserve(_header);
			foreach ((int id, Button marker) in _markers)
			{
				Vector3 anchor = _layout.EmployeeStatusAnchor(id);
				Vector3 point = _camera.WorldToViewportPoint(anchor);
				bool visible = point.z > 0 && point.x is >= 0.04f and <= 0.96f && point.y is >= 0.05f and <= 0.96f;
				marker.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
				if (!visible)
					continue;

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
				return bounds;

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
				return upwards;

			Rect right = bounds;
			right.x = rightEdge + MarkerGap;
			Rect left = bounds;
			left.x = leftEdge - bounds.width - MarkerGap;
			bool canPlaceRight = right.xMax <= layerWidth && !OverlapsMarker(right);
			bool canPlaceLeft = left.xMin >= 0f && !OverlapsMarker(left);
			if (canPlaceRight && (!canPlaceLeft || right.x - bounds.x <= bounds.x - left.x))
				return right;

			return canPlaceLeft ? left : bounds;
		}

		private bool OverlapsMarker(Rect bounds)
		{
			foreach (Rect placed in _occupied)
				if (bounds.Overlaps(placed))
					return true;

			return false;
		}
	}
}
