using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DesignLens.Data;
using DesignLens.Utilities;

namespace DesignLens.Catalogue
{
    /// <summary>
    /// Provides searchable, filterable, sortable access to the DesignLens furniture catalogue
    /// and material swatch library. Loads the generated ScriptableObject asset from Resources,
    /// or builds a metadata-accurate bootstrap list if the Editor wizard has not been run yet.
    /// </summary>
    public class CatalogueManager : MonoBehaviour
    {
        [SerializeField] private FurnitureCatalogue catalogueAsset;

        public FurnitureCatalogue Catalogue => catalogueAsset;
        public IReadOnlyList<FurnitureItem> AllItems => _items;
        public IReadOnlyList<MaterialOptionData> FurnitureMaterials => _furnitureMaterials;
        public IReadOnlyList<MaterialOptionData> WallMaterials => _wallMaterials;
        public IReadOnlyList<MaterialOptionData> FloorMaterials => _floorMaterials;
        public bool UsingBootstrapCatalogue { get; private set; }

        public event Action OnCatalogueLoaded;

        private readonly List<FurnitureItem> _items = new List<FurnitureItem>();
        private readonly List<MaterialOptionData> _furnitureMaterials = new List<MaterialOptionData>();
        private readonly List<MaterialOptionData> _wallMaterials = new List<MaterialOptionData>();
        private readonly List<MaterialOptionData> _floorMaterials = new List<MaterialOptionData>();

        private void Awake()
        {
            InitializeCatalogue();
        }

        public void InitializeCatalogue()
        {
            if (catalogueAsset == null)
            {
                catalogueAsset = Resources.Load<FurnitureCatalogue>("DesignLensCatalogue");
            }

            _items.Clear();
            _furnitureMaterials.Clear();
            _wallMaterials.Clear();
            _floorMaterials.Clear();

            if (catalogueAsset != null && catalogueAsset.items.Count > 0)
            {
                UsingBootstrapCatalogue = false;
                for (int i = 0; i < catalogueAsset.items.Count; i++)
                {
                    if (catalogueAsset.items[i] != null)
                        _items.Add(catalogueAsset.items[i]);
                }

                CopyMaterials(catalogueAsset.sharedFurnitureMaterials, _furnitureMaterials);
                CopyMaterials(catalogueAsset.wallMaterials, _wallMaterials);
                CopyMaterials(catalogueAsset.floorMaterials, _floorMaterials);
            }
            else
            {
                UsingBootstrapCatalogue = true;
                BuildDefaultMetadataCatalogue();
                BuildDefaultMaterials();
                AppLogger.Info("Loaded default furniture metadata catalogue. Run DesignLens > Configure Project & Build Assets in Unity to link all 3D prefabs & thumbnails.");
            }

            if (_furnitureMaterials.Count == 0 || _wallMaterials.Count == 0 || _floorMaterials.Count == 0)
            {
                BuildDefaultMaterials();
            }

            OnCatalogueLoaded?.Invoke();
        }

        public FurnitureItem FindItemById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i] != null && _items[i].id == id) return _items[i];
            }
            return null;
        }

        public MaterialOptionData FindMaterialById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            MaterialOptionData found = FindInList(_furnitureMaterials, id);
            if (found != null) return found;
            found = FindInList(_wallMaterials, id);
            if (found != null) return found;
            return FindInList(_floorMaterials, id);
        }

        public List<FurnitureItem> Query(
            string searchText,
            FurnitureCategory category,
            string styleFilter,
            string colorFilter,
            string materialFilter,
            float maxWidthMetres,
            CatalogueSortMode sortMode)
        {
            string q = string.IsNullOrWhiteSpace(searchText) ? string.Empty : searchText.Trim().ToLowerInvariant();
            string style = NormalizeFilter(styleFilter);
            string color = NormalizeFilter(colorFilter);
            string mat = NormalizeFilter(materialFilter);

            IEnumerable<FurnitureItem> result = _items.Where(item =>
            {
                if (item == null) return false;
                if (category != FurnitureCategory.All && item.category != category) return false;
                if (maxWidthMetres > 0.01f && item.widthMetres > maxWidthMetres) return false;
                if (!string.IsNullOrEmpty(style) && !MatchesField(item.style, style)) return false;
                if (!string.IsNullOrEmpty(color) && !MatchesColor(item, color)) return false;
                if (!string.IsNullOrEmpty(mat) && !MatchesField(item.primaryMaterial, mat)) return false;

                if (!string.IsNullOrEmpty(q))
                {
                    bool hit =
                        (item.displayName ?? "").ToLowerInvariant().Contains(q) ||
                        (item.description ?? "").ToLowerInvariant().Contains(q) ||
                        item.category.ToString().ToLowerInvariant().Contains(q) ||
                        (item.style ?? "").ToLowerInvariant().Contains(q) ||
                        (item.primaryMaterial ?? "").ToLowerInvariant().Contains(q) ||
                        (item.primaryColor ?? "").ToLowerInvariant().Contains(q);
                    if (!hit) return false;
                }

                return true;
            });

            switch (sortMode)
            {
                case CatalogueSortMode.NameDescending:
                    result = result.OrderByDescending(i => i.displayName);
                    break;
                case CatalogueSortMode.WidthAscending:
                    result = result.OrderBy(i => i.widthMetres);
                    break;
                case CatalogueSortMode.WidthDescending:
                    result = result.OrderByDescending(i => i.widthMetres);
                    break;
                case CatalogueSortMode.Category:
                    result = result.OrderBy(i => i.category.ToString()).ThenBy(i => i.displayName);
                    break;
                case CatalogueSortMode.NameAscending:
                default:
                    result = result.OrderBy(i => i.displayName);
                    break;
            }

            return result.ToList();
        }

        public List<FurnitureItem> GetFeaturedItems(int maxCount = 6)
        {
            List<FurnitureItem> featured = _items.Where(i => i != null && i.isFeatured).Take(maxCount).ToList();
            if (featured.Count == 0)
            {
                featured = _items.Where(i => i != null).Take(maxCount).ToList();
            }
            return featured;
        }

        public List<string> GetAvailableStyles()
        {
            return _items.Where(i => i != null && !string.IsNullOrWhiteSpace(i.style))
                .Select(i => i.style.Trim()).Distinct().OrderBy(s => s).ToList();
        }

        public List<string> GetAvailableColors()
        {
            return _items.Where(i => i != null && !string.IsNullOrWhiteSpace(i.primaryColor))
                .Select(i => i.primaryColor.Trim()).Distinct().OrderBy(s => s).ToList();
        }

        public List<string> GetAvailableMaterials()
        {
            return _items.Where(i => i != null && !string.IsNullOrWhiteSpace(i.primaryMaterial))
                .Select(i => i.primaryMaterial.Trim()).Distinct().OrderBy(s => s).ToList();
        }

        private static string NormalizeFilter(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw) || raw.Equals("All", StringComparison.OrdinalIgnoreCase)) return string.Empty;
            return raw.Trim().ToLowerInvariant();
        }

        private static bool MatchesField(string field, string filterLower)
        {
            return !string.IsNullOrEmpty(field) && field.ToLowerInvariant().Contains(filterLower);
        }

        private static bool MatchesColor(FurnitureItem item, string colorLower)
        {
            if (MatchesField(item.primaryColor, colorLower)) return true;
            if (item.availableColorNames != null)
            {
                for (int i = 0; i < item.availableColorNames.Count; i++)
                {
                    if (MatchesField(item.availableColorNames[i], colorLower)) return true;
                }
            }
            return false;
        }

        private static void CopyMaterials(List<MaterialOption> src, List<MaterialOptionData> dst)
        {
            if (src == null) return;
            for (int i = 0; i < src.Count; i++)
            {
                if (src[i] != null) dst.Add(src[i].ToRuntimeCopy());
            }
        }

        private static MaterialOptionData FindInList(List<MaterialOptionData> list, string id)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].materialId == id) return list[i];
            }
            return null;
        }

        private void BuildDefaultMetadataCatalogue()
        {
            // Mirrors real repository assets in Assets/Assets/Furnitures and Assets/BigFurniturePack/Prefabs.
            // Editor Setup Wizard links the actual prefabs, thumbnails, and measured mesh Bounds.
            AddItem("sofa_brown", "Walnut Leather Sofa", FurnitureCategory.Sofas, "Deep warm brown upholstered sofa with hardwood frame.", 2.10f, 0.90f, 0.85f, "Modern", "Brown", "Leather", AnchorType.Floor, true);
            AddItem("sofa_light_brown", "Sandstone Lounge Sofa", FurnitureCategory.Sofas, "Light brown tailored fabric sofa for bright contemporary living rooms.", 2.05f, 0.88f, 0.84f, "Scandinavian", "Beige", "Fabric", AnchorType.Floor, true);
            AddItem("sofa_white", "Ivory Minimalist Sofa", FurnitureCategory.Sofas, "Architectural white sofa with low-profile timber feet.", 2.15f, 0.92f, 0.82f, "Minimalist", "Ivory", "Fabric", AnchorType.Floor, true);
            AddItem("sofa_corner", "Corner Sectional Sofa", FurnitureCategory.Sofas, "Spacious L-shaped sectional sofa suited for open living areas.", 2.75f, 1.80f, 0.82f, "Contemporary", "Grey", "Fabric", AnchorType.Floor, true);
            AddItem("chair_1", "Atelier Accent Chair", FurnitureCategory.Chairs, "Curved lounge chair designed for reading corners.", 0.72f, 0.74f, 0.82f, "Modern", "Taupe", "Fabric", AnchorType.Floor, true);
            AddItem("chair_2", "Classic Timber Armchair", FurnitureCategory.Chairs, "Structured wooden armchair with padded upholstery.", 0.68f, 0.70f, 0.85f, "Classic", "Brown", "Wood", AnchorType.Floor, false);
            AddItem("pouf_1", "Soft Fabric Pouf", FurnitureCategory.Chairs, "Versatile low ottoman stool for living or bedroom spaces.", 0.50f, 0.50f, 0.42f, "Minimalist", "Beige", "Fabric", AnchorType.Floor, false);
            AddItem("table_coffee_1", "Oak Coffee Table", FurnitureCategory.Tables, "Low rectangular coffee table with warm wood grain.", 1.20f, 0.60f, 0.42f, "Scandinavian", "Oak", "Wood", AnchorType.Floor, true);
            AddItem("table_dining_1", "Nordic Dining Table", FurnitureCategory.DiningSets, "Clean-lined four-to-six seater dining table.", 1.80f, 0.90f, 0.76f, "Scandinavian", "Oak", "Wood", AnchorType.Floor, false);
            AddItem("desk_table_1", "Studio Work Desk", FurnitureCategory.Desks, "Spacious surface ideal for a minimalist home office.", 1.40f, 0.70f, 0.75f, "Minimalist", "Walnut", "Wood", AnchorType.Floor, false);
            AddItem("bed_1", "Platform Queen Bed", FurnitureCategory.Beds, "Low-profile platform bed with upholstered headboard.", 1.68f, 2.12f, 0.98f, "Modern", "Beige", "Wood", AnchorType.Floor, true);
            AddItem("cabinet_1", "Sideboard Storage Cabinet", FurnitureCategory.Cabinets, "Multi-door credenza cabinet for dining or living storage.", 1.60f, 0.45f, 0.82f, "Contemporary", "Walnut", "Wood", AnchorType.Floor, false);
            AddItem("wardrobe_rack", "Open Shelving Rack", FurnitureCategory.Shelving, "Tall architectural display shelf for books and decor.", 0.90f, 0.36f, 1.85f, "Minimalist", "Oak", "Wood", AnchorType.Floor, false);
            AddItem("tv_table_1", "Low Media Console", FurnitureCategory.TVUnits, "Wide TV console with recessed cable management shelves.", 1.80f, 0.42f, 0.50f, "Modern", "Walnut", "Wood", AnchorType.Floor, false);
            AddItem("torchere_1", "Floor Lamp Torchere", FurnitureCategory.Lighting, "Tall ambient floor lamp with soft warm shade.", 0.38f, 0.38f, 1.65f, "Modern", "Brass", "Metal", AnchorType.Floor, false);
            AddItem("wall_lighter", "Wall Sconce Light", FurnitureCategory.Lighting, "Architectural wall-mounted sconce fixture.", 0.18f, 0.16f, 0.32f, "Minimalist", "Charcoal", "Metal", AnchorType.Wall, false);
            AddItem("mirror_1", "Framed Wall Mirror", FurnitureCategory.Mirrors, "Wall-mounted rectangular mirror to brighten interiors.", 0.65f, 0.05f, 0.95f, "Modern", "Oak", "Wood", AnchorType.Wall, false);
            AddItem("vase_1", "Ceramic Accent Vase", FurnitureCategory.DecorativeAccessories, "Sculptural tabletop ceramic vase.", 0.22f, 0.22f, 0.36f, "Minimalist", "Ivory", "Ceramic", AnchorType.TableTop, false);
        }

        private void AddItem(
            string id, string displayName, FurnitureCategory category, string description,
            float w, float d, float h, string style, string color, string mat,
            AnchorType anchor, bool featured)
        {
            var item = ScriptableObject.CreateInstance<FurnitureItem>();
            item.name = id;
            item.id = id;
            item.displayName = displayName;
            item.category = category;
            item.description = description;
            item.widthMetres = w;
            item.depthMetres = d;
            item.heightMetres = h;
            item.style = style;
            item.primaryColor = color;
            item.primaryMaterial = mat;
            item.anchorType = anchor;
            item.isFeatured = featured;
            item.availableColorNames = new List<string> { color, "Ivory", "Taupe", "Charcoal" };
            _items.Add(item);
        }

        private void BuildDefaultMaterials()
        {
            if (_furnitureMaterials.Count == 0)
            {
                _furnitureMaterials.Add(MakeMat("mat_ivory_linen", "Ivory Linen", MaterialTargetType.FurnitureFabric, "#EDE8DF", 0f, 0.22f));
                _furnitureMaterials.Add(MakeMat("mat_warm_taupe", "Warm Taupe", MaterialTargetType.FurnitureFabric, "#A9927D", 0f, 0.25f));
                _furnitureMaterials.Add(MakeMat("mat_sage_weave", "Sage Weave", MaterialTargetType.FurnitureFabric, "#6F8876", 0f, 0.24f));
                _furnitureMaterials.Add(MakeMat("mat_charcoal_boucle", "Charcoal Bouclé", MaterialTargetType.FurnitureFabric, "#3A3835", 0f, 0.20f));
                _furnitureMaterials.Add(MakeMat("mat_cognac_leather", "Cognac Leather", MaterialTargetType.FurnitureLeather, "#8B5434", 0.05f, 0.58f));
                _furnitureMaterials.Add(MakeMat("mat_espresso_leather", "Espresso Leather", MaterialTargetType.FurnitureLeather, "#3E2C22", 0.05f, 0.62f));
                _furnitureMaterials.Add(MakeMat("mat_natural_oak", "Natural Oak", MaterialTargetType.FurnitureWood, "#C4A482", 0f, 0.42f));
                _furnitureMaterials.Add(MakeMat("mat_dark_walnut", "Dark Walnut", MaterialTargetType.FurnitureWood, "#5A4030", 0f, 0.48f));
                _furnitureMaterials.Add(MakeMat("mat_brushed_brass", "Brushed Brass", MaterialTargetType.FurnitureMetal, "#B99C6B", 0.85f, 0.65f));
                _furnitureMaterials.Add(MakeMat("mat_matte_black", "Matte Black Metal", MaterialTargetType.FurnitureMetal, "#2B2927", 0.72f, 0.45f));
            }

            if (_wallMaterials.Count == 0)
            {
                _wallMaterials.Add(MakeMat("wall_warm_ivory", "Warm Ivory Paint", MaterialTargetType.WallPaint, "#F5F1E8", 0f, 0.12f));
                _wallMaterials.Add(MakeMat("wall_soft_greige", "Soft Greige Paint", MaterialTargetType.WallPaint, "#D7D0C6", 0f, 0.12f));
                _wallMaterials.Add(MakeMat("wall_muted_sage", "Muted Sage Paint", MaterialTargetType.WallPaint, "#B8C4B8", 0f, 0.14f));
                _wallMaterials.Add(MakeMat("wall_terracotta", "Clay Terracotta", MaterialTargetType.WallPaint, "#C58D73", 0f, 0.15f));
                _wallMaterials.Add(MakeMat("wall_limewash", "Sand Limewash", MaterialTargetType.WallFinish, "#E4DBD0", 0f, 0.08f));
                _wallMaterials.Add(MakeMat("wall_linen_paper", "Textured Linen Wallpaper", MaterialTargetType.WallPaper, "#DDD5C8", 0f, 0.10f));
            }

            if (_floorMaterials.Count == 0)
            {
                _floorMaterials.Add(MakeMat("floor_oak", "Honey Oak Wood", MaterialTargetType.FloorWood, "#C39E76", 0f, 0.48f));
                _floorMaterials.Add(MakeMat("floor_walnut", "Smoked Walnut", MaterialTargetType.FloorWood, "#6B503B", 0f, 0.52f));
                _floorMaterials.Add(MakeMat("floor_marble", "Carrara Marble", MaterialTargetType.FloorMarble, "#EAE8E4", 0.05f, 0.82f));
                _floorMaterials.Add(MakeMat("floor_travertine", "Warm Travertine Tile", MaterialTargetType.FloorTile, "#D6CAB9", 0f, 0.55f));
                _floorMaterials.Add(MakeMat("floor_slate", "Architectural Slate Tile", MaterialTargetType.FloorTile, "#616364", 0f, 0.40f));
            }
        }

        private static MaterialOptionData MakeMat(string id, string name, MaterialTargetType target, string hex, float metallic, float smoothness)
        {
            return new MaterialOptionData
            {
                materialId = id,
                displayName = name,
                targetType = target,
                tintColor = DesignLensTheme.Hex(hex),
                metallic = metallic,
                smoothness = smoothness,
                textureTiling = target >= MaterialTargetType.FloorWood ? new Vector2(4f, 4f) : Vector2.one
            };
        }
    }
}
