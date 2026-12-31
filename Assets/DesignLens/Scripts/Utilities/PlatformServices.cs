using System;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace DesignLens.Utilities
{
    /// <summary>
    /// Minimal cross-platform abstraction shared by Android (ARCore) and iOS (ARKit).
    /// Keeps platform-specific APIs isolated in one maintainable file so all feature
    /// modules stay 100% shared across both operating systems.
    /// </summary>
    public static class PlatformServices
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void _DesignLensOpenAppSettings();
#endif

        /// <summary>
        /// Human-readable active AR backend name for UI labels and diagnostics.
        /// </summary>
        public static string ARBackendName
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                return "ARCore";
#elif UNITY_IOS && !UNITY_EDITOR
                return "ARKit";
#elif UNITY_EDITOR
                return "Editor Preview (No Live AR)";
#else
                return "AR Foundation";
#endif
            }
        }

        /// <summary>
        /// Human-readable runtime platform label.
        /// </summary>
        public static string PlatformDisplayName
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                return "Android";
#elif UNITY_IOS && !UNITY_EDITOR
                return "iOS";
#else
                return Application.platform.ToString();
#endif
            }
        }

        /// <summary>
        /// Returns true on iPad or large Android tablets to fine-tune UI scaling &amp; spacing.
        /// </summary>
        public static bool IsTabletScreen()
        {
            float dpi = Screen.dpi > 0f ? Screen.dpi : 160f;
            float widthInches = Screen.width / dpi;
            float heightInches = Screen.height / dpi;
            float diagonalInches = Mathf.Sqrt(widthInches * widthInches + heightInches * heightInches);
            return diagonalInches >= 6.9f;
        }

        /// <summary>
        /// Applies mobile-safe AR performance defaults consistently on Android &amp; iOS.
        /// iOS defaults to 30 fps unless explicitly raised to 60 fps.
        /// </summary>
        public static void ApplyMobilePerformanceDefaults()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
#if UNITY_IOS && !UNITY_EDITOR
            // Avoid unnecessary rendering pauses and optimize Metal GPU usage on iOS
            Application.runInBackground = false;
#endif
        }

        /// <summary>
        /// Keeps the device screen awake while scanning or designing in live AR.
        /// </summary>
        public static void SetKeepScreenAwake(bool keepAwake)
        {
            Screen.sleepTimeout = keepAwake ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
        }

        /// <summary>
        /// Opens the OS app settings screen so the user can re-enable denied camera permissions.
        /// Supported natively on both Android and iOS.
        /// </summary>
        public static bool OpenAppSettings()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    string packageName = currentActivity.Call<string>("getPackageName");
                    using (var uriClass = new AndroidJavaClass("android.net.Uri"))
                    using (var uri = uriClass.CallStatic<AndroidJavaObject>("fromParts", "package", packageName, null))
                    using (var intent = new AndroidJavaObject("android.content.Intent", "android.settings.APPLICATION_DETAILS_SETTINGS", uri))
                    {
                        intent.Call<AndroidJavaObject>("addFlags", 0x10000000); // FLAG_ACTIVITY_NEW_TASK
                        currentActivity.Call("startActivity", intent);
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[DesignLens] Could not open Android app settings: " + ex.Message);
                return false;
            }
#elif UNITY_IOS && !UNITY_EDITOR
            try
            {
                _DesignLensOpenAppSettings();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[DesignLens] Could not open iOS app settings: " + ex.Message);
                return false;
            }
#else
            AppLogger.Info("Open App Settings is available on Android and iOS devices.", true);
            return false;
#endif
        }

        /// <summary>
        /// Returns a friendly description of the device aspect ratio for diagnostics.
        /// </summary>
        public static string GetScreenDiagnosticsSummary()
        {
            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 0f;
            Rect safe = Screen.safeArea;
            bool hasCutout = safe.x > 0f || safe.y > 0f || safe.width < Screen.width || safe.height < Screen.height;
            return $"{Screen.width}×{Screen.height} ({aspect:0.00}:1) • Safe Area: {(hasCutout ? "Active (Notch/Inset)" : "Full Frame")} • {(IsTabletScreen() ? "Tablet" : "Phone")}";
        }
    }
}
