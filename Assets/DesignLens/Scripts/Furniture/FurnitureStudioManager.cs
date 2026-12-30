using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using DesignLens.AR;
using DesignLens.Catalogue;
using DesignLens.Data;
using DesignLens.Utilities;

namespace DesignLens.Furniture
{
    /// <summary>
    /// Orchestrates all placed furniture objects in the AR Design Studio:
    /// creation, true-scale normalization, selection, duplication, deletion,
    /// transform reset, undo/redo recording, and full layout restore from saved data.
    /// </summary>
    public class FurnitureStudioManager : MonoBehaviour
    {
        [SerializeField] private AssetLoader assetLoader;
        [SerializeField] private CatalogueManager catalogueManager;
        [SerializeField] private UndoRedoManager undoRedoManager;
        [SerializeField] private ARSessionController sessionController;

        public IReadOnlyList<PlacedFurnitureObject> PlacedObjects => _placedObjects;
        public PlacedFurnitureObject SelectedObject { get; private set; }
        public FurnitureItem PendingPlacementItem { get; private set; }
        public StudioInteractionMode InteractionMode { get; private set; } = StudioInteractionMode.SelectAndManipulate;
        public float ActiveCalibrationFactor { get; set; } = 1.0f;

        public event Action<PlacedFurnitureObject> OnSelectionChanged;
        public event Action OnLayoutChanged;
        public event Action<StudioInteractionMode> OnInteractionModeChanged;
        public event Action<FurnitureItem> OnPendingItemChanged;

        private readonly List<PlacedFurnitureObject> _placedObjects = new List<PlacedFurnitureObject>();
        private readonly Dictionary<string, Vector3> _initialPositions = new Dictionary<string, Vector3>();
        private readonly Dictionary<string, Quaternion> _initialRotations = new Dictionary<string, Quaternion>();

        private void Awake()
        {
            if (assetLoader == null) assetLoader = FindObjectOfType<AssetLoader>(true);
            if (catalogueManager == null) catalogueManager = FindObjectOfType<CatalogueManager>(true);
            if (undoRedoManager == null) undoRedoManager = FindObjectOfType<UndoRedoManager>(true);
            if (sessionController == null) sessionController = FindObjectOfType<ARSessionController>(true);
        }

        public void BindReferences(
            AssetLoader loader,
            CatalogueManager catalogue,
            UndoRedoManager undoRedo,
            ARSessionController session)
        {
            assetLoader = loader;
            catalogueManager = catalogue;
            undoRedoManager = undoRedo;
            sessionController = session;
        }

        public void SetInteractionMode(StudioInteractionMode mode)
        {
            InteractionMode = mode;
            OnInteractionModeChanged?.Invoke(mode);
        }

        public void SelectFurnitureForPlacement(FurnitureItem item)
        {
            PendingPlacementItem = item;
            OnPendingItemChanged?.Invoke(item);
            if (item != null)
            {
                SetInteractionMode(StudioInteractionMode.PlaceFurniture);
                AppLogger.Info($"Tap a detected {item.anchorType.ToString().ToLowerInvariant()} surface to place {item.displayName}.", true);
            }
            else
            {
                SetInteractionMode(StudioInteractionMode.SelectAndManipulate);
            }
        }

        public void CancelPlacementMode()
        {
            PendingPlacementItem = null;
            OnPendingItemChanged?.Invoke(null);
            SetInteractionMode(StudioInteractionMode.SelectAndManipulate);
        }

        /// <summary>
        /// Instantiates a furniture item at true-to-scale dimensions and anchors it in AR.
        /// </summary>
        public void PlaceItemAtPose(
            FurnitureItem item,
            Pose worldPose,
            ARPlane hitPlane,
            bool recordUndo = true,
            Action<PlacedFurnitureObject> onPlaced = null)
        {
            if (item == null)
            {
                AppLogger.Warn("Select a furniture item before placing.");
                return;
            }

            assetLoader.LoadPrefabAsync(item, (prefab, loadedOk, errorMsg) =>
            {
                GameObject rawInstance = loadedOk && prefab != null
                    ? Instantiate(prefab)
                    : AssetLoader.CreateFallbackBox(item);

                if (!loadedOk)
                {
                    AppLogger.Warn($"Using scaled placeholder bounds for '{item.displayName}'. {errorMsg}");
                }

                GameObject wrapped = TrueScaleNormalizer.NormalizeAndWrap(
                    rawInstance,
                    item,
                    ActiveCalibrationFactor,
                    out Vector3 measuredSize,
                    out BoxCollider col);

                // Face toward the user camera for floor furniture so sofas open toward the room
                Quaternion finalRot = worldPose.rotation;
                if (item.anchorType == AnchorType.Floor && sessionController != null && sessionController.ARCamera != null)
                {
                    Vector3 toCam = sessionController.ARCamera.transform.position - worldPose.position;
                    toCam.y = 0f;
                    if (toCam.sqrMagnitude > 0.01f)
                    {
                        finalRot = Quaternion.LookRotation(toCam.normalized, Vector3.up);
                    }
                }

                Pose adjustedPose = new Pose(worldPose.position, finalRot);
                ARAnchorHelper.AttachToPlaneOrWorld(
                    wrapped,
                    adjustedPose,
                    hitPlane,
                    sessionController != null ? sessionController.AnchorManager : null);

                PlacedFurnitureObject placed = wrapped.AddComponent<PlacedFurnitureObject>();
                placed.Initialize(null, item, measuredSize, col);

                RegisterPlacedObject(placed);
                SelectObject(placed);
                SetInteractionMode(StudioInteractionMode.SelectAndManipulate);

                if (recordUndo && undoRedoManager != null)
                {
                    PlacedFurnitureObject captured = placed;
                    undoRedoManager.RecordExecuted(new ActionCommand(
                        "Place " + item.displayName,
                        () => SetObjectRestoredActive(captured, true),
                        () => SetObjectRestoredActive(captured, false)));
                }

                AppLogger.Info($"Placed {item.displayName} ({measuredSize.x:0.00}×{measuredSize.z:0.00}×{measuredSize.y:0.00} m).", true);
                onPlaced?.Invoke(placed);
            });
        }

        public void SelectObject(PlacedFurnitureObject target)
        {
            if (SelectedObject == target) return;
            if (SelectedObject != null) SelectedObject.SetSelected(false);

            SelectedObject = target;
            if (SelectedObject != null) SelectedObject.SetSelected(true);
            OnSelectionChanged?.Invoke(SelectedObject);
        }

        public void DeselectAll()
        {
            SelectObject(null);
        }

        public void DuplicateSelected()
        {
            if (SelectedObject == null || SelectedObject.ItemMetadata == null)
            {
                AppLogger.Warn("Select a furniture item to duplicate.");
                return;
            }

            PlacedFurnitureObject src = SelectedObject;
            Vector3 offsetPos = src.transform.position + src.transform.right * Mathf.Max(0.45f, src.CurrentWorldDimensions.x + 0.15f);
            Pose dupPose = new Pose(offsetPos, src.transform.rotation);

            PlaceItemAtPose(src.ItemMetadata, dupPose, null, true, duplicated =>
            {
                duplicated.ApplyUserScale(src.UserScaleFactor);
                if (!string.IsNullOrEmpty(src.PrimaryMaterialId) && catalogueManager != null)
                {
                    MaterialOptionData mat = catalogueManager.FindMaterialById(src.PrimaryMaterialId);
                    if (mat != null) duplicated.ApplyMaterialOption(mat);
                }
                OnLayoutChanged?.Invoke();
            });
        }

        public void DeleteSelected()
        {
            if (SelectedObject == null) return;
            PlacedFurnitureObject target = SelectedObject;
            SelectObject(null);

            if (undoRedoManager != null)
            {
                undoRedoManager.RecordAndExecute(new ActionCommand(
                    "Delete " + target.name,
                    () => SetObjectRestoredActive(target, false),
                    () => SetObjectRestoredActive(target, true)));
            }
            else
            {
                SetObjectRestoredActive(target, false);
            }

            AppLogger.Info($"Removed {target.name}. Use Undo to restore.", true);
        }

        public void ResetSelectedTransform()
        {
            if (SelectedObject == null) return;
            string id = SelectedObject.InstanceId;
            Vector3 oldPos = SelectedObject.transform.position;
            Quaternion oldRot = SelectedObject.transform.rotation;
            float oldScale = SelectedObject.UserScaleFactor;

            Vector3 initPos = _initialPositions.ContainsKey(id) ? _initialPositions[id] : oldPos;
            Quaternion initRot = _initialRotations.ContainsKey(id) ? _initialRotations[id] : Quaternion.identity;

            if (undoRedoManager != null)
            {
                undoRedoManager.RecordAndExecute(new TransformCommand(
                    SelectedObject,
                    oldPos, oldRot, oldScale,
                    initPos, initRot, 1.0f,
                    NotifyLayoutChanged));
            }
            else
            {
                SelectedObject.ResetTransform(initPos, initRot);
                NotifyLayoutChanged();
            }
        }

        public void RotateSelectedBy(float deltaDegrees)
        {
            if (SelectedObject == null || SelectedObject.IsLocked) return;
            Vector3 oldPos = SelectedObject.transform.position;
            Quaternion oldRot = SelectedObject.transform.rotation;
            float oldScale = SelectedObject.UserScaleFactor;

            Quaternion newRot = Quaternion.Euler(0f, deltaDegrees, 0f) * oldRot;
            if (undoRedoManager != null)
            {
                undoRedoManager.RecordAndExecute(new TransformCommand(
                    SelectedObject,
                    oldPos, oldRot, oldScale,
                    oldPos, newRot, oldScale,
                    NotifyLayoutChanged));
            }
            else
            {
                SelectedObject.transform.rotation = newRot;
                NotifyLayoutChanged();
            }
        }

        public void SetSelectedScale(float scaleFactor)
        {
            if (SelectedObject == null || SelectedObject.IsLocked) return;
            SelectedObject.ApplyUserScale(scaleFactor);
            NotifyLayoutChanged();
        }

        public void SetSelectedNumericTransform(Vector3 worldPosition, float yRotationDegrees)
        {
            if (SelectedObject == null || SelectedObject.IsLocked) return;
            Vector3 oldPos = SelectedObject.transform.position;
            Quaternion oldRot = SelectedObject.transform.rotation;
            float oldScale = SelectedObject.UserScaleFactor;

            Quaternion newRot = Quaternion.Euler(0f, yRotationDegrees, 0f);
            if (undoRedoManager != null)
            {
                undoRedoManager.RecordAndExecute(new TransformCommand(
                    SelectedObject,
                    oldPos, oldRot, oldScale,
                    worldPosition, newRot, oldScale,
                    NotifyLayoutChanged));
            }
            else
            {
                SelectedObject.transform.SetPositionAndRotation(worldPosition, newRot);
                NotifyLayoutChanged();
            }
        }

        public List<PlacedFurnitureData> SerializeLayout()
        {
            List<PlacedFurnitureData> list = new List<PlacedFurnitureData>();
            for (int i = 0; i < _placedObjects.Count; i++)
            {
                if (_placedObjects[i] != null && _placedObjects[i].gameObject.activeInHierarchy)
                {
                    list.Add(_placedObjects[i].ToData());
                }
            }
            return list;
        }

        public void ClearAllFurniture()
        {
            SelectObject(null);
            for (int i = 0; i < _placedObjects.Count; i++)
            {
                if (_placedObjects[i] != null)
                {
                    ARAnchorHelper.DetachAnchor(_placedObjects[i].gameObject);
                    Destroy(_placedObjects[i].gameObject);
                }
            }
            _placedObjects.Clear();
            _initialPositions.Clear();
            _initialRotations.Clear();
            undoRedoManager?.Clear();
            OnLayoutChanged?.Invoke();
        }

        /// <summary>
        /// Reconstructs all placed furniture items, transforms, scales, and materials
        /// from a saved DesignConfiguration.
        /// </summary>
        public void RestoreLayout(List<PlacedFurnitureData> savedItems)
        {
            ClearAllFurniture();
            if (savedItems == null || savedItems.Count == 0 || catalogueManager == null) return;

            for (int i = 0; i < savedItems.Count; i++)
            {
                PlacedFurnitureData entry = savedItems[i];
                if (entry == null) continue;

                FurnitureItem item = catalogueManager.FindItemById(entry.furnitureId);
                if (item == null)
                {
                    AppLogger.Warn($"Saved furniture item '{entry.displayName}' ({entry.furnitureId}) is missing from the catalogue.");
                    continue;
                }

                Pose pose = new Pose(entry.position.ToVector3(), Quaternion.Euler(entry.eulerRotation.ToVector3()));
                PlacedFurnitureData captured = entry;
                PlaceItemAtPose(item, pose, null, false, placed =>
                {
                    placed.transform.SetPositionAndRotation(captured.position.ToVector3(), Quaternion.Euler(captured.eulerRotation.ToVector3()));
                    placed.ApplyUserScale(captured.userScaleFactor <= 0.01f ? 1f : captured.userScaleFactor);
                    placed.IsLocked = captured.isLocked;
                    if (!string.IsNullOrEmpty(captured.primaryMaterialId))
                    {
                        MaterialOptionData mat = catalogueManager.FindMaterialById(captured.primaryMaterialId);
                        if (mat != null) placed.ApplyMaterialOption(mat);
                    }
                    DeselectAll();
                    NotifyLayoutChanged();
                });
            }
        }

        public void ApplyCalibrationFactorToAll(float newFactor)
        {
            float safeOld = ActiveCalibrationFactor <= 0.01f ? 1f : ActiveCalibrationFactor;
            float safeNew = Mathf.Clamp(newFactor, 0.5f, 2.0f);
            float ratio = safeNew / safeOld;
            ActiveCalibrationFactor = safeNew;

            for (int i = 0; i < _placedObjects.Count; i++)
            {
                if (_placedObjects[i] != null)
                {
                    _placedObjects[i].transform.localScale *= ratio;
                }
            }
            NotifyLayoutChanged();
        }

        public void NotifyLayoutChanged()
        {
            OnLayoutChanged?.Invoke();
        }

        private void RegisterPlacedObject(PlacedFurnitureObject placed)
        {
            _placedObjects.Add(placed);
            _initialPositions[placed.InstanceId] = placed.transform.position;
            _initialRotations[placed.InstanceId] = placed.transform.rotation;
            OnLayoutChanged?.Invoke();
        }

        private void SetObjectRestoredActive(PlacedFurnitureObject target, bool active)
        {
            if (target == null) return;
            target.gameObject.SetActive(active);
            if (!active && SelectedObject == target)
            {
                SelectObject(null);
            }
            OnLayoutChanged?.Invoke();
        }
    }
}
