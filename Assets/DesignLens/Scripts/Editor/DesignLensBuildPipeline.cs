#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DesignLens.Editor
{
    /// <summary>
    /// Cross-platform build pipeline &amp; readiness dashboard for DesignLens.
    /// Supports Android APK, Android AAB (Google Play Store), and iOS Xcode project generation
    /// from the single shared Unity project.
    /// </summary>
    public class DesignLensBuildPipeline : EditorWindow
    {
        private string _appleTeamId = "";
        private bool _requireARKit = false;
        private Vector2 _scroll;

        [MenuItem("DesignLens/Cross-Platform Build Manager", false, 0)]
        public static void OpenWindow()
        {
            var win = GetWindow<DesignLensBuildPipeline>("DesignLens Builds");
            win.minSize = new Vector2(460f, 540f);
            win._appleTeamId = PlayerSettings.iOS.appleDeveloperTeamID ?? "";
            win._requireARKit = PlayerSettings.iOS.requiresARKitSupport;
        }

        [MenuItem("DesignLens/Build/Android APK", false, 20)]
        public static void BuildAndroidAPK()
        {
            CrossPlatformXRConfigurator.ConfigurePlayerSettingsAndroidAndiOS();
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Disabled;
            RunBuild(BuildTarget.Android, "Builds/Android/DesignLens.apk", BuildOptions.None);
        }

        [MenuItem("DesignLens/Build/Android AAB (Google Play)", false, 21)]
        public static void BuildAndroidAAB()
        {
            CrossPlatformXRConfigurator.ConfigurePlayerSettingsAndroidAndiOS();
            EditorUserBuildSettings.buildAppBundle = true;
            RunBuild(BuildTarget.Android, "Builds/Android/DesignLens.aab", BuildOptions.None);
        }

        [MenuItem("DesignLens/Build/iOS Xcode Project", false, 22)]
        public static void BuildIOSXcodeProject()
        {
            CrossPlatformXRConfigurator.ConfigurePlayerSettingsAndroidAndiOS(PlayerSettings.iOS.requiresARKitSupport);
            RunBuild(BuildTarget.iOS, "Builds/iOS/DesignLens_Xcode", BuildOptions.None);
        }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.Space(8);
            GUILayout.Label("DesignLens — Cross-Platform Build Manager", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "One shared Unity project targeting Android (ARCore APK/AAB) and iOS (ARKit Xcode project). " +
                "Note: Final iOS compilation & signing require macOS + Xcode on a Mac.",
                MessageType.Info);

            EditorGUILayout.Space(10);
            GUILayout.Label("1. Package & XR Readiness", EditorStyles.boldLabel);
            DrawCheck("AR Foundation (4.2.10)", CrossPlatformXRConfigurator.IsPackageListedInManifest("com.unity.xr.arfoundation"));
            DrawCheck("ARCore XR Plugin (Android)", CrossPlatformXRConfigurator.IsPackageListedInManifest("com.unity.xr.arcore"));
            DrawCheck("ARKit XR Plugin (iOS)", CrossPlatformXRConfigurator.IsPackageListedInManifest("com.unity.xr.arkit"));
            DrawCheck("Android XR Loader: ARCore", CrossPlatformXRConfigurator.IsLoaderAssigned(BuildTargetGroup.Android, CrossPlatformXRConfigurator.ARCoreLoaderType));
            DrawCheck("iOS XR Loader: ARKit", CrossPlatformXRConfigurator.IsLoaderAssigned(BuildTargetGroup.iOS, CrossPlatformXRConfigurator.ARKitLoaderType));

            EditorGUILayout.Space(8);
            if (GUILayout.Button("Configure Cross-Platform XR (Android & iOS)", GUILayout.Height(32)))
            {
                CrossPlatformXRConfigurator.ConfigureAll();
            }
            if (GUILayout.Button("Generate Branded Icons & iOS Launch Screen", GUILayout.Height(30)))
            {
                DesignLensAssetGenerator.GenerateAndAssignBranding();
            }

            EditorGUILayout.Space(12);
            GUILayout.Label("2. Signing & Deployment Settings", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Bundle / Package ID", CrossPlatformXRConfigurator.BundleId);
            EditorGUILayout.LabelField("App Version / Build", $"{CrossPlatformXRConfigurator.AppVersion} ({CrossPlatformXRConfigurator.BuildNumber})");
            _requireARKit = EditorGUILayout.Toggle("Require ARKit (restrict non-AR iOS)", _requireARKit);
            _appleTeamId = EditorGUILayout.TextField("Apple Developer Team ID", _appleTeamId);
            if (GUILayout.Button("Save iOS Signing Settings", GUILayout.Height(26)))
            {
                PlayerSettings.iOS.requiresARKitSupport = _requireARKit;
                PlayerSettings.iOS.appleDeveloperTeamID = _appleTeamId.Trim();
                PlayerSettings.iOS.appleEnableAutomaticSigning = true;
                AssetDatabase.SaveAssets();
            }

            EditorGUILayout.Space(12);
            GUILayout.Label("3. Export Builds", EditorStyles.boldLabel);
            if (GUILayout.Button("Build Android APK (Direct Device Install)", GUILayout.Height(34)))
            {
                BuildAndroidAPK();
            }
            if (GUILayout.Button("Build Android AAB (Google Play Store)", GUILayout.Height(34)))
            {
                BuildAndroidAAB();
            }
            if (GUILayout.Button("Export iOS Xcode Project", GUILayout.Height(34)))
            {
                BuildIOSXcodeProject();
            }

            EditorGUILayout.EndScrollView();
        }

        private static void DrawCheck(string label, bool ok)
        {
            Color prev = GUI.contentColor;
            GUI.contentColor = ok ? new Color(0.24f, 0.58f, 0.36f) : new Color(0.80f, 0.45f, 0.16f);
            GUILayout.Label($"{(ok ? "✓" : "○")}  {label}");
            GUI.contentColor = prev;
        }

        private static void RunBuild(BuildTarget target, string outputPath, BuildOptions options)
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                EditorUtility.DisplayDialog(
                    "No Build Scenes Configured",
                    "Run 'DesignLens > Configure Project & Build Assets' first to generate and register DesignLens.unity.",
                    "OK");
                return;
            }

            string outDir = target == BuildTarget.iOS ? outputPath : Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
            {
                Directory.CreateDirectory(outDir);
            }

            var opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = target,
                options = options
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                string msg = $"{target} build succeeded!\nOutput: {Path.GetFullPath(outputPath)}\nSize: {summary.totalSize / (1024f * 1024f):0.0} MB";
                Debug.Log("[DesignLens] " + msg);
                EditorUtility.DisplayDialog("Build Succeeded", msg, "OK");
            }
            else
            {
                string msg = $"{target} build finished with status: {summary.result}. Check Unity Console for details.";
                Debug.LogError("[DesignLens] " + msg);
                EditorUtility.DisplayDialog("Build Failed", msg, "OK");
            }
        }
    }
}
#endif
