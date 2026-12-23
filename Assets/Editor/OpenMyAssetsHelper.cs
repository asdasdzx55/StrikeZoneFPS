using UnityEditor;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Helper menu items that open Unity Package Manager directly to the user's
    /// newly added Asset Store packs so Download is just 1 click away!
    /// </summary>
    public static class OpenMyAssetsHelper
    {
        [MenuItem("StrikeZone/Asset Store/1. Download Country House FREE (Old House Map)")]
        public static void OpenCountryHouse() => OpenAssetStoreItem("125731", "Сountry House FREE");

        [MenuItem("StrikeZone/Asset Store/2. Download Insurgent (Urban)")]
        public static void OpenInsurgentUrban() => OpenAssetStoreItem("277398", "Insurgent (Urban)");

        [MenuItem("StrikeZone/Asset Store/3. Download Sci-Fi Trooper Man v3")]
        public static void OpenSciFiTrooper() => OpenAssetStoreItem("279548", "Sci-Fi Trooper Man v3");

        [MenuItem("StrikeZone/Asset Store/4. Download Sci-Fi Space Soldier PolygonR")]
        public static void OpenSpaceSoldier() => OpenAssetStoreItem("66384", "Sci Fi Space Soldier PolygonR");

        [MenuItem("StrikeZone/Asset Store/5. Download Morbid Creatures Mutant 1")]
        public static void OpenMutant1() => OpenAssetStoreItem("289874", "Morbid Creatures: Mutant 1");

        private static void OpenAssetStoreItem(string assetId, string label)
        {
            Debug.Log($"[OpenMyAssetsHelper] Opening Package Manager for {label} ({assetId})...");
            EditorApplication.delayCall += () =>
            {
                EditorApplication.ExecuteMenuItem("Window/Package Manager");
                Application.OpenURL($"com.unity3d.kharma:content/{assetId}");
            };
        }
    }
}
