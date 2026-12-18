using System;
using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StrikeZone
{
    public static class IndustrialMapImporter
    {
        private const string PkgPath = @"C:\Users\ghfra\AppData\Roaming\Unity\Asset Store-5.x\Dmitrii Kutsenko\3D ModelsEnvironmentsIndustrial\RPGFPS Game Assets for PCMobile Industrial Set v30.unitypackage";
        private const string PackRoot = "Assets/RPG_FPS_game_assets_industrial";
        private const string TargetScenePath = "Assets/Scenes/IndustrialDistrict.unity";

        public static void ImportAndConvertMaterials()
        {
            if (!Directory.Exists(PackRoot))
            {
                if (!File.Exists(PkgPath))
                {
                    Debug.LogError("[IndustrialMapImporter] Missing package at: " + PkgPath);
                    EditorApplication.Exit(1);
                    return;
                }
                Debug.Log("[IndustrialMapImporter] Importing Industrial Set v30 unitypackage...");
                AssetDatabase.ImportPackage(PkgPath, false);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            int converted = ConvertAllPackMaterialsToUrp();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[IndustrialMapImporter] URP conversion complete. Processed materials={converted}");

            InspectSourceMap(PackRoot + "/Map_v2.unity");
        }

        public static int ConvertAllPackMaterialsToUrp()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader urpParticles = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Shader skyboxCube = Shader.Find("Skybox/Cubemap");

            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { PackRoot });
            int count = 0;

            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;

                string oldShader = mat.shader != null ? mat.shader.name : "NULL";
                string lowerPath = path.ToLowerInvariant();

                // Keep Skybox cubemap shaders intact
                if (lowerPath.Contains("skybox") || oldShader.StartsWith("Skybox/", StringComparison.OrdinalIgnoreCase))
                {
                    if (skyboxCube != null && mat.HasProperty("_Tex") && (mat.shader == null || mat.shader.name.Contains("Error")))
                    {
                        mat.shader = skyboxCube;
                        EditorUtility.SetDirty(mat);
                    }
                    count++;
                    continue;
                }

                // Read existing properties before switching shader
                Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : (mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null);
                Vector2 mainScale = mat.HasProperty("_MainTex") ? mat.GetTextureScale("_MainTex") : (mat.HasProperty("_BaseMap") ? mat.GetTextureScale("_BaseMap") : Vector2.one);
                Vector2 mainOffset = mat.HasProperty("_MainTex") ? mat.GetTextureOffset("_MainTex") : (mat.HasProperty("_BaseMap") ? mat.GetTextureOffset("_BaseMap") : Vector2.zero);
                Color col = mat.HasProperty("_Color") ? mat.GetColor("_Color") : (mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white);
                if (mat.HasProperty("_TintColor")) col = mat.GetColor("_TintColor");

                Texture bumpMap = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
                float bumpScale = mat.HasProperty("_BumpScale") ? mat.GetFloat("_BumpScale") : 1f;
                Texture metMap = mat.HasProperty("_MetallicGlossMap") ? mat.GetTexture("_MetallicGlossMap") : null;
                float metallic = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f;
                float smoothness = mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : (mat.HasProperty("_Smoothness") ? mat.GetFloat("_Smoothness") : 0.35f);
                Texture occMap = mat.HasProperty("_OcclusionMap") ? mat.GetTexture("_OcclusionMap") : null;
                float occStrength = mat.HasProperty("_OcclusionStrength") ? mat.GetFloat("_OcclusionStrength") : 1f;
                Texture emisMap = mat.HasProperty("_EmissionMap") ? mat.GetTexture("_EmissionMap") : null;
                Color emisCol = mat.HasProperty("_EmissionColor") ? mat.GetColor("_EmissionColor") : Color.black;
                float mode = mat.HasProperty("_Mode") ? mat.GetFloat("_Mode") : 0f;
                float cutoff = mat.HasProperty("_Cutoff") ? mat.GetFloat("_Cutoff") : 0.35f;

                if (lowerPath.Contains("/particles/") || lowerPath.Contains("/dust/") || lowerPath.Contains("/smoke/") || oldShader.Contains("Particles"))
                {
                    if (urpParticles != null)
                    {
                        mat.shader = urpParticles;
                        if (mat.HasProperty("_BaseMap") && mainTex != null)
                        {
                            mat.SetTexture("_BaseMap", mainTex);
                            mat.SetTextureScale("_BaseMap", mainScale);
                            mat.SetTextureOffset("_BaseMap", mainOffset);
                        }
                        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                        bool additive = oldShader.Contains("Additive") || lowerPath.Contains("smoke");
                        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
                        mat.SetFloat("_ZWrite", 0f);
                        mat.renderQueue = 3000;
                        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                        EditorUtility.SetDirty(mat);
                    }
                    count++;
                    continue;
                }

                bool isCutout = lowerPath.Contains("lattice") || oldShader.Contains("Cutout") || Mathf.Approximately(mode, 1f);
                bool isTransparent = !isCutout && (oldShader.Contains("Transparent") || Mathf.Approximately(mode, 2f) || Mathf.Approximately(mode, 3f));

                if (urpLit != null)
                {
                    mat.shader = urpLit;
                    if (mainTex != null)
                    {
                        if (mat.HasProperty("_BaseMap"))
                        {
                            mat.SetTexture("_BaseMap", mainTex);
                            mat.SetTextureScale("_BaseMap", mainScale);
                            mat.SetTextureOffset("_BaseMap", mainOffset);
                        }
                        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", mainTex);
                    }
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                    if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);

                    if (bumpMap != null && mat.HasProperty("_BumpMap"))
                    {
                        mat.SetTexture("_BumpMap", bumpMap);
                        mat.SetTextureScale("_BumpMap", mainScale);
                        mat.SetTextureOffset("_BumpMap", mainOffset);
                        if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", bumpScale);
                        mat.EnableKeyword("_NORMALMAP");
                    }

                    if (metMap != null && mat.HasProperty("_MetallicGlossMap"))
                    {
                        mat.SetTexture("_MetallicGlossMap", metMap);
                        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                    }
                    if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", metMap != null ? smoothness : Mathf.Min(smoothness, 0.34f));

                    if (occMap != null && mat.HasProperty("_OcclusionMap"))
                    {
                        mat.SetTexture("_OcclusionMap", occMap);
                        if (mat.HasProperty("_OcclusionStrength")) mat.SetFloat("_OcclusionStrength", occStrength);
                    }

                    if (emisMap != null || (emisCol.maxColorComponent > 0.02f && mat.IsKeywordEnabled("_EMISSION")))
                    {
                        if (emisMap != null && mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", emisMap);
                        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emisCol);
                        mat.EnableKeyword("_EMISSION");
                    }
                    else
                    {
                        mat.DisableKeyword("_EMISSION");
                    }

                    if (isCutout)
                    {
                        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);
                        if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1f);
                        if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", Mathf.Clamp(cutoff, 0.12f, 0.6f));
                        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f); // Double-sided fences/grates
                        mat.EnableKeyword("_ALPHATEST_ON");
                        mat.renderQueue = 2450;
                    }
                    else if (isTransparent)
                    {
                        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                        if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
                        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                        mat.renderQueue = 3000;
                    }
                    else
                    {
                        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);
                        if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
                        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 1f);
                        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 2f);
                        mat.SetOverrideTag("RenderType", "Opaque");
                        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                        mat.DisableKeyword("_ALPHATEST_ON");
                        mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                        mat.renderQueue = 2000;
                    }

                    EditorUtility.SetDirty(mat);
                    count++;
                }
            }

            return count;
        }

        private static void InspectSourceMap(string scenePath)
        {
            if (!File.Exists(scenePath))
            {
                Debug.LogWarning("[IndustrialMapImporter] Source map missing: " + scenePath);
                return;
            }
            Scene sc = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Bounds total = new Bounds();
            bool init = false;
            int mrCount = 0, colCount = 0, pinkCount = 0, camCount = 0, lightCount = 0;

            foreach (MeshRenderer mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                mrCount++;
                if (!init) { total = mr.bounds; init = true; }
                else total.Encapsulate(mr.bounds);
                foreach (Material m in mr.sharedMaterials)
                {
                    if (m == null || m.shader == null || m.shader.name.Contains("Error") || m.shader.name.Contains("Standard"))
                        pinkCount++;
                }
            }
            colCount = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Length;
            camCount = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length;
            lightCount = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length;

            Debug.Log($"[IndustrialInspect] Scene={sc.name} Roots={sc.rootCount} Renderers={mrCount} Colliders={colCount} PinkOrStd={pinkCount} Cams={camCount} Lights={lightCount} BoundsCenter={total.center} BoundsSize={total.size} MinY={total.min.y:F2} MaxY={total.max.y:F2}");
            foreach (GameObject root in sc.GetRootGameObjects())
                Debug.Log($"[IndustrialRoot] {root.name} pos={root.transform.position} children={root.transform.childCount}");
        }

        public static void ProbeMapV2Layout()
        {
            Scene sc = EditorSceneManager.OpenScene(PackRoot + "/Map_v2.unity", OpenSceneMode.Single);
            Debug.Log($"[MapV2Env] skybox={(RenderSettings.skybox != null ? RenderSettings.skybox.name : "null")} fog={RenderSettings.fog} fogColor={RenderSettings.fogColor} ambient={RenderSettings.ambientMode}");
            GameObject mapRoot = GameObject.Find("Map_v2");
            if (mapRoot == null) { Debug.LogError("[MapV2] Root Map_v2 not found!"); return; }

            for (int i = 0; i < mapRoot.transform.childCount; i++)
            {
                Transform c = mapRoot.transform.GetChild(i);
                Bounds cb = new Bounds();
                bool cInit = false;
                int mrCnt = 0;
                foreach (var mr in c.GetComponentsInChildren<MeshRenderer>(true))
                {
                    mrCnt++;
                    if (!cInit) { cb = mr.bounds; cInit = true; }
                    else cb.Encapsulate(mr.bounds);
                }
                Debug.Log($"[MapV2Child] {c.name} mr={mrCnt} center={cb.center} size={cb.size} min={cb.min} max={cb.max}");
            }

            foreach (Light l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional)
                    Debug.Log($"[MapV2Sun] {l.name} rot={l.transform.rotation.eulerAngles} color={l.color} intensity={l.intensity}");
            }

            // Sample ground Y height across Map_v2 playable footprint
            Bounds pb = new Bounds();
            bool pInit = false;
            foreach (Collider col in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (!pInit) { pb = col.bounds; pInit = true; }
                else pb.Encapsulate(col.bounds);
            }
            Debug.Log($"[MapV2ColliderBounds] center={pb.center} size={pb.size}");

            // Fine 10m grid around Map_v2 center to pick the cleanest open crossroads for (0,0,0)
            float cx = pb.center.x, cz = pb.center.z;
            for (int dz = -50; dz <= 50; dz += 10)
            {
                string row = $"Z={cz + dz:F1}: ";
                for (int dx = -40; dx <= 40; dx += 10)
                {
                    Vector3 orig = new Vector3(cx + dx, 40f, cz + dz);
                    if (Physics.Raycast(orig, Vector3.down, out RaycastHit rh, 80f))
                    {
                        string cn = rh.collider.name;
                        if (cn.Length > 18) cn = cn.Substring(0, 18);
                        row += $"[{cx + dx:F0}:y={rh.point.y:F2}:{cn}] ";
                    }
                    else
                        row += $"[{cx + dx:F0}:MISS] ";
                }
                Debug.Log("[MapV2Grid] " + row);
            }
        }

        [MenuItem("StrikeZone/Build Map 7 (IndustrialDistrict from Map_v2)")]
        public static void BuildIndustrialDistrictScene()
        {
            if (!Directory.Exists(PackRoot))
            {
                Debug.LogError("[IndustrialMapImporter] PackRoot missing!");
                EditorApplication.Exit(1);
                return;
            }

            ConvertAllPackMaterialsToUrp();

            string depotPath = "Assets/Scenes/ArenaDepot.unity";
            string sourceMapPath = PackRoot + "/Map_v2.unity";
            if (!File.Exists(depotPath) || !File.Exists(sourceMapPath))
            {
                Debug.LogError("[IndustrialMapImporter] Missing source scene!");
                EditorApplication.Exit(1);
                return;
            }

            File.Copy(depotPath, TargetScenePath, true);
            AssetDatabase.ImportAsset(TargetScenePath);
            Scene scene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);

            GameObject oldGeo = GameObject.Find("ArenaGeometry");
            if (oldGeo != null) UnityEngine.Object.DestroyImmediate(oldGeo);

            GameObject arena = new GameObject("ArenaGeometry");

            // Load Map_v2 additively to bring over its world geometry, lighting, and skybox
            Scene srcScene = EditorSceneManager.OpenScene(sourceMapPath, OpenSceneMode.Additive);

            // Copy RenderSettings from Map_v2 while srcScene is active/loaded
            Material mapSkybox = RenderSettings.skybox;
            bool mapFog = RenderSettings.fog;
            Color mapFogColor = RenderSettings.fogColor;
            float mapFogDensity = RenderSettings.fogDensity;
            FogMode mapFogMode = RenderSettings.fogMode;

            // Find Map_v2's skybox/sun before moving objects
            EditorSceneManager.SetActiveScene(srcScene);
            mapSkybox = RenderSettings.skybox;
            mapFog = RenderSettings.fog;
            mapFogColor = RenderSettings.fogColor;
            mapFogDensity = RenderSettings.fogDensity;
            mapFogMode = RenderSettings.fogMode;

            Color sunCol = new Color(0.985f, 0.975f, 0.964f, 1f);
            float sunIntensity = 1.5f;
            Quaternion sunRot = Quaternion.Euler(51.7f, 310.52f, 32.52f);
            foreach (GameObject rootObj in srcScene.GetRootGameObjects())
            {
                foreach (Light l in rootObj.GetComponentsInChildren<Light>(true))
                {
                    if (l.type == LightType.Directional)
                    {
                        sunCol = l.color;
                        sunIntensity = l.intensity;
                        sunRot = l.transform.rotation;
                        UnityEngine.Object.DestroyImmediate(l.gameObject);
                    }
                }
                foreach (Camera cam in rootObj.GetComponentsInChildren<Camera>(true))
                    UnityEngine.Object.DestroyImmediate(cam.gameObject);
                foreach (AudioListener al in rootObj.GetComponentsInChildren<AudioListener>(true))
                    UnityEngine.Object.DestroyImmediate(al);

                SceneManager.MoveGameObjectToScene(rootObj, scene);
                rootObj.name = "IndustrialWorld";
                rootObj.transform.SetParent(arena.transform, true);
            }

            EditorSceneManager.SetActiveScene(scene);
            EditorSceneManager.CloseScene(srcScene, true);

            // Apply lighting & skybox settings on main scene
            if (mapSkybox != null) RenderSettings.skybox = mapSkybox;
            RenderSettings.fog = mapFog;
            RenderSettings.fogColor = mapFogColor;
            RenderSettings.fogMode = mapFogMode;
            RenderSettings.fogDensity = Mathf.Min(mapFogDensity > 0f ? mapFogDensity : 0.002f, 0.0032f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.68f, 0.74f, 0.80f);
            RenderSettings.ambientEquatorColor = new Color(0.50f, 0.52f, 0.53f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.27f, 0.25f);

            Light mainSun = null;
            foreach (Light l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional) { mainSun = l; break; }
            }
            if (mainSun != null)
            {
                mainSun.color = sunCol;
                mainSun.intensity = Mathf.Clamp(sunIntensity, 1.3f, 1.75f);
                mainSun.transform.rotation = sunRot;
            }

            foreach (Camera cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                cam.useOcclusionCulling = false;
                if (cam.farClipPlane < 1500f) cam.farClipPlane = 1500f;
            }

            // Center Map_v2's open main crossroads (68, 2.09, -32.5) at (0, 0, 0)
            Transform worldTr = arena.transform.Find("IndustrialWorld");
            if (worldTr != null)
            {
                worldTr.position += new Vector3(-68f, -2.09f, 32.5f);

                // Ensure static geometry flags, zero pink/transparent buildings, and solid colliders on uncollided buildings/gates
                int pinkOrTransCount = 0;
                int addedColliders = 0;
                foreach (MeshRenderer mr in worldTr.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!mr.transform.parent.name.Contains("Dynamic"))
                        mr.gameObject.isStatic = true;

                    foreach (Material m in mr.sharedMaterials)
                    {
                        if (m == null || m.shader == null || m.shader.name.Contains("Error") || m.shader.name.Contains("Standard")
                            || (m.shader.name.Contains("Particles") && !m.name.Contains("Dust") && !m.name.Contains("New Material")))
                            pinkOrTransCount++;
                    }

                    string ln = mr.gameObject.name.ToLowerInvariant();
                    if (ln.Contains("bb") || ln.Contains("blade") || ln.Contains("dust") || ln.Contains("smoke") || ln.Contains("particle"))
                        continue;

                    bool hasCol = mr.GetComponent<Collider>() != null
                        || mr.GetComponentInParent<Collider>() != null
                        || mr.GetComponentInChildren<Collider>() != null;
                    if (!hasCol && mr.bounds.size.magnitude > 0.7f)
                    {
                        MeshFilter mf = mr.GetComponent<MeshFilter>();
                        if (mf != null && mf.sharedMesh != null)
                        {
                            MeshCollider mc = mr.gameObject.AddComponent<MeshCollider>();
                            mc.sharedMesh = mf.sharedMesh;
                            mc.convex = false;
                            addedColliders++;
                        }
                    }
                }
                Debug.Log($"[IndustrialBuild] Centered IndustrialWorld. PinkOrTransCount={pinkOrTransCount} AddedMeshColliders={addedColliders}");
            }

            // Seal off the outer sprawling factory into a crisp ~96m x 96m tactical compound (X in [-48,+48], Z in [-46,+50])
            BuildIndustrialPerimeter(arena.transform);

            // Bake unified NavMesh STRICTLY inside the playable ground volume so roofs/tanks/containers & outer dead yards are never baked!
            NavMeshSurface nav = arena.AddComponent<NavMeshSurface>();
            nav.collectObjects = CollectObjects.Volume;
            nav.center = new Vector3(0f, 1.5f, 2f);
            nav.size = new Vector3(94f, 5.2f, 94f);
            nav.BuildNavMesh();

            // Resolve center BombSite NavMesh hub near (0,0,0)
            Vector3 centerNav = new Vector3(0f, -0.14f, 0f);
            if (UnityEngine.AI.NavMesh.SamplePosition(Vector3.zero, out UnityEngine.AI.NavMeshHit cHit, 6f, UnityEngine.AI.NavMesh.AllAreas))
                centerNav = cHit.position;

            // Ensure 4 SWAT bots (+ Player = 5 anchors) and 5 Hostile bots (= 5 anchors) exist in scene
            EnsureTeamBotCountsInScene(4, 5);

            var placedSpots = new List<Vector3>();
            List<Vector3> swatSpots = SelectOpenTeamFormation(isSwatSide: true, count: 5, centerNav: centerNav);
            List<Vector3> hostileSpots = SelectOpenTeamFormation(isSwatSide: false, count: 5, centerNav: centerNav);

            Vector3 playerPos = swatSpots[0];
            placedSpots.Add(playerPos);
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerFPSController>();
            if (player != null)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = playerPos;
                player.transform.rotation = Quaternion.LookRotation((centerNav - playerPos).ZeroY().normalized);
                if (cc != null) cc.enabled = true;
            }
            Debug.Log($"[IndustrialSpawn] PLAYER team=Swat pos={playerPos} distToCenter={Vector3.Distance(playerPos, centerNav):F1}");

            int si = 1, hi = 0;
            foreach (var bot in UnityEngine.Object.FindObjectsByType<SoldierBot>(FindObjectsSortMode.None))
            {
                Vector3 sp = bot.Team == TeamSide.Swat
                    ? swatSpots[Mathf.Clamp(si++, 1, swatSpots.Count - 1)]
                    : hostileSpots[Mathf.Clamp(hi++, 0, hostileSpots.Count - 1)];
                placedSpots.Add(sp);
                Vector3 lookDir = (centerNav - sp);
                lookDir.y = 0f;
                bot.transform.position = sp;
                bot.transform.rotation = lookDir.sqrMagnitude > 0.05f ? Quaternion.LookRotation(lookDir.normalized) : Quaternion.identity;

                var testP = new UnityEngine.AI.NavMeshPath();
                UnityEngine.AI.NavMesh.CalculatePath(sp, centerNav, UnityEngine.AI.NavMesh.AllAreas, testP);
                Debug.Log($"[IndustrialSpawn] {bot.name} team={bot.Team} pos={sp} dist={Vector3.Distance(sp, centerNav):F1} pathToCenter={testP.status}");
            }

            GameObject wpRoot = GameObject.Find("Waypoints");
            if (wpRoot != null)
            {
                Vector3[] wpWanted = {
                    new Vector3(0f, 0f, 0f),
                    new Vector3(0f, 0f, -14f),
                    new Vector3(-16f, 0f, -10f),
                    new Vector3(16f, 0f, -10f),
                    new Vector3(0f, 0f, 16f),
                    hostileSpots[0],
                    swatSpots[1],
                    hostileSpots[Mathf.Min(1, hostileSpots.Count - 1)]
                };
                var wpUsed = new List<Vector3>();
                for (int i = 0; i < wpRoot.transform.childCount && i < wpWanted.Length; i++)
                {
                    Vector3 wp = PickOpenTacticalSpot(wpWanted[i], centerNav, wpUsed, 14f, requireForwardSight: false);
                    wpUsed.Add(wp);
                    wpRoot.transform.GetChild(i).position = wp;
                }
            }

            Vector3 enemySample = hostileSpots[0];
            var p2c = new UnityEngine.AI.NavMeshPath();
            var c2e = new UnityEngine.AI.NavMeshPath();
            UnityEngine.AI.NavMesh.CalculatePath(playerPos, centerNav, UnityEngine.AI.NavMesh.AllAreas, p2c);
            UnityEngine.AI.NavMesh.CalculatePath(centerNav, enemySample, UnityEngine.AI.NavMesh.AllAreas, c2e);
            Debug.Log($"[IndustrialBuild] NavPaths: player={playerPos} center={centerNav} enemy={enemySample} | P->C={p2c.status} C->E={c2e.status}");

            GameObject orbitCam = GameObject.Find("TitleOrbitCam");
            if (orbitCam != null)
            {
                orbitCam.transform.position = new Vector3(26f, 19f, -36f);
                orbitCam.transform.LookAt(new Vector3(-4f, 3.5f, 0f));
            }

            AssetDatabase.SaveAssets();
            CaptureIndustrialThumbnail();
            AddSceneToBuildSettings(TargetScenePath);
            EditorSceneManager.SaveScene(scene, TargetScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[IndustrialBuild] Saved " + TargetScenePath + " and Assets/Resources/LobbyUI/Map_6.png");
        }

        private static void EnsureTeamBotCountsInScene(int minSwatBots, int minHostileBots)
        {
            SoldierBot swatTpl = null, hostileTpl = null;
            int swatCnt = 0, hostileCnt = 0;
            foreach (var b in UnityEngine.Object.FindObjectsByType<SoldierBot>(FindObjectsSortMode.None))
            {
                if (b.Team == TeamSide.Swat) { swatCnt++; swatTpl = swatTpl ?? b; }
                else if (b.Team == TeamSide.Hostile) { hostileCnt++; hostileTpl = hostileTpl ?? b; }
            }
            for (int i = swatCnt; i < minSwatBots && swatTpl != null; i++)
            {
                GameObject copy = UnityEngine.Object.Instantiate(swatTpl.gameObject, swatTpl.transform.parent);
                copy.name = $"SWAT-RESERVE-{i + 1:D2}";
            }
            for (int i = hostileCnt; i < minHostileBots && hostileTpl != null; i++)
            {
                GameObject copy = UnityEngine.Object.Instantiate(hostileTpl.gameObject, hostileTpl.transform.parent);
                copy.name = $"HOSTILE-{i + 1:D2}";
            }
        }

        private static void BuildIndustrialPerimeter(Transform arenaParent)
        {
            GameObject peri = new GameObject("IndustrialPerimeter");
            peri.transform.SetParent(arenaParent, false);

            Material wallMat = AssetDatabase.LoadAssetAtPath<Material>(PackRoot + "/Textures/Concrete_wall/UNIConcrete_walls/UNIConcrete_wall_v1/UNIConcrete_wall_v1.mat");
            if (wallMat == null)
            {
                wallMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                wallMat.color = new Color(0.42f, 0.42f, 0.40f);
            }
            Material trimMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/House/TrimDark.mat");
            if (trimMat == null) trimMat = wallMat;

            // X in [-48, +48] (96m wide), Z in [-46, +50] (96m deep), Height 5.6m
            const float minX = -48f, maxX = 48f, minZ = -46f, maxZ = 50f;
            const float wallH = 5.6f, thick = 1.6f;
            float midX = (minX + maxX) * 0.5f;
            float midZ = (minZ + maxZ) * 0.5f;
            float widthX = (maxX - minX) + thick;
            float depthZ = (maxZ - minZ) + thick;

            SpawnPerimeterSegment(peri.transform, "PeriWall_North", new Vector3(midX, wallH * 0.5f - 0.6f, maxZ), new Vector3(widthX, wallH, thick), wallMat, trimMat);
            SpawnPerimeterSegment(peri.transform, "PeriWall_South", new Vector3(midX, wallH * 0.5f - 0.6f, minZ), new Vector3(widthX, wallH, thick), wallMat, trimMat);
            SpawnPerimeterSegment(peri.transform, "PeriWall_East", new Vector3(maxX, wallH * 0.5f - 0.6f, midZ), new Vector3(thick, wallH, depthZ), wallMat, trimMat);
            SpawnPerimeterSegment(peri.transform, "PeriWall_West", new Vector3(minX, wallH * 0.5f - 0.6f, midZ), new Vector3(thick, wallH, depthZ), wallMat, trimMat);

            // Corner pillars for clean tactical framing
            Vector3[] corners = {
                new Vector3(minX, wallH * 0.5f - 0.3f, minZ),
                new Vector3(maxX, wallH * 0.5f - 0.3f, minZ),
                new Vector3(minX, wallH * 0.5f - 0.3f, maxZ),
                new Vector3(maxX, wallH * 0.5f - 0.3f, maxZ)
            };
            for (int i = 0; i < corners.Length; i++)
            {
                GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = $"PeriPillar_{i}";
                p.transform.SetParent(peri.transform, false);
                p.transform.position = corners[i];
                p.transform.localScale = new Vector3(2.8f, wallH + 1.0f, 2.8f);
                p.isStatic = true;
                p.GetComponent<Renderer>().sharedMaterial = trimMat;
            }
            Debug.Log("[IndustrialBuild] Built 96m x 96m IndustrialPerimeter containment walls.");
        }

        private static void SpawnPerimeterSegment(Transform parent, string name, Vector3 pos, Vector3 scale, Material wallMat, Material trimMat)
        {
            GameObject w = GameObject.CreatePrimitive(PrimitiveType.Cube);
            w.name = name;
            w.transform.SetParent(parent, false);
            w.transform.position = pos;
            w.transform.localScale = scale;
            w.isStatic = true;
            w.GetComponent<Renderer>().sharedMaterial = wallMat;

            GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cap.name = name + "_Cap";
            cap.transform.SetParent(parent, false);
            cap.transform.position = new Vector3(pos.x, pos.y + scale.y * 0.5f + 0.16f, pos.z);
            cap.transform.localScale = new Vector3(scale.x + 0.15f, 0.32f, scale.z + 0.15f);
            cap.isStatic = true;
            cap.GetComponent<Renderer>().sharedMaterial = trimMat;
        }

        private static List<Vector3> SelectOpenTeamFormation(bool isSwatSide, int count, Vector3 centerNav)
        {
            var candidates = new List<(Vector3 pos, float score)>();
            var path = new UnityEngine.AI.NavMeshPath();
            int mask = ~(1 << 2);

            float zStart = isSwatSide ? -43f : 20f;
            float zEnd = isSwatSide ? -20f : 44f;

            for (float z = zStart; z <= zEnd; z += 4f)
            {
                for (float x = -42f; x <= 42f; x += 4f)
                {
                    Vector3 probe = new Vector3(x, 0f, z);
                    if (!UnityEngine.AI.NavMesh.SamplePosition(probe, out UnityEngine.AI.NavMeshHit hit, 1.4f, UnityEngine.AI.NavMesh.AllAreas))
                        continue;
                    if (hit.position.y < -0.5f || hit.position.y > 0.5f)
                        continue;

                    Vector3 pt = hit.position + Vector3.up * 0.06f;
                    float distCenter = Vector3.Distance(pt, centerNav);
                    if (distCenter < 24f || distCenter > 56f)
                        continue;

                    if (Physics.CheckCapsule(pt + Vector3.up * 0.50f, pt + Vector3.up * 1.75f, 0.85f, mask, QueryTriggerInteraction.Ignore))
                        continue;

                    // Must be open-sky / high ceiling (not trapped inside a low shed)
                    if (Physics.Raycast(pt + Vector3.up * 1.8f, Vector3.up, 4.2f, mask, QueryTriggerInteraction.Ignore))
                        continue;

                    // 4-way clearance >= 2.2m + forward sightline >= 12.0m toward center (avoid spawning staring at oil tanks!)
                    Vector3 fwd = (centerNav - pt).ZeroY().normalized;
                    if (Physics.Raycast(pt + Vector3.up * 1.35f, fwd, 12.0f, mask, QueryTriggerInteraction.Ignore))
                        continue;
                    if (Physics.Raycast(pt + Vector3.up * 1.15f, Vector3.left, 2.2f, mask, QueryTriggerInteraction.Ignore)
                        || Physics.Raycast(pt + Vector3.up * 1.15f, Vector3.right, 2.2f, mask, QueryTriggerInteraction.Ignore)
                        || Physics.Raycast(pt + Vector3.up * 1.15f, -fwd, 2.0f, mask, QueryTriggerInteraction.Ignore))
                        continue;

                    if (!UnityEngine.AI.NavMesh.CalculatePath(pt, centerNav, UnityEngine.AI.NavMesh.AllAreas, path)
                        || path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete)
                        continue;

                    // Prefer open South-West hangar avenue for SWAT & centered lanes at ~35m from BombSite
                    float swBonus = (isSwatSide && pt.x < -10f) ? 8.0f : 0f;
                    float score = swBonus - Mathf.Abs(distCenter - 36f) * 1.1f - Mathf.Abs(pt.x) * 0.25f;
                    candidates.Add((pt, score));
                }
            }

            candidates.Sort((a, b) => b.score.CompareTo(a.score));
            var chosen = new List<Vector3>();
            float[] minSpacings = { 4.5f, 3.0f, 1.8f };
            foreach (float minSp in minSpacings)
            {
                if (chosen.Count >= count) break;
                foreach (var c in candidates)
                {
                    bool farEnough = true;
                    for (int i = 0; i < chosen.Count; i++)
                    {
                        if (Vector3.Distance(c.pos, chosen[i]) < minSp) { farEnough = false; break; }
                    }
                    if (farEnough)
                    {
                        chosen.Add(c.pos);
                        if (chosen.Count >= count) break;
                    }
                }
            }

            Debug.Log($"[IndustrialFormation] side={(isSwatSide ? "SWAT" : "Hostile")} candidates={candidates.Count} picked={chosen.Count}");
            while (chosen.Count < count)
            {
                Vector3 fallback = candidates.Count > 0
                    ? candidates[Mathf.Min(chosen.Count, candidates.Count - 1)].pos
                    : centerNav + (isSwatSide ? Vector3.back : Vector3.forward) * 30f;
                chosen.Add(fallback);
            }
            return chosen;
        }

        private static Vector3 PickOpenTacticalSpot(Vector3 desired, Vector3 connectTarget, List<Vector3> usedSpots, float maxSearchRadius, bool requireForwardSight = true)
        {
            var path = new UnityEngine.AI.NavMeshPath();
            float[] radii = { 0f, 3f, 6f, 9f, 13f, 17f, 21f, 25f, 30f };
            for (int pass = 0; pass < 2; pass++)
            {
                bool checkFwd = requireForwardSight && pass == 0;
                for (int r = 0; r < radii.Length; r++)
                {
                    float rad = radii[r];
                    if (rad > maxSearchRadius) break;
                    int steps = rad < 0.5f ? 1 : 12;
                    for (int s = 0; s < steps; s++)
                    {
                        float ang = (s / (float)steps) * Mathf.PI * 2f;
                        Vector3 probe = desired + new Vector3(Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad);
                        if (!UnityEngine.AI.NavMesh.SamplePosition(probe, out UnityEngine.AI.NavMeshHit hit, 3.0f, UnityEngine.AI.NavMesh.AllAreas))
                            continue;
                        if (hit.position.y < -0.6f || hit.position.y > 0.7f)
                            continue;
                        if (usedSpots != null)
                        {
                            bool tooClose = false;
                            for (int u = 0; u < usedSpots.Count; u++)
                                if (Vector3.Distance(hit.position, usedSpots[u]) < 3.4f) { tooClose = true; break; }
                            if (tooClose) continue;
                        }
                        if (requireForwardSight && Vector3.Distance(hit.position, connectTarget) < 16f)
                            continue;

                        Vector3 candidate = hit.position + Vector3.up * 0.06f;
                        if (Physics.CheckCapsule(candidate + Vector3.up * 0.5f, candidate + Vector3.up * 1.75f, 0.75f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                            continue;

                        if (checkFwd)
                        {
                            Vector3 fwd = (connectTarget - candidate).ZeroY().normalized;
                            if (Physics.Raycast(candidate + Vector3.up * 1.35f, fwd, 6.5f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                                continue;
                        }

                        if (UnityEngine.AI.NavMesh.CalculatePath(candidate, connectTarget, UnityEngine.AI.NavMesh.AllAreas, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete)
                            return candidate;
                    }
                }
            }
            return connectTarget + Vector3.up * 0.06f;
        }

        private static Vector3 ZeroY(this Vector3 v) => new Vector3(v.x, 0f, v.z);

        private static void CaptureIndustrialThumbnail()
        {
            Directory.CreateDirectory("Assets/Resources/LobbyUI");
            DynamicGI.UpdateEnvironment();
            GameObject camObj = new GameObject("IndustrialThumbCam");
            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 58f;
            cam.allowHDR = false;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.transform.position = new Vector3(28f, 18f, -38f);
            cam.transform.LookAt(new Vector3(-8f, 3.5f, 2f));

            int w = 760, h = 360;
            RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            cam.Render();
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes("Assets/Resources/LobbyUI/Map_6.png", tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = prev;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(camObj);
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < list.Count; i++)
                if (list[i].path == scenePath) return;
            list.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        public static void FixIndustrialPlayerSpawnWestAvenue()
        {
            Scene sc = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerFPSController>();
            if (player == null) return;

            Vector3 centerNav = new Vector3(0f, -0.10f, 0f);
            if (UnityEngine.AI.NavMesh.SamplePosition(Vector3.zero, out UnityEngine.AI.NavMeshHit cHit, 6f, UnityEngine.AI.NavMesh.AllAreas))
                centerNav = cHit.position;

            // Place Player on the scenic wide-open South-West hangar avenue (zero oil tanks in front!)
            Vector3 desired = new Vector3(-32f, 0.13f, -28f);
            if (UnityEngine.AI.NavMesh.SamplePosition(desired, out UnityEngine.AI.NavMeshHit nh, 5f, UnityEngine.AI.NavMesh.AllAreas))
                desired = nh.position + Vector3.up * 0.06f;

            // Swap with any SWAT bot too close to (-32,-28) so no two characters overlap
            Vector3 oldPlayerPos = player.transform.position;
            foreach (var b in UnityEngine.Object.FindObjectsByType<SoldierBot>(FindObjectsSortMode.None))
            {
                if (b.Team == TeamSide.Swat && Vector3.Distance(b.transform.position, desired) < 5.0f)
                {
                    b.transform.position = oldPlayerPos;
                    Vector3 bLook = (centerNav - oldPlayerPos).ZeroY().normalized;
                    b.transform.rotation = bLook.sqrMagnitude > 0.05f ? Quaternion.LookRotation(bLook) : Quaternion.identity;
                    Debug.Log($"[IndustrialSpawnFix] Swapped {b.name} -> {oldPlayerPos}");
                    break;
                }
            }

            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = desired;
            Vector3 pLook = (centerNav - desired).ZeroY().normalized;
            player.transform.rotation = pLook.sqrMagnitude > 0.05f ? Quaternion.LookRotation(pLook) : Quaternion.identity;
            if (cc != null) cc.enabled = true;

            bool fwdHit = Physics.Raycast(desired + Vector3.up * 1.35f, pLook, out RaycastHit rh, 15f, ~(1 << 2), QueryTriggerInteraction.Ignore);
            Debug.Log($"[IndustrialSpawnFix] PLAYER -> {desired} fwdHit15m={fwdHit} {(fwdHit ? rh.collider.name + "@" + rh.distance.ToString("F1") : "CLEAR")}");
            EditorSceneManager.SaveScene(sc, TargetScenePath);
        }

        public static void DiagnoseIndustrialIssues()
        {
            Scene sc = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);

            foreach (Camera cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                Debug.Log($"[DiagCam] {cam.name} near={cam.nearClipPlane} far={cam.farClipPlane} occ={cam.useOcclusionCulling} layerCulls={string.Join(",", cam.layerCullDistances)}");
            }
            foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (mb != null && mb.GetType().Name == "CinemachineCamera")
                {
                    var p = mb.GetType().GetProperty("Lens");
                    if (p != null) Debug.Log($"[DiagCine] {mb.name} Lens={p.GetValue(mb)}");
                }
            }

            // 1. Check Materials renderQueue / Surface / Mode / AlphaClip
            foreach (string g in AssetDatabase.FindAssets("t:Material", new[] { PackRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) continue;
                float surf = m.HasProperty("_Surface") ? m.GetFloat("_Surface") : -1f;
                float clip = m.HasProperty("_AlphaClip") ? m.GetFloat("_AlphaClip") : -1f;
                float cull = m.HasProperty("_Cull") ? m.GetFloat("_Cull") : -1f;
                if (surf > 0.1f || clip > 0.1f || m.renderQueue >= 2450)
                    Debug.Log($"[DiagMat] {m.name} shader={(m.shader != null ? m.shader.name : "null")} rq={m.renderQueue} surf={surf} clip={clip} cull={cull}");
            }

            // 2. Check Negative Scales, Renderers without Colliders, and MeshRenderer Lightmaps / LODs
            int noColBig = 0, negScale = 0, lodCount = UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Length;
            int bakedLmCount = 0;
            foreach (MeshRenderer mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                Vector3 ls = mr.transform.lossyScale;
                if (ls.x < 0f || ls.y < 0f || ls.z < 0f)
                {
                    negScale++;
                    Debug.Log($"[DiagNegScale] {mr.name} scale={ls}");
                }
                if (mr.lightmapIndex >= 0 && mr.lightmapIndex < 65000) bakedLmCount++;

                bool hasCol = mr.GetComponent<Collider>() != null
                    || mr.GetComponentInParent<Collider>() != null
                    || mr.GetComponentInChildren<Collider>() != null;
                if (!hasCol && mr.bounds.size.magnitude > 1.5f)
                {
                    noColBig++;
                    if (noColBig <= 30)
                        Debug.Log($"[DiagNoCollider] {mr.name} pos={mr.transform.position} size={mr.bounds.size} parent={mr.transform.parent?.name}");
                }
            }
            Debug.Log($"[DiagSummary] LODGroups={lodCount} NegScales={negScale} NoColBig={noColBig} BakedLightmapRenderers={bakedLmCount}");

            // 3. Check SoldierBots: SkinnedMeshRenderers, updateWhenOffscreen, positions
            foreach (var bot in UnityEngine.Object.FindObjectsByType<SoldierBot>(FindObjectsSortMode.None))
            {
                var smrs = bot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                string smrInfo = "";
                foreach (var s in smrs) smrInfo += $"{s.name}(offscreen={s.updateWhenOffscreen},enabled={s.enabled}) ";
                Debug.Log($"[DiagBot] {bot.name} team={bot.Team} pos={bot.transform.position} smrs=[{smrInfo}]");
            }
        }
    }
}
