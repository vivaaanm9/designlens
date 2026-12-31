using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DesignLens.AR;
using DesignLens.Data;
using DesignLens.Measurements;
using DesignLens.Utilities;

namespace DesignLens.UI
{
    /// <summary>
    /// Settings, Help, AR Troubleshooting Guide, Onboarding Replay, and Academic Project Info.
    /// </summary>
    public class SettingsHelpScreenView : IScreenView
    {
        public AppScreen ScreenType => AppScreen.SettingsHelp;
        public GameObject Root { get; private set; }

        private readonly AppNavigationController _nav;
        private readonly ARPlaneVisualizer _planeVisualizer;
        private readonly RoomMeasurementManager _measurements;

        private Dropdown _defaultUnitDd;
        private Button _togglePlanesBtn;
        private Text _diagnosticsBodyText;

        public SettingsHelpScreenView(
            Transform parent,
            AppNavigationController nav,
            ARPlaneVisualizer planeVisualizer,
            RoomMeasurementManager measurements)
        {
            _nav = nav;
            _planeVisualizer = planeVisualizer;
            _measurements = measurements;
            BuildUI(parent);
        }

        private void BuildUI(Transform parent)
        {
            Image bg = UIComponentFactory.CreatePanel("Screen_Settings", parent, DesignLensTheme.IvoryBackground);
            UIComponentFactory.Stretch(bg.rectTransform, 0f, 118f, 0f, 0f);
            Root = bg.gameObject;

            RectTransform content = UIComponentFactory.CreateVerticalScrollView("SettingsScroll", Root.transform, out _, 18f, new RectOffset(30, 30, 32, 48));
            UIComponentFactory.Stretch(content.parent.parent as RectTransform);

            Text title = UIComponentFactory.CreateText("Title", content, "Settings & Help", 34, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(title, 48f);

            // Preferences Card
            Image prefCard = UIComponentFactory.CreateCard("PrefCard", content, DesignLensTheme.CardSurface, true, true);
            VerticalLayoutGroup pv = prefCard.gameObject.AddComponent<VerticalLayoutGroup>();
            pv.padding = new RectOffset(24, 24, 22, 22);
            pv.spacing = 14f;
            pv.childControlWidth = true;
            pv.childControlHeight = true;
            pv.childForceExpandWidth = true;
            pv.childForceExpandHeight = false;

            Text ph = UIComponentFactory.CreateText("PH", pv.transform, "Preferences", 25, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(ph, 32f);

            HorizontalLayoutGroup unitRow = UIComponentFactory.AddRow(pv.transform, "UnitRow", 12f, 58f);
            Text uLbl = UIComponentFactory.CreateText("ULbl", unitRow.transform, "Default Measurement Unit", 21, DesignLensTheme.SecondaryText);
            uLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _defaultUnitDd = UIComponentFactory.CreateDropdown("DefaultUnit", unitRow.transform, new List<string> { "Centimetres", "Metres", "Feet & Inches" }, idx =>
            {
                _measurements.SetPreferredUnit((MeasurementUnit)idx);
                AppLogger.Info("Default measurement unit updated.", true);
            }, 56f);
            UIComponentFactory.SetPreferredSize(_defaultUnitDd, 230f, 56f);

            _togglePlanesBtn = UIComponentFactory.CreateOutlineButton("TogglePlanes", pv.transform, "Show AR Surface Overlay: ON", () =>
            {
                bool next = !_planeVisualizer.PlanesVisible;
                _planeVisualizer.SetPlanesVisible(next);
                RefreshPlaneButton();
            }, 21, 60f);

            UIComponentFactory.CreateOutlineButton("ReplayOnboarding", pv.transform, "View Welcome Guide", () => _nav.ShowOnboarding(), 21, 60f);

            // Help & Troubleshooting Card
            Image helpCard = UIComponentFactory.CreateCard("HelpCard", content, DesignLensTheme.CardSurface, true, true);
            VerticalLayoutGroup hv = helpCard.gameObject.AddComponent<VerticalLayoutGroup>();
            hv.padding = new RectOffset(24, 24, 22, 22);
            hv.spacing = 10f;
            hv.childControlWidth = true;
            hv.childControlHeight = true;
            hv.childForceExpandWidth = true;
            hv.childForceExpandHeight = false;

            Text hh = UIComponentFactory.CreateText("HH", hv.transform, "AR Scanning Tips & Troubleshooting", 25, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(hh, 34f);

            Text tips = UIComponentFactory.CreateText("Tips", hv.transform,
                "• Use even indoor lighting — avoid dark rooms or strong backlight glare.\n" +
                "• Move your phone slowly in a gentle arc over textured floors or rugs.\n" +
                "• Blank white walls and shiny mirrors lack visual features for SLAM tracking.\n" +
                "• Use Two-Point Calibration in Room Measurements to align AR scale precisely.\n" +
                "• If camera permission was denied, enable it in Android/iOS App Settings.",
                20, DesignLensTheme.SecondaryText);
            UIComponentFactory.SetPreferredHeight(tips, 198f);

            // Platform Diagnostics Card (verifies cross-platform ARCore / ARKit & Safe Area state)
            Image diagCard = UIComponentFactory.CreateCard("DiagnosticsCard", content, DesignLensTheme.CardSurface, true, true);
            VerticalLayoutGroup dv = diagCard.gameObject.AddComponent<VerticalLayoutGroup>();
            dv.padding = new RectOffset(24, 24, 22, 22);
            dv.spacing = 8f;
            dv.childControlWidth = true;
            dv.childControlHeight = true;
            dv.childForceExpandWidth = true;
            dv.childForceExpandHeight = false;

            Text dh = UIComponentFactory.CreateText("DH", dv.transform, "Platform & Display Diagnostics", 25, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(dh, 32f);
            _diagnosticsBodyText = UIComponentFactory.CreateText("DB", dv.transform,
                "",
                19, DesignLensTheme.SecondaryText);
            UIComponentFactory.SetPreferredHeight(_diagnosticsBodyText, 96f);

            // About / Academic Credits Card
            Image aboutCard = UIComponentFactory.CreateCard("AboutCard", content, DesignLensTheme.SoftCream, false, true);
            VerticalLayoutGroup av = aboutCard.gameObject.AddComponent<VerticalLayoutGroup>();
            av.padding = new RectOffset(24, 24, 22, 22);
            av.spacing = 8f;
            av.childControlWidth = true;
            av.childControlHeight = true;
            av.childForceExpandWidth = true;
            av.childForceExpandHeight = false;

            Text ah = UIComponentFactory.CreateText("AH", av.transform, DesignLensTheme.AppName + " — v1.0", 25, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(ah, 32f);
            Text ab = UIComponentFactory.CreateText("AB", av.transform,
                DesignLensTheme.Tagline + "\n\n" +
                "Built with Unity 2021.3, AR Foundation 4.2, ARCore (Android), ARKit (iOS), C#, and modular ScriptableObject architecture.\n" +
                "Note: Spatial validation checks are planning aids based on user-entered room dimensions and AR tracking estimates, not professional architectural or building-code certification.",
                19, DesignLensTheme.SecondaryText);
            UIComponentFactory.SetPreferredHeight(ab, 152f);
        }

        public void OnShow()
        {
            _defaultUnitDd.SetValueWithoutNotify((int)_measurements.CurrentRoom.preferredUnit);
            RefreshPlaneButton();
            if (_diagnosticsBodyText != null)
            {
                _diagnosticsBodyText.text =
                    $"Platform: {PlatformServices.PlatformDisplayName}  •  AR Backend: {PlatformServices.ARBackendName}\n" +
                    $"Display: {PlatformServices.GetScreenDiagnosticsSummary()}\n" +
                    $"Target Frame Rate: {Application.targetFrameRate} fps  •  OS: {SystemInfo.operatingSystem}";
            }
        }

        public void OnHide() { }

        private void RefreshPlaneButton()
        {
            Text lbl = _togglePlanesBtn.GetComponentInChildren<Text>();
            if (lbl != null)
            {
                lbl.text = _planeVisualizer.PlanesVisible ? "Show AR Surface Overlay: ON" : "Show AR Surface Overlay: OFF";
            }
        }
    }
}
