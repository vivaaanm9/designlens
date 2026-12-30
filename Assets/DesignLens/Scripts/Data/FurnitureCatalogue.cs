using System.Collections.Generic;
using UnityEngine;

namespace DesignLens.Data
{
    /// <summary>
    /// Master catalogue ScriptableObject aggregating all available furniture items and finishes.
    /// Place generated asset at Assets/DesignLens/Resources/DesignLensCatalogue.asset for auto-loading.
    /// </summary>
    [CreateAssetMenu(fileName = "DesignLensCatalogue", menuName = "DesignLens/Furniture Catalogue")]
    public class FurnitureCatalogue : ScriptableObject
    {
        public string catalogueVersion = "1.0.0";
        public List<FurnitureItem> items = new List<FurnitureItem>();
        public List<MaterialOption> sharedFurnitureMaterials = new List<MaterialOption>();
        public List<MaterialOption> wallMaterials = new List<MaterialOption>();
        public List<MaterialOption> floorMaterials = new List<MaterialOption>();

        public FurnitureItem FindById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].id == id)
                {
                    return items[i];
                }
            }
            return null;
        }
    }
}
