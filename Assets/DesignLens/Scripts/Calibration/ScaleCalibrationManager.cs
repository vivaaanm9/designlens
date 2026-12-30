using System;
using UnityEngine;
using DesignLens.Data;
using DesignLens.Furniture;
using DesignLens.Measurements;
using DesignLens.Utilities;

namespace DesignLens.Calibration
{
    /// <summary>
    /// Connects manually entered real-world room measurements to AR tracking scale.
    /// Allows picking two reference points (A &amp; B) on a detected floor plane, entering
    /// their real physical distance, computing a consistent scale calibration factor,
    /// and displaying clear warnings when measurements remain uncalibrated/estimated.
    /// </summary>
    public class ScaleCalibrationManager : MonoBehaviour
    {
        [SerializeField] private RoomMeasurementManager measurementManager;
        [SerializeField] private FurnitureStudioManager studioManager;

        public bool HasPointA { get; private set; }
        public bool HasPointB { get; private set; }
        public Vector3 PointA { get; private set; }
        public Vector3 PointB { get; private set; }
        public float MeasuredARDistanceMetres => (HasPointA && HasPointB) ? Vector3.Distance(PointA, PointB) : 0f;

        public CalibrationData ActiveCalibration => measurementManager != null
            ? measurementManager.CurrentRoom.calibration
            : null;

        public event Action OnCalibrationUpdated;

        private GameObject _markerA;
        private GameObject _markerB;
        private LineRenderer _line;

        private void Awake()
        {
            if (measurementManager == null) measurementManager = FindObjectOfType<RoomMeasurementManager>(true);
            if (studioManager == null) studioManager = FindObjectOfType<FurnitureStudioManager>(true);
        }

        public void BindReferences(RoomMeasurementManager measurements, FurnitureStudioManager studio)
        {
            measurementManager = measurements;
            studioManager = studio;
        }

        public void BeginTwoPointCalibration()
        {
            ClearMarkers();
            HasPointA = false;
            HasPointB = false;

            if (studioManager != null)
            {
                studioManager.SetInteractionMode(StudioInteractionMode.CalibratePointA);
            }

            AppLogger.Info("Tap Point A on the detected floor plane to begin calibration.", true);
            OnCalibrationUpdated?.Invoke();
        }

        public void SetCalibrationPointA(Vector3 worldPos)
        {
            PointA = worldPos;
            HasPointA = true;
            _markerA = PlaceMarker(_markerA, "DesignLens_CalibA", worldPos);
            AppLogger.Info("Point A captured. Now tap Point B along the known distance.", true);
            OnCalibrationUpdated?.Invoke();
        }

        public void SetCalibrationPointB(Vector3 worldPos)
        {
            PointB = worldPos;
            HasPointB = true;
            _markerB = PlaceMarker(_markerB, "DesignLens_CalibB", worldPos);
            UpdateLine();
            float dist = Vector3.Distance(PointA, PointB);
            AppLogger.Info($"Measured AR distance: {dist:0.00} m. Enter the real-world distance to apply calibration.", true);
            OnCalibrationUpdated?.Invoke();
        }

        public bool ApplyCalibrationWithRealDistance(float realWorldDistanceMetres, out string message)
        {
            message = string.Empty;
            if (!HasPointA || !HasPointB)
            {
                message = "Pick both Point A and Point B on the floor first.";
                return false;
            }

            float arDist = MeasuredARDistanceMetres;
            if (arDist < 0.15f)
            {
                message = "Selected points are too close together (< 0.15 m). Pick two points further apart for reliable calibration.";
                return false;
            }

            if (realWorldDistanceMetres < 0.15f || realWorldDistanceMetres > 20f)
            {
                message = "Enter a valid physical distance between 0.15 m and 20 m.";
                return false;
            }

            float factor = realWorldDistanceMetres / arDist;
            if (factor < 0.5f || factor > 2.0f)
            {
                message = $"Calculated factor ({factor:0.00}×) is unusually extreme. Verify your distance or rescan the room.";
                return false;
            }

            if (measurementManager != null)
            {
                CalibrationData cal = measurementManager.CurrentRoom.calibration;
                cal.isCalibrated = true;
                cal.scaleFactor = factor;
                cal.measuredArDistanceMetres = arDist;
                cal.realWorldDistanceMetres = realWorldDistanceMetres;
                cal.referencePointA = new SerializableVector3(PointA);
                cal.referencePointB = new SerializableVector3(PointB);
                cal.calibratedAtIso = DateTime.UtcNow.ToString("o");
                measurementManager.NotifyRoomUpdated();
            }

            if (studioManager != null)
            {
                studioManager.ApplyCalibrationFactorToAll(factor);
            }

            message = $"Calibrated ({factor:0.00}×). All furniture and spatial checks now use this verified scale.";
            AppLogger.Info(message, true);
            OnCalibrationUpdated?.Invoke();
            return true;
        }

        public void ResetCalibration()
        {
            ClearMarkers();
            HasPointA = false;
            HasPointB = false;

            if (measurementManager != null)
            {
                measurementManager.CurrentRoom.calibration.Reset();
                measurementManager.NotifyRoomUpdated();
            }
            if (studioManager != null)
            {
                studioManager.ApplyCalibrationFactorToAll(1.0f);
            }

            AppLogger.Info("Calibration reset to default 1:1 AR scale (estimated).", true);
            OnCalibrationUpdated?.Invoke();
        }

        public string GetStatusSummary()
        {
            CalibrationData cal = ActiveCalibration;
            if (cal != null && cal.isCalibrated)
            {
                return $"Calibrated ({cal.scaleFactor:0.00}×) — Verified against {cal.realWorldDistanceMetres:0.00} m reference";
            }
            return "Estimated (Uncalibrated 1:1 AR scale) — Run two-point calibration for higher accuracy";
        }

        private GameObject PlaceMarker(GameObject existing, string name, Vector3 pos)
        {
            if (existing == null)
            {
                existing = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                existing.name = name;
                existing.transform.localScale = Vector3.one * 0.06f;
                Collider c = existing.GetComponent<Collider>();
                if (c != null) Destroy(c);
                Renderer r = existing.GetComponent<Renderer>();
                if (r != null)
                {
                    Material mat = new Material(Shader.Find("Standard"));
                    mat.color = DesignLensTheme.SuccessGreen;
                    r.material = mat;
                }
            }
            existing.transform.position = pos + Vector3.up * 0.03f;
            existing.SetActive(true);
            return existing;
        }

        private void UpdateLine()
        {
            if (_line == null)
            {
                GameObject lineGo = new GameObject("DesignLens_CalibLine");
                _line = lineGo.AddComponent<LineRenderer>();
                _line.positionCount = 2;
                _line.startWidth = 0.012f;
                _line.endWidth = 0.012f;
                _line.material = new Material(Shader.Find("Sprites/Default"));
                _line.startColor = DesignLensTheme.SuccessGreen;
                _line.endColor = DesignLensTheme.SuccessGreen;
            }
            _line.gameObject.SetActive(true);
            _line.SetPosition(0, PointA + Vector3.up * 0.03f);
            _line.SetPosition(1, PointB + Vector3.up * 0.03f);
        }

        private void ClearMarkers()
        {
            if (_markerA != null) _markerA.SetActive(false);
            if (_markerB != null) _markerB.SetActive(false);
            if (_line != null) _line.gameObject.SetActive(false);
        }
    }
}
