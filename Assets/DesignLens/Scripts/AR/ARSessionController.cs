using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using DesignLens.Data;
using DesignLens.Utilities;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

namespace DesignLens.AR
{
    /// <summary>
    /// Manages the complete cross-platform AR session lifecycle for both Android (ARCore)
    /// and iOS (ARKit): camera permissions, availability verification, tracking interruptions
    /// (including background/foreground app switching), recovery guidance, and low-memory handling.
    /// Compatible with AR Foundation 4.2.10 (Unity 2021.3.37f1).
    /// </summary>
    public class ARSessionController : MonoBehaviour
    {
        [Header("AR References")]
        [SerializeField] private ARSession arSession;
        [SerializeField] private ARSessionOrigin sessionOrigin;
        [SerializeField] private ARPlaneManager planeManager;
        [SerializeField] private ARRaycastManager raycastManager;
        [SerializeField] private ARPointCloudManager pointCloudManager;
        [SerializeField] private ARAnchorManager anchorManager;
        [SerializeField] private ARCameraManager cameraManager;

        [Header("Scanning Settings")]
        [SerializeField] private float scanStartTimeoutSeconds = 12f;

        public ARSession Session => arSession;
        public ARSessionOrigin SessionOrigin => sessionOrigin;
        public ARPlaneManager PlaneManager => planeManager;
        public ARRaycastManager RaycastManager => raycastManager;
        public ARPointCloudManager PointCloudManager => pointCloudManager;
        public ARAnchorManager AnchorManager => anchorManager;
        public ARCameraManager CameraManager => cameraManager;
        public Camera ARCamera => sessionOrigin != null && sessionOrigin.camera != null
            ? sessionOrigin.camera
            : Camera.main;

        public ARScanState CurrentState { get; private set; } = ARScanState.Initializing;
        public string StatusMessage { get; private set; } = "Preparing AR camera...";
        public string GuidanceMessage { get; private set; } = "Move your phone slowly across the floor to detect surfaces.";
        public NotTrackingReason LastNotTrackingReason { get; private set; } = NotTrackingReason.None;
        public bool IsLowLightWarning { get; private set; }
        public float ElapsedScanSeconds { get; private set; }
        public bool HasCameraPermission { get; private set; }
        public bool IsARSupportedOnDevice { get; private set; }
        public bool IsSessionInterrupted { get; private set; }

        public event Action<ARScanState, string> OnScanStateChanged;
        public event Action<string> OnGuidanceChanged;

        private bool _isInitializing;
        private bool _hasStartedAR;
        private bool _wasPaused;

        public void BindReferences(
            ARSession session,
            ARSessionOrigin origin,
            ARPlaneManager planes,
            ARRaycastManager raycaster,
            ARPointCloudManager pointClouds,
            ARAnchorManager anchors,
            ARCameraManager camMgr)
        {
            arSession = session;
            sessionOrigin = origin;
            planeManager = planes;
            raycastManager = raycaster;
            pointCloudManager = pointClouds;
            anchorManager = anchors;
            cameraManager = camMgr;
        }

        private void Awake()
        {
            AutoResolveReferences();
        }

        private void OnEnable()
        {
            ARSession.stateChanged += HandleARSessionStateChanged;
            Application.lowMemory += HandleLowMemory;
        }

        private void OnDisable()
        {
            ARSession.stateChanged -= HandleARSessionStateChanged;
            Application.lowMemory -= HandleLowMemory;
            PlatformServices.SetKeepScreenAwake(false);
        }

        private void OnApplicationPause(bool paused)
        {
            if (!_hasStartedAR) return;

            if (paused)
            {
                _wasPaused = true;
                IsSessionInterrupted = true;
                PlatformServices.SetKeepScreenAwake(false);
            }
            else if (_wasPaused)
            {
                _wasPaused = false;
                PlatformServices.SetKeepScreenAwake(true);

                // Verify camera permission was not revoked while backgrounded
                if (!CheckCurrentCameraPermission())
                {
                    HasCameraPermission = false;
                    SetState(
                        ARScanState.PermissionDenied,
                        "Camera permission revoked",
                        "Camera access was disabled in Settings. Re-enable permission to resume AR.");
                    return;
                }

                // Guide user through relocalization after ARKit / ARCore interruption
                SetState(
                    ARScanState.TrackingLost,
                    "Resuming AR tracking...",
                    "Hold your device steady or point toward a previously scanned area to relocalize.");
            }
        }

        private void HandleLowMemory()
        {
            Debug.LogWarning("[DesignLens] Device low memory warning received — unloading unused cached assets.");
            Resources.UnloadUnusedAssets();
        }

        public void AutoResolveReferences()
        {
            if (arSession == null) arSession = FindObjectOfType<ARSession>(true);
            if (sessionOrigin == null) sessionOrigin = FindObjectOfType<ARSessionOrigin>(true);
            if (planeManager == null) planeManager = FindObjectOfType<ARPlaneManager>(true);
            if (raycastManager == null) raycastManager = FindObjectOfType<ARRaycastManager>(true);
            if (pointCloudManager == null) pointCloudManager = FindObjectOfType<ARPointCloudManager>(true);
            if (anchorManager == null) anchorManager = FindObjectOfType<ARAnchorManager>(true);
            if (cameraManager == null) cameraManager = FindObjectOfType<ARCameraManager>(true);
        }

        /// <summary>
        /// Begins permission checks, ARCore/ARKit availability verification, and starts scanning.
        /// </summary>
        public void StartARExperience()
        {
            AutoResolveReferences();
            PlatformServices.SetKeepScreenAwake(true);
            if (_isInitializing) return;
            StartCoroutine(InitializeARRoutine());
        }

        /// <summary>
        /// Restarts plane tracking and clears accumulated session state.
        /// </summary>
        public void RestartScan()
        {
            ElapsedScanSeconds = 0f;
            IsLowLightWarning = false;
            IsSessionInterrupted = false;
            PlatformServices.SetKeepScreenAwake(true);

            if (arSession != null)
            {
                arSession.Reset();
            }

            if (planeManager != null)
            {
                planeManager.enabled = true;
                planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical;
                foreach (var plane in planeManager.trackables)
                {
                    plane.gameObject.SetActive(true);
                }
            }

            if (pointCloudManager != null)
            {
                pointCloudManager.enabled = true;
            }

            SetState(ARScanState.Scanning, "Scanning room...", "Move your device slowly side-to-side over well-lit floors and walls.");
            AppLogger.Info("AR scan restarted.", true);
        }

        public void SetLowLightFlag(bool isLowLight)
        {
            if (IsLowLightWarning == isLowLight) return;
            IsLowLightWarning = isLowLight;
            if (isLowLight)
            {
                SetGuidance("Lighting appears low. Turn on room lights or move closer to a window for better tracking.");
            }
        }

        public void ReportSurfaceDetected(int horizontalCount, int verticalCount)
        {
            if (CurrentState == ARScanState.Unsupported || CurrentState == ARScanState.PermissionDenied) return;

            if (horizontalCount > 0)
            {
                IsSessionInterrupted = false;
                string summary = verticalCount > 0
                    ? $"{horizontalCount} floor & {verticalCount} wall plane(s) ready"
                    : $"{horizontalCount} floor surface(s) detected";
                SetState(ARScanState.SurfaceReady, summary, "Tap Continue to enter the Design Studio, or keep scanning walls.");
            }
            else if (verticalCount > 0)
            {
                SetState(ARScanState.Scanning, $"{verticalCount} wall(s) detected — scan floor", "Angle your camera slightly downward to detect a usable floor surface.");
            }
        }

        private IEnumerator InitializeARRoutine()
        {
            _isInitializing = true;
            ElapsedScanSeconds = 0f;
            string backend = PlatformServices.ARBackendName;

            SetState(ARScanState.Initializing, "Checking camera permissions...", "DesignLens needs camera access to scan your physical room.");

            // 1. Camera permission handling (Android runtime / iOS native prompt)
            yield return RequestCameraPermissionRoutine();
            if (!HasCameraPermission)
            {
                SetState(
                    ARScanState.PermissionDenied,
                    "Camera permission required",
                    "Camera access was denied. Tap Open Settings to enable camera permission and use live AR scanning.");
                _isInitializing = false;
                yield break;
            }

            // 2. Device / SDK AR availability check
#if UNITY_EDITOR
            IsARSupportedOnDevice = false;
            SetState(
                ARScanState.Unsupported,
                "AR preview requires a physical device",
                "Unity Editor has no live ARCore/ARKit camera feed. Catalogue, room measurements, customization, validation, and saving remain usable.");
            _isInitializing = false;
            yield break;
#else
            SetState(ARScanState.Initializing, $"Verifying {backend} support...", $"Checking {backend} availability on this device.");

            if (ARSession.state == ARSessionState.None || ARSession.state == ARSessionState.CheckingAvailability)
            {
                yield return ARSession.CheckAvailability();
            }

#if UNITY_ANDROID
            // ARCore services installation prompt applies only on Android
            if (ARSession.state == ARSessionState.NeedsInstall)
            {
                SetState(ARScanState.Initializing, "Installing Google Play Services for AR...", "Please complete the ARCore services update prompt.");
                yield return ARSession.Install();
            }
#endif

            if (ARSession.state == ARSessionState.Unsupported)
            {
                IsARSupportedOnDevice = false;
                SetState(
                    ARScanState.Unsupported,
                    $"{backend} is not supported on this device",
                    $"This device does not support {backend} world tracking. Room measurements, catalogue browsing, and design planning remain available.");
                _isInitializing = false;
                yield break;
            }

            IsARSupportedOnDevice = true;

            if (arSession != null)
            {
                arSession.gameObject.SetActive(true);
                arSession.enabled = true;
            }

            if (planeManager != null)
            {
                planeManager.enabled = true;
                planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical;
            }

            if (raycastManager != null) raycastManager.enabled = true;
            if (pointCloudManager != null) pointCloudManager.enabled = true;
            if (anchorManager != null) anchorManager.enabled = true;

            _hasStartedAR = true;
            SetState(ARScanState.Scanning, $"Scanning your room ({backend})...", "Point the camera at a well-lit floor and move slowly in a gentle arc.");
            _isInitializing = false;
#endif
        }

        private bool CheckCurrentCameraPermission()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return Permission.HasUserAuthorizedPermission(Permission.Camera);
#elif UNITY_IOS && !UNITY_EDITOR
            return Application.HasUserAuthorization(UserAuthorization.WebCam);
#else
            return true;
#endif
        }

        private IEnumerator RequestCameraPermissionRoutine()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                Permission.RequestUserPermission(Permission.Camera);
                float waited = 0f;
                while (!Permission.HasUserAuthorizedPermission(Permission.Camera) && waited < 10f)
                {
                    waited += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            HasCameraPermission = Permission.HasUserAuthorizedPermission(Permission.Camera);
#elif UNITY_IOS && !UNITY_EDITOR
            if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
            {
                yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
            }
            HasCameraPermission = Application.HasUserAuthorization(UserAuthorization.WebCam);
#else
            HasCameraPermission = true;
            yield return null;
#endif
        }

        private void Update()
        {
            if (!_hasStartedAR) return;

            if (CurrentState == ARScanState.Scanning)
            {
                ElapsedScanSeconds += Time.deltaTime;
                if (ElapsedScanSeconds > scanStartTimeoutSeconds)
                {
                    SetGuidance("No surface locked yet. Ensure bright lighting, avoid blank glossy floors, and slowly sweep the phone across textured areas.");
                }
            }

            if (ARSession.state == ARSessionState.SessionTracking)
            {
                LastNotTrackingReason = NotTrackingReason.None;
                IsSessionInterrupted = false;
            }
            else if (ARSession.notTrackingReason != LastNotTrackingReason)
            {
                LastNotTrackingReason = ARSession.notTrackingReason;
                if (CurrentState == ARScanState.SurfaceReady || CurrentState == ARScanState.Scanning)
                {
                    UpdateGuidanceForTrackingReason(LastNotTrackingReason);
                }
            }
        }

        private void HandleARSessionStateChanged(ARSessionStateChangedEventArgs args)
        {
            switch (args.state)
            {
                case ARSessionState.Unsupported:
                    IsARSupportedOnDevice = false;
                    SetState(ARScanState.Unsupported, $"{PlatformServices.ARBackendName} unsupported", $"This device does not support {PlatformServices.ARBackendName}.");
                    break;
                case ARSessionState.SessionInitializing:
                    if (_hasStartedAR)
                    {
                        SetState(ARScanState.Scanning, "Initializing tracking...", "Slowly pan your camera across the room.");
                    }
                    break;
                case ARSessionState.SessionTracking:
                    IsSessionInterrupted = false;
                    if (CurrentState == ARScanState.TrackingLost || CurrentState == ARScanState.Initializing)
                    {
                        SetState(ARScanState.Scanning, "Tracking active", "Move slowly over floors and walls to map surfaces.");
                    }
                    break;
                case ARSessionState.Ready:
                    if (_hasStartedAR && CurrentState == ARScanState.Initializing)
                    {
                        SetState(ARScanState.Scanning, "AR ready — scanning room...", "Aim at the floor and move steadily.");
                    }
                    break;
            }
        }

        private void UpdateGuidanceForTrackingReason(NotTrackingReason reason)
        {
            switch (reason)
            {
                case NotTrackingReason.InsufficientLight:
                    IsLowLightWarning = true;
                    SetState(ARScanState.TrackingLost, "Low light detected", "Lighting is too low for reliable AR tracking. Add more light and hold steady.");
                    break;
                case NotTrackingReason.InsufficientFeatures:
                    SetState(ARScanState.TrackingLost, "Low surface detail", "This surface lacks visual features (e.g., plain white wall/floor). Aim toward edges, rugs, or textured flooring.");
                    break;
                case NotTrackingReason.ExcessiveMotion:
                    SetState(ARScanState.TrackingLost, "Moving too fast", "Please slow down your phone movement to stabilize AR tracking.");
                    break;
                case NotTrackingReason.Relocalizing:
                    IsSessionInterrupted = true;
                    SetState(ARScanState.TrackingLost, "Relocalizing...", "Return slowly to an area you already scanned to recover tracking.");
                    break;
                case NotTrackingReason.CameraUnavailable:
                    IsSessionInterrupted = true;
                    SetState(ARScanState.SessionError, "Camera unavailable", "Another app or system call may be using the camera. Return here and tap Restart.");
                    break;
                case NotTrackingReason.Unsupported:
                    SetState(ARScanState.Unsupported, $"{PlatformServices.ARBackendName} unsupported", "Required AR hardware or software is unavailable on this device.");
                    break;
            }
        }

        public string GetTrackingQualityLabel()
        {
            if (!_hasStartedAR) return CurrentState == ARScanState.Unsupported ? "Unavailable" : "Standby";
            if (IsSessionInterrupted) return "Interrupted";
            if (ARSession.state == ARSessionState.SessionTracking)
            {
                return IsLowLightWarning ? "Fair (Low Light)" : "Good";
            }
            if (ARSession.state == ARSessionState.SessionInitializing) return "Acquiring";
            return "Limited";
        }

        private void SetState(ARScanState newState, string status, string guidance)
        {
            CurrentState = newState;
            StatusMessage = status;
            GuidanceMessage = guidance;
            OnScanStateChanged?.Invoke(newState, status);
            OnGuidanceChanged?.Invoke(guidance);
        }

        private void SetGuidance(string guidance)
        {
            if (GuidanceMessage == guidance) return;
            GuidanceMessage = guidance;
            OnGuidanceChanged?.Invoke(guidance);
        }
    }
}
