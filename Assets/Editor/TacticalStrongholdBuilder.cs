using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StrikeZone
{
    /// <summary>
    /// Builds TacticalStronghold.unity: a cover-rich tactical fortress map featuring:
    /// - Twin walkable Sniper Watchtowers with shallow ramps and shielded firing parapets
    /// - 6 Armored Military Vehicles/Cars with realistic wheels &amp; hood/cab cover
    /// - 8 Heavy Ballistic Armor Shields &amp; stacked sandbag bunkers around the center Bomb Zone
    /// - Mandatory Prone Crawl Tunnels (0.88m clearance) &amp; Low Crouch Shelters (1.32m clearance)
    /// - Deliberately spaced Squad Spawns + baked NavMeshSurface + Lobby Thumbnail (Map_4.png)
    /// </summary>
    public static class TacticalStrongholdBuilder
    {
        [MenuItem("StrikeZone/Build Map 5 (TacticalStronghold — Towers, Vehicles, Shields & Crawl Cover)")]
        public static void BuildAll()
        {
            BuildStrongholdScene();
            AddSceneToBuildSettings("Assets/Scenes/TacticalStronghold.unity");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TacticalStrongholdBuilder] TacticalStronghold scene & thumbnail built cleanly!");
        }

        public static void BuildStrongholdScene()
        {
            string depotPath = "Assets/Scenes/ArenaDepot.unity";
            string outPath = "Assets/Scenes/TacticalStronghold.unity";
            if (!File.Exists(depotPath))
            {
                Debug.LogError("[TacticalStrongholdBuilder] Missing ArenaDepot.unity!");
                return;
            }

            File.Copy(depotPath, outPath, true);
            AssetDatabase.ImportAsset(outPath);
            Scene scene = EditorSceneManager.OpenScene(outPath, OpenSceneMode.Single);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.66f, 0.76f, 0.90f);
            RenderSettings.ambientEquatorColor = new Color(0.50f, 0.52f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.28f, 0.25f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.58f, 0.66f, 0.76f);
            RenderSettings.fogDensity = 0.0024f;

            Light sun = null;
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional) { sun = l; break; }
            }
            if (sun != null)
            {
                sun.color = new Color(1.0f, 0.96f, 0.90f);
                sun.intensity = 1.45f;
                sun.transform.rotation = Quaternion.Euler(46f, -38f, 0f);
            }

            GameObject oldGeo = GameObject.Find("ArenaGeometry");
            if (oldGeo != null) Object.DestroyImmediate(oldGeo);

            GameObject arena = new GameObject("ArenaGeometry");
            Directory.CreateDirectory("Assets/Materials/Stronghold");

            Material groundMat = MakeMat("Assets/Materials/Stronghold/Ground.mat", new Color(0.48f, 0.44f, 0.37f), 0.04f, 0.16f);
            Material roadMat = MakeMat("Assets/Materials/Stronghold/Asphalt.mat", new Color(0.22f, 0.24f, 0.28f), 0.10f, 0.28f);
            Material concMat = MakeMat("Assets/Materials/Stronghold/Concrete.mat", new Color(0.56f, 0.55f, 0.51f), 0.12f, 0.24f);
            Material armorMat = MakeMat("Assets/Materials/Stronghold/ArmorSteel.mat", new Color(0.18f, 0.22f, 0.27f), 0.72f, 0.48f);
            Material wallMat = MakeMat("Assets/Materials/Stronghold/PerimeterWall.mat", new Color(0.38f, 0.37f, 0.35f), 0.08f, 0.22f);
            Material hazardMat = MakeMat("Assets/Materials/Stronghold/HazardAmber.mat", Palette.Accent, 0.20f, 0.42f);
            Material sandbagMat = MakeMat("Assets/Materials/Stronghold/Sandbag.mat", new Color(0.60f, 0.53f, 0.39f), 0.03f, 0.18f);
            Material carOliveMat = MakeMat("Assets/Materials/Stronghold/VehicleOlive.mat", new Color(0.28f, 0.34f, 0.24f), 0.42f, 0.48f);
            Material carSandMat = MakeMat("Assets/Materials/Stronghold/VehicleSand.mat", new Color(0.62f, 0.54f, 0.39f), 0.36f, 0.42f);
            Material tireMat = MakeMat("Assets/Materials/Stronghold/TireRubber.mat", new Color(0.09f, 0.10f, 0.11f), 0.06f, 0.18f);
            Material glassMat = MakeMat("Assets/Materials/Stronghold/ArmorGlass.mat", new Color(0.14f, 0.26f, 0.34f), 0.85f, 0.88f);
            Material headlightMat = MakeEmissiveMat("Assets/Materials/Stronghold/Headlight.mat", new Color(1f, 0.94f, 0.76f), new Color(1.6f, 1.4f, 1.0f));
            Material taillightMat = MakeEmissiveMat("Assets/Materials/Stronghold/Taillight.mat", Palette.DangerRed, Palette.DangerRed * 1.6f);

            // Base Compound 98m x 98m + Center Bomb Site Plaza
            SpawnBlock(arena.transform, "StrongholdGround", new Vector3(0f, -0.5f, 0f), new Vector3(104f, 1f, 104f), groundMat);
            SpawnBlock(arena.transform, "MainRoadNS", new Vector3(0f, 0.02f, 0f), new Vector3(13f, 0.04f, 92f), roadMat);
            SpawnBlock(arena.transform, "CrossRoadEW", new Vector3(0f, 0.025f, 0f), new Vector3(92f, 0.04f, 13f), roadMat);
            SpawnBlock(arena.transform, "BombPlazaTrim", new Vector3(0f, 0.04f, 0f), new Vector3(14.6f, 0.04f, 14.6f), hazardMat);
            SpawnBlock(arena.transform, "BombPlazaDeck", new Vector3(0f, 0.055f, 0f), new Vector3(13.2f, 0.05f, 13.2f), concMat);

            // Perimeter Fortress Walls
            SpawnBlock(arena.transform, "WallNorth", new Vector3(0f, 4.5f, 49f), new Vector3(102f, 9f, 2.5f), wallMat);
            SpawnBlock(arena.transform, "WallSouth", new Vector3(0f, 4.5f, -49f), new Vector3(102f, 9f, 2.5f), wallMat);
            SpawnBlock(arena.transform, "WallEast", new Vector3(49f, 4.5f, 0f), new Vector3(2.5f, 9f, 102f), wallMat);
            SpawnBlock(arena.transform, "WallWest", new Vector3(-49f, 4.5f, 0f), new Vector3(2.5f, 9f, 102f), wallMat);

            // 1. TWIN CLIMBABLE SNIPER WATCHTOWERS (Y = 4.2m Deck + 21 deg wide stairs/ramp + Shielded Parapets)
            BuildSniperTower(arena.transform, "SniperTower_SW", new Vector3(-25f, 0f, -12f), -1f, concMat, armorMat, hazardMat, sandbagMat);
            BuildSniperTower(arena.transform, "SniperTower_NE", new Vector3(25f, 0f, 12f), 1f, concMat, armorMat, hazardMat, sandbagMat);

            // 2. HIGH-DETAIL 3D JEEP RENEGADE 2016 VEHICLES (USER-PROVIDED REALISTIC OBJ)
            const string jeepObj = "Assets/Models/Vehicles/JeepRenegade2016/Jeep_Renegade_2016.obj";
            Texture2D jeepTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/Vehicles/JeepRenegade2016/Jeep_Renegade_2016/car_jeep_ren.jpg");
            Material jeepUnderbody = MakeMat("Assets/Materials/Stronghold/JeepUnderbody.mat", new Color(0.13f, 0.14f, 0.16f), 0.12f, 0.22f);
            Material jeepWhite = MakeTexturedMat("Assets/Materials/Stronghold/JeepWhite.mat", jeepTex, Color.white, 0.34f, 0.62f);
            Material jeepSwat = MakeTexturedMat("Assets/Materials/Stronghold/JeepSwatNavy.mat", jeepTex, new Color(0.45f, 0.58f, 0.82f), 0.38f, 0.64f);
            Material jeepOlive = MakeTexturedMat("Assets/Materials/Stronghold/JeepOlive.mat", jeepTex, new Color(0.60f, 0.68f, 0.50f), 0.30f, 0.54f);
            Material jeepDesert = MakeTexturedMat("Assets/Materials/Stronghold/JeepDesert.mat", jeepTex, new Color(0.88f, 0.78f, 0.62f), 0.28f, 0.52f);
            Material jeepCharcoal = MakeTexturedMat("Assets/Materials/Stronghold/JeepCharcoal.mat", jeepTex, new Color(0.42f, 0.45f, 0.48f), 0.42f, 0.66f);

            CreateArmoredVehicleFbx(arena.transform, "ArmoredSUV_MidW", jeepObj, 4.65f, new Vector3(-14.5f, 0f, 9.5f), 28f, jeepSwat, jeepUnderbody, tireMat, armorMat, glassMat, headlightMat, taillightMat);
            CreateArmoredVehicleFbx(arena.transform, "ArmoredSUV_MidE", jeepObj, 4.65f, new Vector3(14.5f, 0f, -9.5f), -152f, jeepDesert, jeepUnderbody, tireMat, armorMat, glassMat, headlightMat, taillightMat);
            CreateArmoredVehicleFbx(arena.transform, "ArmoredSUV_South", jeepObj, 4.65f, new Vector3(-8.0f, 0f, -22.5f), -62f, jeepOlive, jeepUnderbody, tireMat, armorMat, glassMat, headlightMat, taillightMat);
            CreateArmoredVehicleFbx(arena.transform, "ArmoredSUV_North", jeepObj, 4.65f, new Vector3(8.0f, 0f, 22.5f), 118f, jeepCharcoal, jeepUnderbody, tireMat, armorMat, glassMat, headlightMat, taillightMat);
            CreateArmoredVehicleFbx(arena.transform, "ArmoredSUV_FlankW", jeepObj, 4.65f, new Vector3(-34f, 0f, 12f), 12f, jeepWhite, jeepUnderbody, tireMat, armorMat, glassMat, headlightMat, taillightMat);
            CreateArmoredVehicleFbx(arena.transform, "ArmoredSUV_FlankE", jeepObj, 4.65f, new Vector3(34f, 0f, -12f), -168f, jeepOlive, jeepUnderbody, tireMat, armorMat, glassMat, headlightMat, taillightMat);

            // 3. MANDATORY PRONE CRAWL TUNNELS (0.88m vertical clearance — MUST crawl Z/C-cycle to enter!)
            CreateMandatoryCrawlTunnel(arena.transform, "CrawlTunnel_West", new Vector3(-11.5f, 0f, 0f), 0f, concMat, armorMat, hazardMat);
            CreateMandatoryCrawlTunnel(arena.transform, "CrawlTunnel_East", new Vector3(11.5f, 0f, 0f), 0f, concMat, armorMat, hazardMat);

            // 4. LOW CROUCH-ONLY PROTECTED BUNKERS (1.32m overhead armor — MUST crouch/crawl inside!)
            CreateLowCrouchBunker(arena.transform, "LowShelter_South", new Vector3(0f, 0f, -10.8f), 0f, concMat, armorMat, hazardMat, sandbagMat);
            CreateLowCrouchBunker(arena.transform, "LowShelter_North", new Vector3(0f, 0f, 10.8f), 180f, concMat, armorMat, hazardMat, sandbagMat);

            // 5. HEAVY BALLISTIC ARMOR SHIELDS & SANDBAG COVER RINGING CENTER & APPROACHES
            CreateBallisticShield(arena.transform, "CenterShield_SW", new Vector3(-4.6f, 0f, -5.0f), -25f, armorMat, hazardMat, glassMat);
            CreateBallisticShield(arena.transform, "CenterShield_SE", new Vector3(4.6f, 0f, -5.0f), 25f, armorMat, hazardMat, glassMat);
            CreateBallisticShield(arena.transform, "CenterShield_NW", new Vector3(-4.6f, 0f, 5.0f), 205f, armorMat, hazardMat, glassMat);
            CreateBallisticShield(arena.transform, "CenterShield_NE", new Vector3(4.6f, 0f, 5.0f), 155f, armorMat, hazardMat, glassMat);
            CreateBallisticShield(arena.transform, "LaneShield_SouthW", new Vector3(-19f, 0f, -26f), 12f, armorMat, hazardMat, glassMat);
            CreateBallisticShield(arena.transform, "LaneShield_SouthE", new Vector3(16f, 0f, -25f), -18f, armorMat, hazardMat, glassMat);
            CreateBallisticShield(arena.transform, "LaneShield_NorthW", new Vector3(-16f, 0f, 25f), 162f, armorMat, hazardMat, glassMat);
            CreateBallisticShield(arena.transform, "LaneShield_NorthE", new Vector3(19f, 0f, 26f), 192f, armorMat, hazardMat, glassMat);

            // Spawn Guard Sandbag/Concrete Cover Walls & Crates
            GameObject containerPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/ShippingContainerCover.prefab");
            GameObject cratePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/MilitaryCrateCover.prefab");
            GameObject barrelPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/WoodenBarrelCover.prefab");

            PlaceProp(containerPf, arena.transform, new Vector3(-36f, 0f, -24f), 90f);
            PlaceProp(containerPf, arena.transform, new Vector3(36f, 0f, 24f), 90f);
            PlaceProp(containerPf, arena.transform, new Vector3(-29f, 0f, 29f), 25f);
            PlaceProp(containerPf, arena.transform, new Vector3(29f, 0f, -29f), 25f);
            PlaceProp(cratePf, arena.transform, new Vector3(-27.2f, 4.2f, -9.8f), 15f);
            PlaceProp(cratePf, arena.transform, new Vector3(27.2f, 4.2f, 9.8f), -15f);
            PlaceProp(barrelPf, arena.transform, new Vector3(-6.2f, 0f, -16f), 0f);
            PlaceProp(barrelPf, arena.transform, new Vector3(6.2f, 0f, 16f), 0f);

            // Bake NavMeshSurface cleanly over ground + tower ramps/decks + bridges
            var nav = arena.AddComponent<NavMeshSurface>();
            nav.collectObjects = CollectObjects.All;
            nav.BuildNavMesh();

            // Place Player & Thoughtfully Spread Squads
            var player = Object.FindFirstObjectByType<PlayerFPSController>();
            if (player != null)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = new Vector3(0f, 0.1f, -39f);
                player.transform.rotation = Quaternion.identity;
                if (cc != null) cc.enabled = true;
            }

            Vector3[] swatAnchors = {
                new Vector3(-13f, 0f, -36f),
                new Vector3(-6f, 0f, -37f),
                new Vector3(7f, 0f, -37f),
                new Vector3(15f, 0f, -35f)
            };
            Vector3[] hostileAnchors = {
                new Vector3(0f, 0f, 39f),
                new Vector3(-14f, 0f, 36f),
                new Vector3(7f, 0f, 37f),
                new Vector3(16f, 0f, 35f),
                new Vector3(25f, 4.2f, 12f)
            };

            int si = 0, hi = 0;
            foreach (var bot in Object.FindObjectsByType<SoldierBot>(FindObjectsSortMode.None))
            {
                Vector3 sp = bot.Team == TeamSide.Swat
                    ? swatAnchors[si++ % swatAnchors.Length]
                    : hostileAnchors[hi++ % hostileAnchors.Length];
                Quaternion rot = Quaternion.LookRotation((Vector3.zero - new Vector3(sp.x, 0f, sp.z)).normalized);
                bot.transform.position = sp;
                bot.transform.rotation = rot;
            }

            GameObject wpRoot = GameObject.Find("Waypoints");
            if (wpRoot != null)
            {
                Vector3[] wps = {
                    new Vector3(0f, 0f, 0f),
                    new Vector3(-25f, 4.2f, -12f),
                    new Vector3(25f, 4.2f, 12f),
                    new Vector3(-14f, 0f, 10f),
                    new Vector3(14f, 0f, -10f),
                    new Vector3(0f, 0f, -20f),
                    new Vector3(0f, 0f, 20f),
                    new Vector3(-28f, 0f, 12f)
                };
                for (int i = 0; i < wpRoot.transform.childCount && i < wps.Length; i++)
                    wpRoot.transform.GetChild(i).position = wps[i];
            }

            GameObject orbitCam = GameObject.Find("TitleOrbitCam");
            if (orbitCam != null)
            {
                orbitCam.transform.position = new Vector3(-24f, 15f, -36f);
                orbitCam.transform.LookAt(Vector3.zero);
            }

            // Capture crisp Lobby Map_4.png preview thumbnail
            AssetDatabase.SaveAssets();
            CaptureStrongholdThumbnail();

            EditorSceneManager.SaveScene(scene, outPath);
            Debug.Log("[TacticalStrongholdBuilder] Saved " + outPath);
        }

        private static void BuildSniperTower(Transform parent, string name, Vector3 pos, float rampDirZ, Material concMat, Material armorMat, Material trimMat, Material sandMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            // 4 corner steel support pillars (center stays open)
            Vector3[] colOffsets = {
                new Vector3(-3.3f, 2.0f, -3.3f), new Vector3(3.3f, 2.0f, -3.3f),
                new Vector3(-3.3f, 2.0f, 3.3f), new Vector3(3.3f, 2.0f, 3.3f)
            };
            for (int i = 0; i < colOffsets.Length; i++)
                SpawnLocalBlock(root.transform, $"Pillar_{i}", colOffsets[i], new Vector3(0.75f, 4.0f, 0.75f), armorMat);

            // Sniper Overwatch Platform Deck (Top surface exact Y = 4.20m!)
            SpawnLocalBlock(root.transform, "OverwatchDeck", new Vector3(0f, 4.0f, 0f), new Vector3(7.6f, 0.4f, 7.6f), concMat);

            // Waist-high Armored Parapet Shield Walls with sniper firing openings (leaving ramp entry side open)
            float oppZ = -rampDirZ * 3.55f;
            SpawnLocalBlock(root.transform, "Parapet_Opp", new Vector3(0f, 4.74f, oppZ), new Vector3(7.6f, 1.08f, 0.45f), armorMat);
            SpawnLocalBlock(root.transform, "Parapet_Trim", new Vector3(0f, 5.30f, oppZ), new Vector3(7.6f, 0.08f, 0.48f), trimMat);
            SpawnLocalBlock(root.transform, "Parapet_SideW", new Vector3(-3.55f, 4.74f, 0f), new Vector3(0.45f, 1.08f, 7.2f), armorMat);
            SpawnLocalBlock(root.transform, "Parapet_SideE", new Vector3(3.55f, 4.74f, 0f), new Vector3(0.45f, 1.08f, 7.2f), armorMat);
            // Front ramp landing guard sides (leaving 3.6m wide center entry clear)
            SpawnLocalBlock(root.transform, "Parapet_EntryL", new Vector3(-2.75f, 4.74f, rampDirZ * 3.55f), new Vector3(2.0f, 1.08f, 0.45f), armorMat);
            SpawnLocalBlock(root.transform, "Parapet_EntryR", new Vector3(2.75f, 4.74f, rampDirZ * 3.55f), new Vector3(2.0f, 1.08f, 0.45f), armorMat);

            // Overhead sniper sunshade corner posts + canopy frame
            for (int i = 0; i < colOffsets.Length; i++)
                SpawnLocalBlock(root.transform, $"RoofPost_{i}", new Vector3(colOffsets[i].x, 5.55f, colOffsets[i].z), new Vector3(0.28f, 2.7f, 0.28f), armorMat);
            SpawnLocalBlock(root.transform, "TowerRoofCap", new Vector3(0f, 6.95f, 0f), new Vector3(7.8f, 0.22f, 7.8f), armorMat);

            // Smooth climbable 21-deg Ramp connecting ground Y=0 directly to Deck Y=4.2m
            float rampRun = 10.8f;
            float rampRise = 4.2f;
            float rampLen = Mathf.Sqrt(rampRun * rampRun + rampRise * rampRise) + 0.4f;
            float slopeDeg = Mathf.Atan2(rampRise, rampRun) * Mathf.Rad2Deg; // ~21.25 deg
            Vector3 rampCenter = new Vector3(0f, rampRise * 0.5f - 0.14f, rampDirZ * (3.8f + rampRun * 0.5f));
            float pitchX = rampDirZ > 0f ? slopeDeg : -slopeDeg;
            SpawnLocalBlockRot(root.transform, "ClimbRamp", rampCenter, new Vector3(3.5f, 0.36f, rampLen), new Vector3(pitchX, 0f, 0f), concMat);

            // Side rails along the climb ramp
            SpawnLocalBlockRot(root.transform, "RampRailL", rampCenter + new Vector3(-1.82f, 0.55f, 0f), new Vector3(0.18f, 0.85f, rampLen), new Vector3(pitchX, 0f, 0f), trimMat);
            SpawnLocalBlockRot(root.transform, "RampRailR", rampCenter + new Vector3(1.82f, 0.55f, 0f), new Vector3(0.18f, 0.85f, rampLen), new Vector3(pitchX, 0f, 0f), trimMat);

            // Ground level sandbag defense under tower
            SpawnLocalBlock(root.transform, "UnderSandbag", new Vector3(0f, 0.42f, -rampDirZ * 2.2f), new Vector3(3.6f, 0.84f, 0.7f), sandMat);
        }

        private static Material MakeTexturedMat(string path, Texture2D albedo, Color tint, float met, float sm)
        {
            Material m = MakeMat(path, tint, met, sm);
            if (albedo != null)
            {
                m.mainTexture = albedo;
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", albedo);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void CreateArmoredVehicleFbx(Transform parent, string name, string fbxPath, float targetLength, Vector3 pos, float yaw, Material fbxMat, Material underbodyMat, Material tireMat, Material metalMat, Material glassMat, Material headMat, Material tailMat)
        {
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbxAsset == null)
            {
                CreateArmoredVehicle(parent, name, pos, yaw, fbxMat, tireMat, metalMat, glassMat, headMat, tailMat);
                return;
            }

            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            // Keep at origin & unrotated while computing exact tight bounds & colliders (avoids diagonal AABB bloat!)
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            inst.name = "VehicleMesh";
            inst.transform.SetParent(root.transform, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            foreach (Camera c in inst.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c.gameObject);
            foreach (Light l in inst.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l.gameObject);

            Bounds? comb = null;
            foreach (MeshRenderer mr in inst.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr == null) continue;
                mr.gameObject.isStatic = true;
                Material[] cur = mr.sharedMaterials;
                int matCount = Mathf.Max(1, cur.Length);
                Material[] mats = new Material[matCount];
                for (int i = 0; i < matCount; i++)
                {
                    string slotName = i < cur.Length && cur[i] != null ? cur[i].name : "";
                    mats[i] = slotName.Contains("FrontColor") && underbodyMat != null ? underbodyMat : fbxMat;
                }
                mr.sharedMaterials = mats;
                comb = comb.HasValue ? MergeBounds(comb.Value, mr.bounds) : mr.bounds;
            }

            if (comb.HasValue)
            {
                Bounds b = comb.Value;
                float rawMaxHoriz = Mathf.Max(0.2f, Mathf.Max(b.size.x, b.size.z));
                float scale = targetLength / rawMaxHoriz;
                inst.transform.localScale = Vector3.one * scale;

                // Recompute scaled bounds in root-local coordinates to ground flush at Y = 0 and center X/Z
                Bounds sb = new Bounds();
                bool init = false;
                foreach (MeshRenderer mr in inst.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (mr == null) continue;
                    Bounds wb = mr.bounds;
                    if (!init) { sb = wb; init = true; }
                    else sb.Encapsulate(wb);
                }
                if (init)
                {
                    Vector3 centerInRoot = root.transform.InverseTransformPoint(sb.center);
                    float minYInRoot = root.transform.InverseTransformPoint(new Vector3(sb.center.x, sb.min.y, sb.center.z)).y;
                    inst.transform.localPosition += new Vector3(-centerInRoot.x, -minYInRoot, -centerInRoot.z);

                    Vector3 localSize = new Vector3(
                        Mathf.Max(1.6f, Vector3.Scale(sb.size, Vector3.one).x),
                        Mathf.Max(1.2f, sb.size.y),
                        Mathf.Max(2.2f, Vector3.Scale(sb.size, Vector3.one).z));
                    // Tight unrotated local collider bounds matching physical bumper, fenders, and roof
                    Bounds lb = ComputeLocalBounds(root.transform, inst.transform);
                    BoxCollider lowerHull = root.AddComponent<BoxCollider>();
                    lowerHull.center = new Vector3(lb.center.x, lb.size.y * 0.27f, lb.center.z);
                    lowerHull.size = new Vector3(lb.size.x * 0.88f, lb.size.y * 0.54f, lb.size.z * 0.92f);

                    BoxCollider upperCab = root.AddComponent<BoxCollider>();
                    upperCab.center = new Vector3(lb.center.x, lb.size.y * 0.72f, lb.center.z - lb.size.z * 0.04f);
                    upperCab.size = new Vector3(lb.size.x * 0.82f, lb.size.y * 0.40f, lb.size.z * 0.54f);
                }
            }
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private static Bounds MergeBounds(Bounds a, Bounds b)
        {
            a.Encapsulate(b);
            return a;
        }

        private static Bounds ComputeLocalBounds(Transform root, Transform child)
        {
            Bounds b = new Bounds(Vector3.zero, Vector3.zero);
            bool init = false;
            foreach (MeshRenderer mr in child.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr == null) continue;
                Bounds wb = mr.bounds;
                Vector3 c = root.InverseTransformPoint(wb.center);
                Vector3 ext = wb.extents;
                Vector3[] corners = {
                    wb.center + new Vector3( ext.x,  ext.y,  ext.z),
                    wb.center + new Vector3(-ext.x,  ext.y,  ext.z),
                    wb.center + new Vector3( ext.x, -ext.y,  ext.z),
                    wb.center + new Vector3(-ext.x, -ext.y,  ext.z),
                    wb.center + new Vector3( ext.x,  ext.y, -ext.z),
                    wb.center + new Vector3(-ext.x,  ext.y, -ext.z),
                    wb.center + new Vector3( ext.x, -ext.y, -ext.z),
                    wb.center + new Vector3(-ext.x, -ext.y, -ext.z)
                };
                for (int i = 0; i < corners.Length; i++)
                {
                    Vector3 lc = root.InverseTransformPoint(corners[i]);
                    if (!init) { b = new Bounds(lc, Vector3.zero); init = true; }
                    else b.Encapsulate(lc);
                }
            }
            return b;
        }

        private static void CreateArmoredVehicle(Transform parent, string name, Vector3 pos, float yaw, Material bodyMat, Material tireMat, Material metalMat, Material glassMat, Material headMat, Material tailMat)
        {
            GameObject car = new GameObject(name);
            car.transform.SetParent(parent, false);
            car.transform.position = pos;
            car.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Main armored lower hull + bumper (height 0.40m..1.18m so crouching hides behind hood!)
            SpawnLocalBlock(car.transform, "ChassisBody", new Vector3(0f, 0.78f, 0f), new Vector3(2.12f, 0.72f, 4.65f), bodyMat);
            SpawnLocalBlock(car.transform, "FrontBumper", new Vector3(0f, 0.52f, 2.42f), new Vector3(2.18f, 0.32f, 0.24f), metalMat);
            SpawnLocalBlock(car.transform, "RearBumper", new Vector3(0f, 0.52f, -2.42f), new Vector3(2.18f, 0.32f, 0.24f), metalMat);

            // Sloped Engine Hood (lower cover front peeking)
            SpawnLocalBlockRot(car.transform, "EngineHood", new Vector3(0f, 1.15f, 1.56f), new Vector3(2.04f, 0.16f, 1.55f), new Vector3(6f, 0f, 0f), bodyMat);

            // Armored Cab & Roof (full standing cover behind center!)
            SpawnLocalBlock(car.transform, "ArmoredCab", new Vector3(0f, 1.54f, -0.05f), new Vector3(2.02f, 0.82f, 2.05f), bodyMat);
            SpawnLocalBlockRot(car.transform, "Windshield", new Vector3(0f, 1.46f, 1.02f), new Vector3(1.82f, 0.54f, 0.14f), new Vector3(-24f, 0f, 0f), glassMat);
            SpawnLocalBlock(car.transform, "SideGlassW", new Vector3(-1.02f, 1.56f, -0.05f), new Vector3(0.06f, 0.42f, 1.65f), glassMat);
            SpawnLocalBlock(car.transform, "SideGlassE", new Vector3(1.02f, 1.56f, -0.05f), new Vector3(0.06f, 0.42f, 1.65f), glassMat);
            SpawnLocalBlock(car.transform, "RoofRack", new Vector3(0f, 1.98f, -0.05f), new Vector3(1.88f, 0.08f, 1.92f), metalMat);

            // Rear Armored Cargo Bed Walls
            SpawnLocalBlock(car.transform, "BedSideL", new Vector3(-0.98f, 1.24f, -1.68f), new Vector3(0.16f, 0.44f, 1.25f), bodyMat);
            SpawnLocalBlock(car.transform, "BedSideR", new Vector3(0.98f, 1.24f, -1.68f), new Vector3(0.16f, 0.44f, 1.25f), bodyMat);
            SpawnLocalBlock(car.transform, "Tailgate", new Vector3(0f, 1.22f, -2.26f), new Vector3(2.02f, 0.42f, 0.16f), bodyMat);

            // 4 Knobby Off-Road Wheels + Steel Rims
            Vector3[] wheelPos = {
                new Vector3(-1.04f, 0.42f, 1.52f), new Vector3(1.04f, 0.42f, 1.52f),
                new Vector3(-1.04f, 0.42f, -1.52f), new Vector3(1.04f, 0.42f, -1.52f)
            };
            for (int w = 0; w < wheelPos.Length; w++)
            {
                GameObject tire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tire.name = $"Wheel_{w}";
                tire.transform.SetParent(car.transform, false);
                tire.transform.localPosition = wheelPos[w];
                tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                tire.transform.localScale = new Vector3(0.84f, 0.17f, 0.84f);
                tire.isStatic = true;
                tire.GetComponent<Renderer>().sharedMaterial = tireMat;

                GameObject hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(hub.GetComponent<Collider>());
                hub.transform.SetParent(tire.transform, false);
                hub.transform.localScale = new Vector3(0.55f, 1.06f, 0.55f);
                hub.GetComponent<Renderer>().sharedMaterial = metalMat;
            }

            // Headlights & Taillights
            SpawnLocalBlock(car.transform, "HeadL", new Vector3(-0.72f, 0.86f, 2.34f), new Vector3(0.28f, 0.16f, 0.08f), headMat);
            SpawnLocalBlock(car.transform, "HeadR", new Vector3(0.72f, 0.86f, 2.34f), new Vector3(0.28f, 0.16f, 0.08f), headMat);
            SpawnLocalBlock(car.transform, "TailL", new Vector3(-0.76f, 0.90f, -2.34f), new Vector3(0.28f, 0.14f, 0.08f), tailMat);
            SpawnLocalBlock(car.transform, "TailR", new Vector3(0.76f, 0.90f, -2.34f), new Vector3(0.28f, 0.14f, 0.08f), tailMat);
        }

        private static void CreateBallisticShield(Transform parent, string name, Vector3 pos, float yaw, Material steelMat, Material trimMat, Material visorMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            // Keep at origin & unrotated while computing exact tight bounds & colliders (avoids diagonal AABB bloat!)
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;

            // Main chest/head shield barrier (1.26m tall — crouch hides completely, stand peeks to shoot!)
            SpawnLocalBlock(root.transform, "ShieldCore", new Vector3(0f, 0.63f, 0f), new Vector3(2.8f, 1.26f, 0.24f), steelMat);
            SpawnLocalBlock(root.transform, "ShieldTopTrim", new Vector3(0f, 1.29f, 0f), new Vector3(2.84f, 0.08f, 0.28f), trimMat);
            SpawnLocalBlock(root.transform, "ShieldVisorBar", new Vector3(0f, 1.04f, 0.13f), new Vector3(1.1f, 0.18f, 0.05f), visorMat);

            // Angled heavy ballistic side wings
            SpawnLocalBlockRot(root.transform, "WingL", new Vector3(-1.72f, 0.63f, 0.28f), new Vector3(1.05f, 1.26f, 0.22f), new Vector3(0f, 32f, 0f), steelMat);
            SpawnLocalBlockRot(root.transform, "WingR", new Vector3(1.72f, 0.63f, 0.28f), new Vector3(1.05f, 1.26f, 0.22f), new Vector3(0f, -32f, 0f), steelMat);

            // Rear steel stabilizer struts
            SpawnLocalBlock(root.transform, "StrutL", new Vector3(-0.95f, 0.35f, -0.35f), new Vector3(0.18f, 0.70f, 0.56f), steelMat);
            SpawnLocalBlock(root.transform, "StrutR", new Vector3(0.95f, 0.35f, -0.35f), new Vector3(0.18f, 0.70f, 0.56f), steelMat);
        }

        private static void CreateMandatoryCrawlTunnel(Transform parent, string name, Vector3 pos, float yaw, Material concMat, Material steelMat, Material hazardMat)
        {
            // Clearance height = 1.02m! Standing (1.85m) and Crouching (1.08m+skin) CANNOT pass; Prone/Crawl (0.58m) glides smoothly!
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            // Keep at origin & unrotated while computing exact tight bounds & colliders (avoids diagonal AABB bloat!)
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;

            SpawnLocalBlock(root.transform, "CrawlWallL", new Vector3(-1.45f, 1.22f, 0f), new Vector3(0.55f, 2.44f, 7.2f), concMat);
            SpawnLocalBlock(root.transform, "CrawlWallR", new Vector3(1.45f, 1.22f, 0f), new Vector3(0.55f, 2.44f, 7.2f), concMat);
            // Bottom of slab sits at exact Y = 1.02m (1.72 - 1.40/2 = 1.02m!)
            SpawnLocalBlock(root.transform, "CrawlRoofSlab", new Vector3(0f, 1.72f, 0f), new Vector3(3.45f, 1.40f, 7.2f), steelMat);
            SpawnLocalBlock(root.transform, "CrawlWarnN", new Vector3(0f, 1.09f, 3.63f), new Vector3(2.45f, 0.14f, 0.10f), hazardMat);
            SpawnLocalBlock(root.transform, "CrawlWarnS", new Vector3(0f, 1.09f, -3.63f), new Vector3(2.45f, 0.14f, 0.10f), hazardMat);
        }

        private static void CreateLowCrouchBunker(Transform parent, string name, Vector3 pos, float yaw, Material concMat, Material armorMat, Material hazardMat, Material sandMat)
        {
            // Overhead slab bottom at Y = 1.48m! Standing (1.85m) blocked; Crouching (1.08m) / Crawling (0.58m) slides smoothly inside!
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            // Keep at origin & unrotated while computing exact tight bounds & colliders (avoids diagonal AABB bloat!)
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;

            SpawnLocalBlock(root.transform, "BunkerSideL", new Vector3(-2.65f, 1.04f, 0f), new Vector3(0.55f, 2.08f, 3.8f), concMat);
            SpawnLocalBlock(root.transform, "BunkerSideR", new Vector3(2.65f, 1.04f, 0f), new Vector3(0.55f, 2.08f, 3.8f), concMat);
            // Roof slab bottom = 1.82 - 0.68/2 = 1.48m!
            SpawnLocalBlock(root.transform, "BunkerRoof", new Vector3(0f, 1.82f, 0f), new Vector3(5.85f, 0.68f, 3.8f), armorMat);
            SpawnLocalBlock(root.transform, "BunkerWarn", new Vector3(0f, 1.54f, -1.92f), new Vector3(4.8f, 0.12f, 0.08f), hazardMat);
            // Front low waist-cover facing mid so player can crouch behind it inside bunker
            SpawnLocalBlock(root.transform, "FrontFiringStep", new Vector3(0f, 0.30f, 1.72f), new Vector3(4.75f, 0.60f, 0.45f), sandMat);
        }

        private static void CaptureStrongholdThumbnail()
        {
            Directory.CreateDirectory("Assets/Resources/LobbyUI");
            GameObject camObj = new GameObject("StrongholdThumbCam");
            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.transform.position = new Vector3(-28f, 16f, -35f);
            cam.transform.LookAt(new Vector3(0f, 1.5f, 2f));

            int w = 760, h = 360;
            RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            cam.Render();
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes("Assets/Resources/LobbyUI/Map_4.png", tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = prev;
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camObj);
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < list.Count; i++)
                if (list[i].path == scenePath) return;
            list.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static Material MakeMat(string path, Color col, float met, float sm)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.color = col;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", met);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", sm);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material MakeEmissiveMat(string path, Color col, Color em)
        {
            Material m = MakeMat(path, col, 0.1f, 0.85f);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", em);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void SpawnBlock(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.isStatic = true;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void SpawnLocalBlock(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.isStatic = true;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void SpawnLocalBlockRot(Transform parent, string name, Vector3 localPos, Vector3 scale, Vector3 localEuler, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = scale;
            go.isStatic = true;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void PlaceProp(GameObject prefab, Transform parent, Vector3 pos, float yaw)
        {
            if (prefab == null) return;
            GameObject go = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (go != null)
            {
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                go.isStatic = true;
            }
        }
    }
}
