using System;
using System.Collections;
using System.IO;
using UnityEngine;
using DesignLens.Data;
using DesignLens.Furniture;
using DesignLens.Measurements;
using DesignLens.Utilities;

namespace DesignLens.SaveSystem
{
    /// <summary>
    /// Captures real PNG snapshots of room layouts (e.g., Layout A / B / C),
    /// stores layout copies alongside each image for side-by-side comparison,
    /// renaming, restoration, and deletion.
    /// </summary>
    public class SnapshotManager : MonoBehaviour
    {
        [SerializeField] private DesignPersistenceManager persistenceManager;
        [SerializeField] private FurnitureStudioManager studioManager;
        [SerializeField] private RoomMeasurementManager measurementManager;

        public event Action OnSnapshotsChanged;

        private void Awake()
        {
            if (persistenceManager == null) persistenceManager = FindObjectOfType<DesignPersistenceManager>(true);
            if (studioManager == null) studioManager = FindObjectOfType<FurnitureStudioManager>(true);
            if (measurementManager == null) measurementManager = FindObjectOfType<RoomMeasurementManager>(true);
        }

        public void BindReferences(
            DesignPersistenceManager persistence,
            FurnitureStudioManager studio,
            RoomMeasurementManager measurements)
        {
            persistenceManager = persistence;
            studioManager = studio;
            measurementManager = measurements;
        }

        public void CaptureSnapshot(string label, string notes, Canvas overlayToHideTemporarily = null, Action<SnapshotRecord> onComplete = null)
        {
            StartCoroutine(CaptureRoutine(label, notes, overlayToHideTemporarily, onComplete));
        }

        private IEnumerator CaptureRoutine(string label, string notes, Canvas overlayToHide, Action<SnapshotRecord> onComplete)
        {
            if (persistenceManager == null || persistenceManager.ActiveDesign == null)
            {
                AppLogger.Warn("Create or open a design before capturing snapshots.");
                yield break;
            }

            bool prevEnabled = overlayToHide != null && overlayToHide.enabled;
            if (overlayToHide != null) overlayToHide.enabled = false;

            yield return new WaitForEndOfFrame();

            string snapId = Guid.NewGuid().ToString("N");
            string fileName = $"snap_{snapId}.png";
            string fullPath = Path.Combine(persistenceManager.SnapshotsDirectory, fileName);

            Texture2D screenTex = null;
            try
            {
                if (!Directory.Exists(persistenceManager.SnapshotsDirectory))
                {
                    Directory.CreateDirectory(persistenceManager.SnapshotsDirectory);
                }

                screenTex = ScreenCapture.CaptureScreenshotAsTexture();
                if (screenTex != null)
                {
                    byte[] pngBytes = screenTex.EncodeToPNG();
                    File.WriteAllBytes(fullPath, pngBytes);
                }
            }
            catch (Exception ex)
            {
                AppLogger.Error("Failed to capture screenshot: " + ex.Message, true);
            }
            finally
            {
                if (screenTex != null) Destroy(screenTex);
                if (overlayToHide != null) overlayToHide.enabled = prevEnabled;
            }

            DesignConfiguration design = persistenceManager.ActiveDesign;
            int idx = design.snapshots != null ? design.snapshots.Count : 0;
            string defaultLabel = $"Layout {(char)('A' + (idx % 26))}";

            SnapshotRecord record = new SnapshotRecord
            {
                snapshotId = snapId,
                label = string.IsNullOrWhiteSpace(label) ? defaultLabel : label.Trim(),
                notes = notes ?? string.Empty,
                imageFilePath = fullPath,
                capturedAtIso = DateTime.UtcNow.ToString("o"),
                furnitureCount = studioManager != null ? studioManager.SerializeLayout().Count : 0,
                layoutSnapshot = studioManager != null ? studioManager.SerializeLayout() : new System.Collections.Generic.List<PlacedFurnitureData>(),
                roomFloorMaterialId = measurementManager != null ? measurementManager.CurrentRoom.floorMaterialId : string.Empty,
                roomWallMaterialId = measurementManager != null ? measurementManager.CurrentRoom.wallMaterialId : string.Empty
            };

            design.snapshots.Add(record);
            design.thumbnailFilePath = fullPath;
            persistenceManager.SaveActiveMetadataOnly();

            OnSnapshotsChanged?.Invoke();
            AppLogger.Info($"Captured snapshot '{record.label}'.", true);
            onComplete?.Invoke(record);
        }

        public bool RenameSnapshot(string snapshotId, string newLabel)
        {
            if (persistenceManager == null || persistenceManager.ActiveDesign == null) return false;
            SnapshotRecord rec = persistenceManager.ActiveDesign.snapshots.Find(s => s != null && s.snapshotId == snapshotId);
            if (rec == null || string.IsNullOrWhiteSpace(newLabel)) return false;

            rec.label = newLabel.Trim();
            persistenceManager.SaveActiveMetadataOnly();
            OnSnapshotsChanged?.Invoke();
            return true;
        }

        public bool DeleteSnapshot(string snapshotId)
        {
            if (persistenceManager == null || persistenceManager.ActiveDesign == null) return false;
            SnapshotRecord rec = persistenceManager.ActiveDesign.snapshots.Find(s => s != null && s.snapshotId == snapshotId);
            if (rec == null) return false;

            try
            {
                if (!string.IsNullOrEmpty(rec.imageFilePath) && File.Exists(rec.imageFilePath))
                {
                    File.Delete(rec.imageFilePath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[DesignLens] Could not delete snapshot image: " + ex.Message);
            }

            persistenceManager.ActiveDesign.snapshots.Remove(rec);
            persistenceManager.SaveActiveMetadataOnly();
            OnSnapshotsChanged?.Invoke();
            return true;
        }

        public void RestoreSnapshotLayout(string snapshotId)
        {
            if (persistenceManager == null || persistenceManager.ActiveDesign == null) return;
            SnapshotRecord rec = persistenceManager.ActiveDesign.snapshots.Find(s => s != null && s.snapshotId == snapshotId);
            if (rec == null) return;

            studioManager?.RestoreLayout(rec.layoutSnapshot);
            if (measurementManager != null)
            {
                if (!string.IsNullOrEmpty(rec.roomFloorMaterialId))
                    measurementManager.CurrentRoom.floorMaterialId = rec.roomFloorMaterialId;
                if (!string.IsNullOrEmpty(rec.roomWallMaterialId))
                    measurementManager.CurrentRoom.wallMaterialId = rec.roomWallMaterialId;
                measurementManager.NotifyRoomUpdated();
            }
            AppLogger.Info($"Restored layout '{rec.label}'.", true);
        }

        public static Texture2D LoadSnapshotTexture(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return null;
            try
            {
                byte[] bytes = File.ReadAllBytes(filePath);
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tex.LoadImage(bytes)) return tex;
                Destroy(tex);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[DesignLens] Failed to load snapshot texture: " + ex.Message);
            }
            return null;
        }
    }
}
