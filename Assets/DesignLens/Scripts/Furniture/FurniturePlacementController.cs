using UnityEngine;
using UnityEngine.XR.ARFoundation;
using DesignLens.AR;
using DesignLens.Calibration;
using DesignLens.Data;
using DesignLens.Utilities;

namespace DesignLens.Furniture
{
    /// <summary>
    /// Handles tap-to-place AR raycasting workflow inside the Design Studio, as well as
    /// picking physical calibration points A &amp; B on a detected floor plane.
    /// Guards all taps against UI overlays so catalogue/toolbar interaction never triggers placement.
    /// </summary>
    public class FurniturePlacementController : MonoBehaviour
    {
        [SerializeField] private ARRaycastPlacementService raycastService;
        [SerializeField] private FurnitureStudioManager studioManager;
        [SerializeField] private ScaleCalibrationManager calibrationManager;

        private bool _studioInputActive;

        private void Awake()
        {
            if (raycastService == null) raycastService = FindObjectOfType<ARRaycastPlacementService>(true);
            if (studioManager == null) studioManager = FindObjectOfType<FurnitureStudioManager>(true);
            if (calibrationManager == null) calibrationManager = FindObjectOfType<ScaleCalibrationManager>(true);
        }

        public void BindReferences(
            ARRaycastPlacementService raycaster,
            FurnitureStudioManager studio,
            ScaleCalibrationManager calibration)
        {
            raycastService = raycaster;
            studioManager = studio;
            calibrationManager = calibration;
        }

        public void SetStudioInputActive(bool active)
        {
            _studioInputActive = active;
            if (!active && raycastService != null)
            {
                raycastService.SetReticleEnabled(false);
            }
        }

        private void Update()
        {
            if (!_studioInputActive || studioManager == null || raycastService == null) return;

            StudioInteractionMode mode = studioManager.InteractionMode;
            bool showReticle =
                mode == StudioInteractionMode.PlaceFurniture ||
                mode == StudioInteractionMode.CalibratePointA ||
                mode == StudioInteractionMode.CalibratePointB;

            raycastService.SetReticleEnabled(showReticle);
            if (!showReticle) return;

            AnchorType requiredAnchor = AnchorType.Floor;
            if (mode == StudioInteractionMode.PlaceFurniture && studioManager.PendingPlacementItem != null)
            {
                requiredAnchor = studioManager.PendingPlacementItem.anchorType;
            }

            raycastService.UpdateReticle(requiredAnchor);

            // Detect clean primary tap on touch or editor mouse
            bool tapped = false;
            Vector2 screenPos = Vector2.zero;

            if (Input.touchCount == 1)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began && !TouchInputHelper.IsTouchOverUI(touch))
                {
                    tapped = true;
                    screenPos = touch.position;
                }
            }
#if UNITY_EDITOR
            else if (Input.GetMouseButtonDown(0) && !TouchInputHelper.IsMouseOverUI())
            {
                tapped = true;
                screenPos = Input.mousePosition;
            }
#endif

            if (!tapped) return;

            if (!raycastService.TryRaycastSurface(screenPos, requiredAnchor, out Pose pose, out ARPlane plane, out string reason))
            {
                AppLogger.Warn(reason, true);
                return;
            }

            if (mode == StudioInteractionMode.PlaceFurniture)
            {
                studioManager.PlaceItemAtPose(studioManager.PendingPlacementItem, pose, plane, true);
            }
            else if (mode == StudioInteractionMode.CalibratePointA)
            {
                calibrationManager?.SetCalibrationPointA(pose.position);
                studioManager.SetInteractionMode(StudioInteractionMode.CalibratePointB);
            }
            else if (mode == StudioInteractionMode.CalibratePointB)
            {
                calibrationManager?.SetCalibrationPointB(pose.position);
                studioManager.SetInteractionMode(StudioInteractionMode.SelectAndManipulate);
            }
        }
    }
}
