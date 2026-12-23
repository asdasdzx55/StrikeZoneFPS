using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Phase A: Imports all 5 downloaded Unity Asset Store packages, converts Built-in/Legacy
    /// materials to Universal Render Pipeline/Lit (zero pink materials!), and logs exact rig types
    /// & bounding boxes so Phase B builds CountryHouse.unity, real AK-47, and real skins accurately.
    /// </summary>
    public static class ImportV45Packages
    {
        public static void RunPhaseA()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string storeRoot = Path.Combine(appData, "Unity", "Asset Store-5.x");
            string[] matchNames =
            {
                "ountry House FREE.unitypackage",
                "Insurgent Urban.unitypackage",
                "Sci Fi Space Soldier PolygonR.unitypackage",
                "FREE Sci-Fi Trooper Man v3.unitypackage",
                "Morbid Creatures Mutant 1.unitypackage",
            };

            foreach (string target in matchNames)
            {
                string[] found = Directory.GetFiles(storeRoot, "*" + target, SearchOption.AllDirectories);
                if (found.Length == 0)
                {
                    Debug.LogWarning($"[ImportV45] Package not found: {target}");
                    continue;
                }
                Debug.Log($"[ImportV45] Importing: {found[0]}");
                AssetDatabase.ImportPackage(found[0], interactive: false);
            }

            AssetDatabase.Refresh();
            ConvertFolderMaterialsToUrp("Assets/ALP_Assets");
            ConvertFolderMaterialsToUrp("Assets/ArtStore3D");
            ConvertFolderMaterialsToUrp("Assets/SciFi_Space_Soldier");
            ConvertFolderMaterialsToUrp("Assets/Sci-FI_Trooper_Man_v.3");
            ConvertFolderMaterialsToUrp("Assets/Mutant1");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Log exact bounds & rig info for Phase B!
            LogPrefabInfo("Assets/ALP_Assets/country house01/Prefabs/House_Prefab.prefab");
            LogPrefabInfo("Assets/ALP_Assets/country house01/Prefabs/House_Green_Prefab.prefab");
            LogPrefabInfo("Assets/ArtStore3D/Insurgent (Urban)/Prefab/InsurgentUrban.prefab");
            LogPrefabInfo("Assets/ArtStore3D/Insurgent (Urban)/Prefab/Ak47.prefab");
            LogPrefabInfo("Assets/SciFi_Space_Soldier/Prefabs/Space_Soldier_A.prefab");
            LogPrefabInfo("Assets/Sci-FI_Trooper_Man_v.3/Prefabs/SK_SciFiTrooperManV3.prefab");
            LogPrefabInfo("Assets/Mutant1/Prefab/Mutated1.prefab");

            Debug.Log("[ImportV45] PHASE_A_COMPLETE!");
        }

        public static void ConvertAndLog()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            ConvertFolderMaterialsToUrp("Assets/ALP_Assets");
            ConvertFolderMaterialsToUrp("Assets/ArtStore3D");
            ConvertFolderMaterialsToUrp("Assets/SciFi_Space_Soldier");
            ConvertFolderMaterialsToUrp("Assets/Sci-FI_Trooper_Man_v.3");
            ConvertFolderMaterialsToUrp("Assets/Mutant1");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            LogPrefabInfo("Assets/ALP_Assets/country house01/Prefabs/House_Prefab.prefab");
            LogPrefabInfo("Assets/ALP_Assets/country house01/Prefabs/House_Green_Prefab.prefab");
            LogPrefabInfo("Assets/ArtStore3D/Insurgent (Urban)/Prefab/InsurgentUrban.prefab");
            LogPrefabInfo("Assets/ArtStore3D/Insurgent (Urban)/Prefab/Ak47.prefab");
            LogPrefabInfo("Assets/SciFi_Space_Soldier/Prefabs/Space_Soldier_A.prefab");
            LogPrefabInfo("Assets/Sci-FI_Trooper_Man_v.3/Prefabs/SK_SciFiTrooperManV3.prefab");
            LogPrefabInfo("Assets/Mutant1/Prefab/Mutated1.prefab");
            Debug.Log("[ImportV45] CONVERT_AND_LOG_COMPLETE!");
        }

        public static void ConvertFolderMaterialsToUrp(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return;
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) { Debug.LogError("[ImportV45] Missing URP/Lit shader!"); return; }

            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { folder });
            int converted = 0;
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null) continue;
                string sn = mat.shader.name;
                if (sn.StartsWith("Universal Render Pipeline/")) continue;

                Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                Vector2 mainScale = mat.HasProperty("_MainTex") ? mat.GetTextureScale("_MainTex") : Vector2.one;
                Color col = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                Texture bumpTex = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
                float bumpScale = mat.HasProperty("_BumpScale") ? mat.GetFloat("_BumpScale") : 1f;
                Texture metTex = mat.HasProperty("_MetallicGlossMap") ? mat.GetTexture("_MetallicGlossMap") : null;
                float metallic = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0.1f;
                float gloss = mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : (mat.HasProperty("_Smoothness") ? mat.GetFloat("_Smoothness") : 0.35f);
                Texture occTex = mat.HasProperty("_OcclusionMap") ? mat.GetTexture("_OcclusionMap") : null;
                Texture emTex = mat.HasProperty("_EmissionMap") ? mat.GetTexture("_EmissionMap") : null;
                Color emCol = mat.HasProperty("_EmissionColor") ? mat.GetColor("_EmissionColor") : Color.black;
                bool isCutout = sn.Contains("Cutout") || (mat.HasProperty("_Mode") && Mathf.RoundToInt(mat.GetFloat("_Mode")) == 1);

                mat.shader = urpLit;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                if (mainTex != null && mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", mainTex);
                    mat.SetTextureScale("_BaseMap", mainScale);
                }
                if (bumpTex != null && mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", bumpTex);
                    mat.SetFloat("_BumpScale", bumpScale);
                    mat.EnableKeyword("_NORMALMAP");
                }
                if (metTex != null && mat.HasProperty("_MetallicGlossMap"))
                {
                    mat.SetTexture("_MetallicGlossMap", metTex);
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metTex != null ? 1f : Mathf.Clamp01(metallic));
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", metTex != null ? 0.85f : Mathf.Clamp01(gloss));
                if (occTex != null && mat.HasProperty("_OcclusionMap")) mat.SetTexture("_OcclusionMap", occTex);
                if (emTex != null || emCol.maxColorComponent > 0.02f)
                {
                    mat.EnableKeyword("_EMISSION");
                    if (emTex != null && mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", emTex);
                    if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emCol);
                }
                if (isCutout)
                {
                    mat.SetFloat("_AlphaClip", 1f);
                    mat.SetFloat("_Cutoff", 0.4f);
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.renderQueue = 2450;
                }
                EditorUtility.SetDirty(mat);
                converted++;
            }
            Debug.Log($"[ImportV45] {folder}: converted {converted} material(s) to URP/Lit.");
        }

        private static void LogPrefabInfo(string path)
        {
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) { Debug.LogWarning($"[ImportV45] Missing prefab: {path}"); return; }
            Animator anim = go.GetComponentInChildren<Animator>(true);
            string rigInfo = anim != null ? $"anim=true human={anim.isHuman} avatar={(anim.avatar != null ? anim.avatar.name : "null")}" : "anim=false";
            Bounds b = new Bounds(Vector3.zero, Vector3.zero);
            bool hasB = false;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!hasB) { b = r.bounds; hasB = true; }
                else b.Encapsulate(r.bounds);
            }
            int cols = go.GetComponentsInChildren<Collider>(true).Length;
            Debug.Log($"[ImportV45] PREFAB {path} | {rigInfo} | size={b.size} | center={b.center} | colliders={cols}");
        }
    }
}
