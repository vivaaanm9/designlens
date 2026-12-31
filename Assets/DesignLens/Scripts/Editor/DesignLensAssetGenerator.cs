#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using DesignLens.Utilities;

namespace DesignLens.Editor
{
    /// <summary>
    /// Generates crisp, high-resolution DesignLens branded app icons (1024x1024)
    /// and a portrait warm-ivory launch screen (1242x2688), then assigns them
    /// automatically to both Android and iOS PlayerSettings.
    /// </summary>
    public static class DesignLensAssetGenerator
    {
        private const string BrandingFolder = "Assets/DesignLens/UI/Branding";
        private const string IconPath = BrandingFolder + "/DesignLens_Icon_1024.png";
        private const string LaunchPath = BrandingFolder + "/DesignLens_Launch_Portrait.png";

        [MenuItem("DesignLens/Generate App Icons & Launch Screen", false, 3)]
        public static void GenerateAndAssignBranding()
        {
            EnsureFolder(BrandingFolder);

            CreateAppIconTexture(IconPath, 1024);
            CreateLaunchScreenTexture(LaunchPath, 1242, 2688);

            AssetDatabase.Refresh();

            ConfigureTextureImport(IconPath, true, 1024);
            ConfigureTextureImport(LaunchPath, false, 2048);

            Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            Texture2D launchTex = AssetDatabase.LoadAssetAtPath<Texture2D>(LaunchPath);

            if (iconTex != null)
            {
                // Shared default icon
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { iconTex });

                // Fill all Android & iOS icon slots cleanly
                AssignAllIconSlots(BuildTargetGroup.Android, iconTex);
                AssignAllIconSlots(BuildTargetGroup.iOS, iconTex);
            }

            if (launchTex != null)
            {
                // Set branded iOS launch screen properties safely via SerializedObject on ProjectSettings
                // (avoids Unity minor-version property-name differences on PlayerSettings.iOS).
                var settingsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
                if (settingsAssets != null && settingsAssets.Length > 0)
                {
                    SerializedObject so = new SerializedObject(settingsAssets[0]);
                    SetIntProp(so, "iOSLaunchScreenType", 2); // ImageAndBackgroundRelative
                    SetObjProp(so, "iOSLaunchScreenPortrait", launchTex);
                    SetIntProp(so, "iOSLaunchScreeniPadType", 2);
                    SetObjProp(so, "iOSLaunchScreeniPadImage", launchTex);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[DesignLens] Generated and assigned Android & iOS app icons and launch screen.");
        }

        private static void SetIntProp(SerializedObject so, string propName, int value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null) prop.intValue = value;
        }

        private static void SetObjProp(SerializedObject so, string propName, Object obj)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null) prop.objectReferenceValue = obj;
        }

        private static void AssignAllIconSlots(BuildTargetGroup group, Texture2D iconTex)
        {
            int[] sizes = PlayerSettings.GetIconSizesForTargetGroup(group);
            if (sizes == null || sizes.Length == 0) return;

            Texture2D[] icons = new Texture2D[sizes.Length];
            for (int i = 0; i < icons.Length; i++) icons[i] = iconTex;
            PlayerSettings.SetIconsForTargetGroup(group, icons);
        }

        private static void CreateAppIconTexture(string outputPath, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color bg = DesignLensTheme.CharcoalButton;
            Color accent = DesignLensTheme.TaupeAccent;
            Color ivory = DesignLensTheme.IvoryBackground;
            Color green = DesignLensTheme.SuccessGreen;

            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;

            // Subtle architectural frame
            int pad = Mathf.RoundToInt(size * 0.14f);
            int thick = Mathf.RoundToInt(size * 0.032f);
            DrawRectOutline(pixels, size, size, pad, pad, size - pad * 2, size - pad * 2, thick, accent);

            // Minimal geometric sofa/room corner monogram + sage AR anchor dot
            int cx = size / 2;
            int cy = size / 2;

            // Vertical lens stem & horizontal floor line
            FillRect(pixels, size, size, cx - Mathf.RoundToInt(size * 0.22f), cy - Mathf.RoundToInt(size * 0.16f), Mathf.RoundToInt(size * 0.44f), thick * 2, ivory);
            FillRect(pixels, size, size, cx - Mathf.RoundToInt(size * 0.22f), cy - Mathf.RoundToInt(size * 0.16f), thick * 2, Mathf.RoundToInt(size * 0.34f), ivory);
            DrawCircleOutline(pixels, size, size, cx + Mathf.RoundToInt(size * 0.04f), cy + Mathf.RoundToInt(size * 0.04f), Mathf.RoundToInt(size * 0.18f), thick * 1.6f, ivory);

            // Signature sage AR detection dot
            FillCircle(pixels, size, size, cx + Mathf.RoundToInt(size * 0.22f), cy + Mathf.RoundToInt(size * 0.22f), Mathf.RoundToInt(size * 0.055f), green);

            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(outputPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void CreateLaunchScreenTexture(string outputPath, int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color bg = DesignLensTheme.IvoryBackground;
            Color charcoal = DesignLensTheme.CharcoalButton;
            Color taupe = DesignLensTheme.TaupeAccent;
            Color green = DesignLensTheme.SuccessGreen;

            Color[] pixels = new Color[w * h];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;

            int cx = w / 2;
            int cy = h / 2;
            int badge = 320;
            FillRect(pixels, w, h, cx - badge / 2, cy - badge / 2, badge, badge, charcoal);
            DrawRectOutline(pixels, w, h, cx - badge / 2 + 28, cy - badge / 2 + 28, badge - 56, badge - 56, 10, taupe);
            DrawCircleOutline(pixels, w, h, cx + 10, cy + 10, 62, 16, bg);
            FillCircle(pixels, w, h, cx + 76, cy + 76, 18, green);

            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(outputPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void ConfigureTextureImport(string path, bool noAlpha, int maxSize)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.maxTextureSize = maxSize;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = !noAlpha;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace("\\", "/");
            string name = Path.GetFileName(folder);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
            {
                EnsureFolder(parent);
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static void FillRect(Color[] p, int tw, int th, int x, int y, int w, int h, Color c)
        {
            int x0 = Mathf.Clamp(x, 0, tw), x1 = Mathf.Clamp(x + w, 0, tw);
            int y0 = Mathf.Clamp(y, 0, th), y1 = Mathf.Clamp(y + h, 0, th);
            for (int py = y0; py < y1; py++)
                for (int px = x0; px < x1; px++)
                    p[py * tw + px] = c;
        }

        private static void DrawRectOutline(Color[] p, int tw, int th, int x, int y, int w, int h, int t, Color c)
        {
            FillRect(p, tw, th, x, y, w, t, c);
            FillRect(p, tw, th, x, y + h - t, w, t, c);
            FillRect(p, tw, th, x, y, t, h, c);
            FillRect(p, tw, th, x + w - t, y, t, h, c);
        }

        private static void FillCircle(Color[] p, int tw, int th, int cx, int cy, int r, Color c)
        {
            int r2 = r * r;
            for (int y = cy - r; y <= cy + r; y++)
            {
                if (y < 0 || y >= th) continue;
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x < 0 || x >= tw) continue;
                    int dx = x - cx, dy = y - cy;
                    if (dx * dx + dy * dy <= r2) p[y * tw + x] = c;
                }
            }
        }

        private static void DrawCircleOutline(Color[] p, int tw, int th, int cx, int cy, int r, float thick, Color c)
        {
            float half = thick * 0.5f;
            int outer = Mathf.CeilToInt(r + half + 1f);
            for (int y = cy - outer; y <= cy + outer; y++)
            {
                if (y < 0 || y >= th) continue;
                for (int x = cx - outer; x <= cx + outer; x++)
                {
                    if (x < 0 || x >= tw) continue;
                    float dist = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    if (Mathf.Abs(dist - r) <= half) p[y * tw + x] = c;
                }
            }
        }
    }
}
#endif
