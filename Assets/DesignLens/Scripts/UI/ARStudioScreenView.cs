using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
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
    /// Central AR Design Studio workspace: keeps the live camera view unobstructed,
    /// provides a collapsible bottom furniture drawer, manipulation toolbar (rotate,
    /// scale, numeric transform, duplicate, delete, reset, undo/redo), traffic-light
    /// validation banner, quick material swatches, save dialog, and snapshot capture.
    /// </summary>
    public class ARStudioScreenView : IScreenView
    {
        public AppScreen ScreenType => AppScreen.ARStudio;
        public GameObject Root { get; private set; }

        private readonly Canvas _hostCanvas;
        private readonly AppNavigationController _nav;
        private readonly ARSessionController _sessionController;
        private readonly ARPlaneVisualizer _planeVisualizer;
        private readonly CatalogueManager _catalogue;
        private readonly AssetLoader _assetLoader;
        private readonly FurnitureStudioManager _studio;
        private readonly FurniturePlacementController _placementCtrl;
        private readonly FurnitureManipulationController _manipulationCtrl;
        private readonly UndoRedoManager _undoRedo;
        private readonly MaterialCustomizationManager _customization;
        private readonly RoomMeasurementManager _measurements;
        private readonly ScaleCalibrationManager _calibration;
        private readonly SpatialValidationManager _validation;
        private readonly DesignPersistenceManager _persistence;
        private readonly SnapshotManager _snapshots;

        private Image _validationBanner;
        private Text _validationText;
        private Text _modeText;
        private Text _selectedDetailsText;
        private Button _undoBtn;
        private Button _redoBtn;
        private GameObject _manipulationPanel;
        private Slider _scaleSlider;
        private GameObject _drawerBody;
        private RectTransform _drawerItemsRow;
        private Button _drawerToggleBtn;
        private bool _drawerExpanded = true;

        private GameObject _saveDialog;
        private InputField _saveNameInput;
        private GameObject _numericDialog;
        private InputField _posXInput, _posZInput, _rotYInput;

        public ARStudioScreenView(
            Transform parent,
            Canvas hostCanvas,
            AppNavigationController nav,
            ARSessionController sessionController,
            ARPlaneVisualizer planeVisualizer,
            CatalogueManager catalogue,
            AssetLoader assetLoader,
            FurnitureStudioManager studio,
            FurniturePlacementController placementCtrl,
            FurnitureManipulationController manipulationCtrl,
            UndoRedoManager undoRedo,
            MaterialCustomizationManager customization,
            RoomMeasurementManager measurements,
            ScaleCalibrationManager calibration,
            SpatialValidationManager validation,
            DesignPersistenceManager persistence,
            SnapshotManager snapshots)
        {
            _hostCanvas = hostCanvas;
            _nav = nav;
            _sessionController = sessionController;
            _planeVisualizer = planeVisualizer;
            _catalogue = catalogue;
            _assetLoader = assetLoader;
            _studio = studio;
            _placementCtrl = placementCtrl;
            _manipulationCtrl = manipulationCtrl;
            _undoRedo = undoRedo;
            _customization = customization;
            _measurements = measurements;
            _calibration = calibration;
            _validation = validation;
            _persistence = persistence;
            _snapshots = snapshots;

            BuildUI(parent);
            BuildSaveDialog(parent);
            BuildNumericDialog(parent);
        }

        private void BuildUI(Transform parent)
        {
            // Transparent root over live AR camera
            RectTransform rt = UIComponentFactory.CreateRect("Screen_ARStudio", parent);
            UIComponentFactory.Stretch(rt);
            Root = rt.gameObject;

            // TOP HUD
            Image topBar = UIComponentFactory.CreatePanel("StudioTopBar", rt, DesignLensTheme.GlassDark, DesignLensTheme.RoundedCardSprite, true);
            topBar.rectTransform.anchorMin = new Vector2(0.03f, 1f);
            topBar.rectTransform.anchorMax = new Vector2(0.97f, 1f);
            topBar.rectTransform.pivot = new Vector2(0.5f, 1f);
            topBar.rectTransform.anchoredPosition = new Vector2(0f, -24f);
            topBar.rectTransform.sizeDelta = new Vector2(0f, 148f);

            VerticalLayoutGroup topVlg = topBar.gameObject.AddComponent<VerticalLayoutGroup>();
            topVlg.padding = new RectOffset(18, 18, 14, 14);
            topVlg.spacing = 8f;
            topVlg.childControlWidth = true;
            topVlg.childControlHeight = true;
            topVlg.childForceExpandWidth = true;
            topVlg.childForceExpandHeight = false;

            HorizontalLayoutGroup actionRow = UIComponentFactory.AddRow(topVlg.transform, "ActionRow", 8f, 54f);
            Button homeBtn = UIComponentFactory.CreateButton("HomeBtn", actionRow.transform, "‹ Home", new Color(1f, 1f, 1f, 0.16f), DesignLensTheme.LightText, () => _nav.NavigateTo(AppScreen.Home), 19, 52f);
            UIComponentFactory.SetPreferredSize(homeBtn, 114f, 52f);

            _undoBtn = UIComponentFactory.CreateButton("UndoBtn", actionRow.transform, "Undo", new Color(1f, 1f, 1f, 0.16f), DesignLensTheme.LightText, () => _undoRedo.Undo(), 18, 52f);
            _redoBtn = UIComponentFactory.CreateButton("RedoBtn", actionRow.transform, "Redo", new Color(1f, 1f, 1f, 0.16f), DesignLensTheme.LightText, () => _undoRedo.Redo(), 18, 52f);
            UIComponentFactory.CreateButton("MeasureBtn", actionRow.transform, "Room", new Color(1f, 1f, 1f, 0.16f), DesignLensTheme.LightText, () => _nav.NavigateTo(AppScreen.Measurements), 18, 52f);
            UIComponentFactory.CreateButton("SnapBtn", actionRow.transform, "Snapshot", DesignLensTheme.TaupeAccent, DesignLensTheme.LightText, () =>
            {
                _snapshots.CaptureSnapshot(string.Empty, "Captured from AR Design Studio", _hostCanvas);
            }, 18, 52f);
            UIComponentFactory.CreateButton("SaveBtn", actionRow.transform, "Save", DesignLensTheme.SuccessGreen, DesignLensTheme.LightText, OpenSaveDialog, 19, 52f);

            // Validation + mode status pill row
            HorizontalLayoutGroup statusRow = UIComponentFactory.AddRow(topVlg.transform, "StatusRow", 10f, 54f);
            _validationBanner = UIComponentFactory.CreatePanel("ValidationBanner", statusRow.transform, DesignLensTheme.SuccessGreen, DesignLensTheme.PillSprite, true);
            _validationBanner.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1.6f;
            _validationText = UIComponentFactory.CreateText("ValTxt", _validationBanner.transform, "Ready — tap a furniture card to place.", 18, DesignLensTheme.LightText, FontStyle.Bold, TextAnchor.MiddleLeft);
            UIComponentFactory.Stretch(_validationText.rectTransform, 18f, 4f, 18f, 4f);

            _modeText = UIComponentFactory.CreateText("ModeTxt", statusRow.transform, "Mode: Select", 17, DesignLensTheme.Hex("#EDE7DD"), FontStyle.Normal, TextAnchor.MiddleRight);
            UIComponentFactory.SetPreferredSize(_modeText, 190f, 46f);

            // BOTTOM DOCK (Selection Toolbar + Collapsible Furniture Drawer)
            RectTransform dockRt = UIComponentFactory.CreateRect("StudioBottomDock", rt);
            dockRt.anchorMin = new Vector2(0.02f, 0f);
            dockRt.anchorMax = new Vector2(0.98f, 0f);
            dockRt.pivot = new Vector2(0.5f, 0f);
            dockRt.anchoredPosition = new Vector2(0f, 18f);
            dockRt.sizeDelta = new Vector2(0f, 520f);

            VerticalLayoutGroup dockVlg = dockRt.gameObject.AddComponent<VerticalLayoutGroup>();
            dockVlg.spacing = 10f;
            dockVlg.childAlignment = TextAnchor.LowerCenter;
            dockVlg.childControlWidth = true;
            dockVlg.childControlHeight = true;
            dockVlg.childForceExpandWidth = true;
            dockVlg.childForceExpandHeight = false;

            BuildManipulationPanel(dockRt);
            BuildCollapsibleDrawer(dockRt);
        }

        private void BuildManipulationPanel(Transform parent)
        {
            Image panel = UIComponentFactory.CreateCard("ManipulationPanel", parent, DesignLensTheme.GlassLight, true, true);
            _manipulationPanel = panel.gameObject;

            VerticalLayoutGroup vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(18, 18, 14, 14);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            HorizontalLayoutGroup infoRow = UIComponentFactory.AddRow(vlg.transform, "SelInfoRow", 10f, 38f);
            _selectedDetailsText = UIComponentFactory.CreateText("SelDetails", infoRow.transform, "No furniture selected", 19, DesignLensTheme.CharcoalText, FontStyle.Bold);
            _selectedDetailsText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Button deselectBtn = UIComponentFactory.CreateOutlineButton("DoneBtn", infoRow.transform, "Done", () => _studio.DeselectAll(), 17, 38f);
            UIComponentFactory.SetPreferredSize(deselectBtn, 96f, 38f);

            // Manipulation buttons row
            HorizontalLayoutGroup toolRow = UIComponentFactory.AddRow(vlg.transform, "ToolRow", 8f, 52f);
            UIComponentFactory.CreateButton("RotL", toolRow.transform, "↺ 15°", DesignLensTheme.SoftCream, DesignLensTheme.CharcoalText, () => _studio.RotateSelectedBy(-15f), 17, 50f);
            UIComponentFactory.CreateButton("RotR", toolRow.transform, "↻ 15°", DesignLensTheme.SoftCream, DesignLensTheme.CharcoalText, () => _studio.RotateSelectedBy(15f), 17, 50f);
            UIComponentFactory.CreateButton("NumBtn", toolRow.transform, "Exact", DesignLensTheme.SoftCream, DesignLensTheme.CharcoalText, OpenNumericDialog, 17, 50f);
            UIComponentFactory.CreateButton("MatBtn", toolRow.transform, "Finish", DesignLensTheme.SoftCream, DesignLensTheme.CharcoalText, () => _nav.NavigateTo(AppScreen.Customization), 17, 50f);
            UIComponentFactory.CreateButton("DupBtn", toolRow.transform, "Copy", DesignLensTheme.SoftCream, DesignLensTheme.CharcoalText, () => _studio.DuplicateSelected(), 17, 50f);
            UIComponentFactory.CreateButton("ResetBtn", toolRow.transform, "Reset", DesignLensTheme.SoftCream, DesignLensTheme.CharcoalText, () => _studio.ResetSelectedTransform(), 17, 50f);
            UIComponentFactory.CreateButton("DelBtn", toolRow.transform, "Delete", DesignLensTheme.ErrorRed, DesignLensTheme.LightText, () => _studio.DeleteSelected(), 17, 50f);

            // Validated scale slider
            HorizontalLayoutGroup scaleRow = UIComponentFactory.AddRow(vlg.transform, "ScaleRow", 10f, 44f);
            Text scaleLbl = UIComponentFactory.CreateText("ScaleLbl", scaleRow.transform, "Scale:", 18, DesignLensTheme.SecondaryText, FontStyle.Bold);
            UIComponentFactory.SetPreferredSize(scaleLbl, 74f, 38f);
            _scaleSlider = UIComponentFactory.CreateSlider("ScaleSlider", scaleRow.transform, 0.85f, 1.25f, 1.0f, val => _studio.SetSelectedScale(val), 40f);
            _scaleSlider.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            _manipulationPanel.SetActive(false);
        }

        private void BuildCollapsibleDrawer(Transform parent)
        {
            Image drawer = UIComponentFactory.CreateCard("FurnitureDrawer", parent, DesignLensTheme.GlassLight, true, true);
            VerticalLayoutGroup vlg = drawer.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 16, 12, 14);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            HorizontalLayoutGroup header = UIComponentFactory.AddRow(vlg.transform, "DrawerHdr", 10f, 46f);
            _drawerToggleBtn = UIComponentFactory.CreateButton("ToggleBtn", header.transform, "Furniture Drawer ▾", DesignLensTheme.SoftCream, DesignLensTheme.CharcoalText, ToggleDrawer, 19, 44f);
            _drawerToggleBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button catBtn = UIComponentFactory.CreateOutlineButton("AllCatBtn", header.transform, "Full Catalogue", () => _nav.NavigateTo(AppScreen.Catalogue), 18, 44f);
            UIComponentFactory.SetPreferredSize(catBtn, 186f, 44f);
            Button planesBtn = UIComponentFactory.CreateOutlineButton("PlanesBtn", header.transform, "Planes", () =>
            {
                _planeVisualizer.SetPlanesVisible(!_planeVisualizer.PlanesVisible);
                AppLogger.Info(_planeVisualizer.PlanesVisible ? "Plane overlay visible." : "Plane overlay hidden.", true);
            }, 18, 44f);
            UIComponentFactory.SetPreferredSize(planesBtn, 118f, 44f);

            _drawerItemsRow = UIComponentFactory.CreateHorizontalScrollView("DrawerScroll", vlg.transform, 12f, new RectOffset(4, 4, 4, 4));
            _drawerBody = (_drawerItemsRow.parent.parent as RectTransform).gameObject;
            UIComponentFactory.SetPreferredHeight(_drawerBody.transform, 184f);
        }

        private void ToggleDrawer()
        {
            _drawerExpanded = !_drawerExpanded;
            _drawerBody.SetActive(_drawerExpanded);
            Text lbl = _drawerToggleBtn.GetComponentInChildren<Text>();
            if (lbl != null) lbl.text = _drawerExpanded ? "Furniture Drawer ▾" : "Furniture Drawer ▴";
        }

        private void PopulateDrawerItems()
        {
            UIComponentFactory.ClearChildren(_drawerItemsRow);
            IReadOnlyList<FurnitureItem> all = _catalogue.AllItems;
            int count = Mathf.Min(all.Count, 24);
            for (int i = 0; i < count; i++)
            {
                FurnitureItem item = all[i];
                if (item == null) continue;

                Image card = UIComponentFactory.CreateCard("DC_" + item.id, _drawerItemsRow, DesignLensTheme.CardSurface, false, true);
                UIComponentFactory.SetPreferredSize(card, 168f, 168f);
                Button btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card;

                FurnitureItem captured = item;
                btn.onClick.AddListener(() => _studio.SelectFurnitureForPlacement(captured));

                VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.padding = new RectOffset(10, 10, 10, 10);
                vlg.spacing = 6f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;

                Image thumb = UIComponentFactory.CreatePanel("Thumb", card.transform, DesignLensTheme.SoftCream, DesignLensTheme.RoundedCardSprite, true);
                UIComponentFactory.SetPreferredHeight(thumb, 84f);
                Sprite sp = _assetLoader.LoadThumbnail(item);
                if (sp != null)
                {
                    Image img = UIComponentFactory.CreatePanel("Img", thumb.transform, Color.white, sp, false);
                    img.preserveAspect = true;
                    UIComponentFactory.Stretch(img.rectTransform, 4f, 4f, 4f, 4f);
                }
                else
                {
                    Text ph = UIComponentFactory.CreateText("Ph", thumb.transform, item.category.ToString(), 15, DesignLensTheme.TaupeAccent, FontStyle.Bold, TextAnchor.MiddleCenter);
                    UIComponentFactory.Stretch(ph.rectTransform);
                }

                Text name = UIComponentFactory.CreateText("Name", card.transform, item.displayName, 15, DesignLensTheme.CharcoalText, FontStyle.Bold, TextAnchor.MiddleCenter);
                UIComponentFactory.SetPreferredHeight(name, 30f);

                Text size = UIComponentFactory.CreateText("Size", card.transform, $"{item.widthMetres * 100f:0}×{item.depthMetres * 100f:0} cm", 14, DesignLensTheme.SecondaryText, FontStyle.Normal, TextAnchor.MiddleCenter);
                UIComponentFactory.SetPreferredHeight(size, 20f);
            }
        }

        private void BuildSaveDialog(Transform parent)
        {
            Image dim = UIComponentFactory.CreatePanel("SaveDialogOverlay", parent, DesignLensTheme.OverlayBackdrop);
            UIComponentFactory.Stretch(dim.rectTransform);
            _saveDialog = dim.gameObject;

            Image card = UIComponentFactory.CreateCard("SaveCard", dim.transform, DesignLensTheme.IvoryBackground, true, true);
            card.rectTransform.anchorMin = new Vector2(0.08f, 0.5f);
            card.rectTransform.anchorMax = new Vector2(0.92f, 0.5f);
            card.rectTransform.sizeDelta = new Vector2(0f, 340f);

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(30, 30, 28, 28);
            vlg.spacing = 18f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            Text title = UIComponentFactory.CreateText("Title", card.transform, "Save Room Design", 30, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(title, 42f);

            _saveNameInput = UIComponentFactory.CreateInputField("DesignName", card.transform, "Enter design name (e.g., Minimalist Living)");
            HorizontalLayoutGroup row = UIComponentFactory.AddRow(card.transform, "SaveActions", 14f, 70f);
            UIComponentFactory.CreateOutlineButton("Cancel", row.transform, "Cancel", () => _saveDialog.SetActive(false), 22, 68f);
            UIComponentFactory.CreateButton("ConfirmSave", row.transform, "Save Design", DesignLensTheme.SuccessGreen, DesignLensTheme.LightText, () =>
            {
                if (_persistence.SaveCurrentDesign(_saveNameInput.text, out _))
                {
                    _saveDialog.SetActive(false);
                }
            }, 22, 68f);

            _saveDialog.SetActive(false);
        }

        private void BuildNumericDialog(Transform parent)
        {
            Image dim = UIComponentFactory.CreatePanel("NumericOverlay", parent, DesignLensTheme.OverlayBackdrop);
            UIComponentFactory.Stretch(dim.rectTransform);
            _numericDialog = dim.gameObject;

            Image card = UIComponentFactory.CreateCard("NumericCard", dim.transform, DesignLensTheme.IvoryBackground, true, true);
            card.rectTransform.anchorMin = new Vector2(0.08f, 0.5f);
            card.rectTransform.anchorMax = new Vector2(0.92f, 0.5f);
            card.rectTransform.sizeDelta = new Vector2(0f, 440f);

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(30, 30, 26, 26);
            vlg.spacing = 14f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            Text title = UIComponentFactory.CreateText("Title", card.transform, "Exact Position & Rotation", 28, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(title, 38f);

            _posXInput = UIComponentFactory.CreateInputField("PosX", card.transform, "X position (m)", "0", InputField.ContentType.DecimalNumber, 62f);
            _posZInput = UIComponentFactory.CreateInputField("PosZ", card.transform, "Z position (m)", "0", InputField.ContentType.DecimalNumber, 62f);
            _rotYInput = UIComponentFactory.CreateInputField("RotY", card.transform, "Y rotation (deg)", "0", InputField.ContentType.DecimalNumber, 62f);

            HorizontalLayoutGroup row = UIComponentFactory.AddRow(card.transform, "Btns", 14f, 68f);
            UIComponentFactory.CreateOutlineButton("Cancel", row.transform, "Cancel", () => _numericDialog.SetActive(false), 21, 66f);
            UIComponentFactory.CreateButton("Apply", row.transform, "Apply", DesignLensTheme.CharcoalButton, DesignLensTheme.LightText, () =>
            {
                if (_studio.SelectedObject != null &&
                    float.TryParse(_posXInput.text, out float x) &&
                    float.TryParse(_posZInput.text, out float z) &&
                    float.TryParse(_rotYInput.text, out float ry))
                {
                    Vector3 pos = _studio.SelectedObject.transform.position;
                    pos.x = x;
                    pos.z = z;
                    _studio.SetSelectedNumericTransform(pos, ry);
                    _numericDialog.SetActive(false);
                }
                else
                {
                    AppLogger.Warn("Enter valid numeric coordinates and rotation.");
                }
            }, 21, 66f);

            _numericDialog.SetActive(false);
        }

        private void OpenSaveDialog()
        {
            _saveNameInput.text = _persistence.ActiveDesign != null ? _persistence.ActiveDesign.designName : "My Space Design";
            _saveDialog.SetActive(true);
            _saveDialog.transform.SetAsLastSibling();
        }

        private void OpenNumericDialog()
        {
            if (_studio.SelectedObject == null) return;
            Vector3 p = _studio.SelectedObject.transform.position;
            _posXInput.text = p.x.ToString("0.00");
            _posZInput.text = p.z.ToString("0.00");
            _rotYInput.text = _studio.SelectedObject.transform.eulerAngles.y.ToString("0.#");
            _numericDialog.SetActive(true);
            _numericDialog.transform.SetAsLastSibling();
        }

        public void OnShow()
        {
            _studio.OnSelectionChanged += HandleSelectionChanged;
            _studio.OnInteractionModeChanged += HandleModeChanged;
            _studio.OnLayoutChanged += RefreshStatusUI;
            _undoRedo.OnHistoryChanged += RefreshUndoRedo;
            _validation.OnValidationUpdated += RefreshStatusUI;

            _placementCtrl.SetStudioInputActive(true);
            _manipulationCtrl.SetStudioInputActive(true);

            PopulateDrawerItems();
            _validation.ValidateLayout();
            HandleSelectionChanged(_studio.SelectedObject);
            HandleModeChanged(_studio.InteractionMode);
            RefreshUndoRedo();
            RefreshStatusUI();
        }

        public void OnHide()
        {
            _studio.OnSelectionChanged -= HandleSelectionChanged;
            _studio.OnInteractionModeChanged -= HandleModeChanged;
            _studio.OnLayoutChanged -= RefreshStatusUI;
            _undoRedo.OnHistoryChanged -= RefreshUndoRedo;
            _validation.OnValidationUpdated -= RefreshStatusUI;

            _placementCtrl.SetStudioInputActive(false);
            _manipulationCtrl.SetStudioInputActive(false);
        }

        private void HandleSelectionChanged(PlacedFurnitureObject selected)
        {
            bool hasSel = selected != null;
            _manipulationPanel.SetActive(hasSel);
            if (hasSel)
            {
                Vector3 sz = selected.CurrentWorldDimensions;
                MeasurementUnit unit = _measurements.CurrentRoom.preferredUnit;
                _selectedDetailsText.text = $"{selected.name}  •  {UnitConverter.FormatDimensions(sz.x, sz.z, sz.y, unit)}";
                if (selected.ItemMetadata != null)
                {
                    _scaleSlider.minValue = selected.ItemMetadata.minScaleFactor;
                    _scaleSlider.maxValue = selected.ItemMetadata.maxScaleFactor;
                }
                _scaleSlider.SetValueWithoutNotify(selected.UserScaleFactor);
            }
            RefreshStatusUI();
        }

        private void HandleModeChanged(StudioInteractionMode mode)
        {
            switch (mode)
            {
                case StudioInteractionMode.PlaceFurniture:
                    string nm = _studio.PendingPlacementItem != null ? _studio.PendingPlacementItem.displayName : "item";
                    _modeText.text = $"Tap floor: {nm}";
                    break;
                case StudioInteractionMode.CalibratePointA:
                    _modeText.text = "Calibrate: Tap Point A";
                    break;
                case StudioInteractionMode.CalibratePointB:
                    _modeText.text = "Calibrate: Tap Point B";
                    break;
                default:
                    _modeText.text = "Mode: Select / Move";
                    break;
            }
        }

        private void RefreshUndoRedo()
        {
            _undoBtn.interactable = _undoRedo.CanUndo;
            _redoBtn.interactable = _undoRedo.CanRedo;
        }

        private void RefreshStatusUI()
        {
            _validationText.text = _validation.SummaryHeadline;
            switch (_validation.OverallSeverity)
            {
                case ValidationSeverity.Invalid:
                    _validationBanner.color = DesignLensTheme.ErrorRed;
                    break;
                case ValidationSeverity.Warning:
                    _validationBanner.color = DesignLensTheme.WarningAmber;
                    break;
                default:
                    _validationBanner.color = DesignLensTheme.SuccessGreen;
                    break;
            }
        }
    }
}
