using System;
using System.Collections.Generic;
using UnityEngine;
using DesignLens.Data;
using DesignLens.Furniture;
using DesignLens.Measurements;

namespace DesignLens.Validation
{
    public class ValidationIssue
    {
        public string objectInstanceId;
        public string objectName;
        public ValidationSeverity severity;
        public string message;
    }

    /// <summary>
    /// Validates every placed furniture object against:
    /// 1. Room width/length/height boundaries
    /// 2. Door opening &amp; swing clearance zones
    /// 3. Window clearance zones
    /// 4. Intersections/overlaps with other furniture objects
    /// 5. Walking pathway / side clearance concerns
    /// Updates traffic-light indicators (Green / Amber / Red) and clear explanations.
    /// Explicitly notes when room geometry or calibration is approximate.
    /// </summary>
    public class SpatialValidationManager : MonoBehaviour
    {
        [SerializeField] private FurnitureStudioManager studioManager;
        [SerializeField] private RoomMeasurementManager measurementManager;
        [SerializeField] private float minimumWalkwayMetres = 0.60f;

        public IReadOnlyList<ValidationIssue> ActiveIssues => _issues;
        public ValidationSeverity OverallSeverity { get; private set; } = ValidationSeverity.Valid;
        public string SummaryHeadline { get; private set; } = "All placed furniture looks good.";
        public bool IsApproximateResult { get; private set; } = true;

        public event Action OnValidationUpdated;

        private readonly List<ValidationIssue> _issues = new List<ValidationIssue>();

        private void Awake()
        {
            if (studioManager == null) studioManager = FindObjectOfType<FurnitureStudioManager>(true);
            if (measurementManager == null) measurementManager = FindObjectOfType<RoomMeasurementManager>(true);
        }

        private void OnEnable()
        {
            if (studioManager != null) studioManager.OnLayoutChanged += ValidateLayout;
            if (measurementManager != null) measurementManager.OnRoomChanged += HandleRoomChanged;
        }

        private void OnDisable()
        {
            if (studioManager != null) studioManager.OnLayoutChanged -= ValidateLayout;
            if (measurementManager != null) measurementManager.OnRoomChanged -= HandleRoomChanged;
        }

        public void BindReferences(FurnitureStudioManager studio, RoomMeasurementManager measurements)
        {
            if (studioManager != null) studioManager.OnLayoutChanged -= ValidateLayout;
            if (measurementManager != null) measurementManager.OnRoomChanged -= HandleRoomChanged;

            studioManager = studio;
            measurementManager = measurements;

            if (isActiveAndEnabled)
            {
                if (studioManager != null) studioManager.OnLayoutChanged += ValidateLayout;
                if (measurementManager != null) measurementManager.OnRoomChanged += HandleRoomChanged;
            }
        }

        private void HandleRoomChanged(RoomData _)
        {
            ValidateLayout();
        }

        public void ValidateLayout()
        {
            _issues.Clear();
            OverallSeverity = ValidationSeverity.Valid;

            if (studioManager == null || measurementManager == null)
            {
                OnValidationUpdated?.Invoke();
                return;
            }

            RoomData room = measurementManager.CurrentRoom;
            IsApproximateResult = !room.hasUserEnteredDimensions || !room.calibration.isCalibrated;

            IReadOnlyList<PlacedFurnitureObject> objects = studioManager.PlacedObjects;
            List<PlacedFurnitureObject> active = new List<PlacedFurnitureObject>();
            for (int i = 0; i < objects.Count; i++)
            {
                if (objects[i] != null && objects[i].gameObject.activeInHierarchy)
                    active.Add(objects[i]);
            }

            float halfW = room.widthMetres * 0.5f;
            float halfL = room.lengthMetres * 0.5f;

            for (int i = 0; i < active.Count; i++)
            {
                PlacedFurnitureObject item = active[i];
                Bounds b = item.GetWorldBounds();
                ValidationSeverity itemWorst = ValidationSeverity.Valid;
                string firstReason = "Valid placement.";

                // 1. Room dimensions boundary check
                if (b.min.x < -halfW || b.max.x > halfW)
                {
                    AddIssue(item, ValidationSeverity.Invalid, "Furniture exceeds available room width.", ref itemWorst, ref firstReason);
                }
                if (b.min.z < -halfL || b.max.z > halfL)
                {
                    AddIssue(item, ValidationSeverity.Invalid, "Furniture exceeds available room length.", ref itemWorst, ref firstReason);
                }
                if (b.size.y > room.heightMetres)
                {
                    AddIssue(item, ValidationSeverity.Invalid, "Furniture exceeds available ceiling height.", ref itemWorst, ref firstReason);
                }

                // 2. Door clearance check
                if (room.doors != null)
                {
                    for (int d = 0; d < room.doors.Count; d++)
                    {
                        Bounds doorZone = GetOpeningZoneBounds(room, room.doors[d].wallOrientation, room.doors[d].distanceFromCornerMetres, room.doors[d].widthMetres, room.doors[d].clearanceDepthMetres, room.doors[d].heightMetres, 0f);
                        if (HorizontalOverlaps(b, doorZone))
                        {
                            AddIssue(item, ValidationSeverity.Invalid, $"Door opening clearance ({room.doors[d].label}) may be blocked.", ref itemWorst, ref firstReason);
                        }
                    }
                }

                // 3. Window clearance check
                if (room.windows != null)
                {
                    for (int w = 0; w < room.windows.Count; w++)
                    {
                        WindowData win = room.windows[w];
                        Bounds winZone = GetOpeningZoneBounds(room, win.wallOrientation, win.distanceFromCornerMetres, win.widthMetres, win.clearanceDepthMetres, win.heightMetres, win.sillHeightMetres);
                        if (HorizontalOverlaps(b, winZone) && b.max.y > win.sillHeightMetres)
                        {
                            AddIssue(item, ValidationSeverity.Warning, $"Possible clearance concern near {win.label}.", ref itemWorst, ref firstReason);
                        }
                    }
                }

                // 4. Furniture-to-furniture overlap and walkway clearance checks
                for (int j = 0; j < active.Count; j++)
                {
                    if (i == j) continue;
                    PlacedFurnitureObject other = active[j];
                    Bounds ob = other.GetWorldBounds();

                    if (BoundsIntersectsSlightlyInset(b, ob, 0.02f))
                    {
                        AddIssue(item, ValidationSeverity.Invalid, $"Overlapping with {other.name}.", ref itemWorst, ref firstReason);
                    }
                    else
                    {
                        float gap = HorizontalGapDistance(b, ob);
                        if (gap > 0f && gap < minimumWalkwayMetres && item.ItemMetadata != null && item.ItemMetadata.anchorType == AnchorType.Floor && other.ItemMetadata != null && other.ItemMetadata.anchorType == AnchorType.Floor)
                        {
                            if (gap < 0.25f)
                            {
                                AddIssue(item, ValidationSeverity.Warning, $"Narrow walkway ({gap:0.00} m) next to {other.name}.", ref itemWorst, ref firstReason);
                            }
                        }
                    }
                }

                if (itemWorst == ValidationSeverity.Valid && IsApproximateResult)
                {
                    firstReason = "Valid placement (approximate — enter room dimensions & calibrate for higher precision).";
                }

                item.SetValidationState(itemWorst, firstReason);
                if (itemWorst > OverallSeverity) OverallSeverity = itemWorst;
            }

            int invalidCount = 0;
            int warningCount = 0;
            for (int i = 0; i < _issues.Count; i++)
            {
                if (_issues[i].severity == ValidationSeverity.Invalid) invalidCount++;
                else if (_issues[i].severity == ValidationSeverity.Warning) warningCount++;
            }

            string approxNote = IsApproximateResult ? " (approximate)" : "";
            if (active.Count == 0)
            {
                SummaryHeadline = "Place furniture to run spatial fit & clearance checks" + approxNote + ".";
            }
            else if (invalidCount > 0)
            {
                SummaryHeadline = $"{invalidCount} issue(s) need attention, {warningCount} warning(s){approxNote}.";
            }
            else if (warningCount > 0)
            {
                SummaryHeadline = $"{warningCount} clearance concern(s) detected{approxNote}.";
            }
            else
            {
                SummaryHeadline = $"All {active.Count} item(s) fit cleanly within configured room bounds{approxNote}.";
            }

            OnValidationUpdated?.Invoke();
        }

        private void AddIssue(
            PlacedFurnitureObject item,
            ValidationSeverity severity,
            string message,
            ref ValidationSeverity worst,
            ref string firstReason)
        {
            if (severity > worst)
            {
                worst = severity;
                firstReason = message;
            }
            else if (firstReason == "Valid placement.")
            {
                firstReason = message;
            }

            _issues.Add(new ValidationIssue
            {
                objectInstanceId = item.InstanceId,
                objectName = item.name,
                severity = severity,
                message = message
            });
        }

        private static Bounds GetOpeningZoneBounds(
            RoomData room,
            WallOrientation wall,
            float distFromCorner,
            float openingWidth,
            float clearanceDepth,
            float openingHeight,
            float sillHeight)
        {
            float halfW = room.widthMetres * 0.5f;
            float halfL = room.lengthMetres * 0.5f;
            float centerY = sillHeight + openingHeight * 0.5f;

            switch (wall)
            {
                case WallOrientation.North:
                    return new Bounds(
                        new Vector3(-halfW + distFromCorner + openingWidth * 0.5f, centerY, halfL - clearanceDepth * 0.5f),
                        new Vector3(openingWidth, openingHeight, clearanceDepth));
                case WallOrientation.South:
                    return new Bounds(
                        new Vector3(-halfW + distFromCorner + openingWidth * 0.5f, centerY, -halfL + clearanceDepth * 0.5f),
                        new Vector3(openingWidth, openingHeight, clearanceDepth));
                case WallOrientation.East:
                    return new Bounds(
                        new Vector3(halfW - clearanceDepth * 0.5f, centerY, -halfL + distFromCorner + openingWidth * 0.5f),
                        new Vector3(clearanceDepth, openingHeight, openingWidth));
                case WallOrientation.West:
                default:
                    return new Bounds(
                        new Vector3(-halfW + clearanceDepth * 0.5f, centerY, -halfL + distFromCorner + openingWidth * 0.5f),
                        new Vector3(clearanceDepth, openingHeight, openingWidth));
            }
        }

        private static bool HorizontalOverlaps(Bounds a, Bounds b)
        {
            return a.min.x < b.max.x && a.max.x > b.min.x &&
                   a.min.z < b.max.z && a.max.z > b.min.z;
        }

        private static bool BoundsIntersectsSlightlyInset(Bounds a, Bounds b, float inset)
        {
            return (a.min.x + inset) < (b.max.x - inset) && (a.max.x - inset) > (b.min.x + inset) &&
                   (a.min.z + inset) < (b.max.z - inset) && (a.max.z - inset) > (b.min.z + inset) &&
                   (a.min.y + inset) < (b.max.y - inset) && (a.max.y - inset) > (b.min.y + inset);
        }

        private static float HorizontalGapDistance(Bounds a, Bounds b)
        {
            float dx = Mathf.Max(0f, Mathf.Max(a.min.x - b.max.x, b.min.x - a.max.x));
            float dz = Mathf.Max(0f, Mathf.Max(a.min.z - b.max.z, b.min.z - a.max.z));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
