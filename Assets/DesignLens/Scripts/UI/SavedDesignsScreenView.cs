using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DesignLens.Data;
using DesignLens.SaveSystem;
using DesignLens.Utilities;

namespace DesignLens.UI
{
    /// <summary>
    /// Persistent Saved Designs &amp; Snapshots Comparison screen.
    /// Allows loading, duplicating, deleting full JSON designs, viewing captured layout
    /// snapshots (A/B/C), restoring layouts, renaming/deleting snapshots, and comparing two side-by-side.
    /// </summary>
    public class SavedDesignsScreenView : IScreenView
    {
        public AppScreen ScreenType => AppScreen.SavedDesigns;
        public GameObject Root { get; private set; }

        private readonly Canvas _hostCanvas;
        private readonly AppNavigationController _nav;
        private readonly DesignPersistenceManager _persistence;
        private readonly SnapshotManager _snapshots;

        private RectTransform _designsContainer;
        private RectTransform _snapshotsContainer;
        private GameObject _compareOverlay;
        private RawImage _compareLeftImg, _compareRightImg;
        private Text _compareLeftLbl, _compareRightLbl;
        private Texture2D _leftTex, _rightTex;

        private readonly List<SnapshotRecord> _selectedForCompare = new List<SnapshotRecord>();

        public SavedDesignsScreenView(
            Transform parent,
            Canvas hostCanvas,
            AppNavigationController nav,
            DesignPersistenceManager persistence,
            SnapshotManager snapshots)
        {
            _hostCanvas = hostCanvas;
            _nav = nav;
            _persistence = persistence;
            _snapshots = snapshots;
            BuildUI(parent);
            BuildCompareOverlay(parent);
        }

        private void BuildUI(Transform parent)
        {
            Image bg = UIComponentFactory.CreatePanel("Screen_Saved", parent, DesignLensTheme.IvoryBackground);
            UIComponentFactory.Stretch(bg.rectTransform, 0f, 118f, 0f, 0f);
            Root = bg.gameObject;

            RectTransform content = UIComponentFactory.CreateVerticalScrollView("SavedScroll", Root.transform, out _, 20f, new RectOffset(28, 28, 30, 50));
            UIComponentFactory.Stretch(content.parent.parent as RectTransform);

            HorizontalLayoutGroup hdr = UIComponentFactory.AddRow(content, "Header", 12f, 58f);
            Text title = UIComponentFactory.CreateText("Title", hdr.transform, "Saved Designs", 34, DesignLensTheme.CharcoalText, FontStyle.Bold);
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button saveNow = UIComponentFactory.CreateButton("SaveNow", hdr.transform, "Save Current", DesignLensTheme.SuccessGreen, DesignLensTheme.LightText, () =>
            {
                string nm = _persistence.ActiveDesign != null ? _persistence.ActiveDesign.designName : "Room Design";
                _persistence.SaveCurrentDesign(nm, out _);
                RefreshAll();
            }, 19, 52f);
            UIComponentFactory.SetPreferredSize(saveNow, 190f, 52f);

            Text dLbl = UIComponentFactory.CreateText("DLbl", content, "Your Saved Room Configurations", 25, DesignLensTheme.CharcoalText, FontStyle.Bold);
            UIComponentFactory.SetPreferredHeight(dLbl, 34f);

            _designsContainer = UIComponentFactory.AddColumn(content, "DesignsList", 14f, new RectOffset(0, 0, 0, 6)).GetComponent<RectTransform>();

            // Snapshots comparison section
            HorizontalLayoutGroup sHdr = UIComponentFactory.AddRow(content, "SnapHdr", 12f, 50f);
            Text sLbl = UIComponentFactory.CreateText("SLbl", sHdr.transform, "Active Design Snapshots (A / B / C)", 24, DesignLensTheme.CharcoalText, FontStyle.Bold);
            sLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button snapBtn = UIComponentFactory.CreateOutlineButton("CapBtn", sHdr.transform, "+ Snapshot", () =>
            {
                _snapshots.CaptureSnapshot(string.Empty, "Snapshot captured", _hostCanvas, _ => RefreshAll());
            }, 18, 48f);
            UIComponentFactory.SetPreferredSize(snapBtn, 160f, 48f);

            _snapshotsContainer = UIComponentFactory.AddColumn(content, "SnapsList", 12f, new RectOffset(0, 0, 0, 12)).GetComponent<RectTransform>();
        }

        private void BuildCompareOverlay(Transform parent)
        {
            Image dim = UIComponentFactory.CreatePanel("CompareOverlay", parent, DesignLensTheme.OverlayBackdrop);
            UIComponentFactory.Stretch(dim.rectTransform);
            _compareOverlay = dim.gameObject;

            Image card = UIComponentFactory.CreateCard("CompareCard", dim.transform, DesignLensTheme.IvoryBackground, true, true);
            card.rectTransform.anchorMin = new Vector2(0.04f, 0.14f);
            card.rectTransform.anchorMax = new Vector2(0.96f, 0.86f);
            card.rectTransform.offsetMin = Vector2.zero;
            card.rectTransform.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(24, 24, 24, 24);
            vlg.spacing = 14f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            Text heading = UIComponentFactory.CreateText("Heading", card.transform, "Layout Comparison", 30, DesignLensTheme.CharcoalText, FontStyle.Bold, TextAnchor.MiddleCenter);
            UIComponentFactory.SetPreferredHeight(heading, 42f);

            HorizontalLayoutGroup imgs = UIComponentFactory.AddRow(card.transform, "Images", 14f, -1f);
            imgs.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            VerticalLayoutGroup colL = UIComponentFactory.AddColumn(imgs.transform, "ColL", 8f, new RectOffset(0, 0, 0, 0));
            RectTransform rtL = UIComponentFactory.CreateRect("ImgL", colL.transform);
            _compareLeftImg = rtL.gameObject.AddComponent<RawImage>();
            rtL.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            _compareLeftLbl = UIComponentFactory.CreateText("LblL", colL.transform, "Layout A", 20, DesignLensTheme.CharcoalText, FontStyle.Bold, TextAnchor.MiddleCenter);
            UIComponentFactory.SetPreferredHeight(_compareLeftLbl, 44f);

            VerticalLayoutGroup colR = UIComponentFactory.AddColumn(imgs.transform, "ColR", 8f, new RectOffset(0, 0, 0, 0));
            RectTransform rtR = UIComponentFactory.CreateRect("ImgR", colR.transform);
            _compareRightImg = rtR.gameObject.AddComponent<RawImage>();
            rtR.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            _compareRightLbl = UIComponentFactory.CreateText("LblR", colR.transform, "Layout B", 20, DesignLensTheme.CharcoalText, FontStyle.Bold, TextAnchor.MiddleCenter);
            UIComponentFactory.SetPreferredHeight(_compareRightLbl, 44f);

            UIComponentFactory.CreateButton("CloseCompare", card.transform, "Close Comparison", DesignLensTheme.CharcoalButton, DesignLensTheme.LightText, () =>
            {
                _compareOverlay.SetActive(false);
                ReleaseCompareTextures();
            }, 22, 68f);

            _compareOverlay.SetActive(false);
        }

        public void OnShow()
        {
            _selectedForCompare.Clear();
            RefreshAll();
        }

        public void OnHide()
        {
            ReleaseCompareTextures();
        }

        private void RefreshAll()
        {
            RefreshDesignsList();
            RefreshSnapshotsList();
        }

        private void RefreshDesignsList()
        {
            UIComponentFactory.ClearChildren(_designsContainer);
            List<DesignSummary> list = _persistence.GetSortedSummaries();

            if (list.Count == 0)
            {
                Image empty = UIComponentFactory.CreateCard("Empty", _designsContainer, DesignLensTheme.SoftCream, false, true);
                Text txt = UIComponentFactory.CreateText("Txt", empty.transform, "No saved designs yet. Open AR Studio and tap Save to store your room configuration.", 20, DesignLensTheme.SecondaryText, FontStyle.Normal, TextAnchor.MiddleCenter);
                UIComponentFactory.Stretch(txt.rectTransform, 24f, 24f, 24f, 24f);
                UIComponentFactory.SetPreferredHeight(empty, 118f);
                return;
            }

            for (int i = 0; i < list.Count; i++)
            {
                DesignSummary s = list[i];
                Image card = UIComponentFactory.CreateCard("Design_" + s.designId, _designsContainer, DesignLensTheme.CardSurface, true, true);
                VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.padding = new RectOffset(22, 22, 18, 18);
                vlg.spacing = 10f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;

                Text name = UIComponentFactory.CreateText("Name", vlg.transform, s.designName, 25, DesignLensTheme.CharcoalText, FontStyle.Bold);
                UIComponentFactory.SetPreferredHeight(name, 32f);

                Text meta = UIComponentFactory.CreateText("Meta", vlg.transform, $"{s.furnitureCount} furniture item(s)  •  {s.snapshotCount} snapshot(s)  •  Room {s.roomWidthMetres:0.0}×{s.roomLengthMetres:0.0} m", 18, DesignLensTheme.SecondaryText);
                UIComponentFactory.SetPreferredHeight(meta, 26f);

                string id = s.designId;
                string dName = s.designName;
                HorizontalLayoutGroup row = UIComponentFactory.AddRow(vlg.transform, "Actions", 10f, 54f);
                UIComponentFactory.CreateButton("Open", row.transform, "Open", DesignLensTheme.CharcoalButton, DesignLensTheme.LightText, () =>
                {
                    if (_persistence.LoadDesign(id, out _)) _nav.NavigateTo(AppScreen.ARStudio);
                }, 19, 52f);
                UIComponentFactory.CreateOutlineButton("Dup", row.transform, "Duplicate", () =>
                {
                    _persistence.DuplicateDesign(id, out _);
                    RefreshAll();
                }, 19, 52f);
                UIComponentFactory.CreateButton("Del", row.transform, "Delete", DesignLensTheme.ErrorRedSoft, DesignLensTheme.ErrorRed, () =>
                {
                    _nav.ShowConfirmation("Delete Design?", $"Permanently delete '{dName}' and its layout data?", "Delete", () =>
                    {
                        _persistence.DeleteDesign(id);
                        RefreshAll();
                    });
                }, 19, 52f);
            }
        }

        private void RefreshSnapshotsList()
        {
            UIComponentFactory.ClearChildren(_snapshotsContainer);
            DesignConfiguration active = _persistence.ActiveDesign;
            if (active == null || active.snapshots == null || active.snapshots.Count == 0)
            {
                Image empty = UIComponentFactory.CreateCard("SnapEmpty", _snapshotsContainer, DesignLensTheme.SoftCream, false, true);
                Text txt = UIComponentFactory.CreateText("Txt", empty.transform, "No snapshots yet. Tap + Snapshot to save Layout A, B, or C for side-by-side comparison.", 19, DesignLensTheme.SecondaryText, FontStyle.Normal, TextAnchor.MiddleCenter);
                UIComponentFactory.Stretch(txt.rectTransform, 22f, 20f, 22f, 20f);
                UIComponentFactory.SetPreferredHeight(empty, 102f);
                return;
            }

            for (int i = 0; i < active.snapshots.Count; i++)
            {
                SnapshotRecord rec = active.snapshots[i];
                bool chosen = _selectedForCompare.Contains(rec);

                Image card = UIComponentFactory.CreateCard("Snap_" + rec.snapshotId, _snapshotsContainer, chosen ? DesignLensTheme.SuccessGreenSoft : DesignLensTheme.CardSurface, false, true);
                VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.padding = new RectOffset(20, 20, 16, 16);
                vlg.spacing = 8f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;

                Text lbl = UIComponentFactory.CreateText("Lbl", vlg.transform, $"{rec.label}  •  {rec.furnitureCount} item(s)", 22, DesignLensTheme.CharcoalText, FontStyle.Bold);
                UIComponentFactory.SetPreferredHeight(lbl, 30f);

                SnapshotRecord captured = rec;
                HorizontalLayoutGroup row = UIComponentFactory.AddRow(vlg.transform, "SnapActions", 8f, 50f);
                UIComponentFactory.CreateOutlineButton("CmpBtn", row.transform, chosen ? "Selected" : "Compare", () =>
                {
                    if (_selectedForCompare.Contains(captured)) _selectedForCompare.Remove(captured);
                    else _selectedForCompare.Add(captured);

                    if (_selectedForCompare.Count == 2)
                    {
                        ShowComparison(_selectedForCompare[0], _selectedForCompare[1]);
                        _selectedForCompare.Clear();
                    }
                    RefreshSnapshotsList();
                }, 18, 48f);

                UIComponentFactory.CreateButton("RestoreBtn", row.transform, "Restore", DesignLensTheme.CharcoalButton, DesignLensTheme.LightText, () =>
                {
                    _snapshots.RestoreSnapshotLayout(captured.snapshotId);
                    _nav.NavigateTo(AppScreen.ARStudio);
                }, 18, 48f);

                UIComponentFactory.CreateButton("DelBtn", row.transform, "Delete", DesignLensTheme.ErrorRedSoft, DesignLensTheme.ErrorRed, () =>
                {
                    _snapshots.DeleteSnapshot(captured.snapshotId);
                    RefreshSnapshotsList();
                }, 18, 48f);
            }
        }

        private void ShowComparison(SnapshotRecord a, SnapshotRecord b)
        {
            ReleaseCompareTextures();
            _leftTex = SnapshotManager.LoadSnapshotTexture(a.imageFilePath);
            _rightTex = SnapshotManager.LoadSnapshotTexture(b.imageFilePath);
            _compareLeftImg.texture = _leftTex;
            _compareRightImg.texture = _rightTex;
            _compareLeftLbl.text = $"{a.label} ({a.furnitureCount} items)";
            _compareRightLbl.text = $"{b.label} ({b.furnitureCount} items)";
            _compareOverlay.SetActive(true);
            _compareOverlay.transform.SetAsLastSibling();
        }

        private void ReleaseCompareTextures()
        {
            if (_leftTex != null) { UnityEngine.Object.Destroy(_leftTex); _leftTex = null; }
            if (_rightTex != null) { UnityEngine.Object.Destroy(_rightTex); _rightTex = null; }
        }
    }
}
