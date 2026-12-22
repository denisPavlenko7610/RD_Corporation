#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace RD.Corporation.Tests
{
	public sealed class SteamEntryPointTests
	{
		private GameObject _entryPointObject;

		[TearDown]
		public void DestroyEntryPoint()
		{
			if (_entryPointObject != null)
			{
				Object.DestroyImmediate(_entryPointObject);
			}
		}

		[UnityTest]
		public IEnumerator SteamEntryPointShowsMenuWithoutLegacyPrototype()
		{
			_entryPointObject = new GameObject("Steam Entry Point Test");
			UIDocument document = _entryPointObject.AddComponent<UIDocument>();
			document.enabled = false;
			document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/UI/OfficePanel.asset");
			document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/SteamEntryPoint.uxml");
			document.enabled = true;
			SteamEntryPoint entryPoint = _entryPointObject.AddComponent<SteamEntryPoint>();
			yield return null;

			Assert.That(document.panelSettings, Is.Not.Null);
			Assert.That(document.visualTreeAsset, Is.Not.Null);
			Assert.That(entryPoint.Profile, Is.Not.Null);
			Assert.That(document.rootVisualElement.Q<Label>("title").text, Is.Not.Empty);
			Assert.That(document.rootVisualElement.Q<Button>("new-game"), Is.Not.Null);
			Assert.That(document.rootVisualElement.Q<Button>("continue"), Is.Not.Null);
			Assert.That(document.rootVisualElement.Q<Button>("load-game"), Is.Not.Null);
			Assert.That(document.rootVisualElement.Q<VisualElement>("slot-panel"), Is.Not.Null);
			Assert.That(document.rootVisualElement.Q<ScrollView>("slot-list"), Is.Not.Null);
			Assert.That(document.rootVisualElement.Q<Button>("exit"), Is.Not.Null);
			Assert.That(_entryPointObject.GetComponent<OfficePreview>(), Is.Null);
			Assert.That(entryPoint.Profile.SaveNamespace, Is.Not.Empty);
		}
	}
}
#endif