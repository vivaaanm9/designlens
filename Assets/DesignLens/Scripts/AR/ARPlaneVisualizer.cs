using System;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using DesignLens.Utilities;

namespace DesignLens.AR
{
    /// <summary>
    /// Tracks detected horizontal (floor/table) and vertical (wall) AR planes,
    /// applies subtle architectural DesignLens translucent styling, and reports counts.
    /// </summary>
    public class ARPlaneVisualizer : MonoBehaviour
    {
        [SerializeField] private ARPlaneManager planeManager;
        [SerializeField] private ARPointCloudManager pointCloudManager;
        [SerializeField] private ARSessionController sessionController;
        [SerializeField] private bool planesVisible = true;

        public int HorizontalPlaneCount { get; private set; }
        public int VerticalPlaneCount { get; private set; }
        public int TotalPlaneCount => HorizontalPlaneCount + VerticalPlaneCount;
        public float EstimatedFloorAreaSqM { get; private set; }
        public bool PlanesVisible => planesVisible;

        public event Action<int, int, float> OnPlanesUpdated;

        private Material _horizontalPlaneMat;
        private Material _verticalPlaneMat;

        private void Awake()
        {
            if (planeManager == null) planeManager = FindObjectOfType<ARPlaneManager>(true);
            if (pointCloudManager == null) pointCloudManager = FindObjectOfType<ARPointCloudManager>(true);
            if (sessionController == null) sessionController = FindObjectOfType<ARSessionController>(true);
            EnsureMaterials();
        }

        private void OnEnable()
        {
            if (planeManager != null)
            {
                planeManager.planesChanged += HandlePlanesChanged;
            }
        }

        private void OnDisable()
        {
            if (planeManager != null)
            {
                planeManager.planesChanged -= HandlePlanesChanged;
            }
        }

        public void BindReferences(ARPlaneManager planes, ARPointCloudManager clouds, ARSessionController session)
        {
            if (planeManager != null) planeManager.planesChanged -= HandlePlanesChanged;
            planeManager = planes;
            pointCloudManager = clouds;
            sessionController = session;
            if (isActiveAndEnabled && planeManager != null)
            {
                planeManager.planesChanged += HandlePlanesChanged;
            }
        }

        public void SetPlanesVisible(bool visible)
        {
            planesVisible = visible;
            if (planeManager != null)
            {
                foreach (ARPlane plane in planeManager.trackables)
                {
                    ApplyPlaneVisibility(plane, visible);
                }
            }
            if (pointCloudManager != null)
            {
                pointCloudManager.SetTrackablesActive(visible);
            }
        }

        public void SetDetectionMode(bool horizontal, bool vertical)
        {
            if (planeManager == null) return;
            PlaneDetectionMode mode = PlaneDetectionMode.None;
            if (horizontal) mode |= PlaneDetectionMode.Horizontal;
            if (vertical) mode |= PlaneDetectionMode.Vertical;
            planeManager.requestedDetectionMode = mode;
        }

        public float? GetPrimaryFloorY()
        {
            if (planeManager == null) return null;
            float bestArea = -1f;
            float bestY = 0f;
            foreach (ARPlane plane in planeManager.trackables)
            {
                if (plane == null || plane.trackingState == TrackingState.None) continue;
                if (plane.alignment == PlaneAlignment.HorizontalUp)
                {
                    float area = plane.size.x * plane.size.y;
                    if (area > bestArea)
                    {
                        bestArea = area;
                        bestY = plane.transform.position.y;
                    }
                }
            }
            return bestArea > 0f ? bestY : (float?)null;
        }

        private void HandlePlanesChanged(ARPlanesChangedEventArgs args)
        {
            for (int i = 0; i < args.added.Count; i++)
            {
                StylePlane(args.added[i]);
                ApplyPlaneVisibility(args.added[i], planesVisible);
            }
            for (int i = 0; i < args.updated.Count; i++)
            {
                ApplyPlaneVisibility(args.updated[i], planesVisible);
            }

            RecalculateCounts();
        }

        private void RecalculateCounts()
        {
            int hCount = 0;
            int vCount = 0;
            float floorArea = 0f;

            if (planeManager != null)
            {
                foreach (ARPlane plane in planeManager.trackables)
                {
                    if (plane == null || plane.trackingState == TrackingState.None) continue;
                    if (plane.alignment == PlaneAlignment.HorizontalUp)
                    {
                        hCount++;
                        floorArea += plane.size.x * plane.size.y;
                    }
                    else if (plane.alignment == PlaneAlignment.Vertical)
                    {
                        vCount++;
                    }
                }
            }

            HorizontalPlaneCount = hCount;
            VerticalPlaneCount = vCount;
            EstimatedFloorAreaSqM = floorArea;

            sessionController?.ReportSurfaceDetected(hCount, vCount);
            OnPlanesUpdated?.Invoke(hCount, vCount, floorArea);
        }

        private void StylePlane(ARPlane plane)
        {
            if (plane == null) return;
            EnsureMaterials();

            bool isVertical = plane.alignment == PlaneAlignment.Vertical;
            MeshRenderer mr = plane.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.material = isVertical ? _verticalPlaneMat : _horizontalPlaneMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }

            LineRenderer lr = plane.GetComponent<LineRenderer>();
            if (lr != null)
            {
                Color border = isVertical ? DesignLensTheme.PlaneBorderVertical : DesignLensTheme.PlaneBorderHorizontal;
                lr.startColor = border;
                lr.endColor = border;
                lr.startWidth = 0.008f;
                lr.endWidth = 0.008f;
            }
        }

        private void ApplyPlaneVisibility(ARPlane plane, bool visible)
        {
            if (plane == null) return;
            MeshRenderer mr = plane.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = visible;
            LineRenderer lr = plane.GetComponent<LineRenderer>();
            if (lr != null) lr.enabled = visible;
        }

        private void EnsureMaterials()
        {
            if (_horizontalPlaneMat == null)
            {
                _horizontalPlaneMat = CreateTranslucentMaterial("DesignLens_HorizontalPlane", DesignLensTheme.PlaneFillHorizontal);
            }
            if (_verticalPlaneMat == null)
            {
                _verticalPlaneMat = CreateTranslucentMaterial("DesignLens_VerticalPlane", DesignLensTheme.PlaneFillVertical);
            }
        }

        private static Material CreateTranslucentMaterial(string name, Color color)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Transparent/Diffuse");
            if (shader == null) shader = Shader.Find("Unlit/Color");

            Material mat = new Material(shader) { name = name };
            mat.color = color;

            // Configure Standard shader for clean transparent rendering
            mat.SetFloat("_Mode", 3f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
            return mat;
        }
    }
}
