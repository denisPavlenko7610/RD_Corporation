using System;
using System.Linq;
using RD.Localization;
using UnityEngine.UIElements;

namespace RD.Corporation
{
	/// <summary>The studio's own games in work, with the entry point to plan a new one.</summary>
	public sealed class OfficeProjectList
	{
		private readonly VisualElement _list;
		private readonly ILocalizationService _text;
		private readonly Action<CompanyCommand> _execute;
		private readonly Action _newGame;
		private CompanyQuerySnapshot _state;
		private int _pendingCancel;

		public OfficeProjectList(VisualElement root, ILocalizationService text, Action<CompanyCommand> execute, Action newGame)
		{
			_list = root.Q("projects");
			_text = text;
			_execute = execute;
			_newGame = newGame;
		}

		public void Render(CompanyQuerySnapshot state)
		{
			_state = state;
			_list.Clear();
			_list.Add(OfficeUi.ActionButton("new-game", _text.Get("newGame"), _newGame, OfficeButtonVariant.Primary));
			CompanyProjectSnapshot[] projects = state.Projects
				.Where(item => item.Stage is not (ProjectStage.Released or ProjectStage.Cancelled)).ToArray();
			if (projects.Length == 0)
			{
				return;
			}

			_list.Add(OfficeUi.Text(_text.Get("myGames"), "section"));
			foreach (CompanyProjectSnapshot project in projects)
			{
				VisualElement card = new() { name = "project-" + project.Id };
				card.AddToClassList("card");
				card.Add(OfficeUi.Text(project.Title, "card-title"));
				string genre = project.GenreId == null ? string.Empty
					: _text.Get("genre-" + project.GenreId) + " · " + _text.Get("topic-" + project.TopicId) + " · ";
				card.Add(OfficeUi.Text(genre + _text.Get("projectStage-" + project.Stage), "card-sub"));
				int id = project.Id;
				OfficeActionButton cancel = OfficeUi.ActionButton("cancel-project-" + id,
					_text.Get(_pendingCancel == id ? "projectCancelConfirm" : "projectCancel"), () => Cancel(id));
				cancel.style.alignSelf = Align.FlexStart;
				card.Add(cancel);
				_list.Add(card);
			}
		}

		private void Cancel(int id)
		{
			if (_pendingCancel == id)
			{
				_pendingCancel = 0;
				_execute(new CancelProjectCommand(id));
				return;
			}

			_pendingCancel = id;
			Render(_state);
		}
	}
}
