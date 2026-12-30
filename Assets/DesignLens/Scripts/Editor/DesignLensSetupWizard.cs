#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using DesignLens.Data;
using DesignLens.Furniture;
using DesignLens.UI;
using DesignLens.Utilities;

namespace DesignLens.Editor
{
    /// <summary>
    /// One-click Unity Editor Setup Wizard for DesignLens.
    /// Scans all real 3D furniture prefabs in Assets/Assets/Furnitures/ and
    /// Assets/BigFurniturePack/Prefabs/, measures their true Bounds, creates
    /// ScriptableObject FurnitureItem &amp; MaterialOption assets, links existing
    /// textures/thumbnails, populates Resources/DesignLensCatalogue.asset,
    /// configures AR Default Plane material, updates DesignLens PlayerSettings,
    /// and generates the clean DesignLens.unity scene.
    /// </summary>
    public static class DesignLensSetupWizard
    {
        private const string BaseFolder = "Assets/DesignLens";
        private const string CatalogueFolder = "Assets/DesignLens/ScriptableObjects/Catalogue";
        private const string MaterialsDataFolder = "Assets/DesignLens/ScriptableObjects/Materials";
        private const string ResourcesFolder = "Assets/DesignLens/Resources";
        private const string ScenesFolder = "Assets/DesignLens/Scenes";
        private const string PrefabsFolder = "Assets/DesignLens/Prefabs";
        private const string MatsFolder = "Assets/DesignLens/Materials";

        [MenuItem("DesignLens/Configure Project & Build Assets", false, 1)]
        public static void RunFullSetup()
        {
            EnsureFolders();
            ConfigurePlayerSettings();
            Material planeMat = ConfigurePlaneMaterialAndPrefab();

            List<MaterialOption> furnMats = CreateFurnitureMaterials();
            List<MaterialOption> wallMats = CreateWallMaterials();
            List<MaterialOption> floorMats = CreateFloorMaterials();

            FurnitureCatalogue catalogue = CreateOrLoadCatalogueAsset();
            catalogue.items.Clear();
            catalogue.sharedFurnitureMaterials = furnMats;
            catalogue.wallMaterials = wallMats;
            catalogue.floorMaterials = floorMats;

            ImportSofaAssets(catalogue, furnMats);
            ImportBigFurniturePackAssets(catalogue, furnMats);

            EditorUtility.SetDirty(catalogue);
            CreateDesignLensScene(planeMat);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "DesignLens Setup Complete",
                $"Linked {catalogue.items.Count} real 3D furniture items with measured bounds, " +
                $"{furnMats.Count + wallMats.Count + floorMats.Count} material finishes, " +
                "configured AR plane overlay, updated PlayerSettings, and created Assets/DesignLens/Scenes/DesignLens.unity.",
                "Awesome");
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                BaseFolder,
                "Assets/DesignLens/ScriptableObjects",
                CatalogueFolder,
                MaterialsDataFolder,
                ResourcesFolder,
                ScenesFolder,
                PrefabsFolder,
                MatsFolder,
                "Assets/DesignLens/Models",
                "Assets/DesignLens/Textures",
                "Assets/DesignLens/UI/Screens",
                "Assets/DesignLens/UI/Components",
                "Assets/DesignLens/UI/Icons"
            };

            foreach (string f in folders)
            {
                if (!AssetDatabase.IsValidFolder(f))
                {
                    string parent = Path.GetDirectoryName(f).Replace("\\", "/");
                    string name = Path.GetFileName(f);
                    if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
                    {
                        AssetDatabase.CreateFolder(parent, name);
                    }
                }
            }
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "DesignLens";
            PlayerSettings.productName = "DesignLens";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.designlens.app");
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, "com.designlens.app");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.iOS.cameraUsageDescription =
                "DesignLens uses the camera to scan your room and visualize true-to-scale 3D furniture in Augmented Reality.";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        }

        private static Material ConfigurePlaneMaterialAndPrefab()
        {
            string matPath = MatsFolder + "/DesignLensPlane.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, matPath);
            }

            mat.color = DesignLensTheme.PlaneFillHorizontal;
            mat.SetFloat("_Mode", 3f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);

            // Also update legacy plane material so Assets/project.unity planes are visible
            Material legacyPlaneMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/materials/planemat.mat");
            if (legacyPlaneMat != null)
            {
                legacyPlaneMat.color = DesignLensTheme.PlaneFillHorizontal;
                EditorUtility.SetDirty(legacyPlaneMat);
            }

            return mat;
        }

        private static FurnitureCatalogue CreateOrLoadCatalogueAsset()
        {
            string path = ResourcesFolder + "/DesignLensCatalogue.asset";
            FurnitureCatalogue cat = AssetDatabase.LoadAssetAtPath<FurnitureCatalogue>(path);
            if (cat == null)
            {
                cat = ScriptableObject.CreateInstance<FurnitureCatalogue>();
                AssetDatabase.CreateAsset(cat, path);
            }
            return cat;
        }

        private static List<MaterialOption> CreateFurnitureMaterials()
        {
            var list = new List<MaterialOption>();
            list.Add(SaveMat("furn_cloth_1", "Ivory Linen", MaterialTargetType.FurnitureFabric, "#F2EDE4", "Assets/BigFurniturePack/Textures/cloth_1.jpg", null, 0f, 0.22f, new Vector2(3, 3)));
            list.Add(SaveMat("furn_cloth_2", "Warm Taupe Weave", MaterialTargetType.FurnitureFabric, "#A9927D", "Assets/BigFurniturePack/Textures/cloth_2.jpg", null, 0f, 0.25f, new Vector2(3, 3)));
            list.Add(SaveMat("furn_cloth_3", "Muted Sage Fabric", MaterialTargetType.FurnitureFabric, "#6F8876", "Assets/BigFurniturePack/Textures/cloth_3.jpg", null, 0f, 0.24f, new Vector2(3, 3)));
            list.Add(SaveMat("furn_cloth_4", "Charcoal Bouclé", MaterialTargetType.FurnitureFabric, "#3A3835", "Assets/BigFurniturePack/Textures/cloth_4.jpg", null, 0f, 0.20f, new Vector2(3, 3)));
            list.Add(SaveMat("furn_cloth_5", "Sand Textured Cloth", MaterialTargetType.FurnitureFabric, "#D6CBB8", "Assets/BigFurniturePack/Textures/cloth_5.jpg", null, 0f, 0.24f, new Vector2(3, 3)));
            list.Add(SaveMat("furn_leather_cognac", "Cognac Leather", MaterialTargetType.FurnitureLeather, "#8B5434", null, null, 0.05f, 0.58f, Vector2.one));
            list.Add(SaveMat("furn_leather_espresso", "Espresso Leather", MaterialTargetType.FurnitureLeather, "#3E2C22", null, null, 0.05f, 0.62f, Vector2.one));
            list.Add(SaveMat("furn_wood_1", "Honey Oak Wood", MaterialTargetType.FurnitureWood, "#C8A985", "Assets/BigFurniturePack/Textures/wood_1.jpg", null, 0f, 0.42f, Vector2.one));
            list.Add(SaveMat("furn_wood_2", "Smoked Walnut Wood", MaterialTargetType.FurnitureWood, "#6A4E39", "Assets/BigFurniturePack/Textures/wood_2.jpg", null, 0f, 0.48f, Vector2.one));
            list.Add(SaveMat("furn_wood_3", "Ash Natural Wood", MaterialTargetType.FurnitureWood, "#D4C1A9", "Assets/BigFurniturePack/Textures/wood_3.JPG", null, 0f, 0.38f, Vector2.one));
            list.Add(SaveMat("furn_metal_brass", "Brushed Brass", MaterialTargetType.FurnitureMetal, "#B99C6B", null, null, 0.85f, 0.65f, Vector2.one));
            list.Add(SaveMat("furn_metal_black", "Matte Black Metal", MaterialTargetType.FurnitureMetal, "#2B2927", null, null, 0.72f, 0.45f, Vector2.one));
            return list;
        }

        private static List<MaterialOption> CreateWallMaterials()
        {
            var list = new List<MaterialOption>();
            list.Add(SaveMat("wall_warm_ivory", "Warm Ivory Paint", MaterialTargetType.WallPaint, "#F5F1E8", null, null, 0f, 0.12f, Vector2.one));
            list.Add(SaveMat("wall_soft_greige", "Soft Greige Paint", MaterialTargetType.WallPaint, "#D7D0C6", null, null, 0f, 0.12f, Vector2.one));
            list.Add(SaveMat("wall_muted_sage", "Muted Sage Paint", MaterialTargetType.WallPaint, "#B8C4B8", null, null, 0f, 0.14f, Vector2.one));
            list.Add(SaveMat("wall_terracotta", "Clay Terracotta", MaterialTargetType.WallPaint, "#C58D73", null, null, 0f, 0.15f, Vector2.one));
            list.Add(SaveMat("wall_limewash", "Sand Limewash", MaterialTargetType.WallFinish, "#E4DBD0", null, null, 0f, 0.08f, Vector2.one));
            list.Add(SaveMat("wall_linen_paper", "Linen Wallpaper", MaterialTargetType.WallPaper, "#DDD5C8", "Assets/BigFurniturePack/Textures/cloth_1.jpg", null, 0f, 0.10f, new Vector2(4, 4)));
            return list;
        }

        private static List<MaterialOption> CreateFloorMaterials()
        {
            var list = new List<MaterialOption>();
            list.Add(SaveMat("floor_oak", "Natural Wood Flooring", MaterialTargetType.FloorWood, "#FFFFFF", "Assets/BigFurniturePack/Textures/floor.jpg", "Assets/BigFurniturePack/Textures/floor_nm.jpg", 0f, 0.48f, new Vector2(6, 6)));
            list.Add(SaveMat("floor_walnut", "Smoked Walnut Floor", MaterialTargetType.FloorWood, "#8F7058", "Assets/BigFurniturePack/Textures/floor.jpg", "Assets/BigFurniturePack/Textures/floor_nm.jpg", 0f, 0.52f, new Vector2(6, 6)));
            list.Add(SaveMat("floor_marble", "Carrara Marble", MaterialTargetType.FloorMarble, "#EAE8E4", null, null, 0.05f, 0.82f, new Vector2(4, 4)));
            list.Add(SaveMat("floor_travertine", "Travertine Tile", MaterialTargetType.FloorTile, "#D6CAB9", null, null, 0f, 0.55f, new Vector2(4, 4)));
            list.Add(SaveMat("floor_slate", "Architectural Slate", MaterialTargetType.FloorTile, "#616364", null, null, 0f, 0.40f, new Vector2(4, 4)));
            return list;
        }

        private static MaterialOption SaveMat(
            string id, string displayName, MaterialTargetType target, string hex,
            string albedoPath, string normalPath, float metallic, float smoothness, Vector2 tiling)
        {
            string path = $"{MaterialsDataFolder}/{id}.asset";
            MaterialOption opt = AssetDatabase.LoadAssetAtPath<MaterialOption>(path);
            if (opt == null)
            {
                opt = ScriptableObject.CreateInstance<MaterialOption>();
                AssetDatabase.CreateAsset(opt, path);
            }

            opt.materialId = id;
            opt.displayName = displayName;
            opt.targetType = target;
            opt.tintColor = DesignLensTheme.Hex(hex);
            opt.metallic = metallic;
            opt.smoothness = smoothness;
            opt.textureTiling = tiling;
            opt.albedoTexture = !string.IsNullOrEmpty(albedoPath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath) : null;
            opt.normalMap = !string.IsNullOrEmpty(normalPath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath) : null;
            EditorUtility.SetDirty(opt);
            return opt;
        }

        private static void ImportSofaAssets(FurnitureCatalogue catalogue, List<MaterialOption> furnMats)
        {
            AddPrefabItem(catalogue, "sofa_brown", "Walnut Leather Sofa", FurnitureCategory.Sofas,
                "Assets/Assets/Furnitures/Brown Sofa/Brown Sofa.prefab",
                "Assets/Assets/UI/Brown Sofa.png",
                "Rich brown upholstered statement sofa reused from the primary collection.",
                "Modern", "Brown", "Leather", AnchorType.Floor, true, new Vector3(2.10f, 0.85f, 0.90f), furnMats);

            AddPrefabItem(catalogue, "sofa_light_brown", "Sandstone Lounge Sofa", FurnitureCategory.Sofas,
                "Assets/Assets/Furnitures/Light Brown Sofa/Light Brown Sofa.prefab",
                "Assets/Assets/UI/Light Brown Sofa.png",
                "Light brown tailored fabric sofa suited for warm minimalist spaces.",
                "Scandinavian", "Beige", "Fabric", AnchorType.Floor, true, new Vector3(2.05f, 0.84f, 0.88f), furnMats);

            AddPrefabItem(catalogue, "sofa_white", "Ivory Minimalist Sofa", FurnitureCategory.Sofas,
                "Assets/Assets/Furnitures/White Sofa/White Sofa.prefab",
                "Assets/Assets/UI/White Sofa.png",
                "Architectural ivory sofa with sculpted arms and timber legs.",
                "Minimalist", "Ivory", "Fabric", AnchorType.Floor, true, new Vector3(2.15f, 0.82f, 0.92f), furnMats);
        }

        private static void ImportBigFurniturePackAssets(FurnitureCatalogue catalogue, List<MaterialOption> furnMats)
        {
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/BigFurniturePack/Prefabs" });
            foreach (string guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string fileName = Path.GetFileNameWithoutExtension(path);
                string folder = Path.GetDirectoryName(path).Replace("\\", "/");
                FurnitureCategory cat = InferCategory(folder, fileName);
                AnchorType anchor = InferAnchor(cat, fileName);
                string niceName = ToTitleCase(fileName.Replace("_", " "));
                string id = "bfp_" + fileName.ToLowerInvariant().Replace(" ", "_");
                bool featured = fileName == "corner_sofa" || fileName == "bed_1" || fileName == "chair_1" || fileName == "coffee_table_1";

                Vector3 defaultSize = InferDefaultSizeMetres(cat, fileName);
                AddPrefabItem(catalogue, id, niceName, cat, path, null,
                    $"Optimized {cat.ToString().ToLowerInvariant()} 3D model from the interior collection.",
                    "Contemporary", "Neutral", InferMaterialName(cat), anchor, featured, defaultSize, furnMats);
            }
        }

        private static void AddPrefabItem(
            FurnitureCatalogue catalogue,
            string id, string displayName, FurnitureCategory category,
            string prefabPath, string thumbPath, string desc,
            string style, string color, string material,
            AnchorType anchor, bool featured, Vector3 fallbackSizeMetres,
            List<MaterialOption> furnMats)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return;

            string assetPath = $"{CatalogueFolder}/{id}.asset";
            FurnitureItem item = AssetDatabase.LoadAssetAtPath<FurnitureItem>(assetPath);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<FurnitureItem>();
                AssetDatabase.CreateAsset(item, assetPath);
            }

            item.id = id;
            item.displayName = displayName;
            item.category = category;
            item.description = desc;
            item.style = style;
            item.primaryColor = color;
            item.primaryMaterial = material;
            item.prefab = prefab;
            item.anchorType = anchor;
            item.isFeatured = featured;
            item.availableColorNames = new List<string> { color, "Ivory", "Taupe", "Charcoal" };
            item.materialOptions = new List<MaterialOption>(furnMats);

            if (!string.IsNullOrEmpty(thumbPath))
            {
                item.thumbnail = AssetDatabase.LoadAssetAtPath<Sprite>(thumbPath);
            }

            // Measure real-world prefab bounds directly in Editor when reasonable; otherwise use target real-world size
            Vector3 measured = MeasurePrefabBounds(prefab);
            if (measured.x > 0.08f && measured.x < 5.0f && measured.y > 0.08f && measured.y < 3.5f && measured.z > 0.08f && measured.z < 5.0f)
            {
                item.widthMetres = measured.x;
                item.heightMetres = measured.y;
                item.depthMetres = measured.z;
            }
            else
            {
                item.widthMetres = fallbackSizeMetres.x;
                item.heightMetres = fallbackSizeMetres.y;
                item.depthMetres = fallbackSizeMetres.z;
            }

            EditorUtility.SetDirty(item);
            catalogue.items.Add(item);
        }

        private static Vector3 MeasurePrefabBounds(GameObject prefab)
        {
            GameObject temp = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            temp.hideFlags = HideFlags.HideAndDontSave;
            Bounds b = TrueScaleNormalizer.CalculateCombinedLocalBounds(temp);
            Object.DestroyImmediate(temp);
            return b.size;
        }

        private static void CreateDesignLensScene(Material planeMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Directional light for soft realistic furniture shadows
            GameObject lightGo = new GameObject("Directional Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.05f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // AR Session
            GameObject sessionGo = new GameObject("AR Session");
            sessionGo.AddComponent<ARSession>();
            sessionGo.AddComponent<ARInputManager>();

            // AR Session Origin + AR Camera
            GameObject originGo = new GameObject("AR Session Origin");
            ARSessionOrigin origin = originGo.AddComponent<ARSessionOrigin>();

            GameObject camGo = new GameObject("AR Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(originGo.transform, false);
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 20f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<ARCameraManager>();
            camGo.AddComponent<ARCameraBackground>();
            camGo.AddComponent<ARPoseDriver>();
            origin.camera = cam;

            ARPlaneManager planeMgr = originGo.AddComponent<ARPlaneManager>();
            planeMgr.requestedDetectionMode = PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical;
            GameObject defaultPlane = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/prefabs/AR Default Plane.prefab");
            if (defaultPlane != null) planeMgr.planePrefab = defaultPlane;

            originGo.AddComponent<ARRaycastManager>();
            originGo.AddComponent<ARPointCloudManager>();
            originGo.AddComponent<ARAnchorManager>();

            // EventSystem
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            // DesignLens composition root
            GameObject appGo = new GameObject("DesignLens_App");
            appGo.AddComponent<DesignLensAppController>();

            string scenePath = ScenesFolder + "/DesignLens.unity";
            EditorSceneManager.SaveScene(scene, scenePath);

            // Add DesignLens.unity as primary enabled scene in Build Settings
            var buildScenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(scenePath, true),
                new EditorBuildSettingsScene("Assets/project.unity", false)
            };
            EditorBuildSettings.scenes = buildScenes.ToArray();
        }

        private static FurnitureCategory InferCategory(string folder, string fileName)
        {
            string lower = (folder + "/" + fileName).ToLowerInvariant();
            if (lower.Contains("sofa") || lower.Contains("corner_sofa")) return FurnitureCategory.Sofas;
            if (lower.Contains("chair") || lower.Contains("pouf")) return FurnitureCategory.Chairs;
            if (lower.Contains("bed")) return FurnitureCategory.Beds;
            if (lower.Contains("tv_table")) return FurnitureCategory.TVUnits;
            if (lower.Contains("kitchen_table")) return FurnitureCategory.DiningSets;
            if (lower.Contains("coffee_table") || lower.Contains("table")) return FurnitureCategory.Tables;
            if (lower.Contains("cabinet")) return FurnitureCategory.Cabinets;
            if (lower.Contains("rack") || lower.Contains("shelf")) return FurnitureCategory.Shelving;
            if (lower.Contains("torchere") || lower.Contains("lighter")) return FurnitureCategory.Lighting;
            if (lower.Contains("mirror")) return FurnitureCategory.Mirrors;
            if (lower.Contains("kitchen")) return FurnitureCategory.Kitchen;
            if (lower.Contains("bathroom") || lower.Contains("toilet") || lower.Contains("shower") || lower.Contains("washbasin") || lower.Contains("brush") || lower.Contains("towel") || lower.Contains("flasket")) return FurnitureCategory.Bathroom;
            if (lower.Contains("vase") || lower.Contains("plate")) return FurnitureCategory.DecorativeAccessories;
            return FurnitureCategory.DecorativeAccessories;
        }

        private static AnchorType InferAnchor(FurnitureCategory cat, string fileName)
        {
            string lower = fileName.ToLowerInvariant();
            if (cat == FurnitureCategory.Mirrors || lower.Contains("wall_lighter")) return AnchorType.Wall;
            if (lower.Contains("vase") || lower.Contains("plate") || lower.Contains("flasket")) return AnchorType.TableTop;
            return AnchorType.Floor;
        }

        private static string InferMaterialName(FurnitureCategory cat)
        {
            switch (cat)
            {
                case FurnitureCategory.Sofas:
                case FurnitureCategory.Chairs: return "Fabric";
                case FurnitureCategory.Lighting: return "Metal";
                case FurnitureCategory.DecorativeAccessories: return "Ceramic";
                case FurnitureCategory.Bathroom: return "Porcelain";
                default: return "Wood";
            }
        }

        private static Vector3 InferDefaultSizeMetres(FurnitureCategory cat, string fileName)
        {
            switch (cat)
            {
                case FurnitureCategory.Sofas: return new Vector3(2.0f, 0.85f, 0.90f);
                case FurnitureCategory.Beds: return new Vector3(1.65f, 0.95f, 2.05f);
                case FurnitureCategory.Chairs: return new Vector3(0.68f, 0.82f, 0.68f);
                case FurnitureCategory.Tables: return new Vector3(1.20f, 0.45f, 0.65f);
                case FurnitureCategory.DiningSets: return new Vector3(1.60f, 0.76f, 0.90f);
                case FurnitureCategory.TVUnits: return new Vector3(1.60f, 0.50f, 0.42f);
                case FurnitureCategory.Cabinets: return new Vector3(1.10f, 0.90f, 0.45f);
                case FurnitureCategory.Shelving: return new Vector3(0.90f, 1.75f, 0.36f);
                case FurnitureCategory.Lighting: return fileName.Contains("wall") ? new Vector3(0.20f, 0.30f, 0.18f) : new Vector3(0.40f, 1.65f, 0.40f);
                case FurnitureCategory.Mirrors: return new Vector3(0.65f, 0.95f, 0.05f);
                default: return new Vector3(0.40f, 0.45f, 0.40f);
            }
        }

        private static string ToTitleCase(string s)
        {
            return System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(s.ToLowerInvariant());
        }
    }
}
#endif
