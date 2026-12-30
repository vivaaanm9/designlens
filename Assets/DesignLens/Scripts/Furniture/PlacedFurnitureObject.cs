using System;
using System.Collections.Generic;
using UnityEngine;
using DesignLens.Data;
using DesignLens.Utilities;

namespace DesignLens.Furniture
{
    /// <summary>
    /// Attached to every placed furniture instance in the AR Design Studio.
    /// Holds metadata, serializable state, original material snapshots (for reset),
    /// selection ring visual, and traffic-light validation border feedback.
    /// </summary>
    public class PlacedFurnitureObject : MonoBehaviour
    {
        public string InstanceId { get; private set; }
        public FurnitureItem ItemMetadata { get; private set; }
        public BoxCollider BoundingCollider { get; private set; }
        public Vector3 BaseDimensionsMetres { get; private set; }
        public float UserScaleFactor { get; private set; } = 1.0f;
        public string PrimaryMaterialId { get; private set; }
        public Color PrimaryTint { get; private set; } = Color.white;
        public bool IsSelected { get; private set; }
        public bool IsLocked { get; set; }
        public ValidationSeverity ValidationStatus { get; private set; } = ValidationSeverity.Valid;
        public string ValidationSummary { get; private set; } = "Valid placement.";

        private Renderer[] _modelRenderers;
        private Material[][] _originalMaterials;
        private GameObject _selectionRing;
        private Renderer _selectionRingRenderer;
        private readonly List<MaterialSelectionEntry> _materialOverrides = new List<MaterialSelectionEntry>();

        public Vector3 CurrentWorldDimensions => BaseDimensionsMetres * UserScaleFactor;

        public void Initialize(
            string instanceId,
            FurnitureItem metadata,
            Vector3 baseDimensionsMetres,
            BoxCollider collider)
        {
            InstanceId = string.IsNullOrEmpty(instanceId) ? Guid.NewGuid().ToString("N") : instanceId;
            ItemMetadata = metadata;
            BaseDimensionsMetres = baseDimensionsMetres;
            BoundingCollider = collider;

            // Cache model renderers & their original materials for non-destructive reset
            List<Renderer> list = new List<Renderer>();
            Renderer[] all = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].gameObject.name != "DesignLens_SelectionRing")
                {
                    list.Add(all[i]);
                }
            }
            _modelRenderers = list.ToArray();
            _originalMaterials = new Material[_modelRenderers.Length][];
            for (int i = 0; i < _modelRenderers.Length; i++)
            {
                Material[] shared = _modelRenderers[i].sharedMaterials;
                _originalMaterials[i] = new Material[shared.Length];
                Array.Copy(shared, _originalMaterials[i], shared.Length);
            }

            CreateSelectionRing();
            SetSelected(false);
        }

        public Renderer[] GetModelRenderers()
        {
            return _modelRenderers ?? new Renderer[0];
        }

        public void ApplyUserScale(float requestedFactor)
        {
            float minS = ItemMetadata != null ? ItemMetadata.minScaleFactor : 0.8f;
            float maxS = ItemMetadata != null ? ItemMetadata.maxScaleFactor : 1.3f;
            UserScaleFactor = Mathf.Clamp(requestedFactor, minS, maxS);
            transform.localScale = Vector3.one * UserScaleFactor;
            UpdateSelectionRingSize();
        }

        public void ResetTransform(Vector3 originalPosition, Quaternion originalRotation)
        {
            transform.position = originalPosition;
            transform.rotation = originalRotation;
            ApplyUserScale(1.0f);
        }

        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            if (_selectionRing != null)
            {
                _selectionRing.SetActive(selected || ValidationStatus != ValidationSeverity.Valid);
                UpdateRingColor();
            }
        }

        public void SetValidationState(ValidationSeverity severity, string summary)
        {
            ValidationStatus = severity;
            ValidationSummary = summary;
            if (_selectionRing != null)
            {
                _selectionRing.SetActive(IsSelected || severity != ValidationSeverity.Valid);
                UpdateRingColor();
            }
        }

        /// <summary>
        /// Applies a material finish ONLY to this furniture instance (instanced copies)
        /// so unrelated placed items are never modified unintentionally.
        /// </summary>
        public void ApplyMaterialOption(MaterialOptionData option)
        {
            if (option == null || _modelRenderers == null) return;

            PrimaryMaterialId = option.materialId;
            PrimaryTint = option.tintColor;
            _materialOverrides.Clear();

            for (int r = 0; r < _modelRenderers.Length; r++)
            {
                Renderer rend = _modelRenderers[r];
                if (rend == null) continue;
                Material[] mats = rend.materials; // instanced copy scoped to this object

                for (int s = 0; s < mats.Length; s++)
                {
                    Material mat = mats[s];
                    if (mat == null) continue;

                    if (option.sourceMaterial != null)
                    {
                        Material copy = new Material(option.sourceMaterial);
                        copy.color = option.tintColor;
                        mats[s] = copy;
                    }
                    else
                    {
                        if (mat.HasProperty("_Color")) mat.color = option.tintColor;
                        if (option.albedoTexture != null && mat.HasProperty("_MainTex"))
                        {
                            mat.mainTexture = option.albedoTexture;
                            mat.mainTextureScale = option.textureTiling;
                        }
                        if (option.normalMap != null && mat.HasProperty("_BumpMap"))
                        {
                            mat.SetTexture("_BumpMap", option.normalMap);
                            mat.EnableKeyword("_NORMALMAP");
                        }
                        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", option.metallic);
                        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", option.smoothness);
                    }

                    _materialOverrides.Add(new MaterialSelectionEntry
                    {
                        rendererIndex = r,
                        materialSlotIndex = s,
                        materialId = option.materialId,
                        tintColor = new SerializableColor(option.tintColor)
                    });
                }

                rend.materials = mats;
            }
        }

        public void RestoreOriginalMaterials()
        {
            if (_modelRenderers == null || _originalMaterials == null) return;
            for (int r = 0; r < _modelRenderers.Length && r < _originalMaterials.Length; r++)
            {
                if (_modelRenderers[r] != null && _originalMaterials[r] != null)
                {
                    _modelRenderers[r].sharedMaterials = _originalMaterials[r];
                }
            }
            PrimaryMaterialId = string.Empty;
            PrimaryTint = Color.white;
            _materialOverrides.Clear();
        }

        /// <summary>
        /// Computes world-space horizontal footprint bounds for spatial validation.
        /// </summary>
        public Bounds GetWorldBounds()
        {
            if (BoundingCollider != null)
            {
                return BoundingCollider.bounds;
            }
            return new Bounds(transform.position + Vector3.up * 0.4f, CurrentWorldDimensions);
        }

        public PlacedFurnitureData ToData()
        {
            return new PlacedFurnitureData
            {
                instanceId = InstanceId,
                furnitureId = ItemMetadata != null ? ItemMetadata.id : string.Empty,
                displayName = ItemMetadata != null ? ItemMetadata.displayName : gameObject.name,
                anchorType = ItemMetadata != null ? ItemMetadata.anchorType : AnchorType.Floor,
                position = new SerializableVector3(transform.position),
                eulerRotation = new SerializableVector3(transform.rotation.eulerAngles),
                userScaleFactor = UserScaleFactor,
                baseDimensionsMetres = new SerializableVector3(BaseDimensionsMetres),
                primaryMaterialId = PrimaryMaterialId,
                primaryTint = new SerializableColor(PrimaryTint),
                materialOverrides = new List<MaterialSelectionEntry>(_materialOverrides),
                isLocked = IsLocked
            };
        }

        private void CreateSelectionRing()
        {
            _selectionRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _selectionRing.name = "DesignLens_SelectionRing";
            _selectionRing.transform.SetParent(transform, false);

            Collider c = _selectionRing.GetComponent<Collider>();
            if (c != null) Destroy(c);

            _selectionRingRenderer = _selectionRing.GetComponent<Renderer>();
            if (_selectionRingRenderer != null)
            {
                Material mat = new Material(Shader.Find("Standard"));
                mat.SetFloat("_Mode", 3f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.renderQueue = 3050;
                _selectionRingRenderer.material = mat;
                _selectionRingRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            UpdateSelectionRingSize();
            UpdateRingColor();
        }

        private void UpdateSelectionRingSize()
        {
            if (_selectionRing == null) return;
            float footprint = Mathf.Max(BaseDimensionsMetres.x, BaseDimensionsMetres.z) * 1.12f;
            _selectionRing.transform.localPosition = new Vector3(0f, 0.006f, 0f);
            _selectionRing.transform.localScale = new Vector3(Mathf.Max(0.25f, footprint), 0.004f, Mathf.Max(0.25f, footprint));
        }

        private void UpdateRingColor()
        {
            if (_selectionRingRenderer == null || _selectionRingRenderer.material == null) return;

            Color c;
            switch (ValidationStatus)
            {
                case ValidationSeverity.Invalid:
                    c = new Color(DesignLensTheme.ErrorRed.r, DesignLensTheme.ErrorRed.g, DesignLensTheme.ErrorRed.b, 0.45f);
                    break;
                case ValidationSeverity.Warning:
                    c = new Color(DesignLensTheme.WarningAmber.r, DesignLensTheme.WarningAmber.g, DesignLensTheme.WarningAmber.b, 0.40f);
                    break;
                case ValidationSeverity.Valid:
                default:
                    c = IsSelected
                        ? new Color(DesignLensTheme.SuccessGreen.r, DesignLensTheme.SuccessGreen.g, DesignLensTheme.SuccessGreen.b, 0.38f)
                        : new Color(DesignLensTheme.SuccessGreen.r, DesignLensTheme.SuccessGreen.g, DesignLensTheme.SuccessGreen.b, 0.14f);
                    break;
            }

            _selectionRingRenderer.material.color = c;
        }
    }
}
