using UnityEngine;
using UnityEngine.UI;
using DesignLens.AR;
using DesignLens.Data;
using DesignLens.Utilities;

namespace DesignLens.UI
{
    /// <summary>
    /// Live transparent AR Room Scanner HUD displaying session state, tracking quality,
    /// detected floor &amp; wall plane counts, coaching instructions, restart, and Continue CTA.
    /// </summary>
    public class RoomScannerScreenView : IScreenView
    {
        public AppScreen ScreenType => AppScreen.RoomScanner;
        public GameObject Root { get; private set; }

        private readonly AppNavigationController _nav;
        private readonly ARSessionController _sessionController;
        private readonly ARPlaneVisualizer _planeVisualizer;

        private Image _statusBadge;
        private Text _statusText;
        private Text _trackingQualityText;
        private Text _surfaceCountText;
        private Text _guidanceText;
        private Button _openSettingsBtn;
        private Button _continueBtn;

        public RoomScannerScreenView(
            Transform parent,
            AppNavigationController nav,
            ARSessionController sessionController,
            ARPlaneVisualizer planeVisualizer)
        {
            _nav = nav;
            _sessionController = sessionController;
            _planeVisualizer = planeVisualizer;
            BuildUI(parent);
        }

        private void BuildUI(Transform parent)
        {
            // Transparent root so live AR camera feed shines through completely
            RectTransform rt = UIComponentFactory.CreateRect("Screen_RoomScanner", parent);
            UIComponentFactory.Stretch(rt);
            Root = rt.gameObject;

            // Top translucent status bar
            Image topCard = UIComponentFactory.CreatePanel("ScanTopBar", rt, DesignLensTheme.GlassDark, DesignLensTheme.RoundedCardSprite, true);
            topCard.rectTransform.anchorMin = new Vector2(0.04f, 1f);
            topCard.rectTransform.anchorMax = new Vector2(0.96f, 1f);
            topCard.rectTransform.pivot = new Vector2(0.5f, 1f);
            topCard.rectTransform.anchoredPosition = new Vector2(0f, -34f);
            topCard.rectTransform.sizeDelta = new Vector2(0f, 148f);

            VerticalLayoutGroup topVlg = topCard.gameObject.AddComponent<VerticalLayoutGroup>();
            topVlg.padding = new RectOffset(24, 24, 18, 18);
            topVlg.spacing = 10f;
            topVlg.childControlWidth = true;
            topVlg.childControlHeight = true;
            topVlg.childForceExpandWidth = true;
            topVlg.childForceExpandHeight = false;

            HorizontalLayoutGroup topRow = UIComponentFactory.AddRow(topVlg.transform, "TopRow", 12f, 52f);
            Button backBtn = UIComponentFactory.CreateButton("BackBtn", topRow.transform, "‹ Back", new Color(1f, 1f, 1f, 0.16f), DesignLensTheme.LightText, () => _nav.NavigateBack(), 22, 50f);
            UIComponentFactory.SetPreferredSize(backBtn, 128f, 50f);

            Text title = UIComponentFactory.CreateText("ScanTitle", topRow.transform, "Room Scanner", 28, DesignLensTheme.LightText, FontStyle.Bold, TextAnchor.MiddleCenter);
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Button restartBtn = UIComponentFactory.CreateButton("RestartBtn", topRow.transform, "Restart", new Color(1f, 1f, 1f, 0.16f), DesignLensTheme.LightText, () => _sessionController.RestartScan(), 21, 50f);
            UIComponentFactory.SetPreferredSize(restartBtn, 138f, 50f);

            HorizontalLayoutGroup metricRow = UIComponentFactory.AddRow(topVlg.transform, "MetricRow", 16f, 44f);
            _statusBadge = UIComponentFactory.CreatePanel("StatusBadge", metricRow.transform, DesignLensTheme.TaupeAccent, DesignLensTheme.PillSprite, true);
            _statusBadge.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1.2f;
            _statusText = UIComponentFactory.CreateText("StatusText", _statusBadge.transform, "Initializing...", 20, DesignLensTheme.LightText, FontStyle.Bold, TextAnchor.MiddleCenter);
            UIComponentFactory.Stretch(_statusText.rectTransform, 14f, 4f, 14f, 4f);

            _trackingQualityText = UIComponentFactory.CreateText("TrackingQuality", metricRow.transform, "Tracking: Standby", 20, DesignLensTheme.Hex("#E7E2DA"), FontStyle.Normal, TextAnchor.MiddleRight);
            _trackingQualityText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // Subtle centre framing bracket cue
            Image reticle = UIComponentFactory.CreatePanel("ScanFrameCue", rt, new Color(1f, 1f, 1f, 0.10f), DesignLensTheme.RoundedCardSprite, true);
            reticle.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            reticle.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            reticle.rectTransform.sizeDelta = new Vector2(220f, 220f);
            reticle.raycastTarget = false;
            Outline outline = reticle.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.45f);
            outline.effectDistance = new Vector2(2f, -2f);
            Text frameHint = UIComponentFactory.CreateText("CueText", reticle.transform, "+", 48, new Color(1f, 1f, 1f, 0.72f), FontStyle.Normal, TextAnchor.MiddleCenter);
            UIComponentFactory.Stretch(frameHint.rectTransform);
            frameHint.raycastTarget = false;

            // Bottom coaching sheet
            Image bottomCard = UIComponentFactory.CreatePanel("ScanBottomCard", rt, DesignLensTheme.GlassLight, DesignLensTheme.RoundedCardSprite, true);
            bottomCard.rectTransform.anchorMin = new Vector2(0.04f, 0f);
            bottomCard.rectTransform.anchorMax = new Vector2(0.96f, 0f);
            bottomCard.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottomCard.rectTransform.anchoredPosition = new Vector2(0f, 34f);
            bottomCard.rectTransform.sizeDelta = new Vector2(0f, 290f);

            VerticalLayoutGroup bVlg = bottomCard.gameObject.AddComponent<VerticalLayoutGroup>();
            bVlg.padding = new RectOffset(28, 28, 22, 24);
            bVlg.spacing = 12f;
            bVlg.childControlWidth = true;
            bVlg.childControlHeight = true;
            bVlg.childForceExpandWidth = true;
            bVlg.childForceExpandHeight = false;

            _surfaceCountText = UIComponentFactory.CreateText("SurfaceCount", bVlg.transform, "Detected surfaces: 0 floor • 0 wall", 23, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(_surfaceCountText, 32f);

            _guidanceText = UIComponentFactory.CreateText("Guidance", bVlg.transform, "Move your phone slowly side-to-side over a well-lit floor to detect usable surfaces.", 21, DesignLensTheme.SecondaryText);
            UIComponentFactory.SetPreferredHeight(_guidanceText, 78f);

            HorizontalLayoutGroup btnRow = UIComponentFactory.AddRow(bVlg.transform, "ScanActions", 14f, 76f);
            _openSettingsBtn = UIComponentFactory.CreateOutlineButton("OpenSettingsBtn", btnRow.transform, "Open Settings", () => PlatformServices.OpenAppSettings(), 21, 74f);
            _openSettingsBtn.gameObject.SetActive(false);
            UIComponentFactory.CreateOutlineButton("MeasureBtn", btnRow.transform, "Room Dimensions", () => _nav.NavigateTo(AppScreen.Measurements), 21, 74f);
            _continueBtn = UIComponentFactory.CreateButton("ContinueBtn", btnRow.transform, "Continue to Studio", DesignLensTheme.SuccessGreen, DesignLensTheme.LightText, () => _nav.NavigateTo(AppScreen.ARStudio), 22, 74f);
        }

        public void OnShow()
        {
            _sessionController.OnScanStateChanged += HandleStateChanged;
            _sessionController.OnGuidanceChanged += HandleGuidanceChanged;
            _planeVisualizer.OnPlanesUpdated += HandlePlanesUpdated;

            _planeVisualizer.SetPlanesVisible(true);
            _sessionController.StartARExperience();
            RefreshUI();
        }

        public void OnHide()
        {
            _sessionController.OnScanStateChanged -= HandleStateChanged;
            _sessionController.OnGuidanceChanged -= HandleGuidanceChanged;
            _planeVisualizer.OnPlanesUpdated -= HandlePlanesUpdated;
        }

        private void HandleStateChanged(ARScanState state, string status) => RefreshUI();
        private void HandleGuidanceChanged(string guidance) => RefreshUI();
        private void HandlePlanesUpdated(int h, int v, float area) => RefreshUI();

        private void RefreshUI()
        {
            ARScanState state = _sessionController.CurrentState;
            _statusText.text = _sessionController.StatusMessage;
            _guidanceText.text = _sessionController.GuidanceMessage;
            _trackingQualityText.text = "Tracking: " + _sessionController.GetTrackingQualityLabel();
            _surfaceCountText.text = $"Detected: {_planeVisualizer.HorizontalPlaneCount} floor • {_planeVisualizer.VerticalPlaneCount} wall ({_planeVisualizer.EstimatedFloorAreaSqM:0.0} m²)";

            switch (state)
            {
                case ARScanState.SurfaceReady:
                    _statusBadge.color = DesignLensTheme.SuccessGreen;
                    break;
                case ARScanState.PermissionDenied:
                case ARScanState.Unsupported:
                case ARScanState.SessionError:
                    _statusBadge.color = DesignLensTheme.ErrorRed;
                    break;
                case ARScanState.TrackingLost:
                    _statusBadge.color = DesignLensTheme.WarningAmber;
                    break;
                default:
                    _statusBadge.color = DesignLensTheme.TaupeAccent;
                    break;
            }

            _openSettingsBtn.gameObject.SetActive(state == ARScanState.PermissionDenied);

            // Always allow continuing to Studio if surface ready OR if user wants to plan offline on unsupported/editor device
            bool canContinue = state == ARScanState.SurfaceReady || state == ARScanState.Unsupported || _planeVisualizer.HorizontalPlaneCount > 0;
            _continueBtn.interactable = true;
            Text btnLbl = _continueBtn.GetComponentInChildren<Text>();
            if (btnLbl != null)
            {
                btnLbl.text = state == ARScanState.SurfaceReady ? "Continue to Studio" : (canContinue ? "Open Studio" : "Skip to Studio");
            }
        }
    }
}
