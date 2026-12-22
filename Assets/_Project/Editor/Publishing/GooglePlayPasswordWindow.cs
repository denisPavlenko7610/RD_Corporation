using UnityEditor;
using UnityEngine.UIElements;

namespace RD.Corporation.Editor
{
	public sealed class GooglePlayPasswordWindow : EditorWindow
	{
		private void CreateGUI()
		{
			TextField password = new TextField("Keystore password") { isPasswordField = true };
			Button save = new Button(() =>
			{
				GooglePlayBuild.StorePassword(password.value);
				Close();
			})
			{
				text = "Save on this computer"
			};
			rootVisualElement.Add(password);
			rootVisualElement.Add(save);
		}
	}
}
