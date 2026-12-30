using System.Collections.Generic;
using UnityEngine;
using DesignLens.Data;
using DesignLens.Furniture;
using DesignLens.Utilities;

namespace DesignLens.Measurements
{
    /// <summary>
    /// Renders a clean architectural top-down 2D room blueprint directly into a Texture2D,
    /// displaying room perimeter, wall thickness, door swing openings, window bays,
    /// floor finish tint, and placed furniture footprints with validation status colours.
    /// </summary>
    public static class FloorPlanVisualizer
    {
        public static Texture2D RenderBlueprint(
            RoomData room,
            IReadOnlyList<PlacedFurnitureObject> placedObjects,
            int texWidth = 640,
            int texHeight = 420)
        {
            Texture2D tex = new Texture2D(texWidth, texHeight, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color bg = DesignLensTheme.SurfaceElevated;
            Color[] pixels = new Color[texWidth * texHeight];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;

            // Subtle architectural dot grid
            Color gridCol = DesignLensTheme.Hex("#E7E1D7");
            for (int y = 0; y < texHeight; y += 20)
            {
                for (int x = 0; x < texWidth; x += 20)
                {
                    pixels[y * texWidth + x] = gridCol;
                }
            }

            float roomW = room != null ? Mathf.Max(1.0f, room.widthMetres) : 4.0f;
            float roomL = room != null ? Mathf.Max(1.0f, room.lengthMetres) : 4.0f;

            float pad = 44f;
            float scale = Mathf.Min((texWidth - pad * 2f) / roomW, (texHeight - pad * 2f) / roomL);
            int drawW = Mathf.RoundToInt(roomW * scale);
            int drawH = Mathf.RoundToInt(roomL * scale);
            int originX = (texWidth - drawW) / 2;
            int originY = (texHeight - drawH) / 2;

            // Floor fill tinted by selected flooring
            Color floorBase = room != null ? room.floorTint.ToColor() : Color.white;
            Color floorFill = Color.Lerp(DesignLensTheme.Hex("#EFE8DC"), floorBase, 0.25f);
            FillRect(pixels, texWidth, texHeight, originX, originY, drawW, drawH, floorFill);

            // Outer walls
            Color wallCol = DesignLensTheme.CharcoalText;
            int wallT = 6;
            FillRect(pixels, texWidth, texHeight, originX - wallT, originY + drawH, drawW + wallT * 2, wallT, wallCol); // North
            FillRect(pixels, texWidth, texHeight, originX - wallT, originY - wallT, drawW + wallT * 2, wallT, wallCol); // South
            FillRect(pixels, texWidth, texHeight, originX - wallT, originY, wallT, drawH, wallCol); // West
            FillRect(pixels, texWidth, texHeight, originX + drawW, originY, wallT, drawH, wallCol); // East

            // Doors (amber clearance band + break in wall)
            if (room != null && room.doors != null)
            {
                Color doorBreak = DesignLensTheme.WarningAmber;
                Color doorClear = new Color(DesignLensTheme.WarningAmber.r, DesignLensTheme.WarningAmber.g, DesignLensTheme.WarningAmber.b, 0.22f);
                for (int i = 0; i < room.doors.Count; i++)
                {
                    DoorData d = room.doors[i];
                    int dw = Mathf.Max(6, Mathf.RoundToInt(d.widthMetres * scale));
                    int off = Mathf.RoundToInt(d.distanceFromCornerMetres * scale);
                    int clr = Mathf.Max(8, Mathf.RoundToInt(d.clearanceDepthMetres * scale));
                    DrawOpening(pixels, texWidth, texHeight, originX, originY, drawW, drawH, d.wallOrientation, off, dw, wallT, doorBreak, doorClear, clr);
                }
            }

            // Windows (sage/blue bay marker)
            if (room != null && room.windows != null)
            {
                Color winCol = DesignLensTheme.Hex("#5E8394");
                Color winClear = new Color(0.37f, 0.51f, 0.58f, 0.16f);
                for (int i = 0; i < room.windows.Count; i++)
                {
                    WindowData w = room.windows[i];
                    int ww = Mathf.Max(6, Mathf.RoundToInt(w.widthMetres * scale));
                    int off = Mathf.RoundToInt(w.distanceFromCornerMetres * scale);
                    DrawOpening(pixels, texWidth, texHeight, originX, originY, drawW, drawH, w.wallOrientation, off, ww, wallT, winCol, winClear, 10);
                }
            }

            // Placed furniture footprints
            if (placedObjects != null)
            {
                for (int i = 0; i < placedObjects.Count; i++)
                {
                    PlacedFurnitureObject f = placedObjects[i];
                    if (f == null || !f.gameObject.activeInHierarchy) continue;

                    Vector3 size = f.CurrentWorldDimensions;
                    Vector3 pos = f.transform.position;

                    int fw = Mathf.Max(8, Mathf.RoundToInt(size.x * scale));
                    int fd = Mathf.Max(8, Mathf.RoundToInt(size.z * scale));
                    int cx = originX + drawW / 2 + Mathf.RoundToInt(pos.x * scale);
                    int cy = originY + drawH / 2 + Mathf.RoundToInt(pos.z * scale);

                    Color statusCol = f.ValidationStatus == ValidationSeverity.Invalid
                        ? DesignLensTheme.ErrorRed
                        : f.ValidationStatus == ValidationSeverity.Warning
                            ? DesignLensTheme.WarningAmber
                            : DesignLensTheme.SuccessGreen;

                    Color fill = new Color(statusCol.r, statusCol.g, statusCol.b, 0.35f);
                    FillRect(pixels, texWidth, texHeight, cx - fw / 2, cy - fd / 2, fw, fd, fill);
                    DrawRectBorder(pixels, texWidth, texHeight, cx - fw / 2, cy - fd / 2, fw, fd, 2, statusCol);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private static void DrawOpening(
            Color[] pixels, int tw, int th,
            int ox, int oy, int dw, int dh,
            WallOrientation wall, int offsetPx, int spanPx, int wallT,
            Color barCol, Color clearanceCol, int clearancePx)
        {
            switch (wall)
            {
                case WallOrientation.North:
                    BlendRect(pixels, tw, th, ox + offsetPx, oy + dh - clearancePx, spanPx, clearancePx, clearanceCol);
                    FillRect(pixels, tw, th, ox + offsetPx, oy + dh, spanPx, wallT, barCol);
                    break;
                case WallOrientation.South:
                    BlendRect(pixels, tw, th, ox + offsetPx, oy, spanPx, clearancePx, clearanceCol);
                    FillRect(pixels, tw, th, ox + offsetPx, oy - wallT, spanPx, wallT, barCol);
                    break;
                case WallOrientation.East:
                    BlendRect(pixels, tw, th, ox + dw - clearancePx, oy + offsetPx, clearancePx, spanPx, clearanceCol);
                    FillRect(pixels, tw, th, ox + dw, oy + offsetPx, wallT, spanPx, barCol);
                    break;
                case WallOrientation.West:
                    BlendRect(pixels, tw, th, ox, oy + offsetPx, clearancePx, spanPx, clearanceCol);
                    FillRect(pixels, tw, th, ox - wallT, oy + offsetPx, wallT, spanPx, barCol);
                    break;
            }
        }

        private static void FillRect(Color[] pixels, int tw, int th, int x, int y, int w, int h, Color col)
        {
            int x0 = Mathf.Clamp(x, 0, tw - 1);
            int y0 = Mathf.Clamp(y, 0, th - 1);
            int x1 = Mathf.Clamp(x + w, 0, tw);
            int y1 = Mathf.Clamp(y + h, 0, th);
            for (int py = y0; py < y1; py++)
            {
                int row = py * tw;
                for (int px = x0; px < x1; px++) pixels[row + px] = col;
            }
        }

        private static void BlendRect(Color[] pixels, int tw, int th, int x, int y, int w, int h, Color col)
        {
            int x0 = Mathf.Clamp(x, 0, tw - 1);
            int y0 = Mathf.Clamp(y, 0, th - 1);
            int x1 = Mathf.Clamp(x + w, 0, tw);
            int y1 = Mathf.Clamp(y + h, 0, th);
            for (int py = y0; py < y1; py++)
            {
                int row = py * tw;
                for (int px = x0; px < x1; px++)
                {
                    pixels[row + px] = Color.Lerp(pixels[row + px], col, col.a);
                }
            }
        }

        private static void DrawRectBorder(Color[] pixels, int tw, int th, int x, int y, int w, int h, int thickness, Color col)
        {
            FillRect(pixels, tw, th, x, y + h - thickness, w, thickness, col);
            FillRect(pixels, tw, th, x, y, w, thickness, col);
            FillRect(pixels, tw, th, x, y, thickness, h, col);
            FillRect(pixels, tw, th, x + w - thickness, y, thickness, h, col);
        }
    }
}
