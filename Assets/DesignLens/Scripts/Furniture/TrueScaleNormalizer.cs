using UnityEngine;
using DesignLens.Data;

namespace DesignLens.Furniture
{
    /// <summary>
    /// Computes accurate combined mesh Bounds across child renderers, normalizes arbitrary
    /// 3D model pivots so floor furniture rests squarely at local Y = 0 (and wall furniture
    /// backs align cleanly to local Z = 0), and validates/applies true-to-scale dimensions
    /// in metres without distorting model aspect ratios.
    /// </summary>
    public static class TrueScaleNormalizer
    {
        public static Bounds CalculateCombinedLocalBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return new Bounds(Vector3.zero, Vector3.one * 0.5f);
            }

            // Temporarily evaluate in root-local coordinates
            Matrix4x4 worldToLocal = root.transform.worldToLocalMatrix;
            bool initialized = false;
            Bounds localBounds = new Bounds();

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r is LineRenderer || r is ParticleSystemRenderer) continue;
                Bounds b = r.bounds;
                Vector3 min = b.min;
                Vector3 max = b.max;

                Vector3[] corners =
                {
                    new Vector3(min.x, min.y, min.z),
                    new Vector3(max.x, min.y, min.z),
                    new Vector3(min.x, max.y, min.z),
                    new Vector3(min.x, min.y, max.z),
                    new Vector3(max.x, max.y, min.z),
                    new Vector3(max.x, min.y, max.z),
                    new Vector3(min.x, max.y, max.z),
                    new Vector3(max.x, max.y, max.z)
                };

                for (int c = 0; c < 8; c++)
                {
                    Vector3 lp = worldToLocal.MultiplyPoint3x4(corners[c]);
                    if (!initialized)
                    {
                        localBounds = new Bounds(lp, Vector3.zero);
                        initialized = true;
                    }
                    else
                    {
                        localBounds.Encapsulate(lp);
                    }
                }
            }

            return initialized ? localBounds : new Bounds(Vector3.zero, Vector3.one * 0.5f);
        }

        /// <summary>
        /// Wraps an instantiated model under a clean parent container so the container's
        /// pivot is centered horizontally and anchored precisely at floor (Y=0) or wall (Z=0).
        /// Applies uniform scale matching real-world dimensions without stretching.
        /// </summary>
        public static GameObject NormalizeAndWrap(
            GameObject modelInstance,
            FurnitureItem metadata,
            float calibrationFactor,
            out Vector3 measuredSizeMetres,
            out BoxCollider boundingCollider)
        {
            GameObject container = new GameObject(metadata != null ? metadata.displayName : modelInstance.name);
            container.transform.position = Vector3.zero;
            container.transform.rotation = Quaternion.identity;
            container.transform.localScale = Vector3.one;

            modelInstance.transform.SetParent(container.transform, false);
            modelInstance.transform.localPosition = Vector3.zero;
            if (metadata != null)
            {
                modelInstance.transform.localRotation = Quaternion.Euler(metadata.defaultEulerRotation);
            }
            else
            {
                modelInstance.transform.localRotation = Quaternion.identity;
            }

            Bounds rawBounds = CalculateCombinedLocalBounds(container);
            Vector3 rawSize = rawBounds.size;

            float safeCalib = Mathf.Clamp(calibrationFactor <= 0.01f ? 1f : calibrationFactor, 0.5f, 2.0f);
            float scaleMultiplier = 1f;

            if (metadata != null && metadata.enforceTrueScale && rawSize.x > 0.001f && rawSize.y > 0.001f && rawSize.z > 0.001f)
            {
                Vector3 target = metadata.RealWorldSizeMetres;
                // Compute uniform scale factor using the dominant real-world dimension
                // so the original furniture geometry is NEVER arbitrarily stretched.
                float sx = target.x / rawSize.x;
                float sy = target.y / rawSize.y;
                float sz = target.z / rawSize.z;
                scaleMultiplier = Mathf.Clamp((sx + sy + sz) / 3f, 0.005f, 100f);

                // If aspect ratio agrees closely, use exact width match for best real-world accuracy
                float maxRatioDiff = Mathf.Max(Mathf.Abs(sx - sy), Mathf.Max(Mathf.Abs(sy - sz), Mathf.Abs(sx - sz))) / Mathf.Max(0.0001f, scaleMultiplier);
                if (maxRatioDiff < 0.35f)
                {
                    scaleMultiplier = sx;
                }
            }

            scaleMultiplier *= safeCalib;
            modelInstance.transform.localScale *= scaleMultiplier;

            Bounds scaledBounds = CalculateCombinedLocalBounds(container);
            Vector3 offset = Vector3.zero;

            if (metadata != null && metadata.anchorType == AnchorType.Wall)
            {
                offset = new Vector3(
                    -scaledBounds.center.x,
                    -scaledBounds.center.y,
                    -scaledBounds.min.z);
            }
            else
            {
                // Anchor bottom center directly onto local Y = 0
                offset = new Vector3(
                    -scaledBounds.center.x,
                    -scaledBounds.min.y,
                    -scaledBounds.center.z);
            }

            modelInstance.transform.localPosition += offset;

            Bounds finalBounds = CalculateCombinedLocalBounds(container);
            measuredSizeMetres = finalBounds.size;

            // Ensure single clean BoxCollider on container for reliable selection & overlap validation
            boundingCollider = container.GetComponent<BoxCollider>();
            if (boundingCollider == null)
            {
                boundingCollider = container.AddComponent<BoxCollider>();
            }
            boundingCollider.center = finalBounds.center;
            boundingCollider.size = new Vector3(
                Mathf.Max(0.05f, finalBounds.size.x),
                Mathf.Max(0.05f, finalBounds.size.y),
                Mathf.Max(0.05f, finalBounds.size.z));

            // Configure shadow casting & receiving for realistic AR grounding
            Renderer[] renderers = modelInstance.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderers[i].receiveShadows = true;
            }

            return container;
        }
    }
}
