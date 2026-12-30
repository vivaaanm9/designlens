using System;

namespace DesignLens.Data
{
    /// <summary>
    /// High-level navigation destinations in DesignLens.
    /// </summary>
    public enum AppScreen
    {
        Home = 0,
        RoomScanner = 1,
        Catalogue = 2,
        ARStudio = 3,
        Customization = 4,
        Measurements = 5,
        SavedDesigns = 6,
        SettingsHelp = 7
    }

    /// <summary>
    /// Supported furniture and interior product categories.
    /// </summary>
    public enum FurnitureCategory
    {
        All = 0,
        Sofas = 1,
        Chairs = 2,
        Tables = 3,
        Beds = 4,
        Wardrobes = 5,
        Cabinets = 6,
        DiningSets = 7,
        TVUnits = 8,
        Desks = 9,
        Shelving = 10,
        Lighting = 11,
        DecorativeAccessories = 12,
        Mirrors = 13,
        Kitchen = 14,
        Bathroom = 15
    }

    /// <summary>
    /// Physical surface type required for placing a furniture item in AR.
    /// </summary>
    public enum AnchorType
    {
        Floor = 0,
        Wall = 1,
        TableTop = 2,
        Ceiling = 3
    }

    /// <summary>
    /// Units supported for room measurements and furniture dimensions.
    /// Internal Unity simulation always stores values in metres (1 unit = 1 m).
    /// </summary>
    public enum MeasurementUnit
    {
        Centimetres = 0,
        Metres = 1,
        FeetInches = 2
    }

    /// <summary>
    /// Cardinal orientation of a room wall in the local room coordinate frame.
    /// </summary>
    public enum WallOrientation
    {
        North = 0,
        East = 1,
        South = 2,
        West = 3,
        Custom = 4
    }

    /// <summary>
    /// Target surface for material and finish customization.
    /// </summary>
    public enum MaterialTargetType
    {
        FurnitureFabric = 0,
        FurnitureLeather = 1,
        FurnitureWood = 2,
        FurnitureMetal = 3,
        WallPaint = 4,
        WallPaper = 5,
        WallFinish = 6,
        FloorWood = 7,
        FloorMarble = 8,
        FloorTile = 9
    }

    /// <summary>
    /// Spatial validation severity displayed with traffic-light semantics.
    /// </summary>
    public enum ValidationSeverity
    {
        Valid = 0,    // Green: placement meets configured constraints
        Warning = 1,  // Amber: potential clearance concern or approximate geometry
        Invalid = 2   // Red: collision, overlap, wrong surface, or exceeds room bounds
    }

    /// <summary>
    /// High-level state of the AR scanning and tracking session.
    /// </summary>
    public enum ARScanState
    {
        Initializing = 0,
        PermissionDenied = 1,
        Unsupported = 2,
        Scanning = 3,
        SurfaceReady = 4,
        TrackingLost = 5,
        SessionError = 6
    }

    /// <summary>
    /// Active interaction mode inside the AR Design Studio.
    /// </summary>
    public enum StudioInteractionMode
    {
        SelectAndManipulate = 0,
        PlaceFurniture = 1,
        CalibratePointA = 2,
        CalibratePointB = 3
    }

    /// <summary>
    /// Catalogue sort orders.
    /// </summary>
    public enum CatalogueSortMode
    {
        NameAscending = 0,
        NameDescending = 1,
        WidthAscending = 2,
        WidthDescending = 3,
        Category = 4
    }

    /// <summary>
    /// Serializable 3D vector helper safe for JsonUtility without extra references.
    /// </summary>
    [Serializable]
    public struct SerializableVector3
    {
        public float x;
        public float y;
        public float z;

        public SerializableVector3(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        public SerializableVector3(UnityEngine.Vector3 v)
        {
            x = v.x;
            y = v.y;
            z = v.z;
        }

        public UnityEngine.Vector3 ToVector3()
        {
            return new UnityEngine.Vector3(x, y, z);
        }
    }

    /// <summary>
    /// Serializable RGBA color helper safe for JsonUtility.
    /// </summary>
    [Serializable]
    public struct SerializableColor
    {
        public float r;
        public float g;
        public float b;
        public float a;

        public SerializableColor(UnityEngine.Color c)
        {
            r = c.r;
            g = c.g;
            b = c.b;
            a = c.a;
        }

        public UnityEngine.Color ToColor()
        {
            return new UnityEngine.Color(r, g, b, a);
        }
    }
}
