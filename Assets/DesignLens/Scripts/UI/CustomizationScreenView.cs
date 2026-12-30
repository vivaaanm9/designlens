using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DesignLens.Catalogue;
using DesignLens.Customization;
using DesignLens.Data;
using DesignLens.Furniture;
using DesignLens.Measurements;
using DesignLens.Utilities;

namespace DesignLens.UI
{
    /// <summary>
    /// Materials &amp; Customization Studio allowing real-time finish changes for the selected
    /// furniture piece (fabric, leather, wood, metal), room walls, and room flooring.
    /// Supports instant preview application and reverting furniture back to original materials.
    /// </summary>
    public class CustomizationScreenView : IScreenView
    {
        public AppScreen ScreenType => AppScreen.Customization;
        public GameObject Root { get; private set; }

        private readonly AppNavigationController _nav;
        private readonly CatalogueManager _catalogue;
        private readonly FurnitureStudioManager _studio;
        private readonly MaterialCustomizationManager _customization;
        private readonly RoomMeasurementManager _measurements;

        private Text _targetSummaryText;
        private Text _roomFinishText;
        private RectTransform _furnitureSwatches;
        private RectTransform _wallSwatches;
        private RectTransform _floorSwatches;

        public CustomizationScreenView(
            Transform parent,
            AppNavigationController nav,
            CatalogueManager catalogue,
            FurnitureStudioManager studio,
            MaterialCustomizationManager customization,
            RoomMeasurementManager measurements)
        {
            _nav = nav;
            _catalogue = catalogue;
            _studio = studio;
            _customization = customization;
            _measurements = measurements;
            BuildUI(parent);
        }

        private void BuildUI(Transform parent)
        {
            Image bg = UIComponentFactory.CreatePanel("Screen_Customization", parent, DesignLensTheme.IvoryBackground);
            UIComponentFactory.Stretch(bg.rectTransform, 0f, 118f, 0f, 0f);
            Root = bg.gameObject;

            RectTransform content = UIComponentFactory.CreateVerticalScrollView("CustScroll", Root.transform, out _, 20f, new RectOffset(30, 30, 32, 48));
            UIComponentFactory.Stretch(content.parent.parent as RectTransform);

            HorizontalLayoutGroup hdr = UIComponentFactory.AddRow(content, "Header", 12f, 58f);
            Text title = UIComponentFactory.CreateText("Title", hdr.transform, "Materials & Customization", 32, DesignLensTheme.CharcoalText, FontStyle.Bold);
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button toStudio = UIComponentFactory.CreateButton("StudioBtn", hdr.transform, "AR Studio", DesignLensTheme.CharcoalButton, DesignLensTheme.LightText, () => _nav.NavigateTo(AppScreen.ARStudio), 19, 52f);
            UIComponentFactory.SetPreferredSize(toStudio, 152f, 52f);

            // Furniture Finishes Card
            Image furnCard = UIComponentFactory.CreateCard("FurnCard", content, DesignLensTheme.CardSurface, true, true);
            VerticalLayoutGroup fv = furnCard.gameObject.AddComponent<VerticalLayoutGroup>();
            fv.padding = new RectOffset(24, 24, 22, 22);
            fv.spacing = 12f;
            fv.childControlWidth = true;
            fv.childControlHeight = true;
            fv.childForceExpandWidth = true;
            fv.childForceExpandHeight = false;

            Text ft = UIComponentFactory.CreateText("FT", fv.transform, "Selected Furniture Finish", 26, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(ft, 34f);
            _targetSummaryText = UIComponentFactory.CreateText("TargetSum", fv.transform, "No furniture selected yet.", 20, DesignLensTheme.SecondaryText);
            UIComponentFactory.SetPreferredHeight(_targetSummaryText, 30f);

            _furnitureSwatches = UIComponentFactory.CreateHorizontalScrollView("FurnSwatches", fv.transform, 14f, new RectOffset(2, 2, 4, 4));
            UIComponentFactory.SetPreferredHeight(_furnitureSwatches.parent.parent, 150f);

            UIComponentFactory.CreateOutlineButton("RestoreOrigBtn", fv.transform, "Restore Original Furniture Material", () =>
            {
                _customization.RestoreSelectedFurnitureOriginal();
                RefreshSummary();
            }, 20, 58f);

            // Wall Finishes Card
            Image wallCard = UIComponentFactory.CreateCard("WallCard", content, DesignLensTheme.CardSurface, true, true);
            VerticalLayoutGroup wv = wallCard.gameObject.AddComponent<VerticalLayoutGroup>();
            wv.padding = new RectOffset(24, 24, 22, 22);
            wv.spacing = 12f;
            wv.childControlWidth = true;
            wv.childControlHeight = true;
            wv.childForceExpandWidth = true;
            wv.childForceExpandHeight = false;

            Text wt = UIComponentFactory.CreateText("WT", wv.transform, "Wall Paint, Limewash & Wallpaper", 26, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(wt, 34f);
            _wallSwatches = UIComponentFactory.CreateHorizontalScrollView("WallSwatches", wv.transform, 14f, new RectOffset(2, 2, 4, 4));
            UIComponentFactory.SetPreferredHeight(_wallSwatches.parent.parent, 150f);

            // Flooring Finishes Card
            Image floorCard = UIComponentFactory.CreateCard("FloorCard", content, DesignLensTheme.CardSurface, true, true);
            VerticalLayoutGroup flv = floorCard.gameObject.AddComponent<VerticalLayoutGroup>();
            flv.padding = new RectOffset(24, 24, 22, 22);
            flv.spacing = 12f;
            flv.childControlWidth = true;
            flv.childControlHeight = true;
            flv.childForceExpandWidth = true;
            flv.childForceExpandHeight = false;

            Text flt = UIComponentFactory.CreateText("FLT", flv.transform, "Flooring Materials (Wood, Marble, Tile)", 26, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(flt, 34f);
            _floorSwatches = UIComponentFactory.CreateHorizontalScrollView("FloorSwatches", flv.transform, 14f, new RectOffset(2, 2, 4, 4));
            UIComponentFactory.SetPreferredHeight(_floorSwatches.parent.parent, 150f);

            _roomFinishText = UIComponentFactory.CreateText("RoomFinishTxt", content, "", 20, DesignLensTheme.SecondaryText, FontStyle.Italic, TextAnchor.MiddleCenter);
            UIComponentFactory.SetPreferredHeight(_roomFinishText, 38f);
        }

        public void OnShow()
        {
            PopulateSwatches(_furnitureSwatches, _catalogue.FurnitureMaterials, opt =>
            {
                _customization.ApplyToSelectedFurniture(opt);
                RefreshSummary();
            });
            PopulateSwatches(_wallSwatches, _catalogue.WallMaterials, opt =>
            {
                _customization.ApplyWallFinish(opt);
                RefreshSummary();
            });
            PopulateSwatches(_floorSwatches, _catalogue.FloorMaterials, opt =>
            {
                _customization.ApplyFloorFinish(opt);
                RefreshSummary();
            });
            RefreshSummary();
        }

        public void OnHide() { }

        private void RefreshSummary()
        {
            if (_studio.SelectedObject != null)
            {
                _targetSummaryText.text = $"Editing: {_studio.SelectedObject.name} (isolated to this object)";
            }
            else
            {
                _targetSummaryText.text = "Select a furniture piece in AR Studio to apply furniture finishes.";
            }

            RoomData room = _measurements.CurrentRoom;
            MaterialOptionData wall = _catalogue.FindMaterialById(room.wallMaterialId);
            MaterialOptionData floor = _catalogue.FindMaterialById(room.floorMaterialId);
            _roomFinishText.text = $"Active Room Finishes — Walls: {(wall != null ? wall.displayName : room.wallMaterialId)}  •  Floor: {(floor != null ? floor.displayName : room.floorMaterialId)}";
        }

        private void PopulateSwatches(RectTransform container, IReadOnlyList<MaterialOptionData> options, System.Action<MaterialOptionData> onSelect)
        {
            UIComponentFactory.ClearChildren(container);
            for (int i = 0; i < options.Count; i++)
            {
                MaterialOptionData opt = options[i];
                Image card = UIComponentFactory.CreateCard("Sw_" + opt.materialId, container, DesignLensTheme.SurfaceElevated, false, true);
                UIComponentFactory.SetPreferredSize(card, 148f, 140f);
                Button btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card;
                MaterialOptionData captured = opt;
                btn.onClick.AddListener(() => onSelect?.Invoke(captured));

                VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.padding = new RectOffset(10, 10, 12, 10);
                vlg.spacing = 8f;
                vlg.childAlignment = TextAnchor.MiddleCenter;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = false;
                vlg.childForceExpandHeight = false;

                Image swatch = UIComponentFactory.CreatePanel("Circle", card.transform, opt.tintColor, DesignLensTheme.CircleSprite, false);
                UIComponentFactory.SetPreferredSize(swatch, 66f, 66f);
                if (opt.albedoTexture != null)
                {
                    swatch.sprite = Sprite.Create(opt.albedoTexture, new Rect(0, 0, opt.albedoTexture.width, opt.albedoTexture.height), new Vector2(0.5f, 0.5f));
                }

                Text lbl = UIComponentFactory.CreateText("Name", card.transform, opt.displayName, 16, DesignLensTheme.CharcoalText, FontStyle.Normal, TextAnchor.MiddleCenter);
                UIComponentFactory.SetPreferredSize(lbl, 126f, 40f);
            }
        }
    }
}
