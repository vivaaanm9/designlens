using UnityEngine;
using UnityEngine.UI;

namespace DesignLens.Utilities
{
    /// <summary>
    /// Central DesignLens brand palette, typography constants, spacing tokens,
    /// and procedurally generated rounded-card sprites for crisp mobile UI.
    /// Aesthetic: warm ivory, charcoal typography, muted beige/taupe, refined sage green.
    /// </summary>
    public static class DesignLensTheme
    {
        public const string AppName = "DesignLens";
        public const string Tagline = "Visualize Your Space Before You Design.";

        // Core brand palette
        public static readonly Color IvoryBackground = Hex("#F7F4EE");
        public static readonly Color SoftCream = Hex("#EFEAE0");
        public static readonly Color CardSurface = Hex("#FFFFFF");
        public static readonly Color SurfaceElevated = Hex("#FAF8F4");
        public static readonly Color OverlayBackdrop = new Color(0.10f, 0.09f, 0.08f, 0.56f);
        public static readonly Color GlassLight = new Color(0.97f, 0.96f, 0.93f, 0.92f);
        public static readonly Color GlassDark = new Color(0.14f, 0.13f, 0.12f, 0.80f);

        // Typography colours
        public static readonly Color CharcoalText = Hex("#232220");
        public static readonly Color SecondaryText = Hex("#625D56");
        public static readonly Color MutedText = Hex("#8F887E");
        public static readonly Color LightText = Hex("#FAF8F4");

        // Accent colours
        public static readonly Color TaupeAccent = Hex("#A9927D");
        public static readonly Color BeigeAccent = Hex("#D8CCC0");
        public static readonly Color CharcoalButton = Hex("#2B2927");
        public static readonly Color BorderSubtle = Hex("#E3DBD0");

        // Semantic AR & validation colours
        public static readonly Color SuccessGreen = Hex("#3F7A5C");
        public static readonly Color SuccessGreenSoft = new Color(0.25f, 0.48f, 0.36f, 0.18f);
        public static readonly Color WarningAmber = Hex("#B87A28");
        public static readonly Color WarningAmberSoft = new Color(0.72f, 0.48f, 0.16f, 0.18f);
        public static readonly Color ErrorRed = Hex("#A93F3B");
        public static readonly Color ErrorRedSoft = new Color(0.66f, 0.25f, 0.23f, 0.18f);

        // AR plane visualization colours
        public static readonly Color PlaneFillHorizontal = new Color(0.25f, 0.48f, 0.36f, 0.20f);
        public static readonly Color PlaneBorderHorizontal = new Color(0.25f, 0.48f, 0.36f, 0.72f);
        public static readonly Color PlaneFillVertical = new Color(0.66f, 0.57f, 0.49f, 0.18f);
        public static readonly Color PlaneBorderVertical = new Color(0.66f, 0.57f, 0.49f, 0.65f);

        // Layout spacing
        public const float PadSmall = 8f;
        public const float PadMedium = 16f;
        public const float PadLarge = 24f;
        public const float NavBarHeight = 84f;
        public const float TopBarHeight = 76f;

        private static Font _cachedFont;
        private static Sprite _roundedRectSprite;
        private static Sprite _roundedPillSprite;
        private static Sprite _circleSprite;

        /// <summary>
        /// Always returns a valid font in Unity 2021.3 without requiring TMP Essential Resources.
        /// </summary>
        public static Font DefaultFont
        {
            get
            {
                if (_cachedFont == null)
                {
                    _cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                    if (_cachedFont == null)
                    {
                        _cachedFont = Font.CreateDynamicFontFromOSFont("Arial", 16);
                    }
                }
                return _cachedFont;
            }
        }

        /// <summary>
        /// 9-sliced rounded rectangle sprite for premium cards and panels.
        /// </summary>
        public static Sprite RoundedCardSprite
        {
            get
            {
                if (_roundedRectSprite == null)
                {
                    _roundedRectSprite = CreateRoundedSprite(64, 64, 16, 16);
                }
                return _roundedRectSprite;
            }
        }

        /// <summary>
        /// 9-sliced pill sprite for chips, badges, and buttons.
        /// </summary>
        public static Sprite PillSprite
        {
            get
            {
                if (_roundedPillSprite == null)
                {
                    _roundedPillSprite = CreateRoundedSprite(64, 64, 28, 28);
                }
                return _roundedPillSprite;
            }
        }

        /// <summary>
        /// Circular sprite for colour swatches, dots, and floating icon buttons.
        /// </summary>
        public static Sprite CircleSprite
        {
            get
            {
                if (_circleSprite == null)
                {
                    _circleSprite = CreateRoundedSprite(64, 64, 32, 0);
                }
                return _circleSprite;
            }
        }

        public static Color Hex(string hex)
        {
            Color color;
            if (ColorUtility.TryParseHtmlString(hex, out color))
            {
                return color;
            }
            return Color.magenta;
        }

        /// <summary>
        /// Generates an anti-aliased rounded rectangle Texture2D + Sprite once at runtime.
        /// </summary>
        private static Sprite CreateRoundedSprite(int width, int height, int radius, int sliceBorder)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.ARGB32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[width * height];
            float r = Mathf.Min(radius, Mathf.Min(width, height) * 0.5f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;

                    float cx = Mathf.Clamp(px, r, width - r);
                    float cy = Mathf.Clamp(py, r, height - r);

                    float dx = px - cx;
                    float dy = py - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    float alpha = 1f - Mathf.Clamp01(dist - (r - 1.0f));
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            Vector4 border = sliceBorder > 0
                ? new Vector4(sliceBorder, sliceBorder, sliceBorder, sliceBorder)
                : Vector4.zero;

            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }
    }
}
