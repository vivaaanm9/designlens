using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using DesignLens.AR;
using DesignLens.Calibration;
using DesignLens.Catalogue;
using DesignLens.Customization;
using DesignLens.Data;
using DesignLens.Furniture;
using DesignLens.Measurements;
using DesignLens.SaveSystem;
using DesignLens.Utilities;
using DesignLens.Validation;

namespace DesignLens.UI
{
    /// <summary>
    /// Composition root for DesignLens. Creates/binds all modular managers, ensures an AR
    /// Foundation rig and responsive UI Canvas exist, registers all 8 primary screens,
    /// and starts the user cleanly on the branded Home dashboard.
    /// </summary>
    public class DesignLensAppController : MonoBehaviour
    {
        public static DesignLensAppController Instance { get; private set; }

        [Header("Core Managers")]
        public ARSessionController SessionController;
        public ARPlaneVisualizer PlaneVisualizer;
        public ARRaycastPlacementService RaycastService;
        public AREnvironmentLighting EnvironmentLighting;
        public CatalogueManager CatalogueManager;
        public AssetLoader AssetLoader;
        public UndoRedoManager UndoRedoManager;
        public FurnitureStudioManager StudioManager;
        public FurniturePlacementController PlacementController;
        public FurnitureManipulationController ManipulationController;
        public RoomMeasurementManager MeasurementManager;
        public ScaleCalibrationManager CalibrationManager;
        public MaterialCustomizationManager CustomizationManager;
        public SpatialValidationManager ValidationManager;
        public DesignPersistenceManager PersistenceManager;
        public SnapshotManager SnapshotManager;
        public AppNavigationController NavigationController;

        private Canvas _rootCanvas;
        private bool _initialized;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializeApp();
        }

        public void InitializeApp()
        {
            if (_initialized) return;
            _initialized = true;

            PlatformServices.ApplyMobilePerformanceDefaults();
            EnsureEventSystem();
            EnsureARRigs();
            EnsureManagers();
            BindAllDependencies();
            BuildResponsiveCanvasAndScreens();

            NavigationController.NavigateTo(AppScreen.Home, false);
            NavigationController.ShowOnboardingIfFirstLaunch();
        }

        private void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>(true) == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
        }

        private void EnsureARRigs()
        {
            ARSession session = FindObjectOfType<ARSession>(true);
            if (session == null)
            {
                GameObject sGo = new GameObject("AR Session");
                session = sGo.AddComponent<ARSession>();
                sGo.AddComponent<ARInputManager>();
            }

            ARSessionOrigin origin = FindObjectOfType<ARSessionOrigin>(true);
            if (origin == null)
            {
                GameObject oGo = new GameObject("AR Session Origin");
                origin = oGo.AddComponent<ARSessionOrigin>();

                GameObject camGo = new GameObject("AR Camera");
                camGo.tag = "MainCamera";
                camGo.transform.SetParent(oGo.transform, false);
                Camera cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 20f;
                camGo.AddComponent<ARCameraManager>();
                camGo.AddComponent<ARCameraBackground>();
                camGo.AddComponent<ARPoseDriver>();
                origin.camera = cam;
            }

            ARPlaneManager planes = origin.GetComponent<ARPlaneManager>();
            if (planes == null) planes = origin.gameObject.AddComponent<ARPlaneManager>();
            planes.requestedDetectionMode = PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical;

            if (origin.GetComponent<ARRaycastManager>() == null) origin.gameObject.AddComponent<ARRaycastManager>();
            if (origin.GetComponent<ARPointCloudManager>() == null) origin.gameObject.AddComponent<ARPointCloudManager>();
            if (origin.GetComponent<ARAnchorManager>() == null) origin.gameObject.AddComponent<ARAnchorManager>();
        }

        private void EnsureManagers()
        {
            SessionController = EnsureComponent<ARSessionController>(SessionController);
            PlaneVisualizer = EnsureComponent<ARPlaneVisualizer>(PlaneVisualizer);
            RaycastService = EnsureComponent<ARRaycastPlacementService>(RaycastService);
            EnvironmentLighting = EnsureComponent<AREnvironmentLighting>(EnvironmentLighting);
            CatalogueManager = EnsureComponent<CatalogueManager>(CatalogueManager);
            AssetLoader = EnsureComponent<AssetLoader>(AssetLoader);
            UndoRedoManager = EnsureComponent<UndoRedoManager>(UndoRedoManager);
            StudioManager = EnsureComponent<FurnitureStudioManager>(StudioManager);
            PlacementController = EnsureComponent<FurniturePlacementController>(PlacementController);
            ManipulationController = EnsureComponent<FurnitureManipulationController>(ManipulationController);
            MeasurementManager = EnsureComponent<RoomMeasurementManager>(MeasurementManager);
            CalibrationManager = EnsureComponent<ScaleCalibrationManager>(CalibrationManager);
            CustomizationManager = EnsureComponent<MaterialCustomizationManager>(CustomizationManager);
            ValidationManager = EnsureComponent<SpatialValidationManager>(ValidationManager);
            PersistenceManager = EnsureComponent<DesignPersistenceManager>(PersistenceManager);
            SnapshotManager = EnsureComponent<SnapshotManager>(SnapshotManager);
            NavigationController = EnsureComponent<AppNavigationController>(NavigationController);
        }

        private T EnsureComponent<T>(T existing) where T : Component
        {
            if (existing != null) return existing;
            T found = GetComponent<T>();
            if (found != null) return found;
            found = FindObjectOfType<T>(true);
            if (found != null) return found;
            return gameObject.AddComponent<T>();
        }

        private void BindAllDependencies()
        {
            ARSession session = FindObjectOfType<ARSession>(true);
            ARSessionOrigin origin = FindObjectOfType<ARSessionOrigin>(true);
            ARPlaneManager planes = FindObjectOfType<ARPlaneManager>(true);
            ARRaycastManager raycaster = FindObjectOfType<ARRaycastManager>(true);
            ARPointCloudManager clouds = FindObjectOfType<ARPointCloudManager>(true);
            ARAnchorManager anchors = FindObjectOfType<ARAnchorManager>(true);
            ARCameraManager camMgr = FindObjectOfType<ARCameraManager>(true);
            Light dirLight = FindObjectOfType<Light>(true);

            SessionController.BindReferences(session, origin, planes, raycaster, clouds, anchors, camMgr);
            PlaneVisualizer.BindReferences(planes, clouds, SessionController);
            RaycastService.BindReferences(raycaster, planes, SessionController);
            EnvironmentLighting.BindReferences(camMgr, dirLight, SessionController);
            StudioManager.BindReferences(AssetLoader, CatalogueManager, UndoRedoManager, SessionController);
            PlacementController.BindReferences(RaycastService, StudioManager, CalibrationManager);
            ManipulationController.BindReferences(SessionController, RaycastService, StudioManager, UndoRedoManager);
            CalibrationManager.BindReferences(MeasurementManager, StudioManager);
            CustomizationManager.BindReferences(StudioManager, MeasurementManager, UndoRedoManager);
            ValidationManager.BindReferences(StudioManager, MeasurementManager);
            PersistenceManager.BindReferences(StudioManager, MeasurementManager);
            SnapshotManager.BindReferences(PersistenceManager, StudioManager, MeasurementManager);
        }

        private void BuildResponsiveCanvasAndScreens()
        {
            // Hide legacy barebones prototype Canvas if running inside Assets/project.unity
            Canvas[] existingCanvases = FindObjectsOfType<Canvas>(true);
            for (int i = 0; i < existingCanvases.Length; i++)
            {
                if (existingCanvases[i].gameObject.name == "Canvas")
                {
                    existingCanvases[i].gameObject.SetActive(false);
                }
            }

            GameObject canvasGo = new GameObject("DesignLens_UICanvas");
            _rootCanvas = canvasGo.AddComponent<Canvas>();
            _rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _rootCanvas.sortingOrder = 10;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = PlatformServices.IsTabletScreen() ? 0.85f : 0.4f;

            canvasGo.AddComponent<GraphicRaycaster>();
            canvasGo.AddComponent<ResponsiveCanvasFitter>();

            // Full-bleed ivory backdrop behind safe area so iPhone notch & home indicator never show black bars
            Image fullBleedBg = UIComponentFactory.CreatePanel("FullBleedBackdrop", canvasGo.transform, DesignLensTheme.IvoryBackground);
            UIComponentFactory.Stretch(fullBleedBg.rectTransform);
            fullBleedBg.raycastTarget = false;

            // Hide full-bleed backdrop automatically during live AR camera screens
            NavigationController.OnScreenChanged += screen =>
            {
                bool liveCamera = screen == AppScreen.RoomScanner || screen == AppScreen.ARStudio;
                fullBleedBg.gameObject.SetActive(!liveCamera);
                PlatformServices.SetKeepScreenAwake(liveCamera);
            };

            // Safe-area aware container for notched iPhones, Android punch-holes & tablets
            RectTransform safeRoot = UIComponentFactory.CreateRect("SafeAreaRoot", canvasGo.transform);
            UIComponentFactory.Stretch(safeRoot);
            safeRoot.gameObject.AddComponent<SafeAreaFitter>();

            NavigationController.RegisterScreen(new HomeScreenView(safeRoot, NavigationController, CatalogueManager, AssetLoader, StudioManager, PersistenceManager));
            NavigationController.RegisterScreen(new RoomScannerScreenView(safeRoot, NavigationController, SessionController, PlaneVisualizer));
            NavigationController.RegisterScreen(new CatalogueScreenView(safeRoot, NavigationController, CatalogueManager, AssetLoader, StudioManager, MeasurementManager));
            NavigationController.RegisterScreen(new ARStudioScreenView(
                safeRoot, _rootCanvas, NavigationController, SessionController, PlaneVisualizer,
                CatalogueManager, AssetLoader, StudioManager, PlacementController, ManipulationController,
                UndoRedoManager, CustomizationManager, MeasurementManager, CalibrationManager,
                ValidationManager, PersistenceManager, SnapshotManager));
            NavigationController.RegisterScreen(new CustomizationScreenView(safeRoot, NavigationController, CatalogueManager, StudioManager, CustomizationManager, MeasurementManager));
            NavigationController.RegisterScreen(new MeasurementsScreenView(safeRoot, NavigationController, MeasurementManager, CalibrationManager, StudioManager));
            NavigationController.RegisterScreen(new SavedDesignsScreenView(safeRoot, _rootCanvas, NavigationController, PersistenceManager, SnapshotManager));
            NavigationController.RegisterScreen(new SettingsHelpScreenView(safeRoot, NavigationController, PlaneVisualizer, MeasurementManager));

            NavigationController.BuildShellOverlays(safeRoot);
        }
    }

    /// <summary>
    /// Dynamically tunes CanvasScaler matchWidthOrHeight for varying phone &amp; tablet aspect ratios
    /// (e.g., iPhone 19.5:9, Android 20:9, iPad 4:3) so layouts remain balanced across devices.
    /// </summary>
    public class ResponsiveCanvasFitter : MonoBehaviour
    {
        private CanvasScaler _scaler;
        private Vector2Int _lastSize;

        private void Awake()
        {
            _scaler = GetComponent<CanvasScaler>();
            Apply();
        }

        private void Update()
        {
            if (Screen.width != _lastSize.x || Screen.height != _lastSize.y)
            {
                Apply();
            }
        }

        private void Apply()
        {
            if (_scaler == null || Screen.width <= 0 || Screen.height <= 0) return;
            _lastSize = new Vector2Int(Screen.width, Screen.height);

            float aspect = (float)Screen.width / Screen.height;
            // Portrait phones (~0.45-0.56) favor width matching; tablets (~0.70-0.80) and landscape favor height matching.
            if (aspect >= 1.0f)
            {
                _scaler.matchWidthOrHeight = 1.0f;
            }
            else if (aspect >= 0.68f)
            {
                _scaler.matchWidthOrHeight = 0.85f;
            }
            else if (aspect <= 0.48f)
            {
                _scaler.matchWidthOrHeight = 0.25f;
            }
            else
            {
                _scaler.matchWidthOrHeight = 0.45f;
            }
        }
    }

    /// <summary>
    /// Adjusts a RectTransform dynamically to match iPhone/Android display cutouts, Dynamic Island,
    /// and home-indicator safe areas.
    /// </summary>
    public class SafeAreaFitter : MonoBehaviour
    {
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;

        private void Start() => Apply();
        private void Update()
        {
            if (Screen.safeArea != _lastSafeArea || Screen.width != _lastScreenSize.x || Screen.height != _lastScreenSize.y)
            {
                Apply();
            }
        }

        private void Apply()
        {
            Rect safe = Screen.safeArea;
            _lastSafeArea = safe;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            if (Screen.width <= 0 || Screen.height <= 0) return;

            RectTransform rt = GetComponent<RectTransform>();
            Vector2 min = safe.position;
            Vector2 max = safe.position + safe.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;
            rt.anchorMin = min;
            rt.anchorMax = max;
        }
    }
}
