using System;
using System.Collections.Generic;
using UnityEngine;
using DesignLens.Data;
using DesignLens.Utilities;

namespace DesignLens.Catalogue
{
    /// <summary>
    /// Cached asynchronous/safe loader for furniture prefabs and thumbnails.
    /// Avoids loading the entire catalogue into memory simultaneously and provides
    /// clear fallback state when a 3D asset reference is missing or fails to load.
    /// </summary>
    public class AssetLoader : MonoBehaviour
    {
        private readonly Dictionary<string, GameObject> _prefabCache = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Sprite> _thumbnailCache = new Dictionary<string, Sprite>();

        public void LoadPrefabAsync(FurnitureItem item, Action<GameObject, bool, string> onLoaded)
        {
            if (item == null)
            {
                onLoaded?.Invoke(null, false, "No furniture item specified.");
                return;
            }

            if (item.prefab != null)
            {
                onLoaded?.Invoke(item.prefab, true, string.Empty);
                return;
            }

            if (_prefabCache.TryGetValue(item.id, out GameObject cached) && cached != null)
            {
                onLoaded?.Invoke(cached, true, string.Empty);
                return;
            }

            if (!string.IsNullOrEmpty(item.resourcesPrefabPath))
            {
                ResourceRequest request = Resources.LoadAsync<GameObject>(item.resourcesPrefabPath);
                request.completed += _ =>
                {
                    GameObject loaded = request.asset as GameObject;
                    if (loaded != null)
                    {
                        _prefabCache[item.id] = loaded;
                        onLoaded?.Invoke(loaded, true, string.Empty);
                    }
                    else
                    {
                        string msg = $"3D model for '{item.displayName}' could not be loaded. Run DesignLens > Configure Project & Build Assets in Unity.";
                        AppLogger.Warn(msg);
                        onLoaded?.Invoke(null, false, msg);
                    }
                };
                return;
            }

            string err = $"No 3D prefab assigned for '{item.displayName}'. Run DesignLens > Configure Project & Build Assets in Unity to link repository models.";
            AppLogger.Warn(err);
            onLoaded?.Invoke(null, false, err);
        }

        public GameObject LoadPrefabImmediate(FurnitureItem item)
        {
            if (item == null) return null;
            if (item.prefab != null) return item.prefab;

            if (_prefabCache.TryGetValue(item.id, out GameObject cached) && cached != null)
            {
                return cached;
            }

            if (!string.IsNullOrEmpty(item.resourcesPrefabPath))
            {
                GameObject loaded = Resources.Load<GameObject>(item.resourcesPrefabPath);
                if (loaded != null)
                {
                    _prefabCache[item.id] = loaded;
                    return loaded;
                }
            }

            return null;
        }

        public Sprite LoadThumbnail(FurnitureItem item)
        {
            if (item == null) return null;
            if (item.thumbnail != null) return item.thumbnail;

            if (_thumbnailCache.TryGetValue(item.id, out Sprite cached) && cached != null)
            {
                return cached;
            }

            if (!string.IsNullOrEmpty(item.resourcesThumbnailPath))
            {
                Sprite loaded = Resources.Load<Sprite>(item.resourcesThumbnailPath);
                if (loaded != null)
                {
                    _thumbnailCache[item.id] = loaded;
                    return loaded;
                }
            }

            return null;
        }

        /// <summary>
        /// Creates a clear visual wireframe-style fallback indicator mesh if a model fails to load,
        /// sized to the item's true real-world dimensions so scale remains accurate.
        /// </summary>
        public static GameObject CreateFallbackBox(FurnitureItem item)
        {
            GameObject root = new GameObject((item != null ? item.displayName : "MissingModel") + "_Fallback");
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "MissingAssetBounds";
            box.transform.SetParent(root.transform, false);

            Vector3 size = item != null ? item.RealWorldSizeMetres : new Vector3(1f, 0.8f, 0.8f);
            box.transform.localScale = size;
            box.transform.localPosition = new Vector3(0f, size.y * 0.5f, 0f);

            Renderer r = box.GetComponent<Renderer>();
            if (r != null)
            {
                Material mat = new Material(Shader.Find("Standard"));
                mat.color = new Color(0.75f, 0.70f, 0.64f, 0.75f);
                mat.SetFloat("_Mode", 3f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.renderQueue = 3000;
                r.material = mat;
            }

            Collider c = box.GetComponent<Collider>();
            if (c != null) Destroy(c);

            return root;
        }

        public void ClearCache()
        {
            _prefabCache.Clear();
            _thumbnailCache.Clear();
            Resources.UnloadUnusedAssets();
        }
    }
}
