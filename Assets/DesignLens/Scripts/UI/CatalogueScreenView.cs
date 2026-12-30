using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DesignLens.Catalogue;
using DesignLens.Data;
using DesignLens.Furniture;
using DesignLens.Measurements;
using DesignLens.Utilities;

namespace DesignLens.UI
{
    /// <summary>
    /// Full searchable, filterable, sortable Furniture Catalogue screen with category chips,
    /// style/color/material/max-width filters, and an interactive Product Detail modal
    /// leading directly into true-to-scale AR placement.
    /// </summary>
    public class CatalogueScreenView : IScreenView
    {
        public AppScreen ScreenType => AppScreen.Catalogue;
        public GameObject Root { get; private set; }

        private readonly AppNavigationController _nav;
        private readonly CatalogueManager _catalogue;
        private readonly AssetLoader _assetLoader;
        private readonly FurnitureStudioManager _studio;
        private readonly RoomMeasurementManager _measurements;

        private InputField _searchInput;
        private Dropdown _sortDropdown;
        private Dropdown _styleDropdown;
        private Dropdown _materialDropdown;
        private RectTransform _categoryChipsRow;
        private RectTransform _itemsContainer;
        private Text _resultCountText;

        private GameObject _detailOverlay;
        private Image _detailImage;
        private Text _detailFallbackText;
        private Text _detailName;
        private Text _detailMeta;
        private Text _detailDims;
        private Text _detailDesc;
        private Text _detailExtras;
        private FurnitureItem _selectedDetailItem;

        private FurnitureCategory _selectedCategory = FurnitureCategory.All;
        private CatalogueSortMode _sortMode = CatalogueSortMode.NameAscending;
        private string _selectedStyle = "All";
        private string _selectedMaterial = "All";
        private float _maxWidthFilter = 0f;

        public CatalogueScreenView(
            Transform parent,
            AppNavigationController nav,
            CatalogueManager catalogue,
            AssetLoader assetLoader,
            FurnitureStudioManager studio,
            RoomMeasurementManager measurements)
        {
            _nav = nav;
            _catalogue = catalogue;
            _assetLoader = assetLoader;
            _studio = studio;
            _measurements = measurements;
            BuildUI(parent);
            BuildDetailModal(parent);
        }

        private void BuildUI(Transform parent)
        {
            Image bg = UIComponentFactory.CreatePanel("Screen_Catalogue", parent, DesignLensTheme.IvoryBackground);
            UIComponentFactory.Stretch(bg.rectTransform, 0f, 118f, 0f, 0f);
            Root = bg.gameObject;

            VerticalLayoutGroup rootVlg = bg.gameObject.AddComponent<VerticalLayoutGroup>();
            rootVlg.padding = new RectOffset(28, 28, 30, 12);
            rootVlg.spacing = 14f;
            rootVlg.childControlWidth = true;
            rootVlg.childControlHeight = true;
            rootVlg.childForceExpandWidth = true;
            rootVlg.childForceExpandHeight = false;

            // Header
            HorizontalLayoutGroup hdr = UIComponentFactory.AddRow(Root.transform, "Header", 12f, 58f);
            Text title = UIComponentFactory.CreateText("Title", hdr.transform, "Furniture Catalogue", 34, DesignLensTheme.CharcoalText, FontStyle.Bold);
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _resultCountText = UIComponentFactory.CreateText("Count", hdr.transform, "0 items", 20, DesignLensTheme.SecondaryText, FontStyle.Normal, TextAnchor.MiddleRight);
            UIComponentFactory.SetPreferredSize(_resultCountText, 150f, 40f);

            // Search + Sort row
            HorizontalLayoutGroup searchRow = UIComponentFactory.AddRow(Root.transform, "SearchRow", 12f, 68f);
            _searchInput = UIComponentFactory.CreateInputField("Search", searchRow.transform, "Search sofas, tables, wood, modern...");
            _searchInput.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1.4f;
            _searchInput.onValueChanged.AddListener(_ => RefreshList());

            _sortDropdown = UIComponentFactory.CreateDropdown("Sort", searchRow.transform, new List<string>
            {
                "Sort: Name A–Z",
                "Sort: Name Z–A",
                "Sort: Width ↑",
                "Sort: Width ↓",
                "Sort: Category"
            }, idx =>
            {
                _sortMode = (CatalogueSortMode)idx;
                RefreshList();
            }, 68f);
            _sortDropdown.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0.85f;

            // Style & Material filters row
            HorizontalLayoutGroup filterRow = UIComponentFactory.AddRow(Root.transform, "FilterRow", 12f, 60f);
            List<string> styles = new List<string> { "All" };
            styles.AddRange(_catalogue.GetAvailableStyles());
            _styleDropdown = UIComponentFactory.CreateDropdown("StyleFilter", filterRow.transform, styles, idx =>
            {
                _selectedStyle = _styleDropdown.options[idx].text;
                RefreshList();
            }, 60f);

            List<string> mats = new List<string> { "All" };
            mats.AddRange(_catalogue.GetAvailableMaterials());
            _materialDropdown = UIComponentFactory.CreateDropdown("MatFilter", filterRow.transform, mats, idx =>
            {
                _selectedMaterial = _materialDropdown.options[idx].text;
                RefreshList();
            }, 60f);

            Button fitRoomBtn = UIComponentFactory.CreateOutlineButton("FitRoomBtn", filterRow.transform, "Fits Room", () =>
            {
                _maxWidthFilter = _maxWidthFilter > 0f ? 0f : _measurements.CurrentRoom.widthMetres;
                RefreshList();
            }, 20, 60f);
            UIComponentFactory.SetPreferredSize(fitRoomBtn, 160f, 60f);

            // Category chips scroll
            _categoryChipsRow = UIComponentFactory.CreateHorizontalScrollView("CatChips", Root.transform, 10f, new RectOffset(2, 2, 4, 4));
            UIComponentFactory.SetPreferredHeight(_categoryChipsRow.parent.parent, 66f);
            BuildCategoryChips();

            // Items vertical scroll
            _itemsContainer = UIComponentFactory.CreateVerticalScrollView("CatItems", Root.transform, out _, 16f, new RectOffset(2, 2, 8, 30));
            LayoutElement scrollLe = (_itemsContainer.parent.parent as RectTransform).gameObject.AddComponent<LayoutElement>();
            scrollLe.flexibleHeight = 1f;
        }

        private void BuildCategoryChips()
        {
            UIComponentFactory.ClearChildren(_categoryChipsRow);
            FurnitureCategory[] cats = (FurnitureCategory[])Enum.GetValues(typeof(FurnitureCategory));
            for (int i = 0; i < cats.Length; i++)
            {
                FurnitureCategory c = cats[i];
                bool active = c == _selectedCategory;
                string label = c == FurnitureCategory.DecorativeAccessories ? "Decor"
                    : c == FurnitureCategory.DiningSets ? "Dining"
                    : c == FurnitureCategory.TVUnits ? "TV Units"
                    : c.ToString();

                Button chip = UIComponentFactory.CreateButton(
                    "Chip_" + c,
                    _categoryChipsRow,
                    label,
                    active ? DesignLensTheme.CharcoalButton : DesignLensTheme.CardSurface,
                    active ? DesignLensTheme.LightText : DesignLensTheme.CharcoalText,
                    () =>
                    {
                        _selectedCategory = c;
                        BuildCategoryChips();
                        RefreshList();
                    },
                    20,
                    54f,
                    true);
                UIComponentFactory.SetPreferredSize(chip, Mathf.Max(110f, label.Length * 16f + 42f), 54f);
            }
        }

        public void OnShow()
        {
            RefreshList();
        }

        public void OnHide()
        {
            if (_detailOverlay != null) _detailOverlay.SetActive(false);
        }

        private void RefreshList()
        {
            UIComponentFactory.ClearChildren(_itemsContainer);
            List<FurnitureItem> results = _catalogue.Query(
                _searchInput != null ? _searchInput.text : string.Empty,
                _selectedCategory,
                _selectedStyle,
                string.Empty,
                _selectedMaterial,
                _maxWidthFilter,
                _sortMode);

            _resultCountText.text = $"{results.Count} item(s)";
            MeasurementUnit unit = _measurements.CurrentRoom.preferredUnit;

            if (results.Count == 0)
            {
                Image emptyCard = UIComponentFactory.CreateCard("Empty", _itemsContainer, DesignLensTheme.SoftCream, false, true);
                VerticalLayoutGroup ev = emptyCard.gameObject.AddComponent<VerticalLayoutGroup>();
                ev.padding = new RectOffset(28, 28, 36, 36);
                ev.spacing = 12f;
                Text msg = UIComponentFactory.CreateText("Msg", emptyCard.transform, "No furniture matches your current filters.\nTry clearing search or choosing another category.", 22, DesignLensTheme.SecondaryText, FontStyle.Normal, TextAnchor.MiddleCenter);
                UIComponentFactory.SetPreferredHeight(msg, 72f);
                return;
            }

            for (int i = 0; i < results.Count; i++)
            {
                FurnitureItem item = results[i];
                CreateProductCard(item, unit);
            }
        }

        private void CreateProductCard(FurnitureItem item, MeasurementUnit unit)
        {
            Image card = UIComponentFactory.CreateCard("Item_" + item.id, _itemsContainer, DesignLensTheme.CardSurface, true, true);
            HorizontalLayoutGroup hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(18, 18, 18, 18);
            hlg.spacing = 18f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.childAlignment = TextAnchor.MiddleLeft;

            Image thumbBox = UIComponentFactory.CreatePanel("Thumb", card.transform, DesignLensTheme.SoftCream, DesignLensTheme.RoundedCardSprite, true);
            UIComponentFactory.SetPreferredSize(thumbBox, 152f, 152f);
            Sprite sp = _assetLoader.LoadThumbnail(item);
            if (sp != null)
            {
                Image img = UIComponentFactory.CreatePanel("Img", thumbBox.transform, Color.white, sp, false);
                img.preserveAspect = true;
                UIComponentFactory.Stretch(img.rectTransform, 8f, 8f, 8f, 8f);
            }
            else
            {
                Text ph = UIComponentFactory.CreateText("Ph", thumbBox.transform, item.category.ToString(), 18, DesignLensTheme.TaupeAccent, FontStyle.Bold, TextAnchor.MiddleCenter);
                UIComponentFactory.Stretch(ph.rectTransform);
            }

            VerticalLayoutGroup info = UIComponentFactory.AddColumn(card.transform, "Info", 6f, new RectOffset(0, 0, 2, 2));
            info.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Text name = UIComponentFactory.CreateText("Name", info.transform, item.displayName, 25, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(name, 32f);

            Text meta = UIComponentFactory.CreateText("Meta", info.transform, $"{item.category}  •  {item.style}  •  {item.primaryMaterial}", 18, DesignLensTheme.TaupeAccent, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(meta, 26f);

            string dimsStr = UnitConverter.FormatDimensions(item.widthMetres, item.depthMetres, item.heightMetres, unit);
            Text dims = UIComponentFactory.CreateText("Dims", info.transform, $"Size: {dimsStr}  ({item.anchorType})", 19, DesignLensTheme.SecondaryText);
            UIComponentFactory.SetPreferredHeight(dims, 26f);

            HorizontalLayoutGroup actions = UIComponentFactory.AddRow(info.transform, "Actions", 10f, 54f);
            FurnitureItem captured = item;
            UIComponentFactory.CreateOutlineButton("DetailsBtn", actions.transform, "Details", () => ShowDetail(captured), 20, 52f);
            UIComponentFactory.CreateButton("SelectARBtn", actions.transform, "Select for AR", DesignLensTheme.SuccessGreen, DesignLensTheme.LightText, () =>
            {
                _studio.SelectFurnitureForPlacement(captured);
                _nav.NavigateTo(AppScreen.ARStudio);
            }, 20, 52f);
        }

        private void BuildDetailModal(Transform parent)
        {
            Image dim = UIComponentFactory.CreatePanel("DetailOverlay", parent, DesignLensTheme.OverlayBackdrop);
            UIComponentFactory.Stretch(dim.rectTransform);
            _detailOverlay = dim.gameObject;

            Image card = UIComponentFactory.CreateCard("DetailCard", dim.transform, DesignLensTheme.IvoryBackground, true, true);
            card.rectTransform.anchorMin = new Vector2(0.06f, 0.5f);
            card.rectTransform.anchorMax = new Vector2(0.94f, 0.5f);
            card.rectTransform.sizeDelta = new Vector2(0f, 880f);

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(32, 32, 28, 28);
            vlg.spacing = 14f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            Image previewBox = UIComponentFactory.CreatePanel("PreviewBox", card.transform, DesignLensTheme.SoftCream, DesignLensTheme.RoundedCardSprite, true);
            UIComponentFactory.SetPreferredHeight(previewBox, 300f);
            _detailImage = UIComponentFactory.CreatePanel("DetailImg", previewBox.transform, Color.white, null, false);
            _detailImage.preserveAspect = true;
            UIComponentFactory.Stretch(_detailImage.rectTransform, 14f, 14f, 14f, 14f);
            _detailFallbackText = UIComponentFactory.CreateText("Fallback", previewBox.transform, "3D Preview Ready in AR", 24, DesignLensTheme.TaupeAccent, FontStyle.Bold, TextAnchor.MiddleCenter);
            UIComponentFactory.Stretch(_detailFallbackText.rectTransform);

            _detailName = UIComponentFactory.CreateText("Name", card.transform, "", 32, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(_detailName, 44f);
            _detailMeta = UIComponentFactory.CreateText("Meta", card.transform, "", 20, DesignLensTheme.TaupeAccent, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(_detailMeta, 28f);
            _detailDims = UIComponentFactory.CreateText("Dims", card.transform, "", 22, DesignLensTheme.CharcoalText);
            UIComponentFactory.SetPreferredHeight(_detailDims, 34f);
            _detailDesc = UIComponentFactory.CreateText("Desc", card.transform, "", 20, DesignLensTheme.SecondaryText);
            UIComponentFactory.SetPreferredHeight(_detailDesc, 92f);
            _detailExtras = UIComponentFactory.CreateText("Extras", card.transform, "", 19, DesignLensTheme.SecondaryText);
            UIComponentFactory.SetPreferredHeight(_detailExtras, 74f);

            HorizontalLayoutGroup btnRow = UIComponentFactory.AddRow(card.transform, "Btns", 14f, 76f);
            UIComponentFactory.CreateOutlineButton("CloseBtn", btnRow.transform, "Close", () => _detailOverlay.SetActive(false), 23, 74f);
            UIComponentFactory.CreateButton("PlaceBtn", btnRow.transform, "Select for AR Placement", DesignLensTheme.CharcoalButton, DesignLensTheme.LightText, () =>
            {
                if (_selectedDetailItem != null)
                {
                    _detailOverlay.SetActive(false);
                    _studio.SelectFurnitureForPlacement(_selectedDetailItem);
                    _nav.NavigateTo(AppScreen.ARStudio);
                }
            }, 22, 74f);

            _detailOverlay.SetActive(false);
        }

        private void ShowDetail(FurnitureItem item)
        {
            _selectedDetailItem = item;
            MeasurementUnit unit = _measurements.CurrentRoom.preferredUnit;

            Sprite sp = _assetLoader.LoadThumbnail(item);
            _detailImage.sprite = sp;
            _detailImage.enabled = sp != null;
            _detailFallbackText.enabled = sp == null;

            _detailName.text = item.displayName;
            _detailMeta.text = $"{item.category}  •  {item.style}  •  Anchor: {item.anchorType}";
            _detailDims.text = "True Scale: " + UnitConverter.FormatDimensions(item.widthMetres, item.depthMetres, item.heightMetres, unit);
            _detailDesc.text = string.IsNullOrWhiteSpace(item.description) ? "Optimized true-to-scale 3D interior furniture model." : item.description;

            string colors = item.availableColorNames != null && item.availableColorNames.Count > 0
                ? string.Join(", ", item.availableColorNames)
                : item.primaryColor;
            string priceStr = item.hasPriceInfo ? $"\nPrice: {item.currencySymbol}{item.priceAmount:N0}" : "";
            string mfgStr = !string.IsNullOrWhiteSpace(item.manufacturer) ? $"  •  Brand: {item.manufacturer}" : "";
            _detailExtras.text = $"ID: {item.id}{mfgStr}\nMaterial: {item.primaryMaterial}  •  Colours: {colors}{priceStr}";

            _detailOverlay.SetActive(true);
            _detailOverlay.transform.SetAsLastSibling();
        }
    }
}
