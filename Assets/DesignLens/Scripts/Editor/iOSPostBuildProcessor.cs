#if UNITY_EDITOR && UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using UnityEngine;

namespace DesignLens.Editor
{
    /// <summary>
    /// Automatically configures the generated iOS Xcode project and Info.plist
    /// so DesignLens builds cleanly on Xcode 14-16 with ARKit camera &amp; photo permissions,
    /// export-compliance flag, bitcode disabled, and correct deployment target.
    /// </summary>
    public static class iOSPostBuildProcessor
    {
        [PostProcessBuild(100)]
        public static void OnPostProcessBuild(BuildTarget target, string pathToBuiltProject)
        {
            if (target != BuildTarget.iOS) return;

            UpdateInfoPlist(pathToBuiltProject);
            UpdateXcodeProject(pathToBuiltProject);
        }

        private static void UpdateInfoPlist(string projectPath)
        {
            string plistPath = Path.Combine(projectPath, "Info.plist");
            if (!File.Exists(plistPath)) return;

            PlistDocument plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            PlistElementDict root = plist.root;

            root.SetString("CFBundleDisplayName", "DesignLens");
            root.SetString("NSCameraUsageDescription", CrossPlatformXRConfigurator.CameraUsageText);
            root.SetString("NSPhotoLibraryAddUsageDescription",
                "DesignLens saves room design snapshots and layout previews to your photo library when requested.");
            root.SetString("NSPhotoLibraryUsageDescription",
                "DesignLens accesses saved room photos when importing or reviewing snapshots.");
            root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            root.SetBoolean("UIRequiresFullScreen", true);

            // Allow running on non-ARKit devices cleanly when ARKit is set to Optional
            if (!PlayerSettings.iOS.requiresARKitSupport && root.values.ContainsKey("UIRequiredDeviceCapabilities"))
            {
                PlistElementArray caps = root["UIRequiredDeviceCapabilities"].AsArray();
                if (caps != null)
                {
                    caps.values.RemoveAll(v => v.AsString() == "arkit");
                }
            }

            plist.WriteToFile(plistPath);
            Debug.Log("[DesignLens] Updated iOS Info.plist with ARKit & privacy descriptions.");
        }

        private static void UpdateXcodeProject(string projectPath)
        {
            string pbxPath = PBXProject.GetPBXProjectPath(projectPath);
            if (!File.Exists(pbxPath)) return;

            PBXProject pbx = new PBXProject();
            pbx.ReadFromFile(pbxPath);

            string mainTarget = pbx.GetUnityMainTargetGuid();
            string frameworkTarget = pbx.GetUnityFrameworkTargetGuid();

            pbx.SetBuildProperty(mainTarget, "ENABLE_BITCODE", "NO");
            pbx.SetBuildProperty(frameworkTarget, "ENABLE_BITCODE", "NO");
            pbx.SetBuildProperty(mainTarget, "ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES", "YES");
            pbx.SetBuildProperty(mainTarget, "IPHONEOS_DEPLOYMENT_TARGET", CrossPlatformXRConfigurator.MinIOSTarget);
            pbx.SetBuildProperty(frameworkTarget, "IPHONEOS_DEPLOYMENT_TARGET", CrossPlatformXRConfigurator.MinIOSTarget);

            if (!string.IsNullOrWhiteSpace(PlayerSettings.iOS.appleDeveloperTeamID))
            {
                pbx.SetTeamId(mainTarget, PlayerSettings.iOS.appleDeveloperTeamID.Trim());
            }

            pbx.WriteToFile(pbxPath);
            Debug.Log("[DesignLens] Updated Xcode project build settings (Bitcode OFF, iOS " + CrossPlatformXRConfigurator.MinIOSTarget + "+).");
        }
    }
}
#endif
