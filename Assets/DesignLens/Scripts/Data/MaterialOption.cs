using System;
using UnityEngine;

namespace DesignLens.Data
{
    /// <summary>
    /// ScriptableObject describing a reusable finish/material swatch for furniture, walls, or flooring.
    /// </summary>
    [CreateAssetMenu(fileName = "NewMaterialOption", menuName = "DesignLens/Material Option")]
    public class MaterialOption : ScriptableObject
    {
        public string materialId;
        public string displayName;
        public MaterialTargetType targetType = MaterialTargetType.FurnitureFabric;
        public Color tintColor = Color.white;
        public Texture2D albedoTexture;
        public Texture2D normalMap;
        public Material sourceMaterial;
        [Range(0f, 1f)] public float metallic = 0f;
        [Range(0f, 1f)] public float smoothness = 0.35f;
        public Vector2 textureTiling = Vector2.one;
        public bool isDefaultOption;

        public MaterialOptionData ToRuntimeCopy()
        {
            return new MaterialOptionData
            {
                materialId = materialId,
                displayName = displayName,
                targetType = targetType,
                tintColor = tintColor,
                albedoTexture = albedoTexture,
                normalMap = normalMap,
                sourceMaterial = sourceMaterial,
                metallic = metallic,
                smoothness = smoothness,
                textureTiling = textureTiling,
                isDefaultOption = isDefaultOption
            };
        }
    }

    /// <summary>
    /// Lightweight runtime material option usable both from ScriptableObjects and
    /// built-in fallback definitions when assets are created dynamically.
    /// </summary>
    [Serializable]
    public class MaterialOptionData
    {
        public string materialId;
        public string displayName;
        public MaterialTargetType targetType;
        public Color tintColor = Color.white;
        public Texture2D albedoTexture;
        public Texture2D normalMap;
        public Material sourceMaterial;
        public float metallic;
        public float smoothness = 0.35f;
        public Vector2 textureTiling = Vector2.one;
        public bool isDefaultOption;
    }
}
