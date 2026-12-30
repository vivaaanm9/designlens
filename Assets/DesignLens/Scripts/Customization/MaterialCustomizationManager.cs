using System;
using UnityEngine;
using DesignLens.Data;
using DesignLens.Furniture;
using DesignLens.Measurements;
using DesignLens.Utilities;

namespace DesignLens.Customization
{
    /// <summary>
    /// Real-time material and colour customization manager for selected furniture,
    /// room walls, and room flooring. Stores chosen finishes inside the active RoomData
    /// and placed objects so designs persist cleanly across reloads.
    /// </summary>
    public class MaterialCustomizationManager : MonoBehaviour
    {
        [SerializeField] private FurnitureStudioManager studioManager;
        [SerializeField] private RoomMeasurementManager measurementManager;
        [SerializeField] private UndoRedoManager undoRedoManager;

        public event Action OnCustomizationChanged;

        private void Awake()
        {
            if (studioManager == null) studioManager = FindObjectOfType<FurnitureStudioManager>(true);
            if (measurementManager == null) measurementManager = FindObjectOfType<RoomMeasurementManager>(true);
            if (undoRedoManager == null) undoRedoManager = FindObjectOfType<UndoRedoManager>(true);
        }

        public void BindReferences(
            FurnitureStudioManager studio,
            RoomMeasurementManager measurements,
            UndoRedoManager undoRedo)
        {
            studioManager = studio;
            measurementManager = measurements;
            undoRedoManager = undoRedo;
        }

        public bool ApplyToSelectedFurniture(MaterialOptionData option)
        {
            if (option == null) return false;
            if (studioManager == null || studioManager.SelectedObject == null)
            {
                AppLogger.Warn("Select a placed furniture object in the Design Studio first.");
                return false;
            }

            PlacedFurnitureObject target = studioManager.SelectedObject;
            target.ApplyMaterialOption(option);
            studioManager.NotifyLayoutChanged();
            OnCustomizationChanged?.Invoke();
            AppLogger.Info($"Applied {option.displayName} to {target.name}.", true);
            return true;
        }

        public bool RestoreSelectedFurnitureOriginal()
        {
            if (studioManager == null || studioManager.SelectedObject == null)
            {
                AppLogger.Warn("Select a placed furniture object first.");
                return false;
            }

            PlacedFurnitureObject target = studioManager.SelectedObject;
            target.RestoreOriginalMaterials();
            studioManager.NotifyLayoutChanged();
            OnCustomizationChanged?.Invoke();
            AppLogger.Info($"Restored original finish for {target.name}.", true);
            return true;
        }

        public void ApplyWallFinish(MaterialOptionData option)
        {
            if (option == null || measurementManager == null) return;
            RoomData room = measurementManager.CurrentRoom;
            room.wallMaterialId = option.materialId;
            room.wallTint = new SerializableColor(option.tintColor);

            for (int i = 0; i < room.walls.Count; i++)
            {
                room.walls[i].materialId = option.materialId;
                room.walls[i].paintColor = room.wallTint;
            }

            measurementManager.NotifyRoomUpdated();
            OnCustomizationChanged?.Invoke();
            AppLogger.Info($"Wall finish set to {option.displayName}.", true);
        }

        public void ApplyFloorFinish(MaterialOptionData option)
        {
            if (option == null || measurementManager == null) return;
            RoomData room = measurementManager.CurrentRoom;
            room.floorMaterialId = option.materialId;
            room.floorTint = new SerializableColor(option.tintColor);

            measurementManager.NotifyRoomUpdated();
            OnCustomizationChanged?.Invoke();
            AppLogger.Info($"Floor finish set to {option.displayName}.", true);
        }
    }
}
