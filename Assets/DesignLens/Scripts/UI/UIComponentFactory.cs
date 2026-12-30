using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using DesignLens.Utilities;

namespace DesignLens.UI
{
    /// <summary>
    /// Reusable UI builder helpers producing DesignLens's minimalist architectural
    /// look (warm ivory, crisp rounded cards, charcoal type, restrained shadows).
    /// Uses standard UnityEngine.UI components so zero external font imports are required.
    /// </summary>
    public static class UIComponentFactory
    {
        public static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        public static void Stretch(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static Image CreatePanel(string name, Transform parent, Color color, Sprite sprite = null, bool sliced = true)
        {
            RectTransform rt = CreateRect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            }
            return img;
        }

        public static Image CreateCard(string name, Transform parent, Color bgColor, bool addShadow = true, bool addBorder = true)
        {
            Image card = CreatePanel(name, parent, bgColor, DesignLensTheme.RoundedCardSprite, true);
            if (addBorder)
            {
                Outline outline = card.gameObject.AddComponent<Outline>();
                outline.effectColor = DesignLensTheme.BorderSubtle;
                outline.effectDistance = new Vector2(1f, -1f);
            }
            if (addShadow)
            {
                Shadow shadow = card.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.14f, 0.12f, 0.10f, 0.08f);
                shadow.effectDistance = new Vector2(0f, -4f);
            }
            return card;
        }

        public static Text CreateText(
            string name,
            Transform parent,
            string content,
            int fontSize,
            Color color,
            FontStyle style = FontStyle.Normal,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            RectTransform rt = CreateRect(name, parent);
            Text txt = rt.gameObject.AddComponent<Text>();
            txt.font = DesignLensTheme.DefaultFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.fontStyle = style;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.supportRichText = true;
            return txt;
        }

        public static Button CreateButton(
            string name,
            Transform parent,
            string label,
            Color bgColor,
            Color textColor,
            UnityAction onClick,
            int fontSize = 26,
            float height = 72f,
            bool pill = true)
        {
            Image bg = CreatePanel(name, parent, bgColor, pill ? DesignLensTheme.PillSprite : DesignLensTheme.RoundedCardSprite, true);
            Button btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;

            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.95f, 0.94f, 0.92f, 1f);
            cb.pressedColor = new Color(0.84f, 0.82f, 0.78f, 1f);
            cb.disabledColor = new Color(0.85f, 0.85f, 0.85f, 0.55f);
            btn.colors = cb;

            if (onClick != null) btn.onClick.AddListener(onClick);

            Text txt = CreateText("Label", bg.transform, label, fontSize, textColor, FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(txt.rectTransform, 14f, 4f, 14f, 4f);

            LayoutElement le = bg.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            return btn;
        }

        public static Button CreateOutlineButton(
            string name,
            Transform parent,
            string label,
            UnityAction onClick,
            int fontSize = 24,
            float height = 64f)
        {
            Button btn = CreateButton(name, parent, label, DesignLensTheme.CardSurface, DesignLensTheme.CharcoalText, onClick, fontSize, height, true);
            Outline outline = btn.gameObject.AddComponent<Outline>();
            outline.effectColor = DesignLensTheme.BeigeAccent;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return btn;
        }

        public static InputField CreateInputField(
            string name,
            Transform parent,
            string placeholder,
            string initialValue = "",
            InputField.ContentType contentType = InputField.ContentType.Standard,
            float height = 68f)
        {
            Image bg = CreatePanel(name, parent, DesignLensTheme.CardSurface, DesignLensTheme.RoundedCardSprite, true);
            Outline outline = bg.gameObject.AddComponent<Outline>();
            outline.effectColor = DesignLensTheme.BeigeAccent;
            outline.effectDistance = new Vector2(1.2f, -1.2f);

            InputField field = bg.gameObject.AddComponent<InputField>();
            field.contentType = contentType;
            field.targetGraphic = bg;

            Text ph = CreateText("Placeholder", bg.transform, placeholder, 24, DesignLensTheme.MutedText, FontStyle.Italic, TextAnchor.MiddleLeft);
            Stretch(ph.rectTransform, 18f, 6f, 18f, 6f);

            Text text = CreateText("Text", bg.transform, initialValue, 25, DesignLensTheme.CharcoalText, FontStyle.Normal, TextAnchor.MiddleLeft);
            Stretch(text.rectTransform, 18f, 6f, 18f, 6f);
            text.supportRichText = false;

            field.textComponent = text;
            field.placeholder = ph;
            field.text = initialValue ?? string.Empty;

            LayoutElement le = bg.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            return field;
        }

        public static Dropdown CreateDropdown(
            string name,
            Transform parent,
            List<string> options,
            UnityAction<int> onChanged,
            float height = 66f)
        {
            Image bg = CreatePanel(name, parent, DesignLensTheme.CardSurface, DesignLensTheme.RoundedCardSprite, true);
            Outline outline = bg.gameObject.AddComponent<Outline>();
            outline.effectColor = DesignLensTheme.BeigeAccent;
            outline.effectDistance = new Vector2(1.2f, -1.2f);

            Dropdown dd = bg.gameObject.AddComponent<Dropdown>();
            dd.targetGraphic = bg;

            Text caption = CreateText("Label", bg.transform, "", 24, DesignLensTheme.CharcoalText, FontStyle.Normal, TextAnchor.MiddleLeft);
            Stretch(caption.rectTransform, 18f, 4f, 44f, 4f);
            dd.captionText = caption;

            Text arrow = CreateText("Arrow", bg.transform, "▾", 26, DesignLensTheme.SecondaryText, FontStyle.Bold, TextAnchor.MiddleCenter);
            arrow.rectTransform.anchorMin = new Vector2(1f, 0f);
            arrow.rectTransform.anchorMax = new Vector2(1f, 1f);
            arrow.rectTransform.sizeDelta = new Vector2(44f, 0f);
            arrow.rectTransform.anchoredPosition = new Vector2(-22f, 0f);

            // Template
            RectTransform templateRt = CreateRect("Template", bg.transform);
            templateRt.anchorMin = new Vector2(0f, 0f);
            templateRt.anchorMax = new Vector2(1f, 0f);
            templateRt.pivot = new Vector2(0.5f, 1f);
            templateRt.anchoredPosition = new Vector2(0f, -4f);
            templateRt.sizeDelta = new Vector2(0f, 340f);
            Image templateImg = templateRt.gameObject.AddComponent<Image>();
            templateImg.color = DesignLensTheme.CardSurface;
            templateImg.sprite = DesignLensTheme.RoundedCardSprite;
            templateImg.type = Image.Type.Sliced;
            Shadow templateShadow = templateRt.gameObject.AddComponent<Shadow>();
            templateShadow.effectColor = new Color(0f, 0f, 0f, 0.16f);
            templateShadow.effectDistance = new Vector2(0f, -6f);

            ScrollRect sr = templateRt.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;

            RectTransform vp = CreateRect("Viewport", templateRt);
            Stretch(vp, 4f, 4f, 4f, 4f);
            vp.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            vp.gameObject.AddComponent<Image>().color = Color.white;
            sr.viewport = vp;

            RectTransform content = CreateRect("Content", vp);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, 64f);
            sr.content = content;

            RectTransform itemRt = CreateRect("Item", content);
            itemRt.anchorMin = new Vector2(0f, 0.5f);
            itemRt.anchorMax = new Vector2(1f, 0.5f);
            itemRt.sizeDelta = new Vector2(0f, 60f);
            Toggle itemToggle = itemRt.gameObject.AddComponent<Toggle>();
            Image itemBg = itemRt.gameObject.AddComponent<Image>();
            itemBg.color = DesignLensTheme.CardSurface;
            itemToggle.targetGraphic = itemBg;

            Image itemCheck = CreatePanel("Item Checkmark", itemRt, DesignLensTheme.SuccessGreenSoft);
            Stretch(itemCheck.rectTransform);
            itemToggle.graphic = itemCheck;

            Text itemLabel = CreateText("Item Label", itemRt, "Option", 24, DesignLensTheme.CharcoalText, FontStyle.Normal, TextAnchor.MiddleLeft);
            Stretch(itemLabel.rectTransform, 18f, 2f, 18f, 2f);

            dd.template = templateRt;
            dd.itemText = itemLabel;
            templateRt.gameObject.SetActive(false);

            dd.ClearOptions();
            if (options != null && options.Count > 0) dd.AddOptions(options);
            if (onChanged != null) dd.onValueChanged.AddListener(onChanged);

            LayoutElement le = bg.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            return dd;
        }

        public static Slider CreateSlider(
            string name,
            Transform parent,
            float min,
            float max,
            float value,
            UnityAction<float> onChanged,
            float height = 56f)
        {
            RectTransform rt = CreateRect(name, parent);
            Slider slider = rt.gameObject.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;

            Image bg = CreatePanel("Background", rt, DesignLensTheme.SoftCream, DesignLensTheme.PillSprite, true);
            bg.rectTransform.anchorMin = new Vector2(0f, 0.35f);
            bg.rectTransform.anchorMax = new Vector2(1f, 0.65f);
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;

            RectTransform fillArea = CreateRect("Fill Area", rt);
            fillArea.anchorMin = new Vector2(0f, 0.35f);
            fillArea.anchorMax = new Vector2(1f, 0.65f);
            fillArea.offsetMin = Vector2.zero;
            fillArea.offsetMax = Vector2.zero;

            Image fill = CreatePanel("Fill", fillArea, DesignLensTheme.SuccessGreen, DesignLensTheme.PillSprite, true);
            Stretch(fill.rectTransform);
            slider.fillRect = fill.rectTransform;

            RectTransform handleArea = CreateRect("Handle Slide Area", rt);
            Stretch(handleArea, 18f, 0f, 18f, 0f);
            Image handle = CreatePanel("Handle", handleArea, DesignLensTheme.CharcoalButton, DesignLensTheme.CircleSprite, false);
            handle.rectTransform.sizeDelta = new Vector2(38f, 38f);
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;

            slider.SetValueWithoutNotify(value);
            if (onChanged != null) slider.onValueChanged.AddListener(onChanged);

            LayoutElement le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            return slider;
        }

        public static RectTransform CreateVerticalScrollView(
            string name,
            Transform parent,
            out ScrollRect scrollRect,
            float spacing = 16f,
            RectOffset padding = null)
        {
            RectTransform root = CreateRect(name, parent);
            scrollRect = root.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.scrollSensitivity = 32f;

            RectTransform vp = CreateRect("Viewport", root);
            Stretch(vp);
            vp.gameObject.AddComponent<RectMask2D>();
            Image vpHit = vp.gameObject.AddComponent<Image>();
            vpHit.color = new Color(0f, 0f, 0f, 0.001f); // invisible raycast catcher
            scrollRect.viewport = vp;

            RectTransform content = CreateRect("Content", vp);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            VerticalLayoutGroup vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = spacing;
            vlg.padding = padding ?? new RectOffset(28, 28, 20, 40);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = content.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.content = content;
            return content;
        }

        public static RectTransform CreateHorizontalScrollView(
            string name,
            Transform parent,
            float spacing = 14f,
            RectOffset padding = null)
        {
            RectTransform root = CreateRect(name, parent);
            ScrollRect sr = root.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = true;
            sr.vertical = false;
            sr.movementType = ScrollRect.MovementType.Elastic;

            RectTransform vp = CreateRect("Viewport", root);
            Stretch(vp);
            vp.gameObject.AddComponent<RectMask2D>();
            Image vpHit = vp.gameObject.AddComponent<Image>();
            vpHit.color = new Color(0f, 0f, 0f, 0.001f);
            sr.viewport = vp;

            RectTransform content = CreateRect("Content", vp);
            content.anchorMin = new Vector2(0f, 0f);
            content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 0.5f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            HorizontalLayoutGroup hlg = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.padding = padding ?? new RectOffset(24, 24, 8, 8);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            ContentSizeFitter csf = content.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.content = content;
            return content;
        }

        public static HorizontalLayoutGroup AddRow(Transform parent, string name, float spacing = 12f, float preferredHeight = -1f)
        {
            RectTransform rt = CreateRect(name, parent);
            HorizontalLayoutGroup hlg = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = false;
            hlg.childAlignment = TextAnchor.MiddleCenter;

            if (preferredHeight > 0f)
            {
                LayoutElement le = rt.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = preferredHeight;
                le.minHeight = preferredHeight;
            }
            return hlg;
        }

        public static VerticalLayoutGroup AddColumn(Transform parent, string name, float spacing = 12f, RectOffset padding = null)
        {
            RectTransform rt = CreateRect(name, parent);
            VerticalLayoutGroup vlg = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = spacing;
            vlg.padding = padding ?? new RectOffset(20, 20, 20, 20);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            return vlg;
        }

        public static void SetPreferredHeight(Component c, float h)
        {
            LayoutElement le = c.gameObject.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = h;
            le.minHeight = h;
        }

        public static void SetPreferredSize(Component c, float w, float h)
        {
            LayoutElement le = c.gameObject.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            if (w >= 0f) { le.preferredWidth = w; le.minWidth = w; }
            if (h >= 0f) { le.preferredHeight = h; le.minHeight = h; }
        }

        public static void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
            }
        }
    }
}
