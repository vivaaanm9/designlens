using System;
using System.Collections.Generic;
using UnityEngine;

namespace DesignLens.Data
{
    [Serializable]
    public class MaterialSelectionEntry
    {
        public int rendererIndex;
        public int materialSlotIndex;
        public string materialId;
        public SerializableColor tintColor = new SerializableColor(Color.white);
    }

    /// <summary>
    /// Complete serializable state of a placed furniture object so designs can be
    /// reconstructed faithfully across app restarts.
    /// </summary>
    [Serializable]
    public class PlacedFurnitureData
    {
        public string instanceId;
        public string furnitureId;
        public string displayName;
        public AnchorType anchorType = AnchorType.Floor;

        public SerializableVector3 position;
        public SerializableVector3 eulerRotation;
        public float userScaleFactor = 1.0f;

        // Real-world dimensions at scale factor 1.0 (metres)
        public SerializableVector3 baseDimensionsMetres;

        public string primaryMaterialId;
        public SerializableColor primaryTint = new SerializableColor(Color.white);
        public List<MaterialSelectionEntry> materialOverrides = new List<MaterialSelectionEntry>();
        public bool isLocked;

        public PlacedFurnitureData Clone()
        {
            string json = JsonUtility.ToJson(this);
            return JsonUtility.FromJson<PlacedFurnitureData>(json);
        }
    }

    /// <summary>
    /// Snapshot record allowing users to save and compare Layout A / B / C alternatives.
    /// </summary>
    [Serializable]
    public class SnapshotRecord
    {
        public string snapshotId;
        public string label;
        public string notes;
        public string imageFilePath;
        public string capturedAtIso;
        public int furnitureCount;
        public List<PlacedFurnitureData> layoutSnapshot = new List<PlacedFurnitureData>();
        public string roomFloorMaterialId;
        public string roomWallMaterialId;
    }

    /// <summary>
    /// Top-level persistent design configuration stored as JSON in Application.persistentDataPath.
    /// </summary>
    [Serializable]
    public class DesignConfiguration
    {
        public string designId;
        public string designName = "Untitled Space";
        public string createdAtIso;
        public string modifiedAtIso;
        public string thumbnailFilePath;
        public RoomData room = new RoomData();
        public List<PlacedFurnitureData> placedObjects = new List<PlacedFurnitureData>();
        public List<SnapshotRecord> snapshots = new List<SnapshotRecord>();

        public static DesignConfiguration CreateNew(string name = "Untitled Space")
        {
            string now = DateTime.UtcNow.ToString("o");
            var config = new DesignConfiguration
            {
                designId = Guid.NewGuid().ToString("N"),
                designName = string.IsNullOrWhiteSpace(name) ? "Untitled Space" : name.Trim(),
                createdAtIso = now,
                modifiedAtIso = now,
                room = new RoomData()
            };
            config.room.EnsureDefaultWalls();
            return config;
        }

        public void Touch()
        {
            modifiedAtIso = DateTime.UtcNow.ToString("o");
        }
    }

    /// <summary>
    /// Lightweight wrapper used by JsonUtility to serialize lists cleanly.
    /// </summary>
    [Serializable]
    public class DesignIndex
    {
        public string lastOpenedDesignId;
        public List<DesignSummary> designs = new List<DesignSummary>();
    }

    [Serializable]
    public class DesignSummary
    {
        public string designId;
        public string designName;
        public string modifiedAtIso;
        public int furnitureCount;
        public int snapshotCount;
        public float roomWidthMetres;
        public float roomLengthMetres;
        public string thumbnailFilePath;
    }
}
