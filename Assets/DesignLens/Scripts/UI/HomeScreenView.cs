using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DesignLens.Catalogue;
using DesignLens.Data;
using DesignLens.Furniture;
using DesignLens.SaveSystem;
using DesignLens.Utilities;

namespace DesignLens.UI
{
    /// <summary>
    /// Branded DesignLens Home dashboard: architectural ivory layout, quick workflow
    /// actions, continue recent design, featured furniture cards, and curated room inspirations.
    /// </summary>
    public class HomeScreenView : IScreenView
    {
        public AppScreen ScreenType => AppScreen.Home;
        public GameObject Root { get; private set; }

        private readonly AppNavigationController _nav;
        private readonly CatalogueManager _catalogue;
        private readonly AssetLoader _assetLoader;
        private readonly FurnitureStudioManager _studio;
        private readonly DesignPersistenceManager _persistence;

        private RectTransform _featuredContainer;
        private Text _recentSummaryText;
        private Button _continueBtn;

        public HomeScreenView(
            Transform parent,
            AppNavigationController nav,
            CatalogueManager catalogue,
            AssetLoader assetLoader,
            FurnitureStudioManager studio,
            DesignPersistenceManager persistence)
        {
            _nav = nav;
            _catalogue = catalogue;
            _assetLoader = assetLoader;
            _studio = studio;
            _persistence = persistence;
            BuildUI(parent);
        }

        private void BuildUI(Transform parent)
        {
            Image bg = UIComponentFactory.CreatePanel("Screen_Home", parent, DesignLensTheme.IvoryBackground);
            UIComponentFactory.Stretch(bg.rectTransform, 0f, 118f, 0f, 0f);
            Root = bg.gameObject;

            RectTransform content = UIComponentFactory.CreateVerticalScrollView("HomeScroll", Root.transform, out _, 22f, new RectOffset(32, 32, 34, 48));
            UIComponentFactory.Stretch(content.parent.parent as RectTransform);

            // Brand header row
            HorizontalLayoutGroup brandRow = UIComponentFactory.AddRow(content, "BrandHeader", 16f, 92f);
            Image mark = UIComponentFactory.CreatePanel("LogoMark", brandRow.transform, DesignLensTheme.CharcoalButton, DesignLensTheme.RoundedCardSprite, true);
            UIComponentFactory.SetPreferredSize(mark, 78f, 78f);
            Text markTxt = UIComponentFactory.CreateText("LogoText", mark.transform, "DL", 32, DesignLensTheme.IvoryBackground, FontStyle.Bold, TextAnchor.MiddleCenter);
            UIComponentFactory.Stretch(markTxt.rectTransform);

            VerticalLayoutGroup titleCol = UIComponentFactory.AddColumn(brandRow.transform, "TitleCol", 2f, new RectOffset(4, 4, 0, 0));
            LayoutElement titleColLe = titleCol.gameObject.AddComponent<LayoutElement>();
            titleColLe.flexibleWidth = 1f;
            Text brandName = UIComponentFactory.CreateText("Brand", titleCol.transform, DesignLensTheme.AppName, 40, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(brandName, 48f);
            Text tagline = UIComponentFactory.CreateText("Tagline", titleCol.transform, DesignLensTheme.Tagline, 21, DesignLensTheme.SecondaryText, FontStyle.Italic);
            UIComponentFactory.SetPreferredHeight(tagline, 30f);

            Button settingsBtn = UIComponentFactory.CreateOutlineButton("SettingsBtn", brandRow.transform, "Settings", () => _nav.NavigateTo(AppScreen.SettingsHelp), 20, 62f);
            UIComponentFactory.SetPreferredSize(settingsBtn, 148f, 62f);

            // Hero welcome card
            Image hero = UIComponentFactory.CreateCard("HeroCard", content, DesignLensTheme.CharcoalButton, true, false);
            VerticalLayoutGroup heroVlg = hero.gameObject.AddComponent<VerticalLayoutGroup>();
            heroVlg.padding = new RectOffset(32, 32, 30, 30);
            heroVlg.spacing = 14f;
            heroVlg.childControlWidth = true;
            heroVlg.childControlHeight = true;
            heroVlg.childForceExpandWidth = true;
            heroVlg.childForceExpandHeight = false;

            Text heroEyebrow = UIComponentFactory.CreateText("Eyebrow", hero.transform, "AUGMENTED REALITY INTERIOR STUDIO", 18, DesignLensTheme.BeigeAccent, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(heroEyebrow, 26f);

            Text heroTitle = UIComponentFactory.CreateText("Title", hero.transform, "Design your room\nat true-to-scale.", 36, DesignLensTheme.LightText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(heroTitle, 94f);

            Text heroBody = UIComponentFactory.CreateText("Body", hero.transform, "Scan real floors & walls, verify clearances against doors and windows, customize finishes, and save complete layouts.", 21, DesignLensTheme.Hex("#DED7CD"));
            UIComponentFactory.SetPreferredHeight(heroBody, 64f);

            HorizontalLayoutGroup heroActions = UIComponentFactory.AddRow(hero.transform, "HeroActions", 14f, 76f);
            UIComponentFactory.CreateButton("StartNewBtn", heroActions.transform, "Start New Design", DesignLensTheme.SuccessGreen, DesignLensTheme.LightText, () =>
            {
                _persistence.StartNewDesign("New Room Design");
                _nav.NavigateTo(AppScreen.RoomScanner);
            }, 23, 74f);
            UIComponentFactory.CreateButton("ScanRoomBtn", heroActions.transform, "Scan Your Room", DesignLensTheme.IvoryBackground, DesignLensTheme.CharcoalText, () =>
            {
                _nav.NavigateTo(AppScreen.RoomScanner);
            }, 23, 74f);

            // Quick Actions Grid (2x2)
            Text quickHeader = UIComponentFactory.CreateText("QuickHeader", content, "Workspace", 28, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(quickHeader, 38f);

            HorizontalLayoutGroup row1 = UIComponentFactory.AddRow(content, "Row1", 16f, 112f);
            CreateQuickTile(row1.transform, "Browse Furniture", "True-scale 3D catalogue", () => _nav.NavigateTo(AppScreen.Catalogue));
            CreateQuickTile(row1.transform, "Room Measurements", "Walls, doors & calibration", () => _nav.NavigateTo(AppScreen.Measurements));

            HorizontalLayoutGroup row2 = UIComponentFactory.AddRow(content, "Row2", 16f, 112f);
            CreateQuickTile(row2.transform, "Materials & Finishes", "Fabrics, wood, paint & floors", () => _nav.NavigateTo(AppScreen.Customization));
            CreateQuickTile(row2.transform, "Saved Designs", "Reopen & compare snapshots", () => _nav.NavigateTo(AppScreen.SavedDesigns));

            // Continue Recent Design Card
            Image recentCard = UIComponentFactory.CreateCard("RecentCard", content, DesignLensTheme.SoftCream, false, true);
            VerticalLayoutGroup recentVlg = recentCard.gameObject.AddComponent<VerticalLayoutGroup>();
            recentVlg.padding = new RectOffset(26, 26, 22, 22);
            recentVlg.spacing = 10f;
            recentVlg.childControlWidth = true;
            recentVlg.childControlHeight = true;
            recentVlg.childForceExpandWidth = true;
            recentVlg.childForceExpandHeight = false;

            Text rTitle = UIComponentFactory.CreateText("RTitle", recentCard.transform, "Continue Recent Design", 24, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(rTitle, 32f);
            _recentSummaryText = UIComponentFactory.CreateText("RSummary", recentCard.transform, "No saved designs yet — save your first layout from the AR Studio.", 20, DesignLensTheme.SecondaryText);
            UIComponentFactory.SetPreferredHeight(_recentSummaryText, 44f);
            _continueBtn = UIComponentFactory.CreateOutlineButton("ContinueBtn", recentCard.transform, "Open Last Design", () =>
            {
                if (_persistence.LoadMostRecentDesign(out string err))
                {
                    _nav.NavigateTo(AppScreen.ARStudio);
                }
                else
                {
                    AppLogger.Info(err, true);
                }
            }, 22, 64f);

            // Featured Furniture
            HorizontalLayoutGroup featHeaderRow = UIComponentFactory.AddRow(content, "FeatHeaderRow", 12f, 42f);
            Text featTitle = UIComponentFactory.CreateText("FeatTitle", featHeaderRow.transform, "Featured Furniture", 28, DesignLensTheme.CharcoalText, FontStyle.Bold);
            featTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button viewAll = UIComponentFactory.CreateButton("ViewAll", featHeaderRow.transform, "View All", Color.clear, DesignLensTheme.TaupeAccent, () => _nav.NavigateTo(AppScreen.Catalogue), 22, 42f);
            UIComponentFactory.SetPreferredSize(viewAll, 130f, 42f);

            _featuredContainer = UIComponentFactory.CreateHorizontalScrollView("FeaturedScroll", content, 18f, new RectOffset(4, 4, 8, 8));
            UIComponentFactory.SetPreferredHeight(_featuredContainer.parent.parent, 320f);

            // Design Inspiration Section
            Text inspTitle = UIComponentFactory.CreateText("InspTitle", content, "Design Inspiration", 28, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(inspTitle, 38f);

            CreateInspirationCard(content, "Warm Minimalist Living", "Ivory linen sofa paired with natural oak flooring, soft greige walls, and generous 90 cm walking paths.", "#EFE9DE");
            CreateInspirationCard(content, "Scandinavian Reading Corner", "Sandstone armchair, walnut side table, and brass torchere lamp placed beside natural daylight windows.", "#E5ECE7");
            CreateInspirationCard(content, "Compact Urban Studio", "Balanced zoning with low-profile media console and wall-mounted mirror to maximize perceived space.", "#EAE4DC");
        }

        public void OnShow()
        {
            RefreshRecentCard();
            PopulateFeatured();
        }

        public void OnHide() { }

        private void RefreshRecentCard()
        {
            List<DesignSummary> list = _persistence.GetSortedSummaries();
            if (list.Count > 0)
            {
                DesignSummary s = list[0];
                _recentSummaryText.text = $"{s.designName}  •  {s.furnitureCount} item(s)  •  {s.roomWidthMetres:0.0} × {s.roomLengthMetres:0.0} m";
                _continueBtn.interactable = true;
            }
            else
            {
                _recentSummaryText.text = "No saved designs yet. Scan a room or browse furniture to begin.";
                _continueBtn.interactable = false;
            }
        }

        private void PopulateFeatured()
        {
            UIComponentFactory.ClearChildren(_featuredContainer);
            List<FurnitureItem> featured = _catalogue.GetFeaturedItems(6);
            for (int i = 0; i < featured.Count; i++)
            {
                FurnitureItem item = featured[i];
                Image card = UIComponentFactory.CreateCard("Feat_" + item.id, _featuredContainer, DesignLensTheme.CardSurface, true, true);
                UIComponentFactory.SetPreferredSize(card, 270f, 300f);

                VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.padding = new RectOffset(16, 16, 16, 16);
                vlg.spacing = 10f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;

                Image thumbBox = UIComponentFactory.CreatePanel("Thumb", card.transform, DesignLensTheme.SoftCream, DesignLensTheme.RoundedCardSprite, true);
                UIComponentFactory.SetPreferredHeight(thumbBox, 148f);
                Sprite sp = _assetLoader.LoadThumbnail(item);
                if (sp != null)
                {
                    Image preview = UIComponentFactory.CreatePanel("Img", thumbBox.transform, Color.white, sp, false);
                    preview.preserveAspect = true;
                    UIComponentFactory.Stretch(preview.rectTransform, 8f, 8f, 8f, 8f);
                }
                else
                {
                    Text ph = UIComponentFactory.CreateText("Ph", thumbBox.transform, item.category.ToString(), 20, DesignLensTheme.TaupeAccent, FontStyle.Bold, TextAnchor.MiddleCenter);
                    UIComponentFactory.Stretch(ph.rectTransform);
                }

                Text name = UIComponentFactory.CreateText("Name", card.transform, item.displayName, 21, DesignLensTheme.CharcoalText, FontStyle.Bold);
                UIComponentFactory.SetPreferredHeight(name, 30f);

                Text dims = UIComponentFactory.CreateText("Dims", card.transform, $"{item.widthMetres * 100f:0} × {item.depthMetres * 100f:0} × {item.heightMetres * 100f:0} cm", 18, DesignLensTheme.SecondaryText);
                UIComponentFactory.SetPreferredHeight(dims, 24f);

                FurnitureItem captured = item;
                UIComponentFactory.CreateButton("Place", card.transform, "Place in AR", DesignLensTheme.CharcoalButton, DesignLensTheme.LightText, () =>
                {
                    _studio.SelectFurnitureForPlacement(captured);
                    _nav.NavigateTo(AppScreen.ARStudio);
                }, 18, 48f);
            }
        }

        private void CreateQuickTile(Transform parent, string title, string subtitle, UnityEngine.Events.UnityAction onClick)
        {
            Image card = UIComponentFactory.CreateCard("Tile_" + title, parent, DesignLensTheme.CardSurface, true, true);
            Button btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = card;
            btn.onClick.AddListener(onClick);

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(22, 22, 18, 18);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            Text t = UIComponentFactory.CreateText("T", card.transform, title, 23, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(t, 30f);
            Text s = UIComponentFactory.CreateText("S", card.transform, subtitle, 18, DesignLensTheme.SecondaryText);
            UIComponentFactory.SetPreferredHeight(s, 36f);
        }

        private void CreateInspirationCard(Transform parent, string title, string body, string tintHex)
        {
            Image card = UIComponentFactory.CreateCard("Insp_" + title, parent, DesignLensTheme.Hex(tintHex), false, true);
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(24, 24, 20, 20);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            Text t = UIComponentFactory.CreateText("T", card.transform, title, 24, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(t, 30f);
            Text b = UIComponentFactory.CreateText("B", card.transform, body, 19, DesignLensTheme.SecondaryText);
            UIComponentFactory.SetPreferredHeight(b, 50f);

            UIComponentFactory.CreateOutlineButton("ExploreBtn", card.transform, "Browse Matching Furniture", () => _nav.NavigateTo(AppScreen.Catalogue), 20, 54f);
        }
    }
}
