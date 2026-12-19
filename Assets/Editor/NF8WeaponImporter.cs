using System.IO;
using UnityEditor;
using UnityEngine;

namespace StrikeZone.EditorTools
{
    public static class NF8WeaponImporter
    {
        private const string FbxPath = "Assets/Models/Weapons/NF8/NF8_Source.fbx";
        private const string TexDir = "Assets/Models/Weapons/NF8/Textures";
        private const string MatPath = "Assets/Materials/Weapons/NF8_PBR.mat";
        private const string MeshOutPath = "Assets/Models/Weapons/NF8/NF8_RifleMesh.asset";
        private const string PrefabOutPath = "Assets/Resources/Weapons/NF8_FPS.prefab";

        [MenuItem("StrikeZone/Import NF-8 Weapon & Icons")]
        public static void ImportNF8AndIcons()
        {
            Directory.CreateDirectory("Assets/Materials/Weapons");
            Directory.CreateDirectory("Assets/Resources/Weapons");
            Directory.CreateDirectory("Assets/Resources/LobbyUI");

            // 1. Configure normal map texture importer
            string normPath = $"{TexDir}/Weapon_Normal.png";
            if (AssetImporter.GetAtPath(normPath) is TextureImporter nImp && nImp.textureType != TextureImporterType.NormalMap)
            {
                nImp.textureType = TextureImporterType.NormalMap;
                nImp.SaveAndReimport();
            }

            // 2. Build URP/Lit PBR Material
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, MatPath);
            }
            mat.shader = lit;

            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/Weapon_Albedo.png");
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normPath);
            Texture2D spec = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/Weapon_Specular.png");
            Texture2D ao = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/Weapon_AO.png");
            Texture2D emis = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/Weapon_Emission.png");

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
            if (normal != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (ao != null && mat.HasProperty("_OcclusionMap"))
                mat.SetTexture("_OcclusionMap", ao);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.55f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.58f);
            if (spec != null && mat.HasProperty("_SpecGlossMap"))
                mat.SetTexture("_SpecGlossMap", spec);
            if (emis != null && mat.HasProperty("_EmissionMap"))
            {
                mat.SetTexture("_EmissionMap", emis);
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(1.0f, 0.55f, 0.22f) * 1.15f);
            }
            EditorUtility.SetDirty(mat);

            // Instantiate FBX temporarily so we preserve the exact rig-relative offset between Body and Magazine!
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (fbx == null)
            {
                Debug.LogError("[NF8Importer] Missing FBX at " + FbxPath);
                return;
            }
            GameObject fbxInst = Object.Instantiate(fbx);
            fbxInst.transform.position = Vector3.zero;
            fbxInst.transform.rotation = Quaternion.identity;
            fbxInst.transform.localScale = Vector3.one;

            Mesh bodyMesh = null;
            Mesh magMesh = null;
            Transform bodyTr = null;
            Transform magTr = null;
            foreach (SkinnedMeshRenderer smr in fbxInst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Debug.Log($"[NF8Importer] SMR '{smr.name}' mesh='{smr.sharedMesh?.name}' verts={smr.sharedMesh?.vertexCount} pos={smr.transform.position}");
                if (smr.sharedMesh != null && smr.sharedMesh.name == "Body") { bodyMesh = smr.sharedMesh; bodyTr = smr.transform; }
                if (smr.sharedMesh != null && smr.sharedMesh.name == "Magazine") { magMesh = smr.sharedMesh; magTr = smr.transform; }
            }
            foreach (MeshFilter mf0 in fbxInst.GetComponentsInChildren<MeshFilter>(true))
            {
                Debug.Log($"[NF8Importer] MF '{mf0.name}' mesh='{mf0.sharedMesh?.name}' verts={mf0.sharedMesh?.vertexCount} pos={mf0.transform.position}");
                if (mf0.sharedMesh != null && mf0.sharedMesh.name == "Body") { bodyMesh = mf0.sharedMesh; bodyTr = mf0.transform; }
                if (mf0.sharedMesh != null && mf0.sharedMesh.name == "Magazine") { magMesh = mf0.sharedMesh; magTr = mf0.transform; }
            }
            if (bodyMesh == null)
            {
                Object.DestroyImmediate(fbxInst);
                Debug.LogError("[NF8Importer] 'Body' mesh not found in NF8_Source.fbx!");
                return;
            }

            // Use Body's exact vertices centered at origin; seat Magazine tightly inside the front angled magwell!
            Vector3 pivotCenter = bodyMesh.bounds.center;
            Mesh bodyCopy = Object.Instantiate(bodyMesh);
            bodyCopy.name = "NF8_BodyMesh";
            Vector3[] bv = bodyCopy.vertices;
            for (int i = 0; i < bv.Length; i++) bv[i] -= pivotCenter;
            bodyCopy.vertices = bv;
            bodyCopy.RecalculateBounds();
            AssetDatabase.DeleteAsset(MeshOutPath);
            AssetDatabase.CreateAsset(bodyCopy, MeshOutPath);

            Mesh magCopy = null;
            Vector3 magWorldDelta = Vector3.zero;
            Quaternion magRelRot = Quaternion.identity;
            string magOutPath = "Assets/Models/Weapons/NF8/NF8_MagMesh.asset";
            if (magMesh != null)
            {
                magCopy = Object.Instantiate(magMesh);
                magCopy.name = "NF8_MagMesh";
                Vector3 magPivot = magCopy.bounds.center;
                Vector3[] mv = magCopy.vertices;
                for (int i = 0; i < mv.Length; i++) mv[i] -= magPivot;
                magCopy.vertices = mv;
                magCopy.RecalculateBounds();
                AssetDatabase.DeleteAsset(magOutPath);
                AssetDatabase.CreateAsset(magCopy, magOutPath);
                // Place magazine cleanly inside the angled front magwell slot of the NF-8 body (below & slightly forward of center)
                magWorldDelta = new Vector3(0.055f, 0.0f, -0.095f);
                if (bodyTr != null && magTr != null)
                    Debug.Log($"[NF8Importer] Raw bodyTr={bodyTr.position} rot={bodyTr.eulerAngles} magTr={magTr.position} rot={magTr.eulerAngles}");
            }
            Object.DestroyImmediate(fbxInst);

            // Build prefab: Body bounds=(0.79, 0.10, 0.30) -> X=length(0.79), Y=thickness(0.10), Z=height(0.30)
            // Rotate X by -90 so Z(height) -> +Y(up) and Y(thickness) -> Z(width), keeping X along barrel!
            GameObject root = new GameObject("NF8_FPS");
            GameObject holder = new GameObject("NF8_Holder");
            holder.transform.SetParent(root.transform, false);
            float normScale = 0.48f / Mathf.Max(0.001f, bodyCopy.bounds.size.x);
            holder.transform.localScale = Vector3.one * normScale;
            holder.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            holder.transform.localPosition = new Vector3(0.13f, 0.012f, -0.0028f);

            GameObject bodyGo = new GameObject("NF8_Body");
            bodyGo.transform.SetParent(holder.transform, false);
            bodyGo.AddComponent<MeshFilter>().sharedMesh = bodyCopy;
            bodyGo.AddComponent<MeshRenderer>().sharedMaterial = mat;

            if (magCopy != null)
            {
                GameObject magGo = new GameObject("NF8_Magazine");
                magGo.transform.SetParent(holder.transform, false);
                magGo.transform.localPosition = magWorldDelta;
                magGo.transform.localRotation = magRelRot;
                magGo.AddComponent<MeshFilter>().sharedMesh = magCopy;
                magGo.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }

            PrefabUtility.SaveAsPrefabAsset(root, PrefabOutPath);
            Debug.Log($"[NF8Importer] Saved {PrefabOutPath} normScale={normScale:F4} hasMag={magCopy != null}");

            // Render crisp Lobby Icon for NF-8 (side profile looking along Z)
            RenderIconFromRoot(root, "Assets/Resources/LobbyUI/Wep_NF8.png", 512, 256, 35f);
            Object.DestroyImmediate(root);

            // Only generate fallback icons if crisp PNGs aren't present yet
            if (!File.Exists("Assets/Resources/LobbyUI/Wep_M249.png"))
                BuildAndRenderM249Icon();
            if (!File.Exists("Assets/Resources/LobbyUI/Wep_G18C.png"))
                BuildAndRenderG18CIcon();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[NF8Importer] DONE importing NF-8 prefab and 3 weapon icons.");
        }

        private static void BuildAndRenderM249Icon()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material steel = MakeMat(lit, new Color(0.18f, 0.20f, 0.23f), 0.78f, 0.55f);
            Material poly = MakeMat(lit, new Color(0.11f, 0.12f, 0.14f), 0.20f, 0.35f);
            Material olive = MakeMat(lit, new Color(0.28f, 0.33f, 0.22f), 0.22f, 0.38f);
            Material bronze = MakeMat(lit, new Color(0.45f, 0.36f, 0.22f), 0.75f, 0.52f);

            GameObject root = new GameObject("TempM249Icon");
            AddBox(root.transform, new Vector3(0.04f, 0.02f, 0f), new Vector3(0.22f, 0.058f, 0.044f), steel);
            AddBox(root.transform, new Vector3(0.04f, 0.055f, 0f), new Vector3(0.16f, 0.014f, 0.038f), bronze);
            AddBox(root.transform, new Vector3(-0.11f, 0.01f, 0f), new Vector3(0.12f, 0.044f, 0.032f), poly);
            AddBox(root.transform, new Vector3(-0.04f, -0.03f, 0f), new Vector3(0.028f, 0.058f, 0.022f), poly);
            AddBox(root.transform, new Vector3(0.21f, 0.028f, 0f), new Vector3(0.165f, 0.044f, 0.040f), poly);
            AddCyl(root.transform, new Vector3(0.32f, 0.028f, 0f), new Vector3(0.018f, 0.145f, 0.018f), new Vector3(0f, 0f, 90f), steel);
            AddBox(root.transform, new Vector3(0.064f, -0.045f, 0f), new Vector3(0.076f, 0.074f, 0.058f), olive);
            AddCyl(root.transform, new Vector3(0.255f, -0.008f, -0.022f), new Vector3(0.008f, 0.056f, 0.008f), new Vector3(0f, 0f, 90f), poly);
            AddCyl(root.transform, new Vector3(0.145f, 0.076f, 0.018f), new Vector3(0.014f, 0.036f, 0.014f), new Vector3(0f, 0f, 90f), poly);
            AddBox(root.transform, new Vector3(0.02f, 0.074f, 0f), new Vector3(0.038f, 0.022f, 0.022f), steel);

            RenderIconFromRoot(root, "Assets/Resources/LobbyUI/Wep_M249.png", 512, 256, 22f);
            Object.DestroyImmediate(root);
        }

        private static void BuildAndRenderG18CIcon()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material slide = MakeMat(lit, new Color(0.14f, 0.16f, 0.19f), 0.72f, 0.56f);
            Material frame = MakeMat(lit, new Color(0.10f, 0.11f, 0.13f), 0.18f, 0.35f);
            Material green = MakeMat(lit, new Color(0.20f, 0.90f, 0.45f), 0.1f, 0.8f);
            Material gold = MakeMat(lit, new Color(0.92f, 0.72f, 0.22f), 0.85f, 0.70f);

            GameObject root = new GameObject("TempG18CIcon");
            AddBox(root.transform, new Vector3(0.03f, 0.06f, 0f), new Vector3(0.185f, 0.032f, 0.028f), slide);
            AddBox(root.transform, new Vector3(0.02f, 0.038f, 0f), new Vector3(0.175f, 0.022f, 0.025f), frame);
            AddBox(root.transform, new Vector3(-0.048f, -0.008f, 0f), new Vector3(0.036f, 0.088f, 0.024f), frame).transform.localRotation = Quaternion.Euler(0f, 0f, -15f);
            AddBox(root.transform, new Vector3(-0.062f, -0.056f, 0f), new Vector3(0.026f, 0.070f, 0.020f), frame).transform.localRotation = Quaternion.Euler(0f, 0f, -15f);
            AddBox(root.transform, new Vector3(0.115f, 0.080f, 0f), new Vector3(0.010f, 0.010f, 0.008f), green);
            AddBox(root.transform, new Vector3(-0.045f, 0.060f, -0.016f), new Vector3(0.012f, 0.010f, 0.008f), gold);
            AddBox(root.transform, new Vector3(0.01f, 0.012f, 0f), new Vector3(0.042f, 0.010f, 0.012f), frame);

            RenderIconFromRoot(root, "Assets/Resources/LobbyUI/Wep_G18C.png", 512, 256, 22f);
            Object.DestroyImmediate(root);
        }

        private static void RenderIconFromRoot(GameObject target, string outPngPath, int w, int h, float fov)
        {
            // Place target far away in isolation so it doesn't collide with scene geometry
            Vector3 isoOrigin = new Vector3(0f, 500f, 0f);
            target.transform.position = isoOrigin;
            target.transform.rotation = Quaternion.identity;

            Bounds b = new Bounds(isoOrigin, Vector3.zero);
            bool hasBounds = false;
            foreach (Renderer r in target.GetComponentsInChildren<Renderer>())
            {
                if (!hasBounds) { b = r.bounds; hasBounds = true; }
                else b.Encapsulate(r.bounds);
            }
            if (!hasBounds) return;

            GameObject camGo = new GameObject("TempIconCam");
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 20f;
            cam.orthographic = true;
            float orthoHalf = Mathf.Max(b.size.y * 0.72f, (b.size.x * 0.58f) / (w / (float)h));
            cam.orthographicSize = Mathf.Max(0.08f, orthoHalf);
            camGo.transform.position = b.center + new Vector3(0f, 0.04f, -2.2f);
            camGo.transform.LookAt(b.center);

            GameObject lGo = new GameObject("TempIconLight");
            Light l = lGo.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 2.0f;
            l.color = new Color(1f, 0.98f, 0.94f);
            lGo.transform.rotation = Quaternion.Euler(28f, 35f, 0f);

            RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            RenderTexture.active = rt;
            cam.Render();

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(outPngPath, tex.EncodeToPNG());
            Debug.Log($"[NF8Importer] Rendered icon {outPngPath} ({w}x{h})");

            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(lGo);
        }

        private static Material MakeMat(Shader sh, Color col, float met, float sm)
        {
            Material m = new Material(sh);
            m.color = col;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", met);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", sm);
            return m;
        }

        private static GameObject AddBox(Transform p, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject AddCyl(Transform p, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }
}
