using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace StrikeZone
{
    public static class AugWeaponAssetBuilder
    {
        [MenuItem("StrikeZone/Build AUG Weapon Prefab")]
        public static void BuildAugPrefab()
        {
            const string fbxPath = "Assets/Models/Weapons/AUG/AUG.fbx";
            const string texPath = "Assets/Models/Weapons/AUG/Texture/iR7Yqb.png";
            const string outPrefabPath = "Assets/Resources/Weapons/AUG_FPS.prefab";

            AssetDatabase.ImportAsset(texPath);
            AssetDatabase.ImportAsset(fbxPath);

            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null)
            {
                Debug.LogError("[AugWeaponAssetBuilder] Missing AUG.fbx!");
                return;
            }

            Directory.CreateDirectory("Assets/Materials/Weapons");
            Directory.CreateDirectory("Assets/Resources/Weapons");

            Texture2D camoTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Material camoMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Weapons/AUG_Camo.mat");
            if (camoMat == null)
            {
                camoMat = new Material(urp);
                AssetDatabase.CreateAsset(camoMat, "Assets/Materials/Weapons/AUG_Camo.mat");
            }
            camoMat.color = Color.white;
            if (camoMat.HasProperty("_BaseColor")) camoMat.SetColor("_BaseColor", Color.white);
            if (camoTex != null)
            {
                camoMat.mainTexture = camoTex;
                if (camoMat.HasProperty("_BaseMap")) camoMat.SetTexture("_BaseMap", camoTex);
            }
            if (camoMat.HasProperty("_Metallic")) camoMat.SetFloat("_Metallic", 0.16f);
            if (camoMat.HasProperty("_Smoothness")) camoMat.SetFloat("_Smoothness", 0.42f);
            EditorUtility.SetDirty(camoMat);

            Material gunMetalMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Weapons/AUG_Steel.mat");
            if (gunMetalMat == null)
            {
                gunMetalMat = new Material(urp);
                AssetDatabase.CreateAsset(gunMetalMat, "Assets/Materials/Weapons/AUG_Steel.mat");
            }
            Color steelCol = new Color(0.20f, 0.22f, 0.25f);
            gunMetalMat.color = steelCol;
            if (gunMetalMat.HasProperty("_BaseColor")) gunMetalMat.SetColor("_BaseColor", steelCol);
            if (gunMetalMat.HasProperty("_Metallic")) gunMetalMat.SetFloat("_Metallic", 0.70f);
            if (gunMetalMat.HasProperty("_Smoothness")) gunMetalMat.SetFloat("_Smoothness", 0.54f);
            EditorUtility.SetDirty(gunMetalMat);

            GameObject root = new GameObject("AUG_FPS");
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.name = "AUG_Model";
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (Camera cam in model.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(cam.gameObject);
            foreach (Light l in model.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l.gameObject);

            // Strip stray Blender default Cube.014 at (-29.88, 1.67, -5.84)
            var toDestroy = new List<GameObject>();
            foreach (MeshRenderer mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr.gameObject.name == "Cube.014" || mr.bounds.center.x < -10f)
                    toDestroy.Add(mr.gameObject);
            }
            foreach (GameObject go in toDestroy)
                Object.DestroyImmediate(go);

            // Rotate Blender Z-up -> Unity Y-up (-90 deg around X keeps barrel on +X, height +Z -> +Y)
            model.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            model.transform.localScale = Vector3.one;

            Bounds raw = new Bounds();
            bool init = false;
            foreach (MeshRenderer mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                string origName = mr.gameObject.name;
                bool isMag = origName == "Cube.004";
                bool isMetalPart = origName == "Cube.001" || isMag || origName == "Cube.006" || origName == "Cube.007"
                    || origName == "Cube.009" || origName == "Cube.010" || origName == "Cube.013"
                    || origName == "Cylinder" || origName == "Cylinder.001";

                int cnt = Mathf.Max(1, mr.sharedMaterials.Length);
                Material[] mats = new Material[cnt];
                for (int i = 0; i < cnt; i++)
                    mats[i] = isMetalPart ? gunMetalMat : camoMat;
                mr.sharedMaterials = mats;
                mr.gameObject.name = isMag ? "AUG_Magazine" : $"AUG_{origName}";

                if (!init) { raw = mr.bounds; init = true; }
                else raw.Encapsulate(mr.bounds);
            }

            if (init)
            {
                // Scale clean AUG (~8.94 units) -> 0.56f in rifleRoot space (~0.77m world scaled by 1.38)
                float sc = 0.56f / Mathf.Max(0.1f, raw.size.x);
                model.transform.localScale = Vector3.one * sc;

                Bounds sb = new Bounds();
                bool sInit = false;
                foreach (MeshRenderer mr in model.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!sInit) { sb = mr.bounds; sInit = true; }
                    else sb.Encapsulate(mr.bounds);
                }
                if (sInit)
                {
                    // Align grip loop near X~0.02, Y~-0.015, barrel tip X~0.33, top rail Y~0.055, Z centerline -0.0028
                    model.transform.localPosition = new Vector3(-sb.center.x + 0.045f, -sb.center.y + 0.006f, -sb.center.z - 0.0028f);

                    Bounds fb = new Bounds();
                    bool fInit = false;
                    foreach (MeshRenderer mr in model.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (!fInit) { fb = mr.bounds; fInit = true; }
                        else fb.Encapsulate(mr.bounds);
                    }
                    Debug.Log($"[AugBuilder] Clean AUG final bounds={fb.size} min={fb.min} max={fb.max} center={fb.center}");
                }
            }

            AssetDatabase.SaveAssets();
            PrefabUtility.SaveAsPrefabAsset(root, outPrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[AugBuilder] Saved " + outPrefabPath);
        }
    }
}
