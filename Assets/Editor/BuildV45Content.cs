using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StrikeZone
{
    /// <summary>
    /// Phase B: Builds the new playable OLD HOUSE ESTATE map (Assets/Scenes/CountryHouse.unity)
    /// using the real downloaded ALP_Assets House_Prefab, upgrades HostileVisual.prefab to the real
    /// 4K PBR ArtStore3D InsurgentUrban humanoid rig, builds real 4K PBR AK47_FPS.prefab, and prepares
    /// SpaceSoldierVisual.prefab + Mutant1Zombie.prefab for runtime skins & mutant zombies!
    /// </summary>
    public static class BuildV45Content
    {
        private const string ControllerPath = "Assets/Animations/SoldierAnimator.controller";

        [MenuItem("StrikeZone/Build v45 Real Assets (Old House + Insurgent + AK47 + SpaceSoldier + Mutant1)")]
        public static void BuildAll()
        {
            BuildCountryHouseScene();
            BuildRealHostileVisual();
            BuildRealSpaceSoldierVisual();
            BuildRealMutantZombie();
            BuildRealAk47FpsPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BuildV45Content] ALL v45 REAL ASSET STORE CONTENT BUILT SUCCESSFULLY!");
        }

        private static void BuildCountryHouseScene()
        {
            const string depotPath = "Assets/Scenes/ArenaDepot.unity";
            const string outPath = "Assets/Scenes/CountryHouse.unity";
            if (!File.Exists(depotPath)) { Debug.LogError("[BuildV45Content] Missing ArenaDepot.unity!"); return; }
            File.Copy(depotPath, outPath, true);
            AssetDatabase.ImportAsset(outPath);
            Scene scene = EditorSceneManager.OpenScene(outPath, OpenSceneMode.Single);

            // Warm golden afternoon countryside lighting
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.84f, 0.80f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.64f, 0.58f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.29f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.76f, 0.72f, 0.64f);
            RenderSettings.fogDensity = 0.0048f;

            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional)
                {
                    l.color = new Color(1.0f, 0.91f, 0.76f);
                    l.intensity = 1.65f;
                    l.transform.rotation = Quaternion.Euler(36f, -38f, 0f);
                    break;
                }
            }

            GameObject oldGeo = GameObject.Find("ArenaGeometry");
            if (oldGeo != null) Object.DestroyImmediate(oldGeo);
            GameObject arena = new GameObject("ArenaGeometry");

            Material grassMat = MakeTexturedMat("CountryGrass", new Color(0.27f, 0.38f, 0.17f), new Color(0.19f, 0.28f, 0.11f), 18f, 0.08f, false);
            Material hillMat = MakeTexturedMat("CountryHills", new Color(0.25f, 0.34f, 0.16f), new Color(0.18f, 0.25f, 0.13f), 12f, 0.05f, false);
            Material dirtRoadMat = MakeTexturedMat("CountryDirtRoad", new Color(0.46f, 0.38f, 0.28f), new Color(0.34f, 0.28f, 0.20f), 8f, 0.06f, false);
            Material stoneMat = MakeTexturedMat("CountryStoneWall", new Color(0.44f, 0.41f, 0.36f), new Color(0.30f, 0.28f, 0.24f), 6f, 0.12f, true);
            Material plazaMat = MakeTexturedMat("CountryPlazaStone", new Color(0.50f, 0.47f, 0.41f), new Color(0.38f, 0.35f, 0.30f), 4f, 0.14f, true);

            // 88m x 88m lush countryside estate ground + dirt driveway & cobblestone bomb plaza
            SpawnBox(arena.transform, "EstateGrassGround", new Vector3(0f, -0.5f, 0f), new Vector3(130f, 1f, 130f), grassMat);
            SpawnBox(arena.transform, "DirtDrivewayNS", new Vector3(0f, 0.02f, 0f), new Vector3(7.6f, 0.04f, 88f), dirtRoadMat);
            SpawnBox(arena.transform, "DirtCrossEW", new Vector3(0f, 0.015f, 0f), new Vector3(24f, 0.03f, 7.2f), dirtRoadMat);
            SpawnBox(arena.transform, "CenterPlazaPad", new Vector3(0f, 0.03f, 0f), new Vector3(11.5f, 0.06f, 11.5f), plazaMat);

            // Clean low weathered stone perimeter estate walls (88m x 88m playable arena — NEVER clipped by hills!)
            SpawnBox(arena.transform, "EstateWallN", new Vector3(0f, 1.45f, 44f), new Vector3(89.4f, 2.9f, 1.2f), stoneMat);
            SpawnBox(arena.transform, "EstateWallS", new Vector3(0f, 1.45f, -44f), new Vector3(89.4f, 2.9f, 1.2f), stoneMat);
            SpawnBox(arena.transform, "EstateWallE", new Vector3(44f, 1.45f, 0f), new Vector3(1.2f, 2.9f, 89.4f), stoneMat);
            SpawnBox(arena.transform, "EstateWallW", new Vector3(-44f, 1.45f, 0f), new Vector3(1.2f, 2.9f, 89.4f), stoneMat);
            for (int p = -44; p <= 44; p += 11)
            {
                SpawnBox(arena.transform, $"PillarN_{p}", new Vector3(p, 1.7f, 44f), new Vector3(1.7f, 3.4f, 1.7f), plazaMat);
                SpawnBox(arena.transform, $"PillarS_{p}", new Vector3(p, 1.7f, -44f), new Vector3(1.7f, 3.4f, 1.7f), plazaMat);
                if (Mathf.Abs(p) < 44)
                {
                    SpawnBox(arena.transform, $"PillarE_{p}", new Vector3(44f, 1.7f, p), new Vector3(1.7f, 3.4f, 1.7f), plazaMat);
                    SpawnBox(arena.transform, $"PillarW_{p}", new Vector3(-44f, 1.7f, p), new Vector3(1.7f, 3.4f, 1.7f), plazaMat);
                }
            }

            // Real downloaded Country House FREE prefabs framing a dramatic central courtyard!
            GameObject housePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ALP_Assets/country house01/Prefabs/House_Prefab.prefab");
            if (housePf != null)
            {
                PlaceCenteredHouse(housePf, arena.transform, "OldHouse_West", new Vector3(-16.5f, 0f, 2f), 90f);
                PlaceCenteredHouse(housePf, arena.transform, "OldHouse_East", new Vector3(16.5f, 0f, -2f), -90f);
            }
            else
            {
                Debug.LogError("[BuildV45Content] Missing House_Prefab.prefab!");
            }

            // Cover props: 2 real Jeep Renegades + barrels + crates & barricades flanking the center bomb courtyard!
            GameObject cratePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/MilitaryCrateCover.prefab");
            GameObject barPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/ConcreteBarricadeCover.prefab");
            GameObject barrelPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/WoodenBarrelCover.prefab");
            PlaceProp(barPf, arena.transform, new Vector3(-4.2f, 0f, -12.5f), 0f);
            PlaceProp(barPf, arena.transform, new Vector3(4.2f, 0f, 12.5f), 180f);
            PlaceProp(barPf, arena.transform, new Vector3(-4.8f, 0f, 17.5f), 180f);
            PlaceProp(barPf, arena.transform, new Vector3(4.8f, 0f, -17.5f), 0f);
            PlaceProp(cratePf, arena.transform, new Vector3(-9.5f, 0f, -18f), 18f);
            PlaceProp(cratePf, arena.transform, new Vector3(9.5f, 0f, 18f), -16f);
            PlaceProp(cratePf, arena.transform, new Vector3(-11.5f, 0f, 19f), -25f);
            PlaceProp(cratePf, arena.transform, new Vector3(11.5f, 0f, -19f), 22f);
            PlaceProp(cratePf, arena.transform, new Vector3(-28f, 0f, -18f), 10f);
            PlaceProp(cratePf, arena.transform, new Vector3(28f, 0f, 18f), -12f);
            PlaceProp(barrelPf, arena.transform, new Vector3(-9.2f, 0f, 10.5f), 0f);
            PlaceProp(barrelPf, arena.transform, new Vector3(-10.1f, 0f, 11.4f), 25f);
            PlaceProp(barrelPf, arena.transform, new Vector3(9.2f, 0f, -10.5f), 0f);
            PlaceProp(barrelPf, arena.transform, new Vector3(10.1f, 0f, -11.4f), -25f);

            PlaceJeep(arena.transform, "EstateJeep_SouthW", new Vector3(-9.2f, 0f, -9.8f), 24f, "Assets/Materials/Stronghold/JeepOlive.mat");
            PlaceJeep(arena.transform, "EstateJeep_NorthE", new Vector3(9.2f, 0f, 9.8f), -156f, "Assets/Materials/Stronghold/JeepCharcoal.mat");

            // Lush rustic countryside trees around the perimeter & house corners
            Material trunkMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Village/TreeTrunk.mat") ?? MakeFallbackMat(new Color(0.28f, 0.20f, 0.13f));
            Material leafA = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Village/FoliageA.mat") ?? MakeFallbackMat(new Color(0.18f, 0.36f, 0.14f));
            Material leafB = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Village/FoliageB.mat") ?? MakeFallbackMat(new Color(0.24f, 0.42f, 0.16f));
            Vector3[] treeSpots = {
                new Vector3(-34f, 0f, -26f), new Vector3(-36f, 0f, 14f), new Vector3(-32f, 0f, 34f),
                new Vector3(-18f, 0f, -28f), new Vector3(-19f, 0f, 26f),
                new Vector3(34f, 0f, 26f), new Vector3(36f, 0f, -14f), new Vector3(32f, 0f, -34f),
                new Vector3(18f, 0f, 28f), new Vector3(19f, 0f, -26f),
                new Vector3(-38f, 0f, -2f), new Vector3(38f, 0f, 2f)
            };
            for (int ti = 0; ti < treeSpots.Length; ti++)
                SpawnCountryTree(arena.transform, $"EstateTree_{ti}", treeSpots[ti], 0.9f + (ti % 3) * 0.22f, trunkMat, (ti % 2 == 0) ? leafA : leafB);

            // Distant green rolling hills cleanly OUTSIDE the ±44m perimeter walls!
            BuildCountrysideHills(arena.transform, hillMat);

            // Opposite-side team spawns (SWAT South z=-33 vs Hostile North z=+33, zero mid-street spawns!)
            PlayerFPSController player = Object.FindFirstObjectByType<PlayerFPSController>();
            if (player != null)
            {
                Vector3 pStart = new Vector3(0f, 0.15f, -33f);
                player.SetRespawnPoint(pStart, Quaternion.identity);
                player.transform.SetPositionAndRotation(pStart, Quaternion.identity);
            }
            Vector3[] swatSpawns = { new Vector3(-6f, 0.15f, -33f), new Vector3(6f, 0.15f, -33f), new Vector3(-11f, 0.15f, -35f), new Vector3(11f, 0.15f, -35f) };
            Vector3[] hostileSpawns = { new Vector3(0f, 0.15f, 33f), new Vector3(-6f, 0.15f, 33f), new Vector3(6f, 0.15f, 33f), new Vector3(-11f, 0.15f, 35f), new Vector3(11f, 0.15f, 35f) };
            SoldierBot[] bots = Object.FindObjectsByType<SoldierBot>(FindObjectsSortMode.None);
            int si = 0, hi = 0;
            for (int i = 0; i < bots.Length; i++)
            {
                if (bots[i].Team == TeamSide.Swat)
                {
                    Vector3 sp = swatSpawns[si++ % swatSpawns.Length];
                    bots[i].transform.position = sp;
                    bots[i].SetSpawnPoint(sp, Quaternion.identity);
                }
                else
                {
                    Vector3 sp = hostileSpawns[hi++ % hostileSpawns.Length];
                    bots[i].transform.position = sp;
                    bots[i].SetSpawnPoint(sp, Quaternion.Euler(0f, 180f, 0f));
                }
            }

            // Fresh patrol waypoints across central plaza, flanks, and opposite yards
            GameObject wpRoot = GameObject.Find("Waypoints");
            if (wpRoot != null)
            {
                while (wpRoot.transform.childCount > 0) Object.DestroyImmediate(wpRoot.transform.GetChild(0).gameObject);
                Vector3[] wps = {
                    new Vector3(0,0.1f,0), new Vector3(0,0.1f,-18), new Vector3(0,0.1f,18),
                    new Vector3(-8,0.1f,-22), new Vector3(8,0.1f,22), new Vector3(-8,0.1f,22), new Vector3(8,0.1f,-22),
                    new Vector3(-30,0.1f,0), new Vector3(30,0.1f,0), new Vector3(-28,0.1f,-24), new Vector3(28,0.1f,24),
                    new Vector3(-28,0.1f,24), new Vector3(28,0.1f,-24)
                };
                for (int i = 0; i < wps.Length; i++)
                {
                    var w = new GameObject($"WP_{i + 1}");
                    w.transform.SetParent(wpRoot.transform, false);
                    w.transform.position = wps[i];
                }
            }

            NavMeshSurface nms = Object.FindFirstObjectByType<NavMeshSurface>();
            if (nms == null) nms = new GameObject("NavMeshSurface").AddComponent<NavMeshSurface>();
            nms.collectObjects = CollectObjects.All;
            nms.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            nms.RemoveData();
            nms.BuildNavMesh();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, outPath);
            Debug.Log("[BuildV45Content] Built CountryHouse.unity cleanly!");
        }

        private static void PlaceCenteredHouse(GameObject prefab, Transform parent, string name, Vector3 targetPos, float yaw)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = name;
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.identity;
            Bounds b = GetBounds(inst);
            // Center horizontally and sit foundation squarely at y = 0
            inst.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Bounds br = GetBounds(inst);
            Vector3 shift = new Vector3(targetPos.x - br.center.x, targetPos.y - br.min.y - 0.08f, targetPos.z - br.center.z);
            inst.transform.position += shift;
            // Ensure static occlusion/NavMesh friendliness
            foreach (Transform t in inst.GetComponentsInChildren<Transform>(true))
                t.gameObject.isStatic = true;
            Debug.Log($"[BuildV45Content] Placed {name} at {inst.transform.position}, bounds={GetBounds(inst).size}");
        }

        private static void BuildRealHostileVisual()
        {
            const string srcPath = "Assets/ArtStore3D/Insurgent (Urban)/Prefab/InsurgentUrban.prefab";
            const string outPath = "Assets/Resources/Characters/HostileVisual.prefab";
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(srcPath);
            if (src == null) { Debug.LogWarning("[BuildV45Content] Missing InsurgentUrban.prefab!"); return; }

            GameObject inst = Object.Instantiate(src);
            inst.name = "HostileVisual";
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            Animator anim = inst.GetComponentInChildren<Animator>(true);
            RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            if (anim != null && ctrl != null)
            {
                anim.runtimeAnimatorController = ctrl;
                anim.applyRootMotion = false;
            }
            foreach (SkinnedMeshRenderer smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr != null) smr.updateWhenOffscreen = true;

            Directory.CreateDirectory("Assets/Resources/Characters");
            PrefabUtility.SaveAsPrefabAsset(inst, outPath);
            Object.DestroyImmediate(inst);
            Debug.Log("[BuildV45Content] Saved REAL 4K PBR InsurgentUrban -> Assets/Resources/Characters/HostileVisual.prefab!");
        }

        private static void BuildRealSpaceSoldierVisual()
        {
            const string srcPath = "Assets/SciFi_Space_Soldier/Prefabs/Space_Soldier_A.prefab";
            const string outPath = "Assets/Resources/Characters/SpaceSoldierVisual.prefab";
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(srcPath);
            if (src == null) return;

            GameObject inst = Object.Instantiate(src);
            inst.name = "SpaceSoldierVisual";
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one * 0.88f; // normalize 2.18m sci-fi height -> ~1.92m soldier height

            Animator anim = inst.GetComponentInChildren<Animator>(true);
            RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            if (anim != null && ctrl != null)
            {
                anim.runtimeAnimatorController = ctrl;
                anim.applyRootMotion = false;
            }
            foreach (SkinnedMeshRenderer smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr != null) smr.updateWhenOffscreen = true;
            foreach (Collider c in inst.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);

            PrefabUtility.SaveAsPrefabAsset(inst, outPath);
            Object.DestroyImmediate(inst);
            Debug.Log("[BuildV45Content] Saved REAL PolygonR SpaceSoldier -> Assets/Resources/Characters/SpaceSoldierVisual.prefab!");
        }

        private static void BuildRealMutantZombie()
        {
            const string srcPath = "Assets/Mutant1/Prefab/Mutated1.prefab";
            const string outPath = "Assets/Resources/Zombies/Mutant1Zombie.prefab";
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(srcPath);
            if (src == null) return;

            GameObject inst = Object.Instantiate(src);
            inst.name = "Mutant1Zombie";
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            GameObject existingWalker = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Zombies/ZombieWalker.prefab");
            RuntimeAnimatorController zCtrl = null;
            if (existingWalker != null)
            {
                Animator wa = existingWalker.GetComponentInChildren<Animator>(true);
                if (wa != null) zCtrl = wa.runtimeAnimatorController;
            }
            Animator anim = inst.GetComponentInChildren<Animator>(true);
            if (anim != null && zCtrl != null)
            {
                anim.runtimeAnimatorController = zCtrl;
                anim.applyRootMotion = false;
            }
            foreach (SkinnedMeshRenderer smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr != null) smr.updateWhenOffscreen = true;

            Directory.CreateDirectory("Assets/Resources/Zombies");
            PrefabUtility.SaveAsPrefabAsset(inst, outPath);
            Object.DestroyImmediate(inst);
            Debug.Log("[BuildV45Content] Saved REAL Morbid Creatures Mutant 1 -> Assets/Resources/Zombies/Mutant1Zombie.prefab!");
        }

        private static void BuildRealAk47FpsPrefab()
        {
            const string srcPath = "Assets/ArtStore3D/Insurgent (Urban)/Prefab/Ak47.prefab";
            const string outPath = "Assets/Resources/Weapons/AK47_FPS.prefab";
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(srcPath);
            if (src == null) return;

            GameObject root = new GameObject("AK47_FPS");
            GameObject model = Object.Instantiate(src, root.transform);
            model.name = "AK47_Model";
            // Ak47.prefab is +Z forward (length 0.86m); WeaponArsenal rifleRoot is +X forward (~0.56m length)
            model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            float scale = 0.64f;
            model.transform.localScale = Vector3.one * scale;
            Bounds b = GetBounds(model);
            // Center grip/receiver neatly at WeaponArsenal rifleRoot origin (x=+0.08, y=0.015, z=-0.0028)
            model.transform.localPosition = new Vector3(0.085f - b.center.x, 0.012f - b.center.y, -0.0028f - b.center.z);
            foreach (Collider c in model.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);

            Directory.CreateDirectory("Assets/Resources/Weapons");
            PrefabUtility.SaveAsPrefabAsset(root, outPath);
            Object.DestroyImmediate(root);
            Debug.Log("[BuildV45Content] Saved REAL 4K PBR AK47 -> Assets/Resources/Weapons/AK47_FPS.prefab!");
        }

        private static void BuildCountrysideHills(Transform parent, Material rockMat)
        {
            const int segs = 72, rings = 5;
            Vector3[] verts = new Vector3[(segs + 1) * rings];
            Vector2[] uvs = new Vector2[verts.Length];
            int[] tris = new int[segs * (rings - 1) * 6];
            for (int r = 0; r < rings; r++)
            {
                float rf = r / (float)(rings - 1);
                float rad = Mathf.Lerp(62f, 146f, rf);
                float arch = Mathf.Sin(rf * Mathf.PI);
                for (int s = 0; s <= segs; s++)
                {
                    float ang = (s / (float)segs) * Mathf.PI * 2f;
                    float nx = Mathf.Cos(ang) * 2.0f + 9.1f;
                    float nz = Mathf.Sin(ang) * 2.0f + 3.7f;
                    float n = Mathf.PerlinNoise(nx + rf, nz + rf);
                    float h = arch * (8f + n * 20f) - (r == 0 ? 0.5f : 0f);
                    verts[r * (segs + 1) + s] = new Vector3(Mathf.Cos(ang) * rad, h, Mathf.Sin(ang) * rad);
                    uvs[r * (segs + 1) + s] = new Vector2(s / 5f, rf * 2.5f);
                }
            }
            int ti = 0;
            for (int r = 0; r < rings - 1; r++)
                for (int s = 0; s < segs; s++)
                {
                    int a = r * (segs + 1) + s, b = a + 1, c = (r + 1) * (segs + 1) + s, d = c + 1;
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                    tris[ti++] = b; tris[ti++] = d; tris[ti++] = c;
                }
            Mesh m = new Mesh { name = "CountrysideHillsMesh", vertices = verts, uv = uvs, triangles = tris };
            m.RecalculateNormals();
            GameObject go = new GameObject("CountrysideHills");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = rockMat;
        }

        private static Bounds GetBounds(GameObject go)
        {
            Bounds b = new Bounds(go.transform.position, Vector3.zero);
            bool init = false;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!init) { b = r.bounds; init = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        private static GameObject SpawnBox(Transform p, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.isStatic = true;
            return go;
        }

        private static void PlaceProp(GameObject pf, Transform parent, Vector3 pos, float yaw)
        {
            if (pf == null) return;
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.isStatic = true;
        }

        private static void PlaceJeep(Transform parent, string name, Vector3 pos, float yaw, string bodyMatPath)
        {
            GameObject jeepSrc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Vehicles/JeepRenegade2016/Jeep_Renegade_2016.obj");
            if (jeepSrc == null) return;
            GameObject go = Object.Instantiate(jeepSrc, parent);
            go.name = name;
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Bounds b = GetBounds(go);
            float targetLen = 4.2f;
            float curMax = Mathf.Max(b.size.x, b.size.z);
            if (curMax > 0.01f) go.transform.localScale *= (targetLen / curMax);
            b = GetBounds(go);
            go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
            Material bodyMat = AssetDatabase.LoadAssetAtPath<Material>(bodyMatPath);
            if (bodyMat != null)
            {
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name.ToLowerInvariant().Contains("glass") || r.name.ToLowerInvariant().Contains("wheel") || r.name.ToLowerInvariant().Contains("tire"))
                        continue;
                    r.sharedMaterial = bodyMat;
                }
            }
            BoxCollider bc = go.AddComponent<BoxCollider>();
            Bounds localB = GetBounds(go);
            bc.center = go.transform.InverseTransformPoint(localB.center);
            bc.size = new Vector3(localB.size.x / go.transform.lossyScale.x, localB.size.y / go.transform.lossyScale.y, localB.size.z / go.transform.lossyScale.z) * 0.92f;
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
        }

        private static void SpawnCountryTree(Transform parent, string name, Vector3 pos, float sc, Material trunkMat, Material leafMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.transform.SetParent(root.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 1.9f * sc, 0f);
            trunk.transform.localScale = new Vector3(0.42f * sc, 1.9f * sc, 0.42f * sc);
            trunk.GetComponent<MeshRenderer>().sharedMaterial = trunkMat;
            trunk.isStatic = true;
            Vector3[] blobs = { new Vector3(0f, 4.4f, 0f), new Vector3(1.1f, 3.8f, 0.6f), new Vector3(-1.0f, 3.9f, -0.5f), new Vector3(0.2f, 5.2f, -0.3f) };
            float[] radii = { 2.9f, 2.2f, 2.1f, 2.1f };
            for (int i = 0; i < blobs.Length; i++)
            {
                GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                crown.transform.SetParent(root.transform, false);
                crown.transform.localPosition = blobs[i] * sc;
                crown.transform.localScale = new Vector3(radii[i], radii[i] * 0.78f, radii[i]) * sc;
                crown.GetComponent<MeshRenderer>().sharedMaterial = leafMat;
                Object.DestroyImmediate(crown.GetComponent<Collider>());
                crown.isStatic = true;
            }
        }

        private static Material MakeTexturedMat(string name, Color colA, Color colB, float tiling, float smoothness, bool brickPattern)
        {
            const string dir = "Assets/Textures/CountryHouse";
            Directory.CreateDirectory(dir);
            string texPath = $"{dir}/{name}.png";
            string matPath = $"{dir}/{name}.mat";
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, true);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float n = Mathf.PerlinNoise(u * 10f + 1.3f, v * 10f + 4.7f) * 0.65f + Mathf.PerlinNoise(u * 26f + 7.1f, v * 26f + 2.9f) * 0.35f;
                    Color c = Color.Lerp(colB, colA, n);
                    if (brickPattern)
                    {
                        int row = (y / 32);
                        int offX = (row % 2 == 0) ? 0 : 32;
                        bool mortar = (y % 32 < 3) || ((x + offX) % 64 < 3);
                        if (mortar) c *= 0.62f;
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath);
            Texture2D imported = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, matPath); }
            m.shader = s;
            if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", imported); m.SetTextureScale("_BaseMap", new Vector2(tiling, tiling)); }
            if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", imported); m.SetTextureScale("_MainTex", new Vector2(tiling, tiling)); }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material MakeFallbackMat(Color col)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(s);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            m.color = col;
            return m;
        }
    }
}
