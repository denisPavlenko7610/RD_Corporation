using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RD.Corporation.Editor
{
	public static class GooglePlayBuild
	{
		private const string ApplicationIdentifier = "com.rd.corporation";
		private const string KeystorePath = "Keystore/rdcorporation-upload.keystore";
		private const string KeyAlias = "rdcorporation-upload";
		private const string BundleName = "RDCorporation";
		private const string PasswordVariable = "RDCORPORATION_KEYSTORE_PASS";
		private const string PasswordKey = "RDCorporation.Android.KeystorePass";
		private const string LastVersionCodeKey = "RDCorporation.Android.LastBuiltVersionCode";

		[MenuItem("RD Corporation/Android/Build release AAB")]
		public static void BuildReleaseBundle()
		{
			ApplyReleaseSettings();
			ApplySigning();
			string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
			if (scenes.Length == 0)
			{
				throw new BuildFailedException("No enabled scenes in Build Settings.");
			}

			int versionCode = Math.Max(PlayerSettings.Android.bundleVersionCode, EditorPrefs.GetInt(LastVersionCodeKey, 0) + 1);
			PlayerSettings.Android.bundleVersionCode = versionCode;
			AssetDatabase.SaveAssets();

			string output = $"Builds/Android/{BundleName}-{PlayerSettings.bundleVersion}-{versionCode}.aab";
			Directory.CreateDirectory(Path.GetDirectoryName(output));
			bool buildAppBundle = EditorUserBuildSettings.buildAppBundle;
			bool development = EditorUserBuildSettings.development;
			BuildReport report;
			try
			{
				EditorUserBuildSettings.buildAppBundle = true;
				EditorUserBuildSettings.development = false;
				report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
				{
					scenes = scenes,
					locationPathName = output,
					target = BuildTarget.Android,
					targetGroup = BuildTargetGroup.Android
				});
			}
			finally
			{
				EditorUserBuildSettings.buildAppBundle = buildAppBundle;
				EditorUserBuildSettings.development = development;
			}

			if (report.summary.result != BuildResult.Succeeded)
			{
				throw new BuildFailedException($"Android build failed: {report.summary.result}");
			}

			EditorPrefs.SetInt(LastVersionCodeKey, versionCode);
			Debug.Log($"Google Play bundle: {output}, version {PlayerSettings.bundleVersion} (code {versionCode}).");
		}

		[MenuItem("RD Corporation/Android/Set signing password")]
		public static void OpenPasswordWindow()
		{
			EditorWindow.GetWindow<GooglePlayPasswordWindow>(true, "Android signing password").Show();
		}

		public static void StorePassword(string password)
		{
			if (string.IsNullOrEmpty(password))
			{
				EditorPrefs.DeleteKey(PasswordKey);
				return;
			}

			EditorPrefs.SetString(PasswordKey, password);
		}

		private static void ApplyReleaseSettings()
		{
			PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ApplicationIdentifier);
			PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
			PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
			PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
		}

		private static void ApplySigning()
		{
			if (!File.Exists(KeystorePath))
			{
				throw new BuildFailedException($"Upload keystore not found: {KeystorePath}. Run Tools/New-UploadKeystore.ps1.");
			}

			string password = Environment.GetEnvironmentVariable(PasswordVariable);
			if (string.IsNullOrEmpty(password))
			{
				password = EditorPrefs.GetString(PasswordKey, string.Empty);
			}

			if (string.IsNullOrEmpty(password))
			{
				throw new BuildFailedException($"No signing password. Use RD Corporation/Android/Set signing password or set {PasswordVariable}.");
			}

			PlayerSettings.Android.useCustomKeystore = true;
			PlayerSettings.Android.keystoreName = KeystorePath;
			PlayerSettings.Android.keystorePass = password;
			PlayerSettings.Android.keyaliasName = KeyAlias;
			PlayerSettings.Android.keyaliasPass = password;
		}
	}
}
