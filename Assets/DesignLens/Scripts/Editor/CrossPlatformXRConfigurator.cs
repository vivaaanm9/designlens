#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;

namespace DesignLens.Editor
{
    /// <summary>
    /// Configures XR Plug-in Management and PlayerSettings independently for BOTH
    /// Android (ARCore) and iOS (ARKit) inside the single shared Unity project.
    /// Uses loader type-name lookup via XRPackageMetadataStore so it compiles cleanly
    /// before and after Unity resolves com.unity.xr.arkit.
    /// </summary>
    public static class CrossPlatformXRConfigurator
    {
        public const string BundleId = "com.designlens.app";
        public const string AppVersion = "1.0.0";
        public const int BuildNumber = 1;
        public const string MinIOSTarget = "13.0";
        public const string CameraUsageText =
            "DesignLens uses the camera to scan your room and visualize true-to-scale 3D furniture in Augmented Reality.";

        public const string ARCoreLoaderType = "UnityEngine.XR.ARCore.ARCoreLoader";
        public const string ARKitLoaderType = "UnityEngine.XR.ARKit.ARKitLoader";

        [MenuItem("DesignLens/Configure Cross-Platform XR (Android & iOS)", false, 2)]
        public static void ConfigureAll()
        {
            ConfigurePlayerSettingsAndroidAndiOS();
            bool androidOk = AssignXRLoader(BuildTargetGroup.Android, ARCoreLoaderType, "ARCoreLoader");
            bool iosOk = AssignXRLoader(BuildTargetGroup.iOS, ARKitLoaderType, "ARKitLoader");
            EnsureStandaloneHasNoARLoader();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string summary =
                $"Android (ARCore): {(androidOk ? "Enabled" : "Pending package import / check XR settings")}\n" +
                $"iOS (ARKit): {(iosOk ? "Enabled" : "Pending com.unity.xr.arkit import (wait for Unity Package Manager resolve and re-run)")}\n" +
                $"Bundle ID: {BundleId}\n" +
                $"iOS Min Target: {MinIOSTarget}  |  Android Min SDK: API 24";

            Debug.Log("[DesignLens] Cross-Platform XR Configuration:\n" + summary);
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("DesignLens Cross-Platform XR", summary, "OK");
            }
        }

        public static void ConfigurePlayerSettingsAndroidAndiOS(bool requireARKit = false)
        {
            // Shared branding
            PlayerSettings.companyName = "DesignLens";
            PlayerSettings.productName = "DesignLens";
            PlayerSettings.bundleVersion = AppVersion;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // Android (preserving ARCore OpenGLES3 + ARM64 + IL2CPP compatibility)
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, BundleId);
            PlayerSettings.Android.bundleVersionCode = BuildNumber;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTargetGroup.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTargetGroup.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.Android.maxAspectRatio = 2.4f;
            PlayerSettings.Android.renderOutsideSafeArea = true;

            // iOS (ARKit + Metal + ARM64 + iOS 13.0+)
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, BundleId);
            PlayerSettings.iOS.buildNumber = BuildNumber.ToString();
            PlayerSettings.iOS.targetOSVersionString = MinIOSTarget;
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.iOS.cameraUsageDescription = CameraUsageText;
            PlayerSettings.iOS.requiresARKitSupport = requireARKit;
            PlayerSettings.iOS.requiresFullScreen = true;
            PlayerSettings.iOS.hideHomeButton = false;
            PlayerSettings.iOS.statusBarStyle = iOSStatusBarStyle.Default;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetArchitecture(BuildTargetGroup.iOS, 1); // ARM64
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTargetGroup.iOS, false);
            PlayerSettings.SetGraphicsAPIs(BuildTargetGroup.iOS, new[] { GraphicsDeviceType.Metal });
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
        }

        public static bool IsLoaderAssigned(BuildTargetGroup group, string loaderTypeFullName)
        {
            var settings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(group);
            if (settings == null || settings.Manager == null) return false;
            foreach (var loader in settings.Manager.activeLoaders)
            {
                if (loader != null && loader.GetType().FullName == loaderTypeFullName)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsPackageListedInManifest(string packageId)
        {
            string manifestPath = Path.Combine(Directory.GetCurrentDirectory(), "Packages", "manifest.json");
            if (!File.Exists(manifestPath)) return false;
            return File.ReadAllText(manifestPath).Contains($"\"{packageId}\"");
        }

        private static bool AssignXRLoader(BuildTargetGroup targetGroup, string loaderTypeName, string friendlyName)
        {
            var perBuildTarget = GetOrCreatePerBuildTargetSettings();
            if (perBuildTarget == null)
            {
                Debug.LogWarning("[DesignLens] Could not access XRGeneralSettingsPerBuildTarget.");
                return false;
            }

            if (!perBuildTarget.HasSettingsForBuildTarget(targetGroup))
            {
                perBuildTarget.CreateDefaultManagerSettingsForBuildTarget(targetGroup);
            }

            XRGeneralSettings generalSettings = perBuildTarget.SettingsForBuildTarget(targetGroup);
            if (generalSettings == null) return false;

            generalSettings.InitManagerOnStart = true;

            if (generalSettings.Manager == null)
            {
                XRManagerSettings manager = ScriptableObject.CreateInstance<XRManagerSettings>();
                manager.name = $"{targetGroup} Providers";
                AssetDatabase.AddObjectToAsset(manager, perBuildTarget);
                generalSettings.Manager = manager;
            }

            // Already enabled?
            if (IsLoaderAssigned(targetGroup, loaderTypeName))
            {
                EditorUtility.SetDirty(generalSettings);
                EditorUtility.SetDirty(perBuildTarget);
                return true;
            }

            // Attempt official XRPackageMetadataStore assignment first
            bool assigned = XRPackageMetadataStore.AssignLoader(generalSettings.Manager, loaderTypeName, targetGroup);
            if (!assigned)
            {
                // Fallback: load existing loader asset or create if type is loaded
                string assetPath = $"Assets/XR/Loaders/{friendlyName}.asset";
                XRLoader loader = AssetDatabase.LoadAssetAtPath<XRLoader>(assetPath);
                if (loader == null)
                {
                    Type loaderType = FindTypeAcrossAssemblies(loaderTypeName);
                    if (loaderType != null)
                    {
                        EnsureDirectory("Assets/XR/Loaders");
                        loader = ScriptableObject.CreateInstance(loaderType) as XRLoader;
                        if (loader != null)
                        {
                            AssetDatabase.CreateAsset(loader, assetPath);
                        }
                    }
                }

                if (loader != null)
                {
                    assigned = generalSettings.Manager.TryAddLoader(loader);
                }
            }

            EditorUtility.SetDirty(generalSettings.Manager);
            EditorUtility.SetDirty(generalSettings);
            EditorUtility.SetDirty(perBuildTarget);
            return assigned;
        }

        private static void EnsureStandaloneHasNoARLoader()
        {
            var perBuildTarget = GetOrCreatePerBuildTargetSettings();
            if (perBuildTarget == null || !perBuildTarget.HasSettingsForBuildTarget(BuildTargetGroup.Standalone)) return;
            var settings = perBuildTarget.SettingsForBuildTarget(BuildTargetGroup.Standalone);
            if (settings != null && settings.Manager != null)
            {
                EditorUtility.SetDirty(settings.Manager);
            }
        }

        private static XRGeneralSettingsPerBuildTarget GetOrCreatePerBuildTargetSettings()
        {
            const string path = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";
            var settings = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(path);
            if (settings == null)
            {
                EnsureDirectory("Assets/XR");
                settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(settings, path);
            }
            return settings;
        }

        private static Type FindTypeAcrossAssemblies(string fullName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = asm.GetType(fullName);
                if (t != null) return t;
            }
            return null;
        }

        private static void EnsureDirectory(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace("\\", "/");
            string name = Path.GetFileName(folder);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
            {
                EnsureDirectory(parent);
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}
#endif
