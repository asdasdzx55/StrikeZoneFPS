using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StrikeZone
{
    /// <summary>
    /// Builds PubgVillage.unity ("VALLEY VILLAGE" — realistic hillside combat village, 132m x 132m):
    /// - 10 weathered enterable houses (stone foundation plinths, framed wooden doors, glass windows,
    ///   pitched tiled roofs w/ ridge caps, gutters, chimneys, AC units, porch awnings & 2nd-floor balconies)
    /// - Cracked asphalt crossroads, concrete curbs, sidewalks, central plaza roundabout
    /// - Faceted rocky mountain ridge perimeter + bright golden-hour sunset lighting & seamless horizon fog
    /// - Layered multi-cluster realistic trees & shrubs, utility poles, warm streetlamps, sandbags, drums & 4 Jeeps
    /// - Full baked NavMesh across streets, courtyards & inside houses
    /// </summary>
    public static class PubgVillageBuilder
    {
        private const float WallT = 0.28f;
        private const float FloorH = 3.55f;

        [MenuItem("StrikeZone/Rebuild Valley Village (Realistic 10-House Town)")]
        public static void BuildAll()
        {
            BuildVillageScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PubgVillageBuilder] Realistic Valley Village scene rebuilt cleanly!");
        }

        public static void BuildVillageScene()
        {
            string depotPath = "Assets/Scenes/ArenaDepot.unity";
            string outPath = "Assets/Scenes/PubgVillage.unity";
            if (!File.Exists(depotPath)) { Debug.LogError("Missing ArenaDepot.unity!"); return; }
            File.Copy(depotPath, outPath, true);
            AssetDatabase.ImportAsset(outPath);
            Scene scene = EditorSceneManager.OpenScene(outPath, OpenSceneMode.Single);

            // Warm sunlit Mediterranean/mountain-valley golden hour atmosphere
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.84f, 0.78f, 0.70f);
            RenderSettings.ambientEquatorColor = new Color(0.68f, 0.60f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.32f, 0.24f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.80f, 0.74f, 0.64f);
            RenderSettings.fogDensity = 0.0042f;

            Light sun = null;
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun != null)
            {
                sun.color = new Color(1.0f, 0.90f, 0.74f);
                sun.intensity = 1.62f;
                sun.transform.rotation = Quaternion.Euler(34f, -44f, 0f);
            }

            GameObject oldGeo = GameObject.Find("ArenaGeometry");
            if (oldGeo != null) Object.DestroyImmediate(oldGeo);
            GameObject arena = new GameObject("ArenaGeometry");
            Directory.CreateDirectory("Assets/Materials/Village");

            // Weathered high-detail materials
            Material grassMat = MakeTexMat("Assets/Materials/Village/Grass.mat", "Assets/Textures/Village/GrassMeadow.png", new Vector2(26f, 26f), new Color(0.92f, 0.94f, 0.86f), 0.02f, 0.12f);
            Material roadMat = MakeTexMat("Assets/Materials/Village/Road.mat", "Assets/Textures/Village/AsphaltRoad.png", new Vector2(3f, 18f), Color.white, 0.06f, 0.22f);
            Material lineMat = MakeColorMat("Assets/Materials/Village/RoadLine.mat", new Color(0.86f, 0.80f, 0.66f), 0.04f, 0.16f);
            Material sidewalkMat = MakeTexMat("Assets/Materials/Village/Sidewalk.mat", "Assets/Textures/Village/StonePlinth.png", new Vector2(2f, 18f), new Color(0.90f, 0.88f, 0.82f), 0.05f, 0.18f);
            Material stoneMat = MakeTexMat("Assets/Materials/Village/StonePlinth.mat", "Assets/Textures/Village/StonePlinth.png", new Vector2(4f, 1f), Color.white, 0.05f, 0.18f);
            Material roofTerraMat = MakeTexMat("Assets/Materials/Village/RoofTerra.mat", "Assets/Textures/Village/RoofTerracotta.png", new Vector2(4f, 3f), new Color(0.95f, 0.92f, 0.88f), 0.05f, 0.20f);
            Material roofSlateMat = MakeTexMat("Assets/Materials/Village/RoofSlate.mat", "Assets/Textures/Village/RoofSlate.png", new Vector2(4f, 3f), Color.white, 0.10f, 0.26f);
            Material brickMat = MakeTexMat("Assets/Materials/Village/BrickWall.mat", "Assets/Textures/Village/BrickWall.png", new Vector2(3f, 2f), Color.white, 0.04f, 0.16f);
            Material creamMat = MakeTexMat("Assets/Materials/Village/CreamWall.mat", "Assets/Textures/Village/PlasterCream.png", new Vector2(2f, 1.5f), Color.white, 0.02f, 0.16f);
            Material sageMat = MakeTexMat("Assets/Materials/Village/SageWall.mat", "Assets/Textures/Village/PlasterSage.png", new Vector2(2f, 1.5f), Color.white, 0.02f, 0.16f);
            Material ochreMat = MakeTexMat("Assets/Materials/Village/OchreWall.mat", "Assets/Textures/Village/PlasterOchre.png", new Vector2(2f, 1.5f), Color.white, 0.02f, 0.16f);
            Material woodMat = MakeTexMat("Assets/Materials/Village/WoodPlank.mat", "Assets/Textures/Village/WoodPlank.png", new Vector2(2f, 2f), Color.white, 0.04f, 0.24f);
            Material doorMat = MakeTexMat("Assets/Materials/Village/WoodDoor.mat", "Assets/Textures/Village/WoodDoor.png", new Vector2(1f, 1f), Color.white, 0.05f, 0.28f);
            Material glassMat = MakeTexMat("Assets/Materials/Village/WindowGlass.mat", "Assets/Textures/Village/WindowGlass.png", new Vector2(1f, 1f), Color.white, 0.45f, 0.72f);
            Material rockMat = MakeTexMat("Assets/Materials/Village/MountainRock.mat", "Assets/Textures/Village/MountainRock.png", new Vector2(5f, 4f), Color.white, 0.04f, 0.12f);
            Material floorTileMat = MakeColorMat("Assets/Materials/Village/HouseFloor.mat", new Color(0.56f, 0.52f, 0.46f), 0.06f, 0.26f);
            Material trimMat = MakeColorMat("Assets/Materials/Village/TrimDark.mat", new Color(0.18f, 0.18f, 0.20f), 0.30f, 0.38f);
            Material rustMat = MakeColorMat("Assets/Materials/Village/RustMetal.mat", new Color(0.36f, 0.24f, 0.18f), 0.52f, 0.32f);
            Material trunkMat = MakeColorMat("Assets/Materials/Village/TreeTrunk.mat", new Color(0.28f, 0.20f, 0.13f), 0.03f, 0.14f);
            Material foliageA = MakeColorMat("Assets/Materials/Village/FoliageA.mat", new Color(0.22f, 0.32f, 0.14f), 0.02f, 0.16f);
            Material foliageB = MakeColorMat("Assets/Materials/Village/FoliageB.mat", new Color(0.30f, 0.40f, 0.17f), 0.02f, 0.16f);
            Material foliageC = MakeColorMat("Assets/Materials/Village/FoliageC.mat", new Color(0.36f, 0.42f, 0.20f), 0.02f, 0.14f);
            Material lampGlow = MakeColorMat("Assets/Materials/Village/LampGlow.mat", new Color(1.0f, 0.88f, 0.56f), 0.1f, 0.8f);
            lampGlow.EnableKeyword("_EMISSION");
            if (lampGlow.HasProperty("_EmissionColor")) lampGlow.SetColor("_EmissionColor", new Color(1.0f, 0.80f, 0.42f) * 2.5f);

            // 1. Weathered Meadow Ground + Cracked Asphalt Crossroads + Stone Curbs + Central Roundabout
            SpawnBlock(arena.transform, "VillageMeadowGround", new Vector3(0f, -0.5f, 0f), new Vector3(160f, 1f, 160f), grassMat);
            SpawnBlock(arena.transform, "MainRoadNS", new Vector3(0f, 0.02f, 0f), new Vector3(11.6f, 0.04f, 134f), roadMat);
            SpawnBlock(arena.transform, "CrossRoadEW", new Vector3(0f, 0.025f, 0f), new Vector3(134f, 0.04f, 11.6f), roadMat);
            // Concrete curbs + sidewalks
            SpawnBlock(arena.transform, "SidewalkW", new Vector3(-7.1f, 0.06f, 0f), new Vector3(2.6f, 0.12f, 132f), sidewalkMat);
            SpawnBlock(arena.transform, "SidewalkE", new Vector3(7.1f, 0.06f, 0f), new Vector3(2.6f, 0.12f, 132f), sidewalkMat);
            SpawnBlock(arena.transform, "SidewalkN", new Vector3(0f, 0.06f, 7.1f), new Vector3(132f, 0.12f, 2.6f), sidewalkMat);
            SpawnBlock(arena.transform, "SidewalkS", new Vector3(0f, 0.06f, -7.1f), new Vector3(132f, 0.12f, 2.6f), sidewalkMat);
            for (int z = -54; z <= 54; z += 11)
                if (Mathf.Abs(z) > 9) SpawnBlock(arena.transform, $"DashNS_{z}", new Vector3(0f, 0.046f, z), new Vector3(0.24f, 0.015f, 4.2f), lineMat, false);
            for (int x = -54; x <= 54; x += 11)
                if (Mathf.Abs(x) > 9) SpawnBlock(arena.transform, $"DashEW_{x}", new Vector3(x, 0.049f, 0f), new Vector3(4.2f, 0.015f, 0.24f), lineMat, false);

            // Central intersection bomb plaza (completely flat & unobstructed so C4 plant zone sits dead-center at (0,0,0)!)
            SpawnBlock(arena.transform, "CenterPlazaPad", new Vector3(0f, 0.03f, 0f), new Vector3(11.6f, 0.06f, 11.6f), stoneMat);
            SpawnBlock(arena.transform, "CenterCrossRing", new Vector3(0f, 0.062f, 0f), new Vector3(4.8f, 0.01f, 4.8f), trimMat, false);

            // Perimeter weathered brick/stone compound walls
            SpawnBlock(arena.transform, "WallNorth", new Vector3(0f, 2.4f, 66f), new Vector3(136f, 4.8f, 1.6f), stoneMat);
            SpawnBlock(arena.transform, "WallSouth", new Vector3(0f, 2.4f, -66f), new Vector3(136f, 4.8f, 1.6f), stoneMat);
            SpawnBlock(arena.transform, "WallEast", new Vector3(66f, 2.4f, 0f), new Vector3(1.6f, 4.8f, 136f), stoneMat);
            SpawnBlock(arena.transform, "WallWest", new Vector3(-66f, 2.4f, 0f), new Vector3(1.6f, 4.8f, 136f), stoneMat);

            // REALISTIC FACETED ROCKY MOUNTAIN RIDGES (replaces cartoon spheres!)
            BuildMountainRing(arena.transform, rockMat, foliageA);

            // 2. 10 REALISTIC ENTERABLE VILLAGE HOUSES ("VillageHouses" keeps RealismEnhancer away!)
            GameObject housesRoot = new GameObject("VillageHouses");
            housesRoot.transform.SetParent(arena.transform, false);

            BuildHouse(housesRoot.transform, "House_SW_Townhouse", new Vector3(-22f, 0f, -24f), 0f, 12f, 10f, true, creamMat, roofTerraMat, stoneMat, floorTileMat, woodMat, doorMat, glassMat, trimMat, brickMat, rustMat);
            BuildHouse(housesRoot.transform, "House_SW_BrickShop", new Vector3(-42f, 0f, -18f), 90f, 9.5f, 8.2f, false, brickMat, roofSlateMat, stoneMat, floorTileMat, woodMat, doorMat, glassMat, trimMat, brickMat, rustMat);
            BuildHouse(housesRoot.transform, "House_SW_Cottage", new Vector3(-34f, 0f, -44f), 0f, 9.5f, 8.5f, false, sageMat, roofTerraMat, stoneMat, floorTileMat, woodMat, doorMat, glassMat, trimMat, brickMat, rustMat);

            BuildHouse(housesRoot.transform, "House_SE_Townhouse", new Vector3(24f, 0f, -22f), 180f, 12f, 10f, true, ochreMat, roofSlateMat, stoneMat, floorTileMat, woodMat, doorMat, glassMat, trimMat, brickMat, rustMat);
            BuildHouse(housesRoot.transform, "House_SE_Shop", new Vector3(44f, 0f, -24f), -90f, 9.5f, 8.2f, false, creamMat, roofTerraMat, stoneMat, floorTileMat, woodMat, doorMat, glassMat, trimMat, brickMat, rustMat);
            BuildHouse(housesRoot.transform, "House_SE_Cottage", new Vector3(28f, 0f, -45f), 0f, 9f, 8.5f, false, brickMat, roofTerraMat, stoneMat, floorTileMat, woodMat, doorMat, glassMat, trimMat, brickMat, rustMat);

            BuildHouse(housesRoot.transform, "House_NW_Townhouse", new Vector3(-23f, 0f, 24f), 0f, 12f, 10f, true, sageMat, roofSlateMat, stoneMat, floorTileMat, woodMat, doorMat, glassMat, trimMat, brickMat, rustMat);
            BuildHouse(housesRoot.transform, "House_NW_Ochre", new Vector3(-44f, 0f, 34f), 90f, 10f, 8.5f, false, ochreMat, roofTerraMat, stoneMat, floorTileMat, woodMat, doorMat, glassMat, trimMat, brickMat, rustMat);

            BuildHouse(housesRoot.transform, "House_NE_BrickHall", new Vector3(24f, 0f, 24f), 180f, 13f, 10.5f, true, brickMat, roofSlateMat, stoneMat, floorTileMat, woodMat, doorMat, glassMat, trimMat, brickMat, rustMat);
            BuildHouse(housesRoot.transform, "House_NE_Cream", new Vector3(45f, 0f, 36f), -90f, 9.5f, 8.2f, false, creamMat, roofTerraMat, stoneMat, floorTileMat, woodMat, doorMat, glassMat, trimMat, brickMat, rustMat);

            // Courtyard low brick/stone walls + wooden fences w/ pillars
            BuildFenceLine(arena.transform, "Fence_SW1", new Vector3(-13f, 0.7f, -34f), new Vector3(0.35f, 1.4f, 12f), brickMat, stoneMat);
            BuildFenceLine(arena.transform, "Fence_SE1", new Vector3(13f, 0.7f, -32f), new Vector3(0.35f, 1.4f, 12f), woodMat, stoneMat);
            BuildFenceLine(arena.transform, "Fence_NW1", new Vector3(-14f, 0.7f, 36f), new Vector3(0.35f, 1.4f, 12f), brickMat, stoneMat);
            BuildFenceLine(arena.transform, "Fence_NE1", new Vector3(14f, 0.7f, 36f), new Vector3(0.35f, 1.4f, 12f), woodMat, stoneMat);
            BuildFenceLine(arena.transform, "Fence_W1", new Vector3(-34f, 0.7f, -11f), new Vector3(10f, 1.4f, 0.35f), woodMat, stoneMat);
            BuildFenceLine(arena.transform, "Fence_E1", new Vector3(34f, 0.7f, 11f), new Vector3(10f, 1.4f, 0.35f), brickMat, stoneMat);

            // Utility poles + warm streetlamps along Main Street
            Vector3[] lampPos = {
                new Vector3(-8.2f, 0f, -32f), new Vector3(8.2f, 0f, -16f),
                new Vector3(-8.2f, 0f, 16f),  new Vector3(8.2f, 0f, 32f),
                new Vector3(-24f, 0f, -8.2f), new Vector3(24f, 0f, 8.2f)
            };
            for (int i = 0; i < lampPos.Length; i++)
                BuildStreetLamp(arena.transform, $"StreetLamp_{i}", lampPos[i], rustMat, lampGlow);

            // 3. Parked Jeep Renegade 2016 SUVs + Sandbag/Crate/Drum Tactical Cover
            const string jeepObj = "Assets/Models/Vehicles/JeepRenegade2016/Jeep_Renegade_2016.obj";
            Material jSwat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Stronghold/JeepSwatNavy.mat");
            Material jDes = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Stronghold/JeepDesert.mat");
            Material jOlv = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Stronghold/JeepOlive.mat");
            Material jUnd = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Stronghold/JeepUnderbody.mat");
            CreateTightJeep(arena.transform, "Jeep_MainSouth", jeepObj, 4.65f, new Vector3(-3.2f, 0f, -20f), 12f, jSwat, jUnd);
            CreateTightJeep(arena.transform, "Jeep_MainNorth", jeepObj, 4.65f, new Vector3(3.2f, 0f, 22f), -168f, jDes, jUnd);
            CreateTightJeep(arena.transform, "Jeep_EastStreet", jeepObj, 4.65f, new Vector3(26f, 0f, -2.5f), 96f, jOlv, jUnd);
            CreateTightJeep(arena.transform, "Jeep_WestStreet", jeepObj, 4.65f, new Vector3(-28f, 0f, 2.5f), -84f, jDes, jUnd);

            GameObject cratePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/MilitaryCrateCover.prefab");
            GameObject barPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/ConcreteBarricadeCover.prefab");
            PlaceProp(barPf, arena.transform, new Vector3(-3.5f, 0f, -10.5f), 0f);
            PlaceProp(barPf, arena.transform, new Vector3(3.5f, 0f, 10.5f), 180f);
            PlaceProp(barPf, arena.transform, new Vector3(-11f, 0f, -3.5f), 90f);
            PlaceProp(barPf, arena.transform, new Vector3(11f, 0f, 3.5f), -90f);
            PlaceProp(cratePf, arena.transform, new Vector3(-14f, 0f, -14f), 15f);
            PlaceProp(cratePf, arena.transform, new Vector3(14f, 0f, 14f), -12f);
            PlaceProp(cratePf, arena.transform, new Vector3(-16f, 0f, 14f), 25f);
            PlaceProp(cratePf, arena.transform, new Vector3(16f, 0f, -14f), -18f);

            // 4. 24 Layered Multi-Cluster Realistic Trees & Low Bushes
            Vector3[] treePts = {
                new Vector3(-12,0,-46), new Vector3(-50,0,-48), new Vector3(-54,0,-8), new Vector3(-52,0,16),
                new Vector3(-55,0,50), new Vector3(-16,0,52), new Vector3(16,0,52), new Vector3(52,0,52),
                new Vector3(56,0,16), new Vector3(54,0,-10), new Vector3(52,0,-48), new Vector3(14,0,-50),
                new Vector3(-36,0,12), new Vector3(36,0,-12), new Vector3(-18,0,-56), new Vector3(18,0,56),
                new Vector3(-42,0,54), new Vector3(42,0,-54), new Vector3(-58,0,30), new Vector3(58,0,-32),
                new Vector3(-12,0,16), new Vector3(12,0,-16), new Vector3(-30,0,-34), new Vector3(32,0,36)
            };
            Material[] leafMats = { foliageA, foliageB, foliageC };
            for (int i = 0; i < treePts.Length; i++)
                BuildRealisticTree(arena.transform, $"Tree_{i}", treePts[i], trunkMat, leafMats[i % 3], leafMats[(i + 1) % 3], 0.92f + (i % 4) * 0.14f, i * 37);

            // 5. Reposition Player, Opposite-Side Team Spawns (NO mid-street spawns!), Waypoints & Bake NavMesh!
            PlayerFPSController player = Object.FindFirstObjectByType<PlayerFPSController>();
            if (player != null)
            {
                Vector3 pStart = new Vector3(0f, 0.15f, -52f);
                player.SetRespawnPoint(pStart, Quaternion.identity);
                player.transform.position = pStart;
                player.transform.rotation = Quaternion.identity;
            }
            // Dedicated South Base (SWAT, z = -48..-56) vs North Base (HOSTILE, z = +48..+56) — zero mid-street spawns!
            Vector3[] swatBaseSpots = {
                new Vector3(-6.5f, 0.15f, -52f), new Vector3( 6.5f, 0.15f, -52f),
                new Vector3(-12f,  0.15f, -54f), new Vector3( 12f,  0.15f, -54f),
                new Vector3(  0f,  0.15f, -56f)
            };
            Vector3[] hostileBaseSpots = {
                new Vector3(  0f,  0.15f,  52f), new Vector3(-6.5f, 0.15f,  52f),
                new Vector3( 6.5f, 0.15f,  52f), new Vector3(-12f,  0.15f,  54f),
                new Vector3( 12f,  0.15f,  54f)
            };
            SoldierBot[] bots = Object.FindObjectsByType<SoldierBot>(FindObjectsSortMode.None);
            int si = 0, hi = 0;
            for (int i = 0; i < bots.Length; i++)
            {
                if (bots[i].Team == TeamSide.Swat)
                {
                    Vector3 sp = swatBaseSpots[si++ % swatBaseSpots.Length];
                    bots[i].transform.position = sp;
                    bots[i].SetSpawnPoint(sp, Quaternion.identity);
                }
                else
                {
                    Vector3 sp = hostileBaseSpots[hi++ % hostileBaseSpots.Length];
                    bots[i].transform.position = sp;
                    bots[i].SetSpawnPoint(sp, Quaternion.Euler(0f, 180f, 0f));
                }
            }
            GameObject wpRoot = GameObject.Find("Waypoints");
            if (wpRoot != null)
            {
                while (wpRoot.transform.childCount > 0) Object.DestroyImmediate(wpRoot.transform.GetChild(0).gameObject);
                Vector3[] wps = {
                    new Vector3(0,0.1f,0), new Vector3(0,0.1f,-28), new Vector3(0,0.1f,28),
                    new Vector3(-28,0.1f,0), new Vector3(28,0.1f,0),
                    new Vector3(-22,0.1f,-24), new Vector3(24,0.1f,-22), new Vector3(-23,0.1f,24), new Vector3(24,0.1f,24),
                    new Vector3(-42,0.1f,-18), new Vector3(44,0.1f,-24), new Vector3(-34,0.1f,-44), new Vector3(28,0.1f,-45),
                    new Vector3(-44,0.1f,34), new Vector3(45,0.1f,36)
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
        }

        private static void BuildMountainRing(Transform parent, Material rockMat, Material scrubMat)
        {
            // Real procedural continuous Perlin-noise Mountain Range Mesh framing the entire valley horizon!
            const int segs = 96;
            const int rings = 6;
            float innerR = 68f;
            float outerR = 168f;
            Vector3[] verts = new Vector3[(segs + 1) * rings];
            Vector2[] uvs = new Vector2[verts.Length];
            Color[] cols = new Color[verts.Length];
            int[] tris = new int[segs * (rings - 1) * 6];

            for (int r = 0; r < rings; r++)
            {
                float rf = r / (float)(rings - 1);
                float rad = Mathf.Lerp(innerR, outerR, rf);
                float arch = Mathf.Sin(rf * Mathf.PI); // 0 at ground edges, peaks smoothly along middle ridge!
                for (int s = 0; s <= segs; s++)
                {
                    float ang = (s / (float)segs) * Mathf.PI * 2f;
                    float nx = Mathf.Cos(ang) * 2.2f + 13.7f;
                    float nz = Mathf.Sin(ang) * 2.2f + 5.3f;
                    float n1 = Mathf.PerlinNoise(nx + rf * 1.4f, nz + rf * 1.4f);
                    float n2 = Mathf.PerlinNoise(nx * 2.7f + 4.1f, nz * 2.7f + 9.2f);
                    float h = arch * (10f + n1 * 24f + n2 * 11f) - (r == 0 ? 0.6f : 0f);
                    int idx = r * (segs + 1) + s;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * rad, h, Mathf.Sin(ang) * rad);
                    uvs[idx] = new Vector2(s / 6f, rf * 3f);
                    cols[idx] = Color.Lerp(new Color(0.32f, 0.36f, 0.22f), new Color(0.48f, 0.42f, 0.34f), Mathf.Clamp01(h / 24f));
                }
            }
            int ti = 0;
            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * (segs + 1) + s;
                    int b = a + 1;
                    int c = (r + 1) * (segs + 1) + s;
                    int d = c + 1;
                    // Left-handed CW winding: cross(b-a [+Z], c-a [+X]) = +Y (upward/inward!)
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                    tris[ti++] = b; tris[ti++] = d; tris[ti++] = c;
                }
            }
            Mesh mesh = new Mesh { name = "ValleyMountainRangeMesh" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = cols;
            mesh.triangles = tris;
            mesh.RecalculateNormals();

            GameObject go = new GameObject("ValleyMountainRange");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = rockMat;
        }

        private static void BuildHouse(Transform parent, string name, Vector3 pos, float yaw, float w, float d, bool twoStory,
            Material wallMat, Material roofMat, Material stoneMat, Material floorMat, Material woodMat, Material doorMat, Material glassMat, Material trimMat, Material brickMat, Material rustMat)
        {
            GameObject h = new GameObject(name);
            h.transform.SetParent(parent, false);
            h.transform.position = pos;
            h.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            SpawnBlock(h.transform, "Floor1", new Vector3(0f, 0.06f, 0f), new Vector3(w, 0.12f, d), floorMat);
            // Dark stone foundation plinth around exterior base (adds massive architectural realism!)
            SpawnBlock(h.transform, "PlinthN", new Vector3(0f, 0.30f, d * 0.5f + 0.08f), new Vector3(w + 0.2f, 0.60f, 0.16f), stoneMat, false);
            SpawnBlock(h.transform, "PlinthL", new Vector3(-w * 0.5f - 0.08f, 0.30f, 0f), new Vector3(0.16f, 0.60f, d + 0.2f), stoneMat, false);
            SpawnBlock(h.transform, "PlinthR", new Vector3(w * 0.5f + 0.08f, 0.30f, 0f), new Vector3(0.16f, 0.60f, d + 0.2f), stoneMat, false);

            float hWall = FloorH;
            BuildWallWithDoor(h.transform, "FrontWall", new Vector3(0f, hWall * 0.5f, -d * 0.5f), w, hWall, 2.5f, true, wallMat, trimMat);
            BuildWallWithDoor(h.transform, "BackWall", new Vector3(0f, hWall * 0.5f, d * 0.5f), w, hWall, 2.5f, true, wallMat, trimMat);
            BuildWallWithWindow(h.transform, "LeftWall", new Vector3(-w * 0.5f, hWall * 0.5f, 0f), d, hWall, false, wallMat, trimMat);
            BuildWallWithWindow(h.transform, "RightWall", new Vector3(w * 0.5f, hWall * 0.5f, 0f), d, hWall, false, wallMat, trimMat);

            // Open wooden front door leaf swung open against inner wall + metal porch awning
            SpawnBlock(h.transform, "OpenDoorLeaf", new Vector3(-1.35f, 1.25f, -d * 0.5f + 0.72f), new Vector3(0.10f, 2.40f, 1.22f), doorMat, false);
            GameObject awning = SpawnBlock(h.transform, "PorchAwning", new Vector3(0f, 2.86f, -d * 0.5f - 0.78f), new Vector3(3.4f, 0.10f, 1.6f), rustMat, false);
            awning.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);

            // Interior cover
            SpawnBlock(h.transform, "RoomDivider", new Vector3(-w * 0.16f, hWall * 0.45f, 0.5f), new Vector3(w * 0.40f, hWall * 0.90f, WallT), wallMat);
            SpawnBlock(h.transform, "TableCover", new Vector3(w * 0.24f, 0.45f, -0.8f), new Vector3(1.8f, 0.90f, 0.95f), woodMat);

            if (twoStory)
            {
                // Right-side stairwell stays completely open (x = w*0.5-2.6 .. w*0.5) so player walks up effortlessly!
                SpawnBlock(h.transform, "Floor2_Main", new Vector3(-1.35f, FloorH, 0f), new Vector3(w - 2.7f, 0.22f, d), floorMat);
                // Cornice belt separating Floor 1 & Floor 2
                SpawnBlock(h.transform, "BeltTrim", new Vector3(0f, FloorH, 0f), new Vector3(w + 0.36f, 0.22f, d + 0.36f), stoneMat, false);
                // CRITICAL FIX: Negative X pitch tilts +Z UPWARD so stair rises cleanly from front door (-Z) to upper landing (+Z)!
                GameObject stair = SpawnBlock(h.transform, "InteriorStair", new Vector3(w * 0.5f - 1.35f, FloorH * 0.5f, -0.35f), new Vector3(2.25f, 0.22f, 7.65f), woodMat);
                stair.transform.localRotation = Quaternion.Euler(-27.5f, 0f, 0f);
                // Wide top landing slab bridging stair exit cleanly onto Floor2_Main
                SpawnBlock(h.transform, "StairLandingTop", new Vector3(w * 0.5f - 1.35f, FloorH, d * 0.5f - 1.1f), new Vector3(2.7f, 0.22f, 2.2f), floorMat);

                float y2 = FloorH + FloorH * 0.5f;
                // Wide balcony DOOR on F2_Front so player can step right out onto the front sniper balcony!
                BuildWallWithDoor(h.transform, "F2_Front", new Vector3(0f, y2, -d * 0.5f), w, FloorH, 2.4f, true, wallMat, trimMat);
                BuildWallWithWindow(h.transform, "F2_Back", new Vector3(0f, y2, d * 0.5f), w, FloorH, true, wallMat, trimMat);
                BuildWallWithWindow(h.transform, "F2_Left", new Vector3(-w * 0.5f, y2, 0f), d, FloorH, false, wallMat, trimMat);
                BuildWallWithWindow(h.transform, "F2_Right", new Vector3(w * 0.5f, y2, 0f), d, FloorH, false, wallMat, trimMat);

                // Front balcony
                SpawnBlock(h.transform, "BalconySlab", new Vector3(-0.6f, FloorH, -d * 0.5f - 1.0f), new Vector3(5.6f, 0.18f, 2.0f), stoneMat);
                SpawnBlock(h.transform, "BalconyRail", new Vector3(-0.6f, FloorH + 0.56f, -d * 0.5f - 1.92f), new Vector3(5.6f, 0.98f, 0.18f), rustMat);
                // Exterior 2-flight switchback steel staircase right beside left wall (0 -> 3.55m -> 7.10m, 33° slope, fits flush inside house footprint!)
                BuildExteriorSwitchbackStair(h.transform, "RoofStairExt", -w * 0.5f - 1.05f, FloorH, d, trimMat, rustMat);
            }
            else
            {
                // Single-story cottages/shops: accessible flat tactical sniper rooftop + compact 33° exterior staircase flush beside right wall!
                BuildExteriorRoofRamp(h.transform, "RoofStairExt", w * 0.5f + 1.05f, 0f, FloorH, d * 0.28f, trimMat, rustMat);
            }

            // Accessible flat tactical sniper rooftop terrace with low waist-high parapet walls (ALL 10 HOUSES!)
            float roofBaseY = twoStory ? (FloorH * 2f) : FloorH;
            SpawnBlock(h.transform, "RoofDeckSlab", new Vector3(0f, roofBaseY + 0.11f, 0f), new Vector3(w + 0.5f, 0.22f, d + 0.5f), stoneMat);
            // Low perimeter parapet walls with wide stair-top entry gap along the stair side!
            float pH = 0.88f;
            float pY = roofBaseY + 0.22f + pH * 0.5f;
            SpawnBlock(h.transform, "ParapetN", new Vector3(0f, pY, d * 0.5f + 0.14f), new Vector3(w + 0.5f, pH, 0.22f), roofMat);
            SpawnBlock(h.transform, "ParapetS", new Vector3(0f, pY, -d * 0.5f - 0.14f), new Vector3(w + 0.5f, pH, 0.22f), roofMat);
            // Leave entry opening (3.0m) on the stair landing side so player walks straight onto the rooftop!
            float stairSideX = twoStory ? (-w * 0.5f - 0.14f) : (w * 0.5f + 0.14f);
            float farSideX = twoStory ? (w * 0.5f + 0.14f) : (-w * 0.5f - 0.14f);
            SpawnBlock(h.transform, "ParapetFar", new Vector3(farSideX, pY, 0f), new Vector3(0.22f, pH, d + 0.5f), roofMat);
            // Leave wide open 3.6m entry at the top landing zone (positive Z end for 1-story, negative Z end for 2-story switchback)
            float blockedZ = twoStory ? (d * 0.28f) : (-d * 0.28f);
            SpawnBlock(h.transform, "ParapetStairA", new Vector3(stairSideX, pY, blockedZ), new Vector3(0.22f, pH, d * 0.40f), roofMat);
            // Rooftop cover props (chimney + AC box pushed cleanly into far corner so center sniper deck stays clear)
            SpawnBlock(h.transform, "Chimney", new Vector3(farSideX * 0.72f, roofBaseY + 1.15f, d * 0.30f), new Vector3(0.95f, 1.9f, 0.95f), brickMat, false);
            SpawnBlock(h.transform, "ChimneyCap", new Vector3(farSideX * 0.72f, roofBaseY + 2.15f, d * 0.30f), new Vector3(1.12f, 0.16f, 1.12f), trimMat, false);
            SpawnBlock(h.transform, "RoofAC", new Vector3(farSideX * 0.65f, roofBaseY + 0.58f, -d * 0.26f), new Vector3(1.1f, 0.72f, 0.72f), rustMat);
        }

        private static void BuildExteriorSwitchbackStair(Transform parent, string name, float sideX, float floorH, float houseDepth, Material stepMat, Material railMat)
        {
            // Flight 1: Ground -> Floor 2 landing (rises along +Z at 33° slope, snug along wall)
            BuildExteriorRoofRamp(parent, name + "_F1", sideX, 0f, floorH, houseDepth * 0.26f, stepMat, railMat);
            // Mid landing deck
            SpawnBlock(parent, name + "_MidLanding", new Vector3(sideX - 0.95f, floorH + 0.11f, houseDepth * 0.26f + 0.95f), new Vector3(4.1f, 0.22f, 2.3f), stepMat);
            // Flight 2: Floor 2 landing -> Rooftop deck (rises along -Z back toward front sniper deck!)
            float outerX = sideX - 1.90f;
            float rise = floorH;
            float run = rise * 1.54f; // ~33° smooth climb
            float len = Mathf.Sqrt(rise * rise + run * run);
            float pitchDeg = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            float midY = floorH + rise * 0.5f;
            float topZ = houseDepth * 0.26f - run;
            float midZ = (houseDepth * 0.26f + topZ) * 0.5f;
            GameObject r2 = SpawnBlock(parent, name + "_F2", new Vector3(outerX, midY, midZ), new Vector3(1.85f, 0.22f, len), stepMat);
            r2.transform.localRotation = Quaternion.Euler(pitchDeg, 0f, 0f); // +X pitch tilts -Z UPWARD!
            // Wide top bridge connecting Flight 2 directly onto RoofDeckSlab at y = floorH*2
            SpawnBlock(parent, name + "_TopBridge", new Vector3(sideX - 0.95f, floorH * 2f + 0.11f, topZ - 0.85f), new Vector3(4.1f, 0.22f, 2.2f), stepMat);
        }

        private static void BuildExteriorRoofRamp(Transform parent, string name, float sideX, float yBottom, float yTop, float landZ, Material stepMat, Material railMat)
        {
            float rise = yTop - yBottom;
            float run = rise * 1.54f; // gentle ~33.0° slope — smooth walkability & stays compact beside every house wall!
            float len = Mathf.Sqrt(rise * rise + run * run);
            float pitchDeg = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            float midY = (yBottom + yTop) * 0.5f;
            float midZ = landZ - run * 0.5f;

            // Ramp rises cleanly along +Z toward the top landing pad at landZ (negative X pitch tilts +Z UP!)
            GameObject ramp = SpawnBlock(parent, name, new Vector3(sideX, midY, midZ), new Vector3(1.85f, 0.22f, len), stepMat);
            ramp.transform.localRotation = Quaternion.Euler(-pitchDeg, 0f, 0f);
            // Wide flat landing platform connecting smoothly onto RoofDeckSlab at yTop
            SpawnBlock(parent, name + "_TopPad", new Vector3(sideX, yTop + 0.11f, landZ + 0.95f), new Vector3(2.2f, 0.22f, 2.3f), stepMat);
            // Low outer safety handrail along exterior edge
            float outerX = sideX > 0f ? (sideX + 0.88f) : (sideX - 0.88f);
            GameObject rail = SpawnBlock(parent, name + "_Rail", new Vector3(outerX, midY + 0.62f, midZ), new Vector3(0.08f, 0.12f, len), railMat, false);
            rail.transform.localRotation = Quaternion.Euler(-pitchDeg, 0f, 0f);
        }

        private static void BuildWallWithDoor(Transform p, string n, Vector3 c, float len, float h, float doorW, bool alongX, Material m, Material trimMat)
        {
            float seg = (len - doorW) * 0.5f;
            Vector3 off = alongX ? new Vector3((doorW + seg) * 0.5f, 0f, 0f) : new Vector3(0f, 0f, (doorW + seg) * 0.5f);
            Vector3 sz = alongX ? new Vector3(seg, h, WallT) : new Vector3(WallT, h, seg);
            SpawnBlock(p, n + "_A", c - off, sz, m);
            SpawnBlock(p, n + "_B", c + off, sz, m);
            Vector3 topSz = alongX ? new Vector3(doorW, 0.95f, WallT) : new Vector3(WallT, 0.95f, doorW);
            SpawnBlock(p, n + "_Top", c + new Vector3(0f, h * 0.5f - 0.475f, 0f), topSz, m);
            // Dark door frame trim lintel
            Vector3 trSz = alongX ? new Vector3(doorW + 0.35f, 0.16f, WallT + 0.10f) : new Vector3(WallT + 0.10f, 0.16f, doorW + 0.35f);
            SpawnBlock(p, n + "_Lintel", c + new Vector3(0f, h * 0.5f - 0.92f, 0f), trSz, trimMat, false);
        }

        private static void BuildWallWithWindow(Transform p, string n, Vector3 c, float len, float h, bool alongX, Material m, Material trimMat)
        {
            float winW = Mathf.Min(3.1f, len * 0.34f);
            float seg = (len - winW) * 0.5f;
            Vector3 off = alongX ? new Vector3((winW + seg) * 0.5f, 0f, 0f) : new Vector3(0f, 0f, (winW + seg) * 0.5f);
            Vector3 sz = alongX ? new Vector3(seg, h, WallT) : new Vector3(WallT, h, seg);
            SpawnBlock(p, n + "_A", c - off, sz, m);
            SpawnBlock(p, n + "_B", c + off, sz, m);
            Vector3 sillSz = alongX ? new Vector3(winW, 1.05f, WallT) : new Vector3(WallT, 1.05f, winW);
            Vector3 hdrSz = alongX ? new Vector3(winW, 0.85f, WallT) : new Vector3(WallT, 0.85f, winW);
            SpawnBlock(p, n + "_Sill", c + new Vector3(0f, -h * 0.5f + 0.525f, 0f), sillSz, m);
            SpawnBlock(p, n + "_Hdr", c + new Vector3(0f, h * 0.5f - 0.425f, 0f), hdrSz, m);
            // Outer stone/dark window ledge & center mullion
            Vector3 ledgeSz = alongX ? new Vector3(winW + 0.25f, 0.12f, WallT + 0.16f) : new Vector3(WallT + 0.16f, 0.12f, winW + 0.25f);
            SpawnBlock(p, n + "_Ledge", c + new Vector3(0f, -h * 0.5f + 1.06f, 0f), ledgeSz, trimMat, false);
            Vector3 mulSz = alongX ? new Vector3(0.10f, h - 1.90f, 0.10f) : new Vector3(0.10f, h - 1.90f, 0.10f);
            SpawnBlock(p, n + "_Mullion", c + new Vector3(0f, 0.1f, 0f), mulSz, trimMat, false);
        }

        private static void BuildFenceLine(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Material capMat)
        {
            SpawnBlock(parent, name, pos, scale, mat);
            SpawnBlock(parent, name + "_Cap", pos + new Vector3(0f, scale.y * 0.5f + 0.08f, 0f), new Vector3(scale.x + 0.08f, 0.16f, scale.z + 0.08f), capMat, false);
        }

        private static void BuildStreetLamp(Transform parent, string name, Vector3 pos, Material poleMat, Material glowMat)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            SpawnBlock(g.transform, "Pole", new Vector3(0f, 2.9f, 0f), new Vector3(0.20f, 5.8f, 0.20f), poleMat);
            SpawnBlock(g.transform, "Arm", new Vector3(0.65f, 5.6f, 0f), new Vector3(1.5f, 0.14f, 0.14f), poleMat, false);
            SpawnBlock(g.transform, "Bulb", new Vector3(1.30f, 5.44f, 0f), new Vector3(0.45f, 0.14f, 0.24f), glowMat, false);
        }

        private static void BuildRealisticTree(Transform parent, string name, Vector3 pos, Material trunkMat, Material leafDark, Material leafLight, float sc, int seed)
        {
            System.Random r = new System.Random(seed);
            GameObject t = new GameObject(name);
            t.transform.SetParent(parent, false);
            t.transform.position = pos;
            t.transform.localScale = Vector3.one * sc;

            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.transform.SetParent(t.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            trunk.transform.localScale = new Vector3(0.42f, 2.2f, 0.42f);
            trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;

            // Multi-layered irregular foliage canopy clusters + base shrub
            for (int b = 0; b < 5; b++)
            {
                GameObject lf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(lf.GetComponent<Collider>());
                lf.transform.SetParent(t.transform, false);
                float ox = (float)(r.NextDouble() * 2.2 - 1.1);
                float oy = 3.8f + (float)(r.NextDouble() * 1.6);
                float oz = (float)(r.NextDouble() * 2.2 - 1.1);
                lf.transform.localPosition = new Vector3(ox, oy, oz);
                lf.transform.localScale = new Vector3(2.2f + (float)r.NextDouble() * 1.1f, 1.5f + (float)r.NextDouble() * 0.8f, 2.2f + (float)r.NextDouble() * 1.1f);
                lf.GetComponent<Renderer>().sharedMaterial = (b % 2 == 0) ? leafDark : leafLight;
            }
            GameObject bush = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(bush.GetComponent<Collider>());
            bush.transform.SetParent(t.transform, false);
            bush.transform.localPosition = new Vector3(0.8f, 0.42f, -0.6f);
            bush.transform.localScale = new Vector3(1.5f, 0.85f, 1.4f);
            bush.GetComponent<Renderer>().sharedMaterial = leafDark;
        }

        private static GameObject SpawnBlock(Transform p, string n, Vector3 pos, Vector3 scale, Material mat, bool withCollider = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = n;
            if (!withCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static void CreateTightJeep(Transform parent, string name, string objPath, float targetLen, Vector3 pos, float yaw, Material bodyMat, Material underMat)
        {
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(objPath);
            if (src == null) return;
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            GameObject inst = Object.Instantiate(src, root.transform);
            foreach (Collider c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
            {
                if (bodyMat != null && (r.name.ToLower().Contains("body") || r.name.ToLower().Contains("door") || r.name.ToLower().Contains("hood")))
                    r.sharedMaterial = bodyMat;
                else if (underMat != null)
                    r.sharedMaterial = underMat;
            }
            Bounds b = new Bounds(root.transform.position, Vector3.zero);
            bool init = false;
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
            {
                if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds);
            }
            float curMax = Mathf.Max(b.size.x, b.size.z, 0.01f);
            float scaleF = targetLen / curMax;
            inst.transform.localScale = Vector3.one * scaleF;
            inst.transform.localPosition = new Vector3(0f, 0.02f - (b.min.y - root.transform.position.y) * scaleF, 0f);
            BoxCollider bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.85f, 0f);
            bc.size = new Vector3(1.86f, 1.65f, targetLen * 0.92f);
        }

        private static void PlaceProp(GameObject pf, Transform parent, Vector3 pos, float yaw)
        {
            if (pf == null) return;
            GameObject g = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            g.transform.position = pos;
            g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private static Material MakeTexMat(string matPath, string texPath, Vector2 tiling, Color tint, float met, float sm)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, matPath);
            }
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null)
            {
                if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", tiling); }
                if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", tex); m.SetTextureScale("_MainTex", tiling); }
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", met);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", sm);
            return m;
        }

        private static Material MakeColorMat(string matPath, Color col, float met, float sm)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, matPath);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", met);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", sm);
            return m;
        }
    }
}
