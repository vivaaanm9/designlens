using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DesignLens.Calibration;
using DesignLens.Data;
using DesignLens.Furniture;
using DesignLens.Measurements;
using DesignLens.Utilities;

namespace DesignLens.UI
{
    /// <summary>
    /// First-class Room Measurements, Doors/Windows, Live 2D Architectural Blueprint,
    /// Unit Selector (cm / m / ft-in), and Two-Point Scale Calibration interface.
    /// </summary>
    public class MeasurementsScreenView : IScreenView
    {
        public AppScreen ScreenType => AppScreen.Measurements;
        public GameObject Root { get; private set; }

        private readonly AppNavigationController _nav;
        private readonly RoomMeasurementManager _measurements;
        private readonly ScaleCalibrationManager _calibration;
        private readonly FurnitureStudioManager _studio;

        private Dropdown _unitDropdown;
        private InputField _roomNameInput, _widthInput, _lengthInput, _heightInput;
        private Text _areaSummaryText;
        private RawImage _blueprintImage;
        private Texture2D _blueprintTex;

        private Dropdown _doorWallDd;
        private InputField _doorWidthInput, _doorHeightInput, _doorOffsetInput;
        private RectTransform _doorsListContainer;

        private Dropdown _winWallDd;
        private InputField _winWidthInput, _winHeightInput, _winSillInput, _winOffsetInput;
        private RectTransform _windowsListContainer;

        private Text _calibStatusText;
        private Text _calibArDistText;
        private InputField _calibRealDistInput;

        public MeasurementsScreenView(
            Transform parent,
            AppNavigationController nav,
            RoomMeasurementManager measurements,
            ScaleCalibrationManager calibration,
            FurnitureStudioManager studio)
        {
            _nav = nav;
            _measurements = measurements;
            _calibration = calibration;
            _studio = studio;
            BuildUI(parent);
        }

        private void BuildUI(Transform parent)
        {
            Image bg = UIComponentFactory.CreatePanel("Screen_Measurements", parent, DesignLensTheme.IvoryBackground);
            UIComponentFactory.Stretch(bg.rectTransform, 0f, 118f, 0f, 0f);
            Root = bg.gameObject;

            RectTransform content = UIComponentFactory.CreateVerticalScrollView("MeasScroll", Root.transform, out _, 20f, new RectOffset(28, 28, 30, 50));
            UIComponentFactory.Stretch(content.parent.parent as RectTransform);

            // Header + Unit switcher
            HorizontalLayoutGroup hdr = UIComponentFactory.AddRow(content, "Header", 12f, 62f);
            Text title = UIComponentFactory.CreateText("Title", hdr.transform, "Room Measurements", 32, DesignLensTheme.CharcoalText, FontStyle.Bold);
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _unitDropdown = UIComponentFactory.CreateDropdown("UnitDd", hdr.transform, new List<string> { "cm", "metres", "ft / in" }, idx =>
            {
                _measurements.SetPreferredUnit((MeasurementUnit)idx);
                LoadValuesIntoFields();
                RefreshBlueprintAndLists();
            }, 58f);
            UIComponentFactory.SetPreferredSize(_unitDropdown, 178f, 58f);

            // Live 2D Blueprint card
            Image bpCard = UIComponentFactory.CreateCard("BlueprintCard", content, DesignLensTheme.CardSurface, true, true);
            VerticalLayoutGroup bpVlg = bpCard.gameObject.AddComponent<VerticalLayoutGroup>();
            bpVlg.padding = new RectOffset(20, 20, 18, 18);
            bpVlg.spacing = 10f;
            bpVlg.childControlWidth = true;
            bpVlg.childControlHeight = true;
            bpVlg.childForceExpandWidth = true;
            bpVlg.childForceExpandHeight = false;

            _areaSummaryText = UIComponentFactory.CreateText("AreaSum", bpVlg.transform, "", 21, DesignLensTheme.CharcoalText, FontStyle.Bold, TextAnchor.MiddleCenter);
            UIComponentFactory.SetPreferredHeight(_areaSummaryText, 30f);

            RectTransform bpRt = UIComponentFactory.CreateRect("BlueprintRaw", bpVlg.transform);
            _blueprintImage = bpRt.gameObject.AddComponent<RawImage>();
            UIComponentFactory.SetPreferredHeight(bpRt, 340f);

            Text legend = UIComponentFactory.CreateText("Legend", bpVlg.transform, "■ Walls   <color=#B87A28>■ Doors & Swing</color>   <color=#5E8394>■ Windows</color>   <color=#3F7A5C>■ Furniture</color>", 16, DesignLensTheme.SecondaryText, FontStyle.Normal, TextAnchor.MiddleCenter);
            UIComponentFactory.SetPreferredHeight(legend, 26f);

            // Room Dimensions Card
            Image roomCard = CreateSectionCard(content, "Room & Flooring Dimensions");
            _roomNameInput = UIComponentFactory.CreateInputField("RoomName", roomCard.transform, "Room name (e.g., Living Room)");
            HorizontalLayoutGroup dimRow = UIComponentFactory.AddRow(roomCard.transform, "DimRow", 10f, 68f);
            _widthInput = UIComponentFactory.CreateInputField("Width", dimRow.transform, "Width");
            _lengthInput = UIComponentFactory.CreateInputField("Length", dimRow.transform, "Length");
            _heightInput = UIComponentFactory.CreateInputField("Height", dimRow.transform, "Height");
            UIComponentFactory.CreateButton("ApplyRoomBtn", roomCard.transform, "Save Room Dimensions", DesignLensTheme.CharcoalButton, DesignLensTheme.LightText, OnApplyRoomClicked, 21, 66f);

            // Scale Calibration Card
            Image calibCard = CreateSectionCard(content, "AR Scale Calibration (Two-Point)");
            _calibStatusText = UIComponentFactory.CreateText("CalibStatus", calibCard.transform, "", 19, DesignLensTheme.SecondaryText);
            UIComponentFactory.SetPreferredHeight(_calibStatusText, 48f);
            _calibArDistText = UIComponentFactory.CreateText("CalibDist", calibCard.transform, "AR Measured Distance: —", 19, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(_calibArDistText, 30f);

            HorizontalLayoutGroup calibBtns = UIComponentFactory.AddRow(calibCard.transform, "CalibBtns", 10f, 62f);
            UIComponentFactory.CreateButton("PickPtsBtn", calibBtns.transform, "Pick A & B in AR", DesignLensTheme.SuccessGreen, DesignLensTheme.LightText, () =>
            {
                _calibration.BeginTwoPointCalibration();
                _nav.NavigateTo(AppScreen.ARStudio);
            }, 20, 60f);
            UIComponentFactory.CreateOutlineButton("ResetCalibBtn", calibBtns.transform, "Reset", () =>
            {
                _calibration.ResetCalibration();
                RefreshCalibrationUI();
            }, 20, 60f);

            HorizontalLayoutGroup calibApplyRow = UIComponentFactory.AddRow(calibCard.transform, "CalibApplyRow", 10f, 66f);
            _calibRealDistInput = UIComponentFactory.CreateInputField("RealDist", calibApplyRow.transform, "Actual distance");
            _calibRealDistInput.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1.2f;
            Button applyCalib = UIComponentFactory.CreateButton("ApplyCalibBtn", calibApplyRow.transform, "Apply", DesignLensTheme.CharcoalButton, DesignLensTheme.LightText, OnApplyCalibrationClicked, 20, 64f);
            UIComponentFactory.SetPreferredSize(applyCalib, 150f, 64f);

            // Doors Card
            Image doorCard = CreateSectionCard(content, "Doors & Swing Clearances");
            List<string> walls = new List<string> { "North", "East", "South", "West" };
            _doorWallDd = UIComponentFactory.CreateDropdown("DoorWall", doorCard.transform, walls, null, 58f);
            HorizontalLayoutGroup dRow = UIComponentFactory.AddRow(doorCard.transform, "DoorInputs", 8f, 62f);
            _doorWidthInput = UIComponentFactory.CreateInputField("DW", dRow.transform, "Width", "", InputField.ContentType.Standard, 60f);
            _doorHeightInput = UIComponentFactory.CreateInputField("DH", dRow.transform, "Height", "", InputField.ContentType.Standard, 60f);
            _doorOffsetInput = UIComponentFactory.CreateInputField("DOff", dRow.transform, "Corner dist", "", InputField.ContentType.Standard, 60f);
            UIComponentFactory.CreateOutlineButton("AddDoorBtn", doorCard.transform, "+ Add Door", OnAddDoorClicked, 20, 58f);
            _doorsListContainer = UIComponentFactory.AddColumn(doorCard.transform, "DoorsList", 8f, new RectOffset(0, 0, 4, 0)).GetComponent<RectTransform>();

            // Windows Card
            Image winCard = CreateSectionCard(content, "Windows & Sill Heights");
            _winWallDd = UIComponentFactory.CreateDropdown("WinWall", winCard.transform, walls, null, 58f);
            HorizontalLayoutGroup wRow1 = UIComponentFactory.AddRow(winCard.transform, "WinInputs1", 8f, 62f);
            _winWidthInput = UIComponentFactory.CreateInputField("WW", wRow1.transform, "Width", "", InputField.ContentType.Standard, 60f);
            _winHeightInput = UIComponentFactory.CreateInputField("WH", wRow1.transform, "Height", "", InputField.ContentType.Standard, 60f);
            HorizontalLayoutGroup wRow2 = UIComponentFactory.AddRow(winCard.transform, "WinInputs2", 8f, 62f);
            _winSillInput = UIComponentFactory.CreateInputField("WSill", wRow2.transform, "Sill height", "", InputField.ContentType.Standard, 60f);
            _winOffsetInput = UIComponentFactory.CreateInputField("WOff", wRow2.transform, "Corner dist", "", InputField.ContentType.Standard, 60f);
            UIComponentFactory.CreateOutlineButton("AddWinBtn", winCard.transform, "+ Add Window", OnAddWindowClicked, 20, 58f);
            _windowsListContainer = UIComponentFactory.AddColumn(winCard.transform, "WindowsList", 8f, new RectOffset(0, 0, 4, 0)).GetComponent<RectTransform>();
        }

        private Image CreateSectionCard(Transform parent, string heading)
        {
            Image card = UIComponentFactory.CreateCard("Sec_" + heading, parent, DesignLensTheme.CardSurface, true, true);
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(24, 24, 20, 22);
            vlg.spacing = 12f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            Text h = UIComponentFactory.CreateText("H", vlg.transform, heading, 24, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(h, 32f);
            return card;
        }

        public void OnShow()
        {
            _unitDropdown.SetValueWithoutNotify((int)_measurements.CurrentRoom.preferredUnit);
            LoadValuesIntoFields();
            RefreshBlueprintAndLists();
            RefreshCalibrationUI();
        }

        public void OnHide()
        {
            if (_blueprintTex != null)
            {
                UnityEngine.Object.Destroy(_blueprintTex);
                _blueprintTex = null;
            }
        }

        private void LoadValuesIntoFields()
        {
            RoomData r = _measurements.CurrentRoom;
            MeasurementUnit u = r.preferredUnit;
            _roomNameInput.text = r.roomName;
            _widthInput.text = FormatForInput(r.widthMetres, u);
            _lengthInput.text = FormatForInput(r.lengthMetres, u);
            _heightInput.text = FormatForInput(r.heightMetres, u);

            _doorWidthInput.text = FormatForInput(0.90f, u);
            _doorHeightInput.text = FormatForInput(2.10f, u);
            _doorOffsetInput.text = FormatForInput(0.50f, u);

            _winWidthInput.text = FormatForInput(1.20f, u);
            _winHeightInput.text = FormatForInput(1.20f, u);
            _winSillInput.text = FormatForInput(0.90f, u);
            _winOffsetInput.text = FormatForInput(1.00f, u);
        }

        private string FormatForInput(float metres, MeasurementUnit u)
        {
            if (u == MeasurementUnit.FeetInches)
            {
                return UnitConverter.FormatLength(metres, u);
            }
            return UnitConverter.FromMetres(metres, u).ToString(u == MeasurementUnit.Centimetres ? "0" : "0.00");
        }

        private void OnApplyRoomClicked()
        {
            MeasurementUnit u = _measurements.CurrentRoom.preferredUnit;
            if (!UnitConverter.TryParseLengthToMetres(_widthInput.text, u, out float w) ||
                !UnitConverter.TryParseLengthToMetres(_lengthInput.text, u, out float l) ||
                !UnitConverter.TryParseLengthToMetres(_heightInput.text, u, out float h))
            {
                AppLogger.Warn("Enter valid numeric room width, length, and height.");
                return;
            }

            if (_measurements.UpdateRoomDimensions(_roomNameInput.text, w, l, h, out string err))
            {
                RefreshBlueprintAndLists();
            }
            else
            {
                AppLogger.Warn(err);
            }
        }

        private void OnAddDoorClicked()
        {
            MeasurementUnit u = _measurements.CurrentRoom.preferredUnit;
            if (!UnitConverter.TryParseLengthToMetres(_doorWidthInput.text, u, out float w) ||
                !UnitConverter.TryParseLengthToMetres(_doorHeightInput.text, u, out float h) ||
                !UnitConverter.TryParseLengthToMetres(_doorOffsetInput.text, u, out float off))
            {
                AppLogger.Warn("Enter valid door dimensions.");
                return;
            }

            if (_measurements.AddDoor($"Door {_measurements.CurrentRoom.doors.Count + 1}", (WallOrientation)_doorWallDd.value, w, h, off, out string err))
            {
                RefreshBlueprintAndLists();
            }
            else
            {
                AppLogger.Warn(err);
            }
        }

        private void OnAddWindowClicked()
        {
            MeasurementUnit u = _measurements.CurrentRoom.preferredUnit;
            if (!UnitConverter.TryParseLengthToMetres(_winWidthInput.text, u, out float w) ||
                !UnitConverter.TryParseLengthToMetres(_winHeightInput.text, u, out float h) ||
                !UnitConverter.TryParseLengthToMetres(_winSillInput.text, u, out float sill) ||
                !UnitConverter.TryParseLengthToMetres(_winOffsetInput.text, u, out float off))
            {
                AppLogger.Warn("Enter valid window dimensions.");
                return;
            }

            if (_measurements.AddWindow($"Window {_measurements.CurrentRoom.windows.Count + 1}", (WallOrientation)_winWallDd.value, w, h, sill, off, out string err))
            {
                RefreshBlueprintAndLists();
            }
            else
            {
                AppLogger.Warn(err);
            }
        }

        private void OnApplyCalibrationClicked()
        {
            MeasurementUnit u = _measurements.CurrentRoom.preferredUnit;
            if (!UnitConverter.TryParseLengthToMetres(_calibRealDistInput.text, u, out float realDist))
            {
                AppLogger.Warn("Enter the real physical distance between Points A and B.");
                return;
            }
            if (!_calibration.ApplyCalibrationWithRealDistance(realDist, out string msg))
            {
                AppLogger.Warn(msg);
            }
            RefreshCalibrationUI();
        }

        private void RefreshCalibrationUI()
        {
            _calibStatusText.text = _calibration.GetStatusSummary();
            float arDist = _calibration.MeasuredARDistanceMetres;
            MeasurementUnit u = _measurements.CurrentRoom.preferredUnit;
            _calibArDistText.text = arDist > 0.01f
                ? $"AR Measured Distance: {UnitConverter.FormatLength(arDist, u)}"
                : "AR Measured Distance: Not picked yet (tap Pick A & B in AR)";
        }

        private void RefreshBlueprintAndLists()
        {
            RoomData r = _measurements.CurrentRoom;
            MeasurementUnit u = r.preferredUnit;
            _areaSummaryText.text = $"{r.roomName}  •  {UnitConverter.FormatLength(r.widthMetres, u)} × {UnitConverter.FormatLength(r.lengthMetres, u)}  •  Floor Area: {UnitConverter.FormatArea(r.FloorAreaSqMetres, u)}";

            if (_blueprintTex != null) UnityEngine.Object.Destroy(_blueprintTex);
            _blueprintTex = FloorPlanVisualizer.RenderBlueprint(r, _studio.PlacedObjects);
            _blueprintImage.texture = _blueprintTex;

            // Doors list
            UIComponentFactory.ClearChildren(_doorsListContainer);
            for (int i = 0; i < r.doors.Count; i++)
            {
                DoorData d = r.doors[i];
                HorizontalLayoutGroup row = UIComponentFactory.AddRow(_doorsListContainer, "D_" + d.doorId, 8f, 48f);
                Text txt = UIComponentFactory.CreateText("Txt", row.transform, $"{d.label} ({d.wallOrientation}) — {UnitConverter.FormatLength(d.widthMetres, u)} @ {UnitConverter.FormatLength(d.distanceFromCornerMetres, u)}", 18, DesignLensTheme.CharcoalText);
                txt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                string id = d.doorId;
                Button rem = UIComponentFactory.CreateButton("Rem", row.transform, "Remove", DesignLensTheme.ErrorRedSoft, DesignLensTheme.ErrorRed, () =>
                {
                    _measurements.RemoveDoor(id);
                    RefreshBlueprintAndLists();
                }, 16, 44f);
                UIComponentFactory.SetPreferredSize(rem, 110f, 44f);
            }

            // Windows list
            UIComponentFactory.ClearChildren(_windowsListContainer);
            for (int i = 0; i < r.windows.Count; i++)
            {
                WindowData w = r.windows[i];
                HorizontalLayoutGroup row = UIComponentFactory.AddRow(_windowsListContainer, "W_" + w.windowId, 8f, 48f);
                Text txt = UIComponentFactory.CreateText("Txt", row.transform, $"{w.label} ({w.wallOrientation}) — {UnitConverter.FormatLength(w.widthMetres, u)}, sill {UnitConverter.FormatLength(w.sillHeightMetres, u)}", 18, DesignLensTheme.CharcoalText);
                txt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                string id = w.windowId;
                Button rem = UIComponentFactory.CreateButton("Rem", row.transform, "Remove", DesignLensTheme.ErrorRedSoft, DesignLensTheme.ErrorRed, () =>
                {
                    _measurements.RemoveWindow(id);
                    RefreshBlueprintAndLists();
                }, 16, 44f);
                UIComponentFactory.SetPreferredSize(rem, 110f, 44f);
            }
        }
    }
}
