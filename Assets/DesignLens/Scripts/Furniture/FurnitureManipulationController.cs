using UnityEngine;
using UnityEngine.XR.ARFoundation;
using DesignLens.AR;
using DesignLens.Data;
using DesignLens.Utilities;

namespace DesignLens.Furniture
{
    /// <summary>
    /// Smooth mobile touch manipulation for placed furniture:
    /// - Single finger tap: select/deselect object
    /// - Single finger drag: reposition across detected AR surface (anchored)
    /// - Two fingers twist: smooth yaw rotation
    /// - Two fingers pinch: validated scale adjustment within item limits
    /// Never moves objects while interacting with UI controls.
    /// </summary>
    public class FurnitureManipulationController : MonoBehaviour
    {
        [SerializeField] private ARSessionController sessionController;
        [SerializeField] private ARRaycastPlacementService raycastService;
        [SerializeField] private FurnitureStudioManager studioManager;
        [SerializeField] private UndoRedoManager undoRedoManager;

        [SerializeField] private float rotationSensitivity = 1.1f;
        [SerializeField] private float dragThresholdPixels = 10f;

        private bool _studioInputActive;
        private bool _isDragging;
        private bool _dragStartedOnSelected;
        private Vector2 _touchStartScreenPos;
        private Vector3 _dragStartObjPos;
        private Quaternion _dragStartObjRot;
        private float _dragStartObjScale;
        private float _lastTwoFingerAngle;
        private float _lastTwoFingerDistance;
        private bool _wasTwoFingerGesture;

        private void Awake()
        {
            if (sessionController == null) sessionController = FindObjectOfType<ARSessionController>(true);
            if (raycastService == null) raycastService = FindObjectOfType<ARRaycastPlacementService>(true);
            if (studioManager == null) studioManager = FindObjectOfType<FurnitureStudioManager>(true);
            if (undoRedoManager == null) undoRedoManager = FindObjectOfType<UndoRedoManager>(true);
        }

        public void BindReferences(
            ARSessionController session,
            ARRaycastPlacementService raycaster,
            FurnitureStudioManager studio,
            UndoRedoManager undoRedo)
        {
            sessionController = session;
            raycastService = raycaster;
            studioManager = studio;
            undoRedoManager = undoRedo;
        }

        public void SetStudioInputActive(bool active)
        {
            _studioInputActive = active;
            _isDragging = false;
            _wasTwoFingerGesture = false;
        }

        private void Update()
        {
            if (!_studioInputActive || studioManager == null) return;
            if (studioManager.InteractionMode != StudioInteractionMode.SelectAndManipulate) return;

            if (Input.touchCount == 1)
            {
                _wasTwoFingerGesture = false;
                HandleSingleTouch(Input.GetTouch(0));
            }
            else if (Input.touchCount == 2)
            {
                _isDragging = false;
                HandleTwoFingerGesture(Input.GetTouch(0), Input.GetTouch(1));
            }
            else
            {
                if (_wasTwoFingerGesture)
                {
                    CommitGestureUndo();
                    _wasTwoFingerGesture = false;
                }
            }
        }

        private void HandleSingleTouch(Touch touch)
        {
            Camera arCam = sessionController != null ? sessionController.ARCamera : Camera.main;
            if (arCam == null) return;

            if (touch.phase == TouchPhase.Began)
            {
                if (TouchInputHelper.IsTouchOverUI(touch))
                {
                    _dragStartedOnSelected = false;
                    return;
                }

                _touchStartScreenPos = touch.position;
                _isDragging = false;
                PlacedFurnitureObject hitObj = RaycastFurniture(arCam, touch.position);

                if (hitObj != null)
                {
                    studioManager.SelectObject(hitObj);
                    _dragStartedOnSelected = !hitObj.IsLocked;
                    CaptureTransformSnapshot(hitObj);
                }
                else
                {
                    _dragStartedOnSelected = false;
                }
            }
            else if (touch.phase == TouchPhase.Moved && _dragStartedOnSelected && studioManager.SelectedObject != null)
            {
                if (!_isDragging && Vector2.Distance(touch.position, _touchStartScreenPos) > dragThresholdPixels)
                {
                    _isDragging = true;
                }

                if (_isDragging && raycastService != null)
                {
                    PlacedFurnitureObject selected = studioManager.SelectedObject;
                    AnchorType required = selected.ItemMetadata != null ? selected.ItemMetadata.anchorType : AnchorType.Floor;
                    if (raycastService.TryRaycastSurface(touch.position, required, out Pose pose, out ARPlane _, out _))
                    {
                        selected.transform.position = pose.position;
                        studioManager.NotifyLayoutChanged();
                    }
                }
            }
            else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
            {
                if (_isDragging && studioManager.SelectedObject != null)
                {
                    CommitGestureUndo();
                }
                else if (!_isDragging && !TouchInputHelper.IsTouchOverUI(touch))
                {
                    PlacedFurnitureObject hitObj = RaycastFurniture(arCam, touch.position);
                    if (hitObj == null)
                    {
                        studioManager.DeselectAll();
                    }
                }

                _isDragging = false;
                _dragStartedOnSelected = false;
            }
        }

        private void HandleTwoFingerGesture(Touch t0, Touch t1)
        {
            PlacedFurnitureObject selected = studioManager.SelectedObject;
            if (selected == null || selected.IsLocked) return;
            if (TouchInputHelper.IsTouchOverUI(t0) || TouchInputHelper.IsTouchOverUI(t1)) return;

            float angle = Mathf.Atan2(t1.position.y - t0.position.y, t1.position.x - t0.position.x) * Mathf.Rad2Deg;
            float distance = Vector2.Distance(t0.position, t1.position);

            if (!_wasTwoFingerGesture || t0.phase == TouchPhase.Began || t1.phase == TouchPhase.Began)
            {
                _wasTwoFingerGesture = true;
                _lastTwoFingerAngle = angle;
                _lastTwoFingerDistance = Mathf.Max(1f, distance);
                CaptureTransformSnapshot(selected);
                return;
            }

            // Twist -> rotate around Y axis
            float deltaAngle = Mathf.DeltaAngle(_lastTwoFingerAngle, angle);
            if (Mathf.Abs(deltaAngle) > 0.25f)
            {
                selected.transform.Rotate(Vector3.up, -deltaAngle * rotationSensitivity, Space.World);
                _lastTwoFingerAngle = angle;
                studioManager.NotifyLayoutChanged();
            }

            // Pinch -> validated scale within item min/max
            if (distance > 1f && _lastTwoFingerDistance > 1f)
            {
                float ratio = distance / _lastTwoFingerDistance;
                if (Mathf.Abs(ratio - 1f) > 0.005f)
                {
                    selected.ApplyUserScale(selected.UserScaleFactor * ratio);
                    _lastTwoFingerDistance = distance;
                    studioManager.NotifyLayoutChanged();
                }
            }
        }

        private PlacedFurnitureObject RaycastFurniture(Camera cam, Vector2 screenPos)
        {
            Ray ray = cam.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit, 25f))
            {
                return hit.collider.GetComponentInParent<PlacedFurnitureObject>();
            }
            return null;
        }

        private void CaptureTransformSnapshot(PlacedFurnitureObject obj)
        {
            _dragStartObjPos = obj.transform.position;
            _dragStartObjRot = obj.transform.rotation;
            _dragStartObjScale = obj.UserScaleFactor;
        }

        private void CommitGestureUndo()
        {
            PlacedFurnitureObject obj = studioManager.SelectedObject;
            if (obj == null || undoRedoManager == null) return;

            bool changed =
                Vector3.Distance(_dragStartObjPos, obj.transform.position) > 0.005f ||
                Quaternion.Angle(_dragStartObjRot, obj.transform.rotation) > 0.5f ||
                Mathf.Abs(_dragStartObjScale - obj.UserScaleFactor) > 0.005f;

            if (!changed) return;

            undoRedoManager.RecordExecuted(new TransformCommand(
                obj,
                _dragStartObjPos, _dragStartObjRot, _dragStartObjScale,
                obj.transform.position, obj.transform.rotation, obj.UserScaleFactor,
                studioManager.NotifyLayoutChanged));
        }
    }
}
