using System.Collections.Generic;
using UnityEngine;

namespace DesignLens.Data
{
    /// <summary>
    /// Master ScriptableObject storing furniture metadata and true-to-scale dimensions in metres.
    /// Unity convention: 1 world unit = 1 metre.
    /// </summary>
    [CreateAssetMenu(fileName = "NewFurnitureItem", menuName = "DesignLens/Furniture Item")]
    public class FurnitureItem : ScriptableObject
    {
        [Header("Identity")]
        public string id;
        public string displayName;
        public FurnitureCategory category = FurnitureCategory.Sofas;
        [TextArea(2, 4)] public string description;
        public string style = "Contemporary";
        public string primaryColor = "Neutral";
        public string primaryMaterial = "Fabric";
        public string manufacturer;
        public bool hasPriceInfo;
        public float priceAmount;
        public string currencySymbol = "₹";

        [Header("3D Asset References")]
        public GameObject prefab;
        public string resourcesPrefabPath;
        public Sprite thumbnail;
        public string resourcesThumbnailPath;

        [Header("True-to-Scale Dimensions (Metres)")]
        [Tooltip("Left-to-right width in metres (e.g., 2.10 for a 210 cm sofa).")]
        public float widthMetres = 1.0f;
        [Tooltip("Front-to-back depth in metres (e.g., 0.90 for a 90 cm sofa).")]
        public float depthMetres = 0.8f;
        [Tooltip("Bottom-to-top height in metres (e.g., 0.85 for an 85 cm sofa).")]
        public float heightMetres = 0.8f;
        [Tooltip("When true, normalizer validates mesh bounds against real-world dimensions.")]
        public bool enforceTrueScale = true;
        public Vector3 defaultEulerRotation = Vector3.zero;
        public AnchorType anchorType = AnchorType.Floor;

        [Header("Scale Adjustment Limits")]
        [Range(0.5f, 1f)] public float minScaleFactor = 0.85f;
        [Range(1f, 2f)] public float maxScaleFactor = 1.25f;

        [Header("Clearance Guidance (Metres)")]
        public float recommendedClearanceFront = 0.6f;
        public float recommendedClearanceSides = 0.15f;

        [Header("Available Customizations")]
        public List<MaterialOption> materialOptions = new List<MaterialOption>();
        public List<string> availableColorNames = new List<string>();
        public bool isFeatured;

        public Vector3 RealWorldSizeMetres => new Vector3(
            Mathf.Max(0.05f, widthMetres),
            Mathf.Max(0.05f, heightMetres),
            Mathf.Max(0.05f, depthMetres));
    }
}
