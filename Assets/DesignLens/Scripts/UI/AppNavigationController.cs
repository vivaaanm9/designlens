using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DesignLens.Data;
using DesignLens.Utilities;

namespace DesignLens.UI
{
    /// <summary>
    /// Base interface for every primary DesignLens UI screen.
    /// </summary>
    public interface IScreenView
    {
        AppScreen ScreenType { get; }
        GameObject Root { get; }
        void OnShow();
        void OnHide();
    }

    /// <summary>
    /// Manages navigation between all 8 primary DesignLens screens, persistent bottom navigation,
    /// Android back button history, toast notifications, onboarding modal, and confirmation dialogs.
    /// </summary>
    public class AppNavigationController : MonoBehaviour
    {
        private readonly Dictionary<AppScreen, IScreenView> _screens = new Dictionary<AppScreen, IScreenView>();
        private readonly Stack<AppScreen> _history = new Stack<AppScreen>();
        private readonly Dictionary<AppScreen, Button> _navButtons = new Dictionary<AppScreen, Button>();

        private RectTransform _bottomNavBar;
        private Image _toastPanel;
        private Text _toastText;
        private Coroutine _toastCoroutine;
        private GameObject _confirmOverlay;
        private Text _confirmTitle;
        private Text _confirmBody;
        private Button _confirmAcceptBtn;
        private GameObject _onboardingOverlay;
        private Action _pendingConfirmAction;

        public AppScreen CurrentScreen { get; private set; } = AppScreen.Home;
        public event Action<AppScreen> OnScreenChanged;

        private const string OnboardingKey = "DesignLens_OnboardingDone_v1";

        private void OnEnable()
        {
            AppLogger.OnUserNotification += ShowToast;
        }

        private void OnDisable()
        {
            AppLogger.OnUserNotification -= ShowToast;
        }

        public void RegisterScreen(IScreenView screen)
        {
            if (screen == null) return;
            _screens[screen.ScreenType] = screen;
            if (screen.Root != null) screen.Root.SetActive(false);
        }

        public void BuildShellOverlays(Transform canvasRoot)
        {
            BuildBottomNavBar(canvasRoot);
            BuildToastBanner(canvasRoot);
            BuildConfirmDialog(canvasRoot);
            BuildOnboardingModal(canvasRoot);
        }

        public void NavigateTo(AppScreen target, bool recordHistory = true)
        {
            if (!_screens.ContainsKey(target)) return;

            if (recordHistory && _screens.ContainsKey(CurrentScreen) && CurrentScreen != target)
            {
                _history.Push(CurrentScreen);
            }

            foreach (var kv in _screens)
            {
                bool active = kv.Key == target;
                if (kv.Value.Root != null && kv.Value.Root.activeSelf != active)
                {
                    kv.Value.Root.SetActive(active);
                }
                if (!active) kv.Value.OnHide();
            }

            CurrentScreen = target;
            _screens[target].OnShow();

            // Hide bottom navigation bar during full-screen live AR camera modes
            bool showBottomNav = target != AppScreen.RoomScanner && target != AppScreen.ARStudio;
            if (_bottomNavBar != null) _bottomNavBar.gameObject.SetActive(showBottomNav);

            HighlightActiveNav(target);
            OnScreenChanged?.Invoke(target);
        }

        public void NavigateBack()
        {
            if (_history.Count > 0)
            {
                NavigateTo(_history.Pop(), false);
            }
            else if (CurrentScreen != AppScreen.Home)
            {
                NavigateTo(AppScreen.Home, false);
            }
        }

        public void ShowToast(string message, LogType severity = LogType.Log)
        {
            if (_toastPanel == null || _toastText == null) return;

            Color bg = DesignLensTheme.CharcoalButton;
            if (severity == LogType.Warning) bg = DesignLensTheme.WarningAmber;
            else if (severity == LogType.Error) bg = DesignLensTheme.ErrorRed;

            _toastPanel.color = bg;
            _toastText.text = message;
            _toastPanel.gameObject.SetActive(true);
            _toastPanel.transform.SetAsLastSibling();

            if (_toastCoroutine != null) StopCoroutine(_toastCoroutine);
            _toastCoroutine = StartCoroutine(AutoHideToast(severity == LogType.Error ? 4.2f : 2.8f));
        }

        public void ShowConfirmation(string title, string body, string confirmLabel, Action onConfirm)
        {
            if (_confirmOverlay == null)
            {
                onConfirm?.Invoke();
                return;
            }
            _confirmTitle.text = title;
            _confirmBody.text = body;
            Text btnLbl = _confirmAcceptBtn.GetComponentInChildren<Text>();
            if (btnLbl != null) btnLbl.text = confirmLabel;
            _pendingConfirmAction = onConfirm;
            _confirmOverlay.SetActive(true);
            _confirmOverlay.transform.SetAsLastSibling();
        }

        public void ShowOnboardingIfFirstLaunch()
        {
            if (PlayerPrefs.GetInt(OnboardingKey, 0) == 0)
            {
                ShowOnboarding();
            }
        }

        public void ShowOnboarding()
        {
            if (_onboardingOverlay != null)
            {
                _onboardingOverlay.SetActive(true);
                _onboardingOverlay.transform.SetAsLastSibling();
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_confirmOverlay != null && _confirmOverlay.activeSelf)
                {
                    _confirmOverlay.SetActive(false);
                }
                else if (_onboardingOverlay != null && _onboardingOverlay.activeSelf)
                {
                    _onboardingOverlay.SetActive(false);
                }
                else
                {
                    NavigateBack();
                }
            }
        }

        private IEnumerator AutoHideToast(float duration)
        {
            yield return new WaitForSecondsRealtime(duration);
            if (_toastPanel != null) _toastPanel.gameObject.SetActive(false);
        }

        private void BuildBottomNavBar(Transform parent)
        {
            Image bar = UIComponentFactory.CreatePanel("BottomNavBar", parent, DesignLensTheme.CardSurface);
            _bottomNavBar = bar.rectTransform;
            _bottomNavBar.anchorMin = new Vector2(0f, 0f);
            _bottomNavBar.anchorMax = new Vector2(1f, 0f);
            _bottomNavBar.pivot = new Vector2(0.5f, 0f);
            _bottomNavBar.sizeDelta = new Vector2(0f, 118f);

            Outline topLine = bar.gameObject.AddComponent<Outline>();
            topLine.effectColor = DesignLensTheme.BorderSubtle;
            topLine.effectDistance = new Vector2(0f, 1.5f);

            HorizontalLayoutGroup hlg = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 10, 10, 12);
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            AddNavItem(bar.transform, AppScreen.Home, "Home");
            AddNavItem(bar.transform, AppScreen.Catalogue, "Catalogue");
            AddNavItem(bar.transform, AppScreen.RoomScanner, "Scan AR");
            AddNavItem(bar.transform, AppScreen.Measurements, "Measure");
            AddNavItem(bar.transform, AppScreen.SavedDesigns, "Saved");
        }

        private void AddNavItem(Transform parent, AppScreen target, string label)
        {
            Button btn = UIComponentFactory.CreateButton(
                "Nav_" + target,
                parent,
                label,
                Color.clear,
                DesignLensTheme.SecondaryText,
                () => NavigateTo(target),
                21,
                84f,
                true);
            _navButtons[target] = btn;
        }

        private void HighlightActiveNav(AppScreen active)
        {
            foreach (var kv in _navButtons)
            {
                bool isActive = kv.Key == active;
                Image img = kv.Value.GetComponent<Image>();
                Text txt = kv.Value.GetComponentInChildren<Text>();
                if (img != null) img.color = isActive ? DesignLensTheme.SoftCream : Color.clear;
                if (txt != null)
                {
                    txt.color = isActive ? DesignLensTheme.CharcoalText : DesignLensTheme.MutedText;
                    txt.fontStyle = isActive ? FontStyle.Bold : FontStyle.Normal;
                }
            }
        }

        private void BuildToastBanner(Transform parent)
        {
            _toastPanel = UIComponentFactory.CreatePanel("ToastBanner", parent, DesignLensTheme.CharcoalButton, DesignLensTheme.PillSprite, true);
            RectTransform rt = _toastPanel.rectTransform;
            rt.anchorMin = new Vector2(0.06f, 1f);
            rt.anchorMax = new Vector2(0.94f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -26f);
            rt.sizeDelta = new Vector2(0f, 84f);

            _toastText = UIComponentFactory.CreateText("ToastText", rt, "", 22, DesignLensTheme.LightText, FontStyle.Normal, TextAnchor.MiddleCenter);
            UIComponentFactory.Stretch(_toastText.rectTransform, 24f, 8f, 24f, 8f);
            _toastPanel.gameObject.SetActive(false);
        }

        private void BuildConfirmDialog(Transform parent)
        {
            Image dim = UIComponentFactory.CreatePanel("ConfirmOverlay", parent, DesignLensTheme.OverlayBackdrop);
            UIComponentFactory.Stretch(dim.rectTransform);
            _confirmOverlay = dim.gameObject;

            Image card = UIComponentFactory.CreateCard("ConfirmCard", dim.transform, DesignLensTheme.CardSurface, true, true);
            card.rectTransform.anchorMin = new Vector2(0.08f, 0.5f);
            card.rectTransform.anchorMax = new Vector2(0.92f, 0.5f);
            card.rectTransform.sizeDelta = new Vector2(0f, 360f);

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(34, 34, 34, 30);
            vlg.spacing = 20f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _confirmTitle = UIComponentFactory.CreateText("Title", card.transform, "Confirm Action", 30, DesignLensTheme.CharcoalText, FontStyle.Bold, TextAnchor.MiddleLeft);
            UIComponentFactory.SetPreferredHeight(_confirmTitle, 44f);

            _confirmBody = UIComponentFactory.CreateText("Body", card.transform, "Are you sure?", 24, DesignLensTheme.SecondaryText, FontStyle.Normal, TextAnchor.UpperLeft);
            UIComponentFactory.SetPreferredHeight(_confirmBody, 110f);

            HorizontalLayoutGroup row = UIComponentFactory.AddRow(card.transform, "Actions", 16f, 72f);
            UIComponentFactory.CreateOutlineButton("CancelBtn", row.transform, "Cancel", () => _confirmOverlay.SetActive(false), 24, 70f);
            _confirmAcceptBtn = UIComponentFactory.CreateButton("ConfirmBtn", row.transform, "Delete", DesignLensTheme.ErrorRed, DesignLensTheme.LightText, () =>
            {
                _confirmOverlay.SetActive(false);
                Action act = _pendingConfirmAction;
                _pendingConfirmAction = null;
                act?.Invoke();
            }, 24, 70f);

            _confirmOverlay.SetActive(false);
        }

        private void BuildOnboardingModal(Transform parent)
        {
            Image dim = UIComponentFactory.CreatePanel("OnboardingOverlay", parent, DesignLensTheme.OverlayBackdrop);
            UIComponentFactory.Stretch(dim.rectTransform);
            _onboardingOverlay = dim.gameObject;

            Image card = UIComponentFactory.CreateCard("OnboardingCard", dim.transform, DesignLensTheme.IvoryBackground, true, true);
            card.rectTransform.anchorMin = new Vector2(0.06f, 0.5f);
            card.rectTransform.anchorMax = new Vector2(0.94f, 0.5f);
            card.rectTransform.sizeDelta = new Vector2(0f, 820f);

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(36, 36, 40, 34);
            vlg.spacing = 18f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            Text badge = UIComponentFactory.CreateText("Badge", card.transform, "WELCOME TO", 18, DesignLensTheme.TaupeAccent, FontStyle.Bold, TextAnchor.MiddleLeft);
            UIComponentFactory.SetPreferredHeight(badge, 28f);

            Text title = UIComponentFactory.CreateText("Title", card.transform, DesignLensTheme.AppName, 48, DesignLensTheme.CharcoalText, FontStyle.Bold, TextAnchor.MiddleLeft);
            UIComponentFactory.SetPreferredHeight(title, 64f);

            Text sub = UIComponentFactory.CreateText("Sub", card.transform, DesignLensTheme.Tagline, 24, DesignLensTheme.SecondaryText, FontStyle.Italic, TextAnchor.MiddleLeft);
            UIComponentFactory.SetPreferredHeight(sub, 40f);

            AddOnboardingStep(card.transform, "1. Scan Your Room", "Grant camera access and slowly sweep your phone over well-lit floors and walls.");
            AddOnboardingStep(card.transform, "2. Measure & Calibrate", "Enter real room, door & window dimensions and calibrate scale with two floor points.");
            AddOnboardingStep(card.transform, "3. Select True-to-Scale Furniture", "Browse searchable categories with real-world dimensions in metres, cm, or feet/inches.");
            AddOnboardingStep(card.transform, "4. Place, Customize & Validate", "Drag, rotate, swap finishes, inspect Green/Amber/Red clearance checks, and save snapshots.");

            UIComponentFactory.CreateButton("GetStarted", card.transform, "Get Started", DesignLensTheme.CharcoalButton, DesignLensTheme.LightText, () =>
            {
                PlayerPrefs.SetInt(OnboardingKey, 1);
                PlayerPrefs.Save();
                _onboardingOverlay.SetActive(false);
            }, 26, 78f);

            _onboardingOverlay.SetActive(false);
        }

        private void AddOnboardingStep(Transform parent, string heading, string detail)
        {
            Image box = UIComponentFactory.CreateCard("Step", parent, DesignLensTheme.CardSurface, false, true);
            VerticalLayoutGroup vlg = box.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(22, 22, 16, 16);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            Text h = UIComponentFactory.CreateText("H", box.transform, heading, 23, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(h, 30f);
            Text d = UIComponentFactory.CreateText("D", box.transform, detail, 20, DesignLensTheme.SecondaryText);
            UIComponentFactory.SetPreferredHeight(d, 52f);
        }
    }
}
