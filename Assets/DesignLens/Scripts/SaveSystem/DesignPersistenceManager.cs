using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using DesignLens.Data;
using DesignLens.Furniture;
using DesignLens.Measurements;
using DesignLens.Utilities;

namespace DesignLens.SaveSystem
{
    /// <summary>
    /// JSON-based persistent storage manager storing full DesignConfiguration files
    /// (room specs, calibration, placed furniture transforms, scales, material choices,
    /// and snapshot references) inside Application.persistentDataPath/DesignLens/.
    /// </summary>
    public class DesignPersistenceManager : MonoBehaviour
    {
        [SerializeField] private FurnitureStudioManager studioManager;
        [SerializeField] private RoomMeasurementManager measurementManager;

        public DesignConfiguration ActiveDesign { get; private set; }
        public DesignIndex Index { get; private set; } = new DesignIndex();
        public string StorageDirectory => Path.Combine(Application.persistentDataPath, "DesignLens");
        public string DesignsDirectory => Path.Combine(StorageDirectory, "Designs");
        public string SnapshotsDirectory => Path.Combine(StorageDirectory, "Snapshots");
        private string IndexPath => Path.Combine(StorageDirectory, "index.json");

        public event Action OnDesignsListChanged;
        public event Action<DesignConfiguration> OnActiveDesignChanged;

        private void Awake()
        {
            if (studioManager == null) studioManager = FindObjectOfType<FurnitureStudioManager>(true);
            if (measurementManager == null) measurementManager = FindObjectOfType<RoomMeasurementManager>(true);
            EnsureDirectories();
            LoadIndex();
            ActiveDesign = DesignConfiguration.CreateNew("Modern Living Room");
        }

        public void BindReferences(FurnitureStudioManager studio, RoomMeasurementManager measurements)
        {
            studioManager = studio;
            measurementManager = measurements;
        }

        public void StartNewDesign(string name = "Untitled Space")
        {
            ActiveDesign = DesignConfiguration.CreateNew(name);
            measurementManager?.LoadRoom(ActiveDesign.room);
            studioManager?.ClearAllFurniture();
            OnActiveDesignChanged?.Invoke(ActiveDesign);
        }

        public bool SaveCurrentDesign(string designName, out string errorMessage)
        {
            errorMessage = string.Empty;
            try
            {
                EnsureDirectories();
                if (ActiveDesign == null) ActiveDesign = DesignConfiguration.CreateNew(designName);

                if (!string.IsNullOrWhiteSpace(designName))
                {
                    ActiveDesign.designName = designName.Trim();
                }

                if (measurementManager != null)
                {
                    ActiveDesign.room = measurementManager.CurrentRoom.Clone();
                }

                if (studioManager != null)
                {
                    ActiveDesign.placedObjects = studioManager.SerializeLayout();
                }

                ActiveDesign.Touch();

                string filePath = GetDesignFilePath(ActiveDesign.designId);
                string json = JsonUtility.ToJson(ActiveDesign, true);
                File.WriteAllText(filePath, json);

                UpsertSummary(ActiveDesign);
                Index.lastOpenedDesignId = ActiveDesign.designId;
                SaveIndex();

                OnDesignsListChanged?.Invoke();
                OnActiveDesignChanged?.Invoke(ActiveDesign);
                AppLogger.Info($"Saved '{ActiveDesign.designName}' ({ActiveDesign.placedObjects.Count} items).", true);
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = "Could not save design: " + ex.Message;
                AppLogger.Error(errorMessage, true);
                return false;
            }
        }

        public bool LoadDesign(string designId, out string errorMessage)
        {
            errorMessage = string.Empty;
            try
            {
                string filePath = GetDesignFilePath(designId);
                if (!File.Exists(filePath))
                {
                    errorMessage = "Saved design file was not found on disk.";
                    AppLogger.Error(errorMessage, true);
                    return false;
                }

                string json = File.ReadAllText(filePath);
                DesignConfiguration loaded = JsonUtility.FromJson<DesignConfiguration>(json);
                if (loaded == null)
                {
                    errorMessage = "Saved design file could not be parsed.";
                    AppLogger.Error(errorMessage, true);
                    return false;
                }

                ActiveDesign = loaded;
                if (ActiveDesign.room == null) ActiveDesign.room = new RoomData();
                ActiveDesign.room.EnsureDefaultWalls();

                measurementManager?.LoadRoom(ActiveDesign.room);
                studioManager?.RestoreLayout(ActiveDesign.placedObjects);

                Index.lastOpenedDesignId = ActiveDesign.designId;
                SaveIndex();

                OnActiveDesignChanged?.Invoke(ActiveDesign);
                AppLogger.Info($"Opened '{ActiveDesign.designName}'.", true);
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = "Failed to open design: " + ex.Message;
                AppLogger.Error(errorMessage, true);
                return false;
            }
        }

        public bool LoadMostRecentDesign(out string errorMessage)
        {
            if (Index != null && !string.IsNullOrEmpty(Index.lastOpenedDesignId))
            {
                return LoadDesign(Index.lastOpenedDesignId, out errorMessage);
            }
            if (Index != null && Index.designs.Count > 0)
            {
                return LoadDesign(Index.designs[0].designId, out errorMessage);
            }
            errorMessage = "No saved designs yet.";
            return false;
        }

        public bool DuplicateDesign(string designId, out string errorMessage)
        {
            errorMessage = string.Empty;
            try
            {
                string srcPath = GetDesignFilePath(designId);
                if (!File.Exists(srcPath))
                {
                    errorMessage = "Design to duplicate was not found.";
                    return false;
                }

                string json = File.ReadAllText(srcPath);
                DesignConfiguration copy = JsonUtility.FromJson<DesignConfiguration>(json);
                copy.designId = Guid.NewGuid().ToString("N");
                copy.designName = copy.designName + " (Copy)";
                copy.createdAtIso = DateTime.UtcNow.ToString("o");
                copy.Touch();

                File.WriteAllText(GetDesignFilePath(copy.designId), JsonUtility.ToJson(copy, true));
                UpsertSummary(copy);
                SaveIndex();

                OnDesignsListChanged?.Invoke();
                AppLogger.Info($"Duplicated as '{copy.designName}'.", true);
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = "Failed to duplicate design: " + ex.Message;
                AppLogger.Error(errorMessage, true);
                return false;
            }
        }

        public bool DeleteDesign(string designId)
        {
            try
            {
                string filePath = GetDesignFilePath(designId);
                if (File.Exists(filePath)) File.Delete(filePath);

                Index.designs.RemoveAll(d => d != null && d.designId == designId);
                if (Index.lastOpenedDesignId == designId)
                {
                    Index.lastOpenedDesignId = Index.designs.Count > 0 ? Index.designs[0].designId : string.Empty;
                }
                SaveIndex();
                OnDesignsListChanged?.Invoke();
                AppLogger.Info("Deleted saved design.", true);
                return true;
            }
            catch (Exception ex)
            {
                AppLogger.Error("Failed to delete design: " + ex.Message, true);
                return false;
            }
        }

        public void SaveActiveMetadataOnly()
        {
            if (ActiveDesign == null) return;
            EnsureDirectories();
            ActiveDesign.Touch();
            File.WriteAllText(GetDesignFilePath(ActiveDesign.designId), JsonUtility.ToJson(ActiveDesign, true));
            UpsertSummary(ActiveDesign);
            SaveIndex();
            OnDesignsListChanged?.Invoke();
        }

        public List<DesignSummary> GetSortedSummaries()
        {
            List<DesignSummary> list = new List<DesignSummary>(Index.designs);
            list.Sort((a, b) => string.Compare(b.modifiedAtIso, a.modifiedAtIso, StringComparison.Ordinal));
            return list;
        }

        private void EnsureDirectories()
        {
            if (!Directory.Exists(StorageDirectory)) Directory.CreateDirectory(StorageDirectory);
            if (!Directory.Exists(DesignsDirectory)) Directory.CreateDirectory(DesignsDirectory);
            if (!Directory.Exists(SnapshotsDirectory)) Directory.CreateDirectory(SnapshotsDirectory);
        }

        private string GetDesignFilePath(string designId)
        {
            return Path.Combine(DesignsDirectory, designId + ".json");
        }

        private void LoadIndex()
        {
            try
            {
                if (File.Exists(IndexPath))
                {
                    string json = File.ReadAllText(IndexPath);
                    DesignIndex loaded = JsonUtility.FromJson<DesignIndex>(json);
                    if (loaded != null) Index = loaded;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[DesignLens] Failed to read design index: " + ex.Message);
                Index = new DesignIndex();
            }
        }

        private void SaveIndex()
        {
            File.WriteAllText(IndexPath, JsonUtility.ToJson(Index, true));
        }

        private void UpsertSummary(DesignConfiguration cfg)
        {
            Index.designs.RemoveAll(s => s != null && s.designId == cfg.designId);
            Index.designs.Insert(0, new DesignSummary
            {
                designId = cfg.designId,
                designName = cfg.designName,
                modifiedAtIso = cfg.modifiedAtIso,
                furnitureCount = cfg.placedObjects != null ? cfg.placedObjects.Count : 0,
                snapshotCount = cfg.snapshots != null ? cfg.snapshots.Count : 0,
                roomWidthMetres = cfg.room != null ? cfg.room.widthMetres : 0f,
                roomLengthMetres = cfg.room != null ? cfg.room.lengthMetres : 0f,
                thumbnailFilePath = cfg.thumbnailFilePath
            });
        }
    }
}
