using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using DesignLens.Data;

namespace DesignLens.AR
{
    /// <summary>
    /// Encapsulates AR raycasting filtered by surface orientation (floor vs. wall),
    /// and maintains a subtle architectural reticle showing valid placement targets.
    /// </summary>
    public class ARRaycastPlacementService : MonoBehaviour
    {
        [SerializeField] private ARRaycastManager raycastManager;
        [SerializeField] private ARPlaneManager planeManager;
        [SerializeField] private ARSessionController sessionController;

        private readonly List<ARRaycastHit> _hitBuffer = new List<ARRaycastHit>(8);
        private GameObject _reticleObject;
        private Renderer _reticleRenderer;
        private bool _reticleEnabled;

        public Pose LastHitPose { get; private set; }
        public ARPlane LastHitPlane { get; private set; }
        public bool HasValidHit { get; private set; }

        private void Awake()
        {
            if (raycastManager == null) raycastManager = FindObjectOfType<ARRaycastManager>(true);
            if (planeManager == null) planeManager = FindObjectOfType<ARPlaneManager>(true);
            if (sessionController == null) sessionController = FindObjectOfType<ARSessionController>(true);
        }

        public void BindReferences(ARRaycastManager raycaster, ARPlaneManager planes, ARSessionController session)
        {
            raycastManager = raycaster;
            planeManager = planes;
            sessionController = session;
        }

        public void SetReticleEnabled(bool active)
        {
            _reticleEnabled = active;
            if (active && _reticleObject == null)
            {
                CreateReticle();
            }
            if (_reticleObject != null && !active)
            {
                _reticleObject.SetActive(false);
            }
        }

        /// <summary>
        /// Performs an AR raycast at a screen coordinate and validates the plane alignment
        /// against the furniture item's required AnchorType.
        /// </summary>
        public bool TryRaycastSurface(
            Vector2 screenPoint,
            AnchorType requiredAnchor,
            out Pose hitPose,
            out ARPlane hitPlane,
            out string rejectReason)
        {
            hitPose = Pose.identity;
            hitPlane = null;
            rejectReason = string.Empty;

            if (raycastManager == null)
            {
                rejectReason = "AR raycasting is not initialized.";
                return false;
            }

            _hitBuffer.Clear();
            bool hit = raycastManager.Raycast(screenPoint, _hitBuffer, TrackableType.PlaneWithinPolygon);
            if (!hit || _hitBuffer.Count == 0)
            {
                rejectReason = "No detected surface at this point. Move the camera slowly to scan more of the room.";
                return false;
            }

            for (int i = 0; i < _hitBuffer.Count; i++)
            {
                ARRaycastHit candidate = _hitBuffer[i];
                ARPlane plane = planeManager != null ? planeManager.GetPlane(candidate.trackableId) : null;
                if (plane == null)
                {
                    if (requiredAnchor == AnchorType.Floor)
                    {
                        hitPose = candidate.pose;
                        return true;
                    }
                    continue;
                }

                if (IsPlaneSuitable(plane, requiredAnchor))
                {
                    hitPose = candidate.pose;
                    hitPlane = plane;
                    return true;
                }
            }

            rejectReason = requiredAnchor == AnchorType.Wall
                ? "This wall-mounted item must be placed on a vertical wall plane."
                : "Floor furniture must be placed on a horizontal floor surface.";
            return false;
        }

        public bool IsPlaneSuitable(ARPlane plane, AnchorType anchorType)
        {
            if (plane == null) return false;
            switch (anchorType)
            {
                case AnchorType.Floor:
                case AnchorType.TableTop:
                    return plane.alignment == PlaneAlignment.HorizontalUp;
                case AnchorType.Wall:
                    return plane.alignment == PlaneAlignment.Vertical;
                case AnchorType.Ceiling:
                    return plane.alignment == PlaneAlignment.HorizontalDown;
                default:
                    return plane.alignment == PlaneAlignment.HorizontalUp;
            }
        }

        /// <summary>
        /// Updates the centre-screen placement reticle while in placement or calibration mode.
        /// </summary>
        public void UpdateReticle(AnchorType requiredAnchor)
        {
            if (!_reticleEnabled) return;
            if (_reticleObject == null) CreateReticle();

            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            bool valid = TryRaycastSurface(center, requiredAnchor, out Pose pose, out ARPlane plane, out _);
            HasValidHit = valid;
            LastHitPose = pose;
            LastHitPlane = plane;

            _reticleObject.SetActive(valid);
            if (valid)
            {
                _reticleObject.transform.position = pose.position + pose.up * 0.005f;
                _reticleObject.transform.rotation = pose.rotation;
            }
        }

        private void CreateReticle()
        {
            _reticleObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _reticleObject.name = "DesignLens_PlacementReticle";
            _reticleObject.transform.localScale = new Vector3(0.28f, 0.003f, 0.28f);

            Collider col = _reticleObject.GetComponent<Collider>();
            if (col != null) Destroy(col);

            _reticleRenderer = _reticleObject.GetComponent<Renderer>();
            if (_reticleRenderer != null)
            {
                Material mat = new Material(Shader.Find("Standard"));
                mat.color = new Color(0.25f, 0.48f, 0.36f, 0.72f);
                mat.SetFloat("_Mode", 3f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.renderQueue = 3100;
                _reticleRenderer.material = mat;
                _reticleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            _reticleObject.SetActive(false);
        }
    }
}
