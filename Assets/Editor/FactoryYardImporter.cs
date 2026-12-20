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
    public static class FactoryYardImporter
    {
        private const string PackRoot = "Assets/RPG_FPS_game_assets_industrial";
        private const string SourceMapPath = PackRoot + "/Map_v1.unity";
        private const string TargetScenePath = "Assets/Scenes/FactoryYard.unity";

        public static void ProbeMapV1()
        {
            if (!File.Exists(SourceMapPath))
            {
                Debug.LogError("[FactoryYard] Missing " + SourceMapPath);
                EditorApplication.Exit(1);
                return;
            }
            Scene sc = EditorSceneManager.OpenScene(SourceMapPath, OpenSceneMode.Single);
            Bounds tb = new Bounds();
            bool init = false;
            int mrs = 0, cols = 0;
            foreach (var mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                mrs++;
                if (!init) { tb = mr.bounds; init = true; }
                else tb.Encapsulate(mr.bounds);
            }
            foreach (var c in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)) cols++;
            Debug.Log($"[MapV1Probe] Scene={sc.name} MRs={mrs} Cols={cols} Center={tb.center} Size={tb.size} Min={tb.min} Max={tb.max}");

            float cx = tb.center.x, cz = tb.center.z;
            for (int dz = -40; dz <= 40; dz += 10)
            {
                string row = $"Z={cz + dz:F1}: ";
                for (int dx = -40; dx <= 40; dx += 10)
                {
                    if (Physics.Raycast(new Vector3(cx + dx, 40f, cz + dz), Vector3.down, out RaycastHit rh, 80f))
                    {
                        string cn = rh.collider.name;
                        if (cn.Length > 14) cn = cn.Substring(0, 14);
                        row += $"[{cx + dx:F0}:y={rh.point.y:F2}:{cn}] ";
                    }
                    else row += $"[{cx + dx:F0}:MISS] ";
                }
                Debug.Log("[MapV1Grid] " + row);
            }
        }

        [MenuItem("StrikeZone/Build Map 8 (FactoryYard from Map_v1)")]
        public static void BuildFactoryYardScene()
        {
            if (!Directory.Exists(PackRoot) || !File.Exists(SourceMapPath))
            {
                Debug.LogError("[FactoryYard] Source Map_v1 missing!");
                EditorApplication.Exit(1);
                return;
            }

            IndustrialMapImporter.ConvertAllPackMaterialsToUrp();

            string depotPath = "Assets/Scenes/ArenaDepot.unity";
            File.Copy(depotPath, TargetScenePath, true);
            AssetDatabase.ImportAsset(TargetScenePath);
            Scene scene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);

            GameObject oldGeo = GameObject.Find("ArenaGeometry");
            if (oldGeo != null) UnityEngine.Object.DestroyImmediate(oldGeo);
            GameObject arena = new GameObject("ArenaGeometry");

            Scene srcScene = EditorSceneManager.OpenScene(SourceMapPath, OpenSceneMode.Additive);
            EditorSceneManager.SetActiveScene(srcScene);
            Material mapSkybox = RenderSettings.skybox;
            bool mapFog = RenderSettings.fog;
            Color mapFogColor = RenderSettings.fogColor;
            float mapFogDensity = RenderSettings.fogDensity;
            FogMode mapFogMode = RenderSettings.fogMode;

            Color sunCol = new Color(1.0f, 0.94f, 0.86f, 1f);
            float sunIntensity = 1.55f;
            Quaternion sunRot = Quaternion.Euler(42f, 140f, 0f);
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
                rootObj.name = "FactoryYardWorld";
                rootObj.transform.SetParent(arena.transform, true);
            }
            EditorSceneManager.SetActiveScene(scene);
            EditorSceneManager.CloseScene(srcScene, true);

            if (mapSkybox != null) RenderSettings.skybox = mapSkybox;
            RenderSettings.fog = mapFog;
            RenderSettings.fogColor = mapFogColor;
            RenderSettings.fogMode = mapFogMode;
            RenderSettings.fogDensity = Mathf.Min(mapFogDensity > 0f ? mapFogDensity : 0.002f, 0.003f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.76f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.50f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.26f, 0.24f);

            Light mainSun = null;
            foreach (Light l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { mainSun = l; break; }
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

            // Compute ground bounds & center playable yard cleanly at (0,0,0)
            Transform worldTr = arena.transform.Find("FactoryYardWorld");
            Bounds colBounds = new Bounds();
            bool cInit = false;
            int addedCols = 0;
            if (worldTr != null)
            {
                foreach (MeshRenderer mr in worldTr.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (mr.transform.parent != null && !mr.transform.parent.name.Contains("Dynamic"))
                        mr.gameObject.isStatic = true;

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
                            addedCols++;
                        }
                    }
                }
                Physics.SyncTransforms();

                foreach (Collider c in worldTr.GetComponentsInChildren<Collider>(true))
                {
                    if (!cInit) { colBounds = c.bounds; cInit = true; }
                    else colBounds.Encapsulate(c.bounds);
                }

                float groundY = 0f;
                int hits = 0;
                float sumY = 0f;
                for (float dx = -20f; dx <= 20f; dx += 10f)
                {
                    for (float dz = -20f; dz <= 20f; dz += 10f)
                    {
                        if (Physics.Raycast(new Vector3(colBounds.center.x + dx, 40f, colBounds.center.z + dz), Vector3.down, out RaycastHit rh, 80f))
                        {
                            if (rh.point.y < colBounds.min.y + 8f)
                            {
                                sumY += rh.point.y;
                                hits++;
                            }
                        }
                    }
                }
                if (hits > 0) groundY = sumY / hits;

                Vector3 shift = new Vector3(-colBounds.center.x, -groundY, -colBounds.center.z);
                worldTr.position += shift;
                Physics.SyncTransforms();
                Debug.Log($"[FactoryYard] Shifted by {shift} rawCenter={colBounds.center} rawSize={colBounds.size} addedCols={addedCols}");
            }

            // Recompute tight playable perimeter bounds (clamp to reasonable 86m x 86m max tactical yard)
            float halfX = Mathf.Clamp(colBounds.extents.x * 0.85f, 32f, 44f);
            float halfZ = Mathf.Clamp(colBounds.extents.z * 0.85f, 32f, 44f);
            BuildPerimeter(arena.transform, halfX, halfZ);

            // Bake ground-only NavMeshSurface so no rooftops/crates become zombie traps
            NavMeshSurface nav = arena.AddComponent<NavMeshSurface>();
            nav.collectObjects = CollectObjects.Volume;
            nav.center = new Vector3(0f, 1.5f, 0f);
            nav.size = new Vector3(halfX * 2f - 2f, 5.5f, halfZ * 2f - 2f);
            nav.BuildNavMesh();

            Vector3 centerNav = Vector3.zero;
            if (UnityEngine.AI.NavMesh.SamplePosition(Vector3.zero, out UnityEngine.AI.NavMeshHit cHit, 10f, UnityEngine.AI.NavMesh.AllAreas))
                centerNav = cHit.position;

            // Place Player & Team bots on open PathComplete spots
            EnsureTeamCounts(4, 5);
            var used = new List<Vector3>();
            List<Vector3> swatSpots = SelectFormation(true, 5, centerNav, halfX, halfZ, used);
            List<Vector3> hostSpots = SelectFormation(false, 5, centerNav, halfX, halfZ, used);

            var player = UnityEngine.Object.FindFirstObjectByType<PlayerFPSController>();
            if (player != null)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = swatSpots[0];
                Vector3 fwd = centerNav - swatSpots[0]; fwd.y = 0f;
                player.transform.rotation = fwd.sqrMagnitude > 0.1f ? Quaternion.LookRotation(fwd.normalized) : Quaternion.identity;
                if (cc != null) cc.enabled = true;
                Debug.Log($"[FactoryYard] PLAYER -> {swatSpots[0]} half=({halfX:F1},{halfZ:F1}) center={centerNav}");
            }

            int si = 1, hi = 0;
            foreach (var bot in UnityEngine.Object.FindObjectsByType<SoldierBot>(FindObjectsSortMode.None))
            {
                Vector3 sp = bot.Team == TeamSide.Swat
                    ? swatSpots[Mathf.Clamp(si++, 1, swatSpots.Count - 1)]
                    : hostSpots[Mathf.Clamp(hi++, 0, hostSpots.Count - 1)];
                bot.transform.position = sp;
                Vector3 ld = centerNav - sp; ld.y = 0f;
                bot.transform.rotation = ld.sqrMagnitude > 0.1f ? Quaternion.LookRotation(ld.normalized) : Quaternion.identity;
            }

            // Populate evenly distributed reachable Waypoints
            GameObject wpRoot = GameObject.Find("Waypoints");
            if (wpRoot != null)
            {
                Vector3[] desiredWps = {
                    centerNav,
                    new Vector3(-halfX * 0.55f, 0f, -halfZ * 0.50f),
                    new Vector3( halfX * 0.55f, 0f, -halfZ * 0.50f),
                    new Vector3(-halfX * 0.55f, 0f,  halfZ * 0.50f),
                    new Vector3( halfX * 0.55f, 0f,  halfZ * 0.50f),
                    new Vector3(0f, 0f, -halfZ * 0.60f),
                    new Vector3(0f, 0f,  halfZ * 0.60f),
                    new Vector3( halfX * 0.65f, 0f, 0f)
                };
                var wpUsed = new List<Vector3>();
                for (int i = 0; i < wpRoot.transform.childCount && i < desiredWps.Length; i++)
                {
                    if (TryOpenGroundSpot(desiredWps[i], centerNav, wpUsed, 12f, out Vector3 ok))
                    {
                        wpRoot.transform.GetChild(i).position = ok;
                        wpUsed.Add(ok);
                    }
                }
            }

            // Ensure FactoryYard is added to EditorBuildSettings
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == TargetScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(TargetScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[FactoryYard] SUCCESS saved {TargetScenePath} (halfX={halfX:F1} halfZ={halfZ:F1})");
        }

        private static void BuildPerimeter(Transform parent, float halfX, float halfZ)
        {
            GameObject pRoot = new GameObject("FactoryPerimeter");
            pRoot.transform.SetParent(parent, false);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material wallMat = new Material(lit);
            Color c = new Color(0.32f, 0.33f, 0.34f);
            wallMat.color = c;
            if (wallMat.HasProperty("_BaseColor")) wallMat.SetColor("_BaseColor", c);
            if (wallMat.HasProperty("_Smoothness")) wallMat.SetFloat("_Smoothness", 0.18f);

            MakeWall(pRoot.transform, "WallN", new Vector3(0f, 2.8f, halfZ), new Vector3(halfX * 2f + 2f, 5.6f, 1.4f), wallMat);
            MakeWall(pRoot.transform, "WallS", new Vector3(0f, 2.8f, -halfZ), new Vector3(halfX * 2f + 2f, 5.6f, 1.4f), wallMat);
            MakeWall(pRoot.transform, "WallE", new Vector3(halfX, 2.8f, 0f), new Vector3(1.4f, 5.6f, halfZ * 2f + 2f), wallMat);
            MakeWall(pRoot.transform, "WallW", new Vector3(-halfX, 2.8f, 0f), new Vector3(1.4f, 5.6f, halfZ * 2f + 2f), wallMat);
        }

        private static void MakeWall(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject w = GameObject.CreatePrimitive(PrimitiveType.Cube);
            w.name = name;
            w.transform.SetParent(parent, false);
            w.transform.localPosition = pos;
            w.transform.localScale = scale;
            w.isStatic = true;
            w.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void EnsureTeamCounts(int swatWanted, int hostileWanted)
        {
            var swat = new List<SoldierBot>();
            var host = new List<SoldierBot>();
            foreach (var b in UnityEngine.Object.FindObjectsByType<SoldierBot>(FindObjectsSortMode.None))
            {
                if (b.Team == TeamSide.Swat) swat.Add(b);
                else host.Add(b);
            }
            while (swat.Count < swatWanted && swat.Count > 0)
            {
                var c = UnityEngine.Object.Instantiate(swat[0]);
                c.name = $"SWAT_FY_{swat.Count + 1}";
                swat.Add(c);
            }
            while (host.Count < hostileWanted && host.Count > 0)
            {
                var c = UnityEngine.Object.Instantiate(host[0]);
                c.name = $"Hostile_FY_{host.Count + 1}";
                host.Add(c);
            }
        }

        private static List<Vector3> SelectFormation(bool isSwat, int count, Vector3 centerNav, float halfX, float halfZ, List<Vector3> used)
        {
            var res = new List<Vector3>();
            float zSign = isSwat ? -1f : 1f;
            float zBase = zSign * Mathf.Min(24f, halfZ * 0.62f);
            float[] xs = { 0f, -6.5f, 6.5f, -13f, 13f, -19f, 19f };
            for (int i = 0; i < count; i++)
            {
                Vector3 target = new Vector3(xs[i % xs.Length], 0f, zBase + (i >= 3 ? zSign * 4f : 0f));
                if (TryOpenGroundSpot(target, centerNav, used, 14f, out Vector3 ok))
                {
                    res.Add(ok);
                    used.Add(ok);
                }
                else
                {
                    res.Add(centerNav + new Vector3(xs[i % xs.Length] * 0.4f, 0.1f, zSign * 8f));
                }
            }
            return res;
        }

        private static bool TryOpenGroundSpot(Vector3 desired, Vector3 refPos, List<Vector3> used, float maxDist, out Vector3 ok)
        {
            ok = desired;
            for (float r = 0f; r <= maxDist; r += 3.5f)
            {
                int tries = r < 0.1f ? 1 : 8;
                for (int t = 0; t < tries; t++)
                {
                    float a = (t / (float)tries) * Mathf.PI * 2f;
                    Vector3 cand = desired + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                    if (!UnityEngine.AI.NavMesh.SamplePosition(cand, out UnityEngine.AI.NavMeshHit hit, 3.0f, UnityEngine.AI.NavMesh.AllAreas))
                        continue;
                    if (Mathf.Abs(hit.position.y - refPos.y) > 2.2f) continue;
                    Vector3 p = new Vector3(hit.position.x, hit.position.y + 0.10f, hit.position.z);
                    if (Physics.CheckCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.55f, 0.42f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                        continue;
                    bool tooClose = false;
                    foreach (var u in used)
                        if (Vector3.Distance(u, p) < 2.6f) { tooClose = true; break; }
                    if (tooClose) continue;
                    var path = new UnityEngine.AI.NavMeshPath();
                    if (!UnityEngine.AI.NavMesh.CalculatePath(p, refPos, UnityEngine.AI.NavMesh.AllAreas, path) || path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete)
                        continue;
                    ok = p;
                    return true;
                }
            }
            return false;
        }
    }
}
