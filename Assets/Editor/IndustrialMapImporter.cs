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

                if (lowerPath.Contains("particles") || lowerPath.Contains("dust") || lowerPath.Contains("smoke") || oldShader.Contains("Particles"))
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
                        mat.DisableKeyword("_ALPHATEST_ON");
                        mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                        mat.renderQueue = -1;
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

            // Center Map_v2's open main crossroads (68, 2.09, -32.5) at (0, 0, 0)
            Transform worldTr = arena.transform.Find("IndustrialWorld");
            if (worldTr != null)
            {
                worldTr.position += new Vector3(-68f, -2.09f, 32.5f);

                // Ensure static geometry flags & verify zero pink shaders
                int pinkCount = 0;
                foreach (MeshRenderer mr in worldTr.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!mr.transform.parent.name.Contains("Dynamic"))
                        mr.gameObject.isStatic = true;
                    foreach (Material m in mr.sharedMaterials)
                    {
                        if (m == null || m.shader == null || m.shader.name.Contains("Error") || m.shader.name.Contains("Standard"))
                            pinkCount++;
                    }
                }
                Debug.Log($"[IndustrialBuild] Centered IndustrialWorld. PinkOrStdCount={pinkCount}");
            }

            // Bake unified multi-elevation NavMesh across roads, ramps, bridges & hangars
            NavMeshSurface nav = arena.AddComponent<NavMeshSurface>();
            nav.collectObjects = CollectObjects.All;
            nav.BuildNavMesh();

            // Resolve center BombSite NavMesh hub near (0,0,0) first so every spawn guarantees PathComplete!
            Vector3 centerNav = new Vector3(0f, -0.14f, 0f);
            if (UnityEngine.AI.NavMesh.SamplePosition(Vector3.zero, out UnityEngine.AI.NavMeshHit cHit, 6f, UnityEngine.AI.NavMesh.AllAreas))
                centerNav = cHit.position;

            // Place Player & SWAT on South/East avenue, Hostile on North/West-North yard (all verified PathComplete to centerNav)
            Vector3 playerPos = PickConnectedSpot(new Vector3(-14f, 0f, -34f), centerNav, 36f, 12f);
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerFPSController>();
            if (player != null)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = playerPos;
                player.transform.rotation = Quaternion.LookRotation((centerNav - playerPos).ZeroY().normalized);
                if (cc != null) cc.enabled = true;
            }

            Vector3[] swatWanted = {
                new Vector3(-24f, 0f, -40f),
                new Vector3(16f, 0f, -28f),
                new Vector3(14f, 0f, -12f),
                new Vector3(-18f, 0f, -24f)
            };
            Vector3[] hostileWanted = {
                new Vector3(2f, 0f, 30f),
                new Vector3(-14f, 0f, 28f),
                new Vector3(12f, 0f, 22f),
                new Vector3(-4f, 0f, 40f),
                new Vector3(18f, 0f, 12f)
            };

            int si = 0, hi = 0;
            foreach (var bot in UnityEngine.Object.FindObjectsByType<SoldierBot>(FindObjectsSortMode.None))
            {
                Vector3 target = bot.Team == TeamSide.Swat
                    ? swatWanted[si++ % swatWanted.Length]
                    : hostileWanted[hi++ % hostileWanted.Length];
                Vector3 sp = PickConnectedSpot(target, centerNav, 34f, 10f);
                Vector3 lookDir = (centerNav - sp);
                lookDir.y = 0f;
                bot.transform.position = sp;
                bot.transform.rotation = lookDir.sqrMagnitude > 0.05f ? Quaternion.LookRotation(lookDir.normalized) : Quaternion.identity;

                var testP = new UnityEngine.AI.NavMeshPath();
                UnityEngine.AI.NavMesh.CalculatePath(sp, centerNav, UnityEngine.AI.NavMesh.AllAreas, testP);
                Debug.Log($"[IndustrialSpawn] {bot.name} team={bot.Team} pos={sp} pathToCenter={testP.status}");
            }

            GameObject wpRoot = GameObject.Find("Waypoints");
            if (wpRoot != null)
            {
                Vector3[] wpWanted = {
                    new Vector3(0f, 0f, 0f),
                    new Vector3(4f, 0f, -20f),
                    new Vector3(-20f, 0f, -10f),
                    new Vector3(18f, 0f, -10f),
                    new Vector3(0f, 0f, 24f),
                    new Vector3(-16f, 0f, 24f),
                    new Vector3(16f, 0f, 24f),
                    new Vector3(-14f, 0f, -32f)
                };
                for (int i = 0; i < wpRoot.transform.childCount && i < wpWanted.Length; i++)
                    wpRoot.transform.GetChild(i).position = PickConnectedSpot(wpWanted[i], centerNav, 22f);
            }

            Vector3 enemySample = PickConnectedSpot(hostileWanted[0], centerNav, 24f);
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

        private static Vector3 PickConnectedSpot(Vector3 desired, Vector3 connectTarget, float maxSearchRadius, float minDistFromConnect = 0f)
        {
            var path = new UnityEngine.AI.NavMeshPath();
            float[] radii = { 0f, 3f, 6f, 10f, 14f, 18f, 22f, 26f, 30f, 34f };
            for (int r = 0; r < radii.Length; r++)
            {
                float rad = radii[r];
                if (rad > maxSearchRadius) break;
                int steps = rad < 0.5f ? 1 : 12;
                for (int s = 0; s < steps; s++)
                {
                    float ang = (s / (float)steps) * Mathf.PI * 2f;
                    Vector3 probe = desired + new Vector3(Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad);
                    if (!UnityEngine.AI.NavMesh.SamplePosition(probe, out UnityEngine.AI.NavMeshHit hit, 3.5f, UnityEngine.AI.NavMesh.AllAreas))
                        continue;
                    if (hit.position.y < -1.2f || hit.position.y > 1.5f)
                        continue;
                    if (minDistFromConnect > 0f && Vector3.Distance(hit.position, connectTarget) < minDistFromConnect)
                        continue;
                    Vector3 candidate = hit.position + Vector3.up * 0.06f;
                    if (Physics.CheckCapsule(candidate + Vector3.up * 0.45f, candidate + Vector3.up * 1.65f, 0.42f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                        continue;
                    if (UnityEngine.AI.NavMesh.CalculatePath(candidate, connectTarget, UnityEngine.AI.NavMesh.AllAreas, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete)
                        return candidate;
                }
            }
            return connectTarget + Vector3.up * 0.06f;
        }

        private static Vector3 ZeroY(this Vector3 v) => new Vector3(v.x, 0f, v.z);

        private static void CaptureIndustrialThumbnail()
        {
            Directory.CreateDirectory("Assets/Resources/LobbyUI");
            GameObject camObj = new GameObject("IndustrialThumbCam");
            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 58f;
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
    }
}
