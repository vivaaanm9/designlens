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
    /// Headless CI/CD batch-mode entrypoints invoked by GitHub Actions (game-ci/unity-builder)
    /// so Windows-only users can generate complete iOS Xcode projects, Android APKs, and
    /// Google Play AABs in the cloud without needing a local Mac, Xcode, or manual scene setup.
    /// </summary>
    public static class DesignLensCloudBuild
    {
        public static void BuildIOS()
        {
            PrepareProjectForCloudBuild(BuildTarget.iOS);
            string outputPath = GetCommandLineArg("-customBuildPath") ?? "build/iOS";
            ExecuteBuild(BuildTarget.iOS, outputPath, BuildOptions.None);
        }

        public static void BuildAndroidAPK()
        {
            PrepareProjectForCloudBuild(BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Disabled;
            string outputPath = GetCommandLineArg("-customBuildPath") ?? "build/Android/DesignLens.apk";
            ExecuteBuild(BuildTarget.Android, outputPath, BuildOptions.None);
        }

        public static void BuildAndroidAAB()
        {
            PrepareProjectForCloudBuild(BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = true;
            string outputPath = GetCommandLineArg("-customBuildPath") ?? "build/Android/DesignLens.aab";
            ExecuteBuild(BuildTarget.Android, outputPath, BuildOptions.None);
        }

        private static void PrepareProjectForCloudBuild(BuildTarget target)
        {
            Debug.Log($"[DesignLens CloudBuild] Preparing project for {target}...");

            // Run full automated setup (links all 60+ prefabs, generates icons/launch screen, creates DesignLens.unity)
            DesignLensSetupWizard.RunFullSetup();

            // Configure XR Plug-in Management independently (ARCore on Android, ARKit on iOS)
            CrossPlatformXRConfigurator.ConfigureAll();

            // Bump build version automatically if CI passes -buildVersion / env vars
            string buildNumberEnv = Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER");
            if (int.TryParse(buildNumberEnv, out int runNum) && runNum > 0)
            {
                PlayerSettings.Android.bundleVersionCode = runNum;
                PlayerSettings.iOS.buildNumber = runNum.ToString();
            }

            // Optional Apple Developer Team ID passed via GitHub Actions secret
            string teamId = Environment.GetEnvironmentVariable("APPLE_TEAM_ID");
            if (!string.IsNullOrWhiteSpace(teamId))
            {
                PlayerSettings.iOS.appleDeveloperTeamID = teamId.Trim();
                PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            }

            AssetDatabase.SaveAssets();
        }

        private static void ExecuteBuild(BuildTarget target, string outputPath, BuildOptions options)
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                throw new InvalidOperationException("[DesignLens CloudBuild] No enabled scenes found in EditorBuildSettings.");
            }

            string dir = target == BuildTarget.iOS ? outputPath : Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            Debug.Log($"[DesignLens CloudBuild] Starting {target} build -> {outputPath} ({scenes.Length} scene(s))");

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = target,
                options = options
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"[DesignLens CloudBuild] {target} build failed: {summary.result} ({summary.totalErrors} errors).");
            }

            Debug.Log($"[DesignLens CloudBuild] {target} build SUCCEEDED! Output: {outputPath} ({summary.totalSize / (1024f * 1024f):0.0} MB)");
        }

        private static string GetCommandLineArg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }
            return null;
        }
    }
}
#endif
