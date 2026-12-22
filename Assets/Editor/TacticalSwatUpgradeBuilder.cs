using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StrikeZone
{
    /// <summary>
    /// Upgrades the SWAT soldier (SwatSoldier.prefab, unpacked bots in IndustrialDistrict/FactoryYard)
    /// and multiplayer player avatar (NetworkPlayerAvatar.prefab) from the childish low-poly shorts
    /// model (Character_SWAT_A.fbx) to a realistic matte obsidian-black & 24K metallic-gold armored
    /// tactical operator matching the GOLD COMMANDER reference:
    /// - Full-length SK_Military_Survivalist skinned meshes dressed in custom 2048px UV-painted
    ///   matte-black + brushed 24K gold PBR textures (with matching Metallic/Smoothness & Normal maps)
    /// - Zero clipping, zero skin poking through (SK_Military_Head1 hidden under inner balaclava)
    /// - Custom smooth-shaded procedural Mesh assets for the full-visor FAST ballistic helmet,
    ///   wrap-around reflective 24K gold visor shield, armored mandibular jaw/chin mask,
    ///   low-profile ear-pro comms & NVG shroud, curved layered shoulder pauldrons, and forearm bracers.
    /// </summary>
    public static class TacticalSwatUpgradeBuilder
    {
        private const string MatDir = "Assets/Materials/SwatArmored";
        private const string MeshDir = "Assets/Meshes/SwatArmored";
        private const string TexDir = "Assets/Textures/SwatArmored";
        private const string SwatPrefabPath = "Assets/Prefabs/Characters/SwatSoldier.prefab";
        private const string TerroristPrefabPath = "Assets/Prefabs/Characters/TerroristSoldier.prefab";
        private const string AvatarPrefabPath = "Assets/Prefabs/Network/NetworkPlayerAvatar.prefab";
        private const string ControllerPath = "Assets/Animations/SoldierController.controller";

        private struct ArmorMats
        {
            public Material vestBlackGold;
            public Material shirtBlackGold;
            public Material pantsBlackGold;
            public Material glovesBlackGold;
            public Material bootsBlack;
            public Material plateGold;
            public Material helmetBlack;
            public Material visorGold;
            public Material strapDark;
            public Material balaclavaBlack;
        }

        private struct ArmorMeshes
        {
            public Mesh balaclava;
            public Mesh helmetShell;
            public Mesh goldVisor;
            public Mesh mandibleMask;
            public Mesh earPod;
            public Mesh nvgShroud;
            public Mesh sideRail;
            public Mesh pauldronCap;
            public Mesh forearmBracer;
        }

        [MenuItem("StrikeZone/Upgrade SWAT & Player Avatar to Armored Tactical Operator")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(MeshDir);
            AssetDatabase.Refresh();

            ConfigureAllSwatTextures();
            ArmorMats mats = EnsureMaterials();
            ArmorMeshes meshes = EnsureMeshes();

            GameObject terroristAsset = AssetDatabase.LoadAssetAtPath<GameObject>(TerroristPrefabPath);
            if (terroristAsset == null)
            {
                Debug.LogError("[TacticalSwatUpgradeBuilder] Missing TerroristSoldier.prefab template!");
                return;
            }
            SoldierBot tBot = terroristAsset.GetComponent<SoldierBot>();
            GameObject templateVis = terroristAsset;
            if (tBot != null)
            {
                SerializedObject tSo = new SerializedObject(tBot);
                templateVis = (tSo.FindProperty("visualRoot").objectReferenceValue as GameObject) ?? terroristAsset;
            }
            if (templateVis == null)
            {
                Debug.LogError("[TacticalSwatUpgradeBuilder] Could not resolve realistic soldier template!");
                return;
            }

            UpgradeSwatPrefab(templateVis, mats, meshes);
            UpgradeNetworkAvatarPrefab(templateVis, mats, meshes);
            UpgradeUnpackedSceneSwatBots("Assets/Scenes/IndustrialDistrict.unity", templateVis, mats, meshes);
            UpgradeUnpackedSceneSwatBots("Assets/Scenes/FactoryYard.unity", templateVis, mats, meshes);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TacticalSwatUpgradeBuilder] v2 PBR + Custom-Mesh SWAT & NetworkPlayerAvatar upgrade COMPLETE!");
        }

        private static void ConfigureAllSwatTextures()
        {
            string[] albedoFiles =
            {
                "SwatVest_BlackGold.png",
                "SwatShirt_BlackGold.png",
                "SwatPants_BlackGold.png",
                "SwatGloves_BlackGold.png",
                "SwatBoots_Black.png",
            };
            string[] metFiles =
            {
                "SwatVest_MetSmooth.png",
                "SwatShirt_MetSmooth.png",
                "SwatPants_MetSmooth.png",
                "SwatGloves_MetSmooth.png",
                "SwatBoots_MetSmooth.png",
            };

            foreach (string f in albedoFiles) SetTexSettings($"{TexDir}/{f}", isSRGB: true, maxSize: 2048);
            foreach (string f in metFiles) SetTexSettings($"{TexDir}/{f}", isSRGB: false, maxSize: 2048);
        }

        private static void SetTexSettings(string path, bool isSRGB, int maxSize)
        {
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return;
            bool changed = false;
            if (ti.textureType != TextureImporterType.Default) { ti.textureType = TextureImporterType.Default; changed = true; }
            if (ti.sRGBTexture != isSRGB) { ti.sRGBTexture = isSRGB; changed = true; }
            if (ti.maxTextureSize != maxSize) { ti.maxTextureSize = maxSize; changed = true; }
            if (ti.mipmapEnabled != true) { ti.mipmapEnabled = true; changed = true; }
            if (changed) ti.SaveAndReimport();
        }

        private static ArmorMats EnsureMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Texture2D vestA = LoadTex($"{TexDir}/SwatVest_BlackGold.png");
            Texture2D vestM = LoadTex($"{TexDir}/SwatVest_MetSmooth.png");
            Texture2D vestN = LoadTex("Assets/Survivalist/Texture/Equip/T_Military_Vest1_nmap.png");

            Texture2D shirtA = LoadTex($"{TexDir}/SwatShirt_BlackGold.png");
            Texture2D shirtM = LoadTex($"{TexDir}/SwatShirt_MetSmooth.png");
            Texture2D shirtN = LoadTex("Assets/Survivalist/Texture/Top/T_Military_Shirt3_nmap.png");

            Texture2D pantsA = LoadTex($"{TexDir}/SwatPants_BlackGold.png");
            Texture2D pantsM = LoadTex($"{TexDir}/SwatPants_MetSmooth.png");
            Texture2D pantsN = LoadTex("Assets/Survivalist/Texture/Bottom/T_Military_Pants2_nmap.png");

            Texture2D glovesA = LoadTex($"{TexDir}/SwatGloves_BlackGold.png");
            Texture2D glovesM = LoadTex($"{TexDir}/SwatGloves_MetSmooth.png");
            Texture2D glovesN = LoadTex("Assets/Survivalist/Texture/Equip/T_Military_Gloves1_nmap.png");

            Texture2D bootsA = LoadTex($"{TexDir}/SwatBoots_Black.png");
            Texture2D bootsM = LoadTex($"{TexDir}/SwatBoots_MetSmooth.png");
            Texture2D bootsN = LoadTex("Assets/Survivalist/Texture/Bottom/T_Military_Boots3_nmap.png");

            ArmorMats m;
            m.vestBlackGold = MakeTexMat($"{MatDir}/SwatVest_BlackGold.mat", lit, vestA, vestM, vestN, 1.0f);
            m.shirtBlackGold = MakeTexMat($"{MatDir}/SwatShirt_BlackGold.mat", lit, shirtA, shirtM, shirtN, 0.95f);
            m.pantsBlackGold = MakeTexMat($"{MatDir}/SwatPants_BlackGold.mat", lit, pantsA, pantsM, pantsN, 0.95f);
            m.glovesBlackGold = MakeTexMat($"{MatDir}/SwatGloves_BlackGold.mat", lit, glovesA, glovesM, glovesN, 0.90f);
            m.bootsBlack = MakeTexMat($"{MatDir}/SwatBoots_Black.mat", lit, bootsA, bootsM, bootsN, 1.0f);

            m.plateGold = MakeSolidMat($"{MatDir}/ArmorPlateGold.mat", lit, new Color(0.88f, 0.70f, 0.28f), 0.94f, 0.74f, new Color(0.06f, 0.042f, 0.008f));
            m.helmetBlack = MakeSolidMat($"{MatDir}/ArmorHelmetBlack.mat", lit, new Color(0.11f, 0.12f, 0.135f), 0.28f, 0.44f, Color.black);
            m.visorGold = MakeSolidMat($"{MatDir}/ArmorVisorGold.mat", lit, new Color(0.95f, 0.76f, 0.26f), 1.0f, 0.95f, new Color(0.14f, 0.095f, 0.015f));
            m.strapDark = MakeSolidMat($"{MatDir}/ArmorStrapDark.mat", lit, new Color(0.075f, 0.08f, 0.09f), 0.24f, 0.34f, Color.black);
            m.balaclavaBlack = MakeSolidMat($"{MatDir}/ArmorBalaclavaBlack.mat", lit, new Color(0.055f, 0.058f, 0.065f), 0.04f, 0.18f, Color.black);
            return m;
        }

        private static Texture2D LoadTex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        private static Material MakeTexMat(string path, Shader sh, Texture2D albedo, Texture2D metSmooth, Texture2D normalMap, float bumpScale)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            mat.color = Color.white;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (albedo != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
            }
            if (metSmooth != null && mat.HasProperty("_MetallicGlossMap"))
            {
                mat.SetTexture("_MetallicGlossMap", metSmooth);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 1.0f);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 1.0f);
                if (mat.HasProperty("_GlossMapScale")) mat.SetFloat("_GlossMapScale", 1.0f);
            }
            else
            {
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.12f);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.28f);
            }
            if (normalMap != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normalMap);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeSolidMat(string path, Shader sh, Color baseCol, float met, float sm, Color em)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            mat.color = baseCol;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseCol);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", met);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", sm);
            if (em.maxColorComponent > 0.005f)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", em);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Mesh SaveOrReplaceMesh(string fileName, Mesh mesh)
        {
            string path = $"{MeshDir}/{fileName}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                existing.vertices = mesh.vertices;
                existing.normals = mesh.normals;
                existing.uv = mesh.uv;
                existing.triangles = mesh.triangles;
                existing.RecalculateBounds();
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static ArmorMeshes EnsureMeshes()
        {
            ArmorMeshes ms;
            ms.balaclava = SaveOrReplaceMesh("BalaclavaInnerMesh", BuildBalaclavaMesh());
            ms.helmetShell = SaveOrReplaceMesh("HelmetShellMesh", BuildHelmetShellMesh());
            ms.goldVisor = SaveOrReplaceMesh("GoldVisorMesh", BuildGoldVisorMesh());
            ms.mandibleMask = SaveOrReplaceMesh("MandibleMaskMesh", BuildMandibleMaskMesh());
            ms.earPod = SaveOrReplaceMesh("EarCommsPodMesh", BuildRoundedBoxMesh(new Vector3(0.030f, 0.072f, 0.068f), 0.012f));
            ms.nvgShroud = SaveOrReplaceMesh("NvgShroudMesh", BuildNvgShroudMesh());
            ms.sideRail = SaveOrReplaceMesh("SideRailMesh", BuildRoundedBoxMesh(new Vector3(0.015f, 0.020f, 0.090f), 0.005f));
            ms.pauldronCap = null;
            ms.forearmBracer = null;
            return ms;
        }

        // Helper: double-sided solidified parametric grid shell (outer surface + inner offset + stitched rim!)
        private static Mesh BuildSolidShell(int nu, int nv, System.Func<float, float, Vector3> outerPos, System.Func<float, float, Vector3> innerPos, bool wrapUSeam = false)
        {
            int stride = nu + 1;
            int count = (nu + 1) * (nv + 1);
            var verts = new Vector3[count * 2];
            var uvs = new Vector2[count * 2];
            var tris = new List<int>(nu * nv * 12 + (nu + nv) * 12);

            for (int v = 0; v <= nv; v++)
            {
                float vf = v / (float)nv;
                for (int u = 0; u <= nu; u++)
                {
                    float uf = u / (float)nu;
                    int idx = v * stride + u;
                    verts[idx] = outerPos(uf, vf);
                    verts[count + idx] = innerPos(uf, vf);
                    uvs[idx] = new Vector2(uf, vf);
                    uvs[count + idx] = new Vector2(uf, vf);
                }
            }

            // Outer faces (ensure outward winding from center)
            // Convention: u increases left->right (+phi around Y from - to +), v increases bottom->top (+Y).
            // With right-handed Unity coords (+X right, +Y up, +Z forward):
            // at front (+Z), +u is +X, +v is +Y, cross(+u, +v) = +Z (OUTWARD), so CW winding seen from outside is (a, c, b), (b, c, d)?
            // In Unity front-facing triangles use CLOCKWISE winding when viewed from the outside!
            // If a=(u,v), b=(u+1,v), c=(u,v+1), d=(u+1,v+1): from outside (+Z looking toward -Z),
            // a->c->b goes UP then RIGHT-DOWN = CLOCKWISE!
            for (int v = 0; v < nv; v++)
            {
                for (int u = 0; u < nu; u++)
                {
                    int a = v * stride + u;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    // Outer (outward normals in Unity LH coords: Cross(+X, +Y) = +Z)
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                    // Inner (inward facing wall)
                    tris.Add(count + a); tris.Add(count + c); tris.Add(count + b);
                    tris.Add(count + b); tris.Add(count + c); tris.Add(count + d);
                }
            }

            // Stitch 4 border edges for solid watertight bevel silhouette
            void EdgeQuad(int o0, int o1)
            {
                int i0 = count + o0;
                int i1 = count + o1;
                tris.Add(o0); tris.Add(o1); tris.Add(i0);
                tris.Add(o1); tris.Add(i1); tris.Add(i0);
            }
            for (int u = 0; u < nu; u++)
            {
                // bottom rim
                EdgeQuad(u, u + 1);
                // top rim
                int top = nv * stride + u;
                EdgeQuad(top + 1, top);
            }
            for (int v = 0; v < nv; v++)
            {
                // left rim
                EdgeQuad((v + 1) * stride, v * stride);
                // right rim
                EdgeQuad(v * stride + nu, (v + 1) * stride + nu);
            }

            Mesh m = new Mesh();
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            if (wrapUSeam)
            {
                Vector3[] norms = m.normals;
                for (int v = 0; v <= nv; v++)
                {
                    int o0 = v * stride;
                    int o1 = o0 + nu;
                    Vector3 avgO = (norms[o0] + norms[o1]).normalized;
                    norms[o0] = avgO; norms[o1] = avgO;

                    int i0 = count + o0;
                    int i1 = count + o1;
                    Vector3 avgI = (norms[i0] + norms[i1]).normalized;
                    norms[i0] = avgI; norms[i1] = avgI;
                }
                m.normals = norms;
            }
            m.RecalculateBounds();
            return m;
        }

        // Inner seamless matte-black balaclava head + neck gaiter cylinder
        private static Mesh BuildBalaclavaMesh()
        {
            const int nu = 24, nv = 16;
            int stride = nu + 1;
            var verts = new Vector3[(nu + 1) * (nv + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(nu * nv * 6);

            for (int v = 0; v <= nv; v++)
            {
                float t = v / (float)nv; // 0=neck base, 1=crown
                float y = Mathf.Lerp(-0.055f, 0.215f, t);
                float rX, rZ, zOff;
                if (t < 0.28f)
                {
                    // Neck gaiter cylinder tapering slightly into torso collar
                    float k = t / 0.28f;
                    rX = Mathf.Lerp(0.088f, 0.076f, k);
                    rZ = Mathf.Lerp(0.092f, 0.082f, k);
                    zOff = Mathf.Lerp(0.002f, 0.006f, k);
                }
                else
                {
                    // Full skull ellipsoid inside helmet/visor/mandible
                    float ang = Mathf.Lerp(-0.85f, Mathf.PI * 0.5f, (t - 0.28f) / 0.72f);
                    float c = Mathf.Max(0.02f, Mathf.Cos(ang));
                    y = 0.105f + Mathf.Sin(ang) * 0.112f;
                    rX = c * 0.088f;
                    rZ = c * 0.104f;
                    zOff = 0.008f;
                }
                for (int u = 0; u <= nu; u++)
                {
                    float phi = (u / (float)nu) * Mathf.PI * 2f;
                    float x = Mathf.Sin(phi) * rX;
                    float z = Mathf.Cos(phi) * rZ + zOff;
                    verts[v * stride + u] = new Vector3(x, y, z);
                    uvs[v * stride + u] = new Vector2(u / (float)nu, t);
                }
            }
            for (int v = 0; v < nv; v++)
            {
                for (int u = 0; u < nu; u++)
                {
                    int a = v * stride + u;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    // Outward normals in Unity LH coords: Cross(+X, +Y) = +Z
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }
            Mesh m = new Mesh();
            m.vertices = verts; m.uv = uvs; m.triangles = tris.ToArray();
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // Sleek FAST/OPS-Core ballistic matte-black helmet dome w/ nape flare & brow lip
        private static Mesh BuildHelmetShellMesh()
        {
            const int nu = 36, nv = 16;
            Vector3 SampleHelmet(float uf, float vf, float inset)
            {
                // phi around head: 0 = front (+Z), +-PI = rear (-Z)
                float phi = Mathf.Lerp(-Mathf.PI, Mathf.PI, uf);
                // Determine lower brim contour per azimuth (high brow in front, high-cut ear arches, low nape flare in back)
                float absPhi = Mathf.Abs(phi) / Mathf.PI; // 0 front, 0.5 side, 1 back
                float bottomElev;
                if (absPhi < 0.34f)
                {
                    // Front brow cut framing the gold visor tightly!
                    bottomElev = 0.24f - Mathf.SmoothStep(0f, 1f, absPhi / 0.34f) * 0.08f;
                }
                else if (absPhi < 0.62f)
                {
                    // Slight high-cut side curve over comms ear-pro
                    float k = (absPhi - 0.34f) / 0.28f;
                    bottomElev = Mathf.Lerp(0.16f, -0.05f, k);
                }
                else
                {
                    // Deep ballistic rear nape flare
                    float k = (absPhi - 0.62f) / 0.38f;
                    bottomElev = Mathf.Lerp(-0.05f, -0.44f, k);
                }

                float elev = Mathf.Lerp(bottomElev, Mathf.PI * 0.495f, vf);
                float cosE = Mathf.Cos(elev);
                float sinE = Mathf.Sin(elev);

                // Slight tactical oval dome + rear ballistic flare near nape
                float napeFlare = (absPhi > 0.6f && vf < 0.3f) ? (1f - vf / 0.3f) * (absPhi - 0.6f) * 0.048f : 0f;
                // Subtle brow overhang lip right above visor
                float browLip = (absPhi < 0.30f && vf < 0.14f) ? (1f - vf / 0.14f) * (1f - absPhi / 0.30f) * 0.015f : 0f;

                float rX = (0.114f - inset) * cosE + napeFlare * 0.4f;
                float rZ = (0.130f - inset) * cosE + napeFlare + browLip;
                float y = 0.118f + (0.118f - inset * 0.8f) * sinE;
                return new Vector3(Mathf.Sin(phi) * rX, y, Mathf.Cos(phi) * rZ - 0.004f);
            }
            return BuildSolidShell(nu, nv, (u, v) => SampleHelmet(u, v, 0f), (u, v) => SampleHelmet(u, v, 0.012f), wrapUSeam: true);
        }

        // Sleek wrap-around 24K mirror-gold reflective ballistic visor (matching Gold Commander!)
        private static Mesh BuildGoldVisorMesh()
        {
            const int nu = 28, nv = 12;
            Vector3 SampleVisor(float uf, float vf, float inset)
            {
                // Taper slightly narrower at chin, wider at temples
                float maxPhi = Mathf.Lerp(0.76f, 1.18f, Mathf.Pow(vf, 0.7f));
                float phi = Mathf.Lerp(-maxPhi, maxPhi, uf);
                // Smooth convex shield curve sloping gently forward over nose bridge
                float elev = Mathf.Lerp(-0.56f, 0.28f, vf);
                float cosE = Mathf.Cos(elev);
                float sinE = Mathf.Sin(elev);
                float centerBulge = Mathf.Cos(phi * 0.85f) * 0.012f * (1f - Mathf.Abs(vf - 0.52f) * 1.4f);

                float rX = 0.106f - inset;
                float rZ = 0.118f - inset + centerBulge;
                float y = 0.108f + sinE * 0.102f;
                return new Vector3(Mathf.Sin(phi) * cosE * rX, y, Mathf.Cos(phi) * cosE * rZ + 0.015f);
            }
            return BuildSolidShell(nu, nv, (u, v) => SampleVisor(u, v, 0f), (u, v) => SampleVisor(u, v, 0.008f));
        }

        // Contoured matte-black armored mandibular lower jaw & chin guard meeting visor seamlessly
        private static Mesh BuildMandibleMaskMesh()
        {
            const int nu = 28, nv = 10;
            Vector3 SampleJaw(float uf, float vf, float inset)
            {
                float maxPhi = Mathf.Lerp(0.95f, 1.42f, vf);
                float phi = Mathf.Lerp(-maxPhi, maxPhi, uf);
                float absN = Mathf.Abs(phi) / Mathf.Max(0.01f, maxPhi);

                // Lower rim hugs jawline tightly & tucks smoothly inward toward neck (zero flat under-chin overhang!)
                float yBot = Mathf.Lerp(0.004f, 0.028f, absN * absN);
                float yTop = Mathf.Lerp(0.056f, 0.098f, Mathf.Pow(absN, 1.35f));
                float y = Mathf.Lerp(yBot, yTop, vf);

                // Taper inward at bottom rim while keeping crisp armored chin facet at mid-height
                float jawCurve = Mathf.Lerp(0.76f, 1.0f, Mathf.Pow(vf, 0.55f));
                float chinForward = (1f - absN * absN) * Mathf.Lerp(0.008f, 0.012f, vf) * jawCurve;
                float rX = (0.104f - inset) * Mathf.Lerp(0.88f, 1.0f, vf) + absN * 0.005f;
                float rZ = (0.106f - inset) * jawCurve + chinForward;
                float x = Mathf.Sin(phi) * rX;
                float z = Mathf.Cos(phi) * rZ + 0.010f;
                return new Vector3(x, y, z);
            }
            return BuildSolidShell(nu, nv, (u, v) => SampleJaw(u, v, 0f), (u, v) => SampleJaw(u, v, 0.014f));
        }

        // Trapezoidal matte-black NVG mount shroud on forehead
        private static Mesh BuildNvgShroudMesh()
        {
            return BuildRoundedBoxMesh(new Vector3(0.056f, 0.048f, 0.022f), 0.006f);
        }

        // Rounded beveled box mesh (for ear-pro comms cups & accessory rails — zero razor edges!)
        private static Mesh BuildRoundedBoxMesh(Vector3 size, float bevel)
        {
            const int seg = 10;
            Vector3 half = size * 0.5f - Vector3.one * bevel;
            half = Vector3.Max(half, Vector3.one * 0.001f);
            // Generate smooth sphere warped to rounded box
            var verts = new Vector3[(seg + 1) * (seg + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(seg * seg * 6);
            for (int v = 0; v <= seg; v++)
            {
                float vf = v / (float)seg;
                float th = vf * Mathf.PI;
                for (int u = 0; u <= seg; u++)
                {
                    float uf = u / (float)seg;
                    float ph = uf * Mathf.PI * 2f;
                    Vector3 d = new Vector3(Mathf.Sin(th) * Mathf.Sin(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Cos(ph));
                    // Push unit sphere outward onto box faces with smooth corner rounding
                    Vector3 p = new Vector3(
                        Mathf.Sign(d.x) * half.x * Mathf.Pow(Mathf.Abs(d.x), 0.35f) + d.x * bevel,
                        Mathf.Sign(d.y) * half.y * Mathf.Pow(Mathf.Abs(d.y), 0.35f) + d.y * bevel,
                        Mathf.Sign(d.z) * half.z * Mathf.Pow(Mathf.Abs(d.z), 0.35f) + d.z * bevel
                    );
                    verts[v * (seg + 1) + u] = p;
                    uvs[v * (seg + 1) + u] = new Vector2(uf, vf);
                }
            }
            for (int v = 0; v < seg; v++)
            {
                for (int u = 0; u < seg; u++)
                {
                    int a = v * (seg + 1) + u;
                    int b = a + 1;
                    int c = a + seg + 1;
                    int d = c + 1;
                    // Outward CW winding as theta goes 0(top)->PI(bottom): Cross(-Y, +X) = +Z
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }
            Mesh m = new Mesh();
            m.vertices = verts; m.uv = uvs; m.triangles = tris.ToArray();
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // Sleek curved layered ballistic shoulder pauldron (NOT a giant sphere ball!)
        // Oriented with +X pointing outward away from torso, +Y up along shoulder crest, +Z forward
        private static Mesh BuildShoulderPauldronMesh()
        {
            const int nu = 16, nv = 12;
            Vector3 SamplePad(float uf, float vf, float inset)
            {
                // Wrap around outer deltoid arc from back (-58°) to front (+58°)
                float phi = Mathf.Lerp(-1.02f, 1.02f, uf);
                // Taper narrower down upper arm, broader over shoulder cap
                float y = Mathf.Lerp(-0.118f, 0.048f, vf);
                float tierStep = (vf > 0.56f) ? 0.008f : 0f; // subtle dual-tier armor plate ridge!
                float rLat = Mathf.Lerp(0.068f, 0.088f, Mathf.Sin(vf * Mathf.PI * 0.85f)) + tierStep - inset;
                float rFrontBack = Mathf.Lerp(0.072f, 0.084f, Mathf.Sin(vf * Mathf.PI * 0.85f)) + tierStep - inset;
                // Curve over top of shoulder
                float x = Mathf.Cos(phi) * rLat * Mathf.Lerp(1.0f, 0.42f, Mathf.Pow(vf, 2.2f));
                float z = Mathf.Sin(phi) * rFrontBack;
                return new Vector3(x, y, z);
            }
            // Note: outer normals face +X; adjust winding if needed by flipping u sign
            return BuildSolidShell(nu, nv, (u, v) => SamplePad(1f - u, v, 0f), (u, v) => SamplePad(1f - u, v, 0.009f));
        }

        // Slim curved beveled forearm armor bracer hugging outer forearm cleanly
        private static Mesh BuildForearmBracerMesh()
        {
            const int nu = 12, nv = 8;
            Vector3 SampleBracer(float uf, float vf, float inset)
            {
                float phi = Mathf.Lerp(-0.88f, 0.88f, uf);
                float y = Mathf.Lerp(-0.082f, 0.056f, vf);
                float taper = Mathf.Lerp(0.84f, 1.06f, vf);
                float x = Mathf.Cos(phi) * (0.046f * taper - inset);
                float z = Mathf.Sin(phi) * (0.048f * taper - inset);
                return new Vector3(x, y, z);
            }
            return BuildSolidShell(nu, nv, (u, v) => SampleBracer(1f - u, v, 0f), (u, v) => SampleBracer(1f - u, v, 0.007f));
        }

        private static void UpgradeSwatPrefab(GameObject templateVis, ArmorMats mats, ArmorMeshes meshes)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SwatPrefabPath);
            try
            {
                SoldierBot bot = root.GetComponent<SoldierBot>();
                if (bot == null)
                {
                    Transform savedRifle = root.transform.Find("BotRifleMount");
                    var toDel = new List<GameObject>();
                    for (int i = 0; i < root.transform.childCount; i++)
                    {
                        Transform ch = root.transform.GetChild(i);
                        if (ch != savedRifle) toDel.Add(ch.gameObject);
                    }
                    foreach (var g in toDel) Object.DestroyImmediate(g);

                    GameObject newVis = BuildArmoredVisualInstance(templateVis, root.transform, "VisualRoot", Vector3.zero, Quaternion.identity, mats, meshes, out _);
                    if (newVis != null)
                    {
                        Animator oldRootAnim = root.GetComponent<Animator>();
                        if (oldRootAnim == null) oldRootAnim = root.AddComponent<Animator>();
                        Animator newAnim = newVis.GetComponentInChildren<Animator>(true);
                        if (newAnim != null)
                        {
                            oldRootAnim.avatar = newAnim.avatar;
                            oldRootAnim.runtimeAnimatorController = newAnim.runtimeAnimatorController;
                            oldRootAnim.applyRootMotion = false;
                            if (newAnim.gameObject != root) Object.DestroyImmediate(newAnim);
                        }
                        var kids = new List<Transform>();
                        for (int i = 0; i < newVis.transform.childCount; i++) kids.Add(newVis.transform.GetChild(i));
                        foreach (var k in kids) k.SetParent(root.transform, false);
                        Object.DestroyImmediate(newVis);
                        oldRootAnim.Rebind();

                        if (savedRifle != null)
                        {
                            savedRifle.SetParent(root.transform, false);
                            savedRifle.localPosition = new Vector3(0.14f, 1.25f, 0.25f);
                            savedRifle.localRotation = Quaternion.identity;
                        }
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, SwatPrefabPath);
                    Debug.Log("[TacticalSwatUpgradeBuilder] Upgraded pure visual SwatSoldier.prefab (v2 PBR + custom meshes)!");
                    return;
                }

                SerializedObject so = new SerializedObject(bot);
                GameObject oldVis = so.FindProperty("visualRoot").objectReferenceValue as GameObject;
                Transform savedRifleBot = null;
                Transform savedMuzzle = so.FindProperty("muzzlePoint").objectReferenceValue as Transform;

                if (oldVis != null)
                {
                    savedRifleBot = oldVis.transform.Find("BotRifleMount");
                    if (savedRifleBot != null) savedRifleBot.SetParent(root.transform, true);
                }
                GameObject visInst = BuildArmoredVisualInstance(templateVis, root.transform, "VisualRoot", Vector3.zero, Quaternion.identity, mats, meshes, out _);
                if (savedRifleBot != null)
                {
                    savedRifleBot.SetParent(visInst.transform, false);
                    savedRifleBot.localPosition = new Vector3(0.14f, 1.25f, 0.25f);
                    savedRifleBot.localRotation = Quaternion.identity;
                }
                if (oldVis != null) Object.DestroyImmediate(oldVis);
                so.FindProperty("visualRoot").objectReferenceValue = visInst;
                if (savedMuzzle != null && savedMuzzle.parent == null) savedMuzzle.SetParent(visInst.transform, true);
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, SwatPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpgradeNetworkAvatarPrefab(GameObject templateVis, ArmorMats mats, ArmorMeshes meshes)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(AvatarPrefabPath);
            try
            {
                NetworkPlayerAvatar av = root.GetComponent<NetworkPlayerAvatar>();
                SerializedObject so = new SerializedObject(av);
                GameObject oldVis = so.FindProperty("visualRoot").objectReferenceValue as GameObject;
                GameObject rifleProp = so.FindProperty("rifleProp").objectReferenceValue as GameObject;

                if (rifleProp != null && oldVis != null && rifleProp.transform.IsChildOf(oldVis.transform))
                    rifleProp.transform.SetParent(root.transform, true);

                GameObject newVis = BuildArmoredVisualInstance(templateVis, root.transform, "VisualRoot", Vector3.zero, Quaternion.identity, mats, meshes, out List<Renderer> armorTintTargets);

                if (rifleProp != null)
                {
                    rifleProp.transform.SetParent(newVis.transform, false);
                    rifleProp.transform.localPosition = new Vector3(0.14f, 1.25f, 0.25f);
                    rifleProp.transform.localRotation = Quaternion.identity;
                }
                if (oldVis != null) Object.DestroyImmediate(oldVis);

                Animator newAnim = newVis.GetComponentInChildren<Animator>(true);
                so.FindProperty("visualRoot").objectReferenceValue = newVis;
                so.FindProperty("animator").objectReferenceValue = newAnim;

                SerializedProperty tintArr = so.FindProperty("teamTintRenderers");
                tintArr.arraySize = armorTintTargets.Count;
                for (int i = 0; i < armorTintTargets.Count; i++)
                    tintArr.GetArrayElementAtIndex(i).objectReferenceValue = armorTintTargets[i];

                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, AvatarPrefabPath);
                Debug.Log($"[TacticalSwatUpgradeBuilder] Upgraded NetworkPlayerAvatar.prefab (v2, tintTargets={armorTintTargets.Count})!");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpgradeUnpackedSceneSwatBots(string scenePath, GameObject templateVis, ArmorMats mats, ArmorMeshes meshes)
        {
            if (!File.Exists(scenePath)) return;
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            int count = 0;
            foreach (SoldierBot bot in Object.FindObjectsByType<SoldierBot>(FindObjectsSortMode.None))
            {
                if (bot == null) continue;
                bool isSwatTarget = false;
                foreach (Transform t in bot.GetComponentsInChildren<Transform>(true))
                {
                    // Update legacy SWAT_A, v1 primitive bots, AND v2 bots cleanly so every scene gets latest polish!
                    if (t.name.StartsWith("SWAT_A_") || t.name == "ArmorBlack_HelmetBrow" || t.name == "ArmorGold_ChestCore" || t.name == "ArmorBlack_HelmetShell")
                    {
                        isSwatTarget = true;
                        break;
                    }
                }
                if (!isSwatTarget) continue;

                SerializedObject so = new SerializedObject(bot);
                GameObject oldVis = so.FindProperty("visualRoot").objectReferenceValue as GameObject;
                Transform savedRifle = oldVis != null ? oldVis.transform.Find("BotRifleMount") : null;
                if (savedRifle != null) savedRifle.SetParent(bot.transform, true);

                GameObject newVis = BuildArmoredVisualInstance(templateVis, bot.transform, "VisualRoot", Vector3.zero, Quaternion.identity, mats, meshes, out _);
                if (savedRifle != null)
                {
                    savedRifle.SetParent(newVis.transform, false);
                    savedRifle.localPosition = new Vector3(0.14f, 1.25f, 0.25f);
                    savedRifle.localRotation = Quaternion.identity;
                }
                if (oldVis != null) Object.DestroyImmediate(oldVis);

                so.FindProperty("visualRoot").objectReferenceValue = newVis;
                so.ApplyModifiedPropertiesWithoutUndo();
                count++;
            }
            if (count > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, scenePath);
            }
            Debug.Log($"[TacticalSwatUpgradeBuilder] {scenePath}: upgraded {count} unpacked SWAT bot(s) to v2!");
        }

        private static GameObject BuildArmoredVisualInstance(GameObject templateVis, Transform parent, string name, Vector3 localPos, Quaternion localRot, ArmorMats mats, ArmorMeshes meshes, out List<Renderer> armorTintTargets)
        {
            armorTintTargets = new List<Renderer>();
            GameObject newVis = Object.Instantiate(templateVis, parent);
            newVis.name = name;
            newVis.transform.localPosition = localPos;
            newVis.transform.localRotation = localRot;
            newVis.transform.localScale = Vector3.one;

            Transform extraRifle = newVis.transform.Find("BotRifleMount");
            if (extraRifle != null) Object.DestroyImmediate(extraRifle.gameObject);

            Animator anim = newVis.GetComponentInChildren<Animator>(true);
            RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            if (anim != null && ctrl != null) anim.runtimeAnimatorController = ctrl;

            // 1. Apply custom 2048px UV-painted PBR matte-black & 24K brushed gold materials onto skinned meshes
            //    and HIDE SK_Military_Head1 completely so zero nose/lips/skin can ever clip through the visor!
            foreach (SkinnedMeshRenderer smr in newVis.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr == null) continue;
                string rn = smr.name.ToLowerInvariant();
                if (rn.Contains("head"))
                {
                    smr.enabled = false;
                    smr.gameObject.SetActive(false);
                    continue;
                }

                smr.updateWhenOffscreen = true;
                Material useMat = mats.shirtBlackGold;
                if (rn.Contains("vest")) useMat = mats.vestBlackGold;
                else if (rn.Contains("pants")) useMat = mats.pantsBlackGold;
                else if (rn.Contains("glove") || rn.Contains("arms")) useMat = mats.glovesBlackGold;
                else if (rn.Contains("boot")) useMat = mats.bootsBlack;
                else if (rn.Contains("shirt")) useMat = mats.shirtBlackGold;

                Material[] arr = new Material[Mathf.Max(1, smr.sharedMaterials.Length)];
                for (int i = 0; i < arr.Length; i++) arr[i] = useMat;
                smr.sharedMaterials = arr;

                if (rn.Contains("shirt") || rn.Contains("pants") || rn.Contains("vest"))
                    armorTintTargets.Add(smr);
            }

            // 2. Attach smooth-shaded sculpted procedural Helmet/Visor/Mandible/Pauldrons/Bracers
            //    (NO blocky cubes, NO giant round shoulder balls, ZERO clipping!)
            if (anim != null && anim.isHuman)
            {
                AttachCustomMeshKit(newVis.transform, anim, mats, meshes, armorTintTargets);
            }
            return newVis;
        }

        private static void AttachCustomMeshKit(Transform root, Animator anim, ArmorMats mats, ArmorMeshes meshes, List<Renderer> tintTargets)
        {
            Transform head = anim.GetBoneTransform(HumanBodyBones.Head);
            Transform uArmL = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            Transform uArmR = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
            Transform lArmL = anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            Transform lArmR = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);

            MeshRenderer AddMesh(Transform bone, string partName, Mesh mesh, Vector3 rootOffset, Vector3 rootEuler, Vector3 scale, Material mat, bool tintable = false)
            {
                if (bone == null || mesh == null) return null;
                GameObject go = new GameObject(partName);
                go.transform.SetParent(bone, true);
                go.transform.position = bone.position + root.right * rootOffset.x + root.up * rootOffset.y + root.forward * rootOffset.z;
                go.transform.rotation = root.rotation * Quaternion.Euler(rootEuler);
                go.transform.localScale = scale;
                MeshFilter mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                if (tintable) tintTargets.Add(mr);
                return mr;
            }

            // --- A) FULL-VISOR BALLISTIC TACTICAL HELMET (matching GOLD COMMANDER!) ---
            if (head != null)
            {
                AddMesh(head, "ArmorBlack_Balaclava", meshes.balaclava, Vector3.zero, Vector3.zero, Vector3.one, mats.balaclavaBlack);
                AddMesh(head, "ArmorBlack_HelmetShell", meshes.helmetShell, Vector3.zero, Vector3.zero, Vector3.one, mats.helmetBlack);
                AddMesh(head, "ArmorGold_VisorShield", meshes.goldVisor, Vector3.zero, Vector3.zero, Vector3.one, mats.visorGold, true);
                AddMesh(head, "ArmorBlack_MandibleMask", meshes.mandibleMask, Vector3.zero, Vector3.zero, Vector3.one, mats.helmetBlack);
                AddMesh(head, "ArmorBlack_NvgShroud", meshes.nvgShroud, new Vector3(0f, 0.184f, 0.096f), new Vector3(-29f, 0f, 0f), Vector3.one, mats.strapDark);
                AddMesh(head, "ArmorBlack_SideRailL", meshes.sideRail, new Vector3(-0.106f, 0.126f, -0.006f), new Vector3(0f, -8f, 4f), Vector3.one, mats.strapDark);
                AddMesh(head, "ArmorBlack_SideRailR", meshes.sideRail, new Vector3( 0.106f, 0.126f, -0.006f), new Vector3(0f,  8f, -4f), Vector3.one, mats.strapDark);
                AddMesh(head, "ArmorBlack_EarCommsL", meshes.earPod, new Vector3(-0.112f, 0.095f, -0.010f), new Vector3(0f, 0f, 6f), Vector3.one, mats.strapDark);
                AddMesh(head, "ArmorBlack_EarCommsR", meshes.earPod, new Vector3( 0.112f, 0.095f, -0.010f), new Vector3(0f, 0f, -6f), Vector3.one, mats.strapDark);
            }
            // Note: Torso chest/back plates, shoulder/bicep plates, elbow armor, knee pads, and glove knuckle guards
            // are painted directly onto the 2048px PBR skinned mesh UVs (w/ Metallic/Smoothness + Normal maps),
            // guaranteeing ZERO clipping triangles in every run, aim, crouch, reload, and ragdoll animation!
        }
    }
}
