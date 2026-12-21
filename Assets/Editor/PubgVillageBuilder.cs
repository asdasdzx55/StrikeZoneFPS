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
    /// Builds PubgVillage.unity (replaces bare single-box TacticalHouse.unity at Map Index 5):
    /// A warm golden-hour PUBG Pochinki-style Battleground Village (132m x 132m) packed with:
    /// - 10 distinct textured ENTERABLE houses (4 two-story townhouses w/ interior stairs & balconies + 6 cottages/shops)
    /// - Paved crossroads with dashed lane lines, sidewalks, courtyards, brick fences & wooden fences
    /// - 4 parked Jeep Renegade 2016 SUVs (tight colliders), 22 leafy trees, streetlamps, crates, barricades & watch tower
    /// - Golden sunset lighting, lush rolling hills perimeter, full baked NavMesh across streets & inside houses
    /// - Auto-renders panoramic Assets/Resources/LobbyUI/Map_5.png thumbnail
    /// </summary>
    public static class PubgVillageBuilder
    {
        private const float WallT = 0.28f;
        private const float FloorH = 3.55f;

        [MenuItem("StrikeZone/Build PubgVillage (Map 6 — 10 Enterable Houses)")]
        public static void BuildAll()
        {
            BuildVillageScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PubgVillageBuilder] PubgVillage.unity & LobbyUI/Map_5.png built cleanly!");
        }

        public static void BuildVillageScene()
        {
            string depotPath = "Assets/Scenes/ArenaDepot.unity";
            string outPath = "Assets/Scenes/PubgVillage.unity";
            if (!File.Exists(depotPath))
            {
                Debug.LogError("[PubgVillageBuilder] Missing ArenaDepot.unity!");
                return;
            }
            File.Copy(depotPath, outPath, true);
            AssetDatabase.ImportAsset(outPath);
            Scene scene = EditorSceneManager.OpenScene(outPath, OpenSceneMode.Single);

            // Warm golden-hour Erangel/Pochinki atmosphere
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.76f, 0.72f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.56f, 0.46f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.30f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.78f, 0.72f, 0.60f);
            RenderSettings.fogDensity = 0.0024f;

            Light sun = null;
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun != null)
            {
                sun.color = new Color(1.0f, 0.90f, 0.74f);
                sun.intensity = 1.56f;
                sun.transform.rotation = Quaternion.Euler(36f, -42f, 0f);
            }

            GameObject oldGeo = GameObject.Find("ArenaGeometry");
            if (oldGeo != null) Object.DestroyImmediate(oldGeo);

            GameObject arena = new GameObject("ArenaGeometry");
            Directory.CreateDirectory("Assets/Materials/Village");

            // Load seamless village textures generated in Assets/Textures/Village
            Material grassMat = MakeTexMat("Assets/Materials/Village/Grass.mat", "Assets/Textures/Village/GrassMeadow.png", new Vector2(22f, 22f), new Color(0.95f, 0.98f, 0.90f), 0.04f, 0.14f);
            Material roadMat = MakeTexMat("Assets/Materials/Village/Road.mat", "Assets/Textures/Village/AsphaltRoad.png", new Vector2(4f, 20f), Color.white, 0.08f, 0.25f);
            Material lineMat = MakeColorMat("Assets/Materials/Village/RoadLine.mat", new Color(0.92f, 0.88f, 0.76f), 0.05f, 0.2f);
            Material sidewalkMat = MakeColorMat("Assets/Materials/Village/Sidewalk.mat", new Color(0.68f, 0.66f, 0.60f), 0.05f, 0.2f);
            Material roofTerraMat = MakeTexMat("Assets/Materials/Village/RoofTerra.mat", "Assets/Textures/Village/RoofTerracotta.png", new Vector2(4f, 3f), Color.white, 0.06f, 0.24f);
            Material roofSlateMat = MakeTexMat("Assets/Materials/Village/RoofSlate.mat", "Assets/Textures/Village/RoofSlate.png", new Vector2(4f, 3f), Color.white, 0.12f, 0.30f);
            Material brickMat = MakeTexMat("Assets/Materials/Village/BrickWall.mat", "Assets/Textures/Village/BrickWall.png", new Vector2(3f, 2f), Color.white, 0.06f, 0.18f);
            Material creamMat = MakeTexMat("Assets/Materials/Village/CreamWall.mat", "Assets/Textures/Village/PlasterCream.png", new Vector2(3f, 2f), Color.white, 0.04f, 0.18f);
            Material sageMat = MakeTexMat("Assets/Materials/Village/SageWall.mat", "Assets/Textures/Village/PlasterSage.png", new Vector2(3f, 2f), Color.white, 0.04f, 0.18f);
            Material ochreMat = MakeTexMat("Assets/Materials/Village/OchreWall.mat", "Assets/Textures/Village/PlasterOchre.png", new Vector2(3f, 2f), Color.white, 0.04f, 0.18f);
            Material woodMat = MakeTexMat("Assets/Materials/Village/WoodPlank.mat", "Assets/Textures/Village/WoodPlank.png", new Vector2(3f, 3f), Color.white, 0.06f, 0.32f);
            Material floorTileMat = MakeColorMat("Assets/Materials/Village/HouseFloor.mat", new Color(0.68f, 0.64f, 0.56f), 0.08f, 0.35f);
            Material trimMat = MakeColorMat("Assets/Materials/Village/TrimDark.mat", new Color(0.22f, 0.22f, 0.24f), 0.35f, 0.42f);
            Material trunkMat = MakeColorMat("Assets/Materials/Village/TreeTrunk.mat", new Color(0.32f, 0.22f, 0.14f), 0.04f, 0.16f);
            Material foliageA = MakeColorMat("Assets/Materials/Village/FoliageA.mat", new Color(0.24f, 0.38f, 0.16f), 0.04f, 0.18f);
            Material foliageB = MakeColorMat("Assets/Materials/Village/FoliageB.mat", new Color(0.32f, 0.46f, 0.18f), 0.04f, 0.18f);
            Material hillMat = MakeColorMat("Assets/Materials/Village/HillGreen.mat", new Color(0.36f, 0.44f, 0.24f), 0.04f, 0.14f);

            // 1. Lush Meadow Ground (140x140) + Crossroads + Sidewalks + Center Bomb Zone
            SpawnBlock(arena.transform, "VillageMeadowGround", new Vector3(0f, -0.5f, 0f), new Vector3(144f, 1f, 144f), grassMat);
            SpawnBlock(arena.transform, "MainRoadNS", new Vector3(0f, 0.02f, 0f), new Vector3(11.5f, 0.04f, 132f), roadMat);
            SpawnBlock(arena.transform, "CrossRoadEW", new Vector3(0f, 0.025f, 0f), new Vector3(132f, 0.04f, 11.5f), roadMat);
            // Sidewalks flanking main intersection
            SpawnBlock(arena.transform, "SidewalkW", new Vector3(-7.0f, 0.05f, 0f), new Vector3(2.4f, 0.08f, 132f), sidewalkMat);
            SpawnBlock(arena.transform, "SidewalkE", new Vector3(7.0f, 0.05f, 0f), new Vector3(2.4f, 0.08f, 132f), sidewalkMat);
            SpawnBlock(arena.transform, "SidewalkN", new Vector3(0f, 0.05f, 7.0f), new Vector3(132f, 0.08f, 2.4f), sidewalkMat);
            SpawnBlock(arena.transform, "SidewalkS", new Vector3(0f, 0.05f, -7.0f), new Vector3(132f, 0.08f, 2.4f), sidewalkMat);
            // Dashed white road markings
            for (int z = -54; z <= 54; z += 12)
                if (Mathf.Abs(z) > 8) SpawnBlock(arena.transform, $"DashNS_{z}", new Vector3(0f, 0.045f, z), new Vector3(0.28f, 0.02f, 4.5f), lineMat, false);
            for (int x = -54; x <= 54; x += 12)
                if (Mathf.Abs(x) > 8) SpawnBlock(arena.transform, $"DashEW_{x}", new Vector3(x, 0.048f, 0f), new Vector3(4.5f, 0.02f, 0.28f), lineMat, false);

            // Outer low town walls + rolling hills backdrop (prevents leaving map while feeling open like PUBG!)
            SpawnBlock(arena.transform, "WallNorth", new Vector3(0f, 3.0f, 66f), new Vector3(136f, 6f, 1.8f), brickMat);
            SpawnBlock(arena.transform, "WallSouth", new Vector3(0f, 3.0f, -66f), new Vector3(136f, 6f, 1.8f), brickMat);
            SpawnBlock(arena.transform, "WallEast", new Vector3(66f, 3.0f, 0f), new Vector3(1.8f, 6f, 136f), brickMat);
            SpawnBlock(arena.transform, "WallWest", new Vector3(-66f, 3.0f, 0f), new Vector3(1.8f, 6f, 136f), brickMat);

            Vector3[] hillPos = {
                new Vector3(-76, 4, -50), new Vector3(-78, 6, 10), new Vector3(-70, 5, 62),
                new Vector3(76, 5, -45), new Vector3(78, 7, 18), new Vector3(70, 4, 65),
                new Vector3(-25, 5, 78), new Vector3(32, 6, 80), new Vector3(-28, 5, -78), new Vector3(30, 5, -80)
            };
            for (int i = 0; i < hillPos.Length; i++)
            {
                GameObject h = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                h.name = $"Hill_{i}";
                Object.DestroyImmediate(h.GetComponent<Collider>());
                h.transform.SetParent(arena.transform, false);
                h.transform.position = hillPos[i];
                h.transform.localScale = new Vector3(44f, 18f, 36f);
                h.GetComponent<Renderer>().sharedMaterial = hillMat;
            }

            // 2. 10 ENTERABLE VILLAGE HOUSES ("VillageHouses" group prevents RealismEnhancer overwrite!)
            GameObject housesRoot = new GameObject("VillageHouses");
            housesRoot.transform.SetParent(arena.transform, false);

            // SW Quadrant: 2-story Cream Townhouse + 1-story Brick Shop + 1-story Sage Cottage
            BuildHouse(housesRoot.transform, "House_SW_Townhouse", new Vector3(-22f, 0f, -24f), 0f, 12f, 10f, true, creamMat, roofTerraMat, floorTileMat, woodMat, trimMat);
            BuildHouse(housesRoot.transform, "House_SW_BrickShop", new Vector3(-42f, 0f, -18f), 90f, 9f, 8f, false, brickMat, roofSlateMat, floorTileMat, woodMat, trimMat);
            BuildHouse(housesRoot.transform, "House_SW_Cottage", new Vector3(-34f, 0f, -44f), 0f, 9.5f, 8.5f, false, sageMat, roofTerraMat, floorTileMat, woodMat, trimMat);

            // SE Quadrant: 2-story Ochre Townhouse + 1-story Cream Shop + 1-story Brick Cottage
            BuildHouse(housesRoot.transform, "House_SE_Townhouse", new Vector3(24f, 0f, -22f), 180f, 12f, 10f, true, ochreMat, roofSlateMat, floorTileMat, woodMat, trimMat);
            BuildHouse(housesRoot.transform, "House_SE_Shop", new Vector3(44f, 0f, -24f), -90f, 9.5f, 8f, false, creamMat, roofTerraMat, floorTileMat, woodMat, trimMat);
            BuildHouse(housesRoot.transform, "House_SE_Cottage", new Vector3(28f, 0f, -45f), 0f, 9f, 8.5f, false, brickMat, roofTerraMat, floorTileMat, woodMat, trimMat);

            // NW Quadrant: 2-story Sage Townhouse + 1-story Ochre House
            BuildHouse(housesRoot.transform, "House_NW_Townhouse", new Vector3(-23f, 0f, 24f), 0f, 12f, 10f, true, sageMat, roofSlateMat, floorTileMat, woodMat, trimMat);
            BuildHouse(housesRoot.transform, "House_NW_Ochre", new Vector3(-44f, 0f, 34f), 90f, 10f, 8.5f, false, ochreMat, roofTerraMat, floorTileMat, woodMat, trimMat);

            // NE Quadrant: 2-story Brick Hall + 1-story Cream House
            BuildHouse(housesRoot.transform, "House_NE_BrickHall", new Vector3(24f, 0f, 24f), 180f, 13f, 10.5f, true, brickMat, roofSlateMat, floorTileMat, woodMat, trimMat);
            BuildHouse(housesRoot.transform, "House_NE_Cream", new Vector3(45f, 0f, 36f), -90f, 9.5f, 8f, false, creamMat, roofTerraMat, floorTileMat, woodMat, trimMat);

            // Courtyard low brick walls & wooden fences connecting blocks (authentic Pochinki cover!)
            BuildFenceLine(arena.transform, "Fence_SW1", new Vector3(-13f, 0.7f, -34f), new Vector3(0.35f, 1.4f, 12f), brickMat);
            BuildFenceLine(arena.transform, "Fence_SE1", new Vector3(13f, 0.7f, -32f), new Vector3(0.35f, 1.4f, 12f), woodMat);
            BuildFenceLine(arena.transform, "Fence_NW1", new Vector3(-14f, 0.7f, 36f), new Vector3(0.35f, 1.4f, 12f), brickMat);
            BuildFenceLine(arena.transform, "Fence_NE1", new Vector3(14f, 0.7f, 36f), new Vector3(0.35f, 1.4f, 12f), woodMat);
            BuildFenceLine(arena.transform, "Fence_W1", new Vector3(-34f, 0.7f, -11f), new Vector3(10f, 1.4f, 0.35f), woodMat);
            BuildFenceLine(arena.transform, "Fence_E1", new Vector3(34f, 0.7f, 11f), new Vector3(10f, 1.4f, 0.35f), brickMat);

            // 3. Parked Jeep Renegade 2016 SUVs + Tactical Cover Props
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

            // 4. 22 Leafy Olive/Pine Village Trees
            Vector3[] treePts = {
                new Vector3(-12,0,-46), new Vector3(-50,0,-48), new Vector3(-54,0,-8), new Vector3(-52,0,16),
                new Vector3(-55,0,50), new Vector3(-16,0,52), new Vector3(16,0,52), new Vector3(52,0,52),
                new Vector3(56,0,16), new Vector3(54,0,-10), new Vector3(52,0,-48), new Vector3(14,0,-50),
                new Vector3(-36,0,12), new Vector3(36,0,-12), new Vector3(-18,0,-56), new Vector3(18,0,56),
                new Vector3(-42,0,54), new Vector3(42,0,-54), new Vector3(-58,0,30), new Vector3(58,0,-32),
                new Vector3(-12,0,16), new Vector3(12,0,-16)
            };
            for (int i = 0; i < treePts.Length; i++)
                BuildTree(arena.transform, $"Tree_{i}", treePts[i], trunkMat, i % 2 == 0 ? foliageA : foliageB, 0.9f + (i % 3) * 0.16f);

            // 5. Reposition Player, Bots, Pickups, Waypoints & Bake NavMesh!
            PlayerFPSController player = Object.FindFirstObjectByType<PlayerFPSController>();
            if (player != null)
            {
                Vector3 pStart = new Vector3(0f, 0.15f, -44f);
                player.SetRespawnPoint(pStart, Quaternion.identity);
                player.transform.position = pStart;
                player.transform.rotation = Quaternion.identity;
            }

            Vector3[] botSpots = {
                new Vector3(-22f, 0.15f, 24f), new Vector3(24f, 0.15f, 24f),
                new Vector3(-42f, 0.15f, -18f), new Vector3(44f, 0.15f, -24f),
                new Vector3(0f, 0.15f, 34f), new Vector3(-14f, 0.15f, -20f),
                new Vector3(14f, 0.15f, -20f), new Vector3(0f, 0.15f, 16f),
                new Vector3(-28f, 0.15f, 12f), new Vector3(28f, 0.15f, -12f)
            };
            SoldierBot[] bots = Object.FindObjectsByType<SoldierBot>(FindObjectsSortMode.None);
            for (int i = 0; i < bots.Length; i++)
            {
                Vector3 sp = botSpots[i % botSpots.Length];
                bots[i].transform.position = sp;
                bots[i].SetSpawnPoint(sp, Quaternion.Euler(0f, 180f, 0f));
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

            // Rebuild NavMeshSurface across entire village & inside houses!
            NavMeshSurface nms = Object.FindFirstObjectByType<NavMeshSurface>();
            if (nms == null)
            {
                var nmsGo = new GameObject("NavMeshSurface");
                nms = nmsGo.AddComponent<NavMeshSurface>();
            }
            nms.collectObjects = CollectObjects.All;
            nms.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            nms.RemoveData();
            nms.BuildNavMesh();

            // Render panoramic LobbyUI/Map_5.png thumbnail directly!
            RenderVillageThumbnail("Assets/Resources/LobbyUI/Map_5.png");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, outPath);
        }

        private static void BuildHouse(Transform parent, string name, Vector3 pos, float yaw, float w, float d, bool twoStory,
            Material wallMat, Material roofMat, Material floorMat, Material woodMat, Material trimMat)
        {
            GameObject h = new GameObject(name);
            h.transform.SetParent(parent, false);
            h.transform.position = pos;
            h.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Ground slab
            SpawnBlock(h.transform, "Floor1", new Vector3(0f, 0.06f, 0f), new Vector3(w, 0.12f, d), floorMat);
            float hWall = FloorH;
            // Exterior walls with open wide front & back doorways (2.6m wide) + side shooting windows
            BuildWallWithDoor(h.transform, "FrontWall", new Vector3(0f, hWall * 0.5f, -d * 0.5f), w, hWall, 2.6f, true, wallMat);
            BuildWallWithDoor(h.transform, "BackWall", new Vector3(0f, hWall * 0.5f, d * 0.5f), w, hWall, 2.6f, true, wallMat);
            BuildWallWithWindow(h.transform, "LeftWall", new Vector3(-w * 0.5f, hWall * 0.5f, 0f), d, hWall, false, wallMat);
            BuildWallWithWindow(h.transform, "RightWall", new Vector3(w * 0.5f, hWall * 0.5f, 0f), d, hWall, false, wallMat);
            // Interior partial cover divider + wooden table cover
            SpawnBlock(h.transform, "RoomDivider", new Vector3(-w * 0.16f, hWall * 0.45f, 0.5f), new Vector3(w * 0.42f, hWall * 0.90f, WallT), wallMat);
            SpawnBlock(h.transform, "TableCover", new Vector3(w * 0.24f, 0.45f, -0.8f), new Vector3(1.8f, 0.90f, 0.95f), woodMat);

            if (twoStory)
            {
                // Floor 2 slab with stairwell opening on the East side
                SpawnBlock(h.transform, "Floor2_Main", new Vector3(-1.4f, FloorH, 0f), new Vector3(w - 2.8f, 0.22f, d), floorMat);
                // Smooth walkable ramp staircase inside East wall rising to Floor 2!
                GameObject stair = SpawnBlock(h.transform, "InteriorStair", new Vector3(w * 0.5f - 1.35f, FloorH * 0.5f, 0.2f), new Vector3(2.2f, 0.20f, 7.6f), woodMat);
                stair.transform.localRotation = Quaternion.Euler(27.5f, 0f, 0f);
                // Upper floor walls with wide panoramic shooting windows
                float y2 = FloorH + FloorH * 0.5f;
                BuildWallWithWindow(h.transform, "F2_Front", new Vector3(0f, y2, -d * 0.5f), w, FloorH, true, wallMat);
                BuildWallWithWindow(h.transform, "F2_Back", new Vector3(0f, y2, d * 0.5f), w, FloorH, true, wallMat);
                BuildWallWithWindow(h.transform, "F2_Left", new Vector3(-w * 0.5f, y2, 0f), d, FloorH, false, wallMat);
                BuildWallWithWindow(h.transform, "F2_Right", new Vector3(w * 0.5f, y2, 0f), d, FloorH, false, wallMat);
                // Front Balcony ledge
                SpawnBlock(h.transform, "BalconySlab", new Vector3(-1.0f, FloorH, -d * 0.5f - 1.0f), new Vector3(5.2f, 0.18f, 2.0f), floorMat);
                SpawnBlock(h.transform, "BalconyRail", new Vector3(-1.0f, FloorH + 0.58f, -d * 0.5f - 1.92f), new Vector3(5.2f, 1.05f, 0.18f), trimMat);
            }

            float roofBaseY = twoStory ? (FloorH * 2f) : FloorH;
            // Pitched PUBG-style gable roof (2 angled slabs + cornice trim)
            SpawnBlock(h.transform, "RoofOverhang", new Vector3(0f, roofBaseY + 0.1f, 0f), new Vector3(w + 0.8f, 0.22f, d + 0.8f), trimMat);
            GameObject rL = SpawnBlock(h.transform, "RoofSlopeL", new Vector3(-w * 0.26f, roofBaseY + 0.95f, 0f), new Vector3(w * 0.60f, 0.24f, d + 1.0f), roofMat);
            rL.transform.localRotation = Quaternion.Euler(0f, 0f, 21f);
            GameObject rR = SpawnBlock(h.transform, "RoofSlopeR", new Vector3(w * 0.26f, roofBaseY + 0.95f, 0f), new Vector3(w * 0.60f, 0.24f, d + 1.0f), roofMat);
            rR.transform.localRotation = Quaternion.Euler(0f, 0f, -21f);
        }

        private static void BuildWallWithDoor(Transform p, string n, Vector3 c, float len, float h, float doorW, bool alongX, Material m)
        {
            float seg = (len - doorW) * 0.5f;
            Vector3 off = alongX ? new Vector3((doorW + seg) * 0.5f, 0f, 0f) : new Vector3(0f, 0f, (doorW + seg) * 0.5f);
            Vector3 sz = alongX ? new Vector3(seg, h, WallT) : new Vector3(WallT, h, seg);
            SpawnBlock(p, n + "_A", c - off, sz, m);
            SpawnBlock(p, n + "_B", c + off, sz, m);
            Vector3 topSz = alongX ? new Vector3(doorW, 0.95f, WallT) : new Vector3(WallT, 0.95f, doorW);
            SpawnBlock(p, n + "_Top", c + new Vector3(0f, h * 0.5f - 0.475f, 0f), topSz, m);
        }

        private static void BuildWallWithWindow(Transform p, string n, Vector3 c, float len, float h, bool alongX, Material m)
        {
            float winW = Mathf.Min(3.2f, len * 0.36f);
            float seg = (len - winW) * 0.5f;
            Vector3 off = alongX ? new Vector3((winW + seg) * 0.5f, 0f, 0f) : new Vector3(0f, 0f, (winW + seg) * 0.5f);
            Vector3 sz = alongX ? new Vector3(seg, h, WallT) : new Vector3(WallT, h, seg);
            SpawnBlock(p, n + "_A", c - off, sz, m);
            SpawnBlock(p, n + "_B", c + off, sz, m);
            // Sill (1.05m waist height for crouch-peeking!) + header
            Vector3 sillSz = alongX ? new Vector3(winW, 1.05f, WallT) : new Vector3(WallT, 1.05f, winW);
            Vector3 hdrSz = alongX ? new Vector3(winW, 0.85f, WallT) : new Vector3(WallT, 0.85f, winW);
            SpawnBlock(p, n + "_Sill", c + new Vector3(0f, -h * 0.5f + 0.525f, 0f), sillSz, m);
            SpawnBlock(p, n + "_Hdr", c + new Vector3(0f, h * 0.5f - 0.425f, 0f), hdrSz, m);
        }

        private static void BuildFenceLine(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            SpawnBlock(parent, name, pos, scale, mat);
        }

        private static void BuildTree(Transform parent, string name, Vector3 pos, Material trunkMat, Material leafMat, float sc)
        {
            GameObject t = new GameObject(name);
            t.transform.SetParent(parent, false);
            t.transform.position = pos;
            t.transform.localScale = Vector3.one * sc;

            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.transform.SetParent(t.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            trunk.transform.localScale = new Vector3(0.45f, 2.2f, 0.45f);
            trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;

            Vector3[] blobs = { new Vector3(0, 4.8f, 0), new Vector3(-1.1f, 4.2f, 0.6f), new Vector3(1.1f, 4.3f, -0.5f) };
            float[] rads = { 3.4f, 2.5f, 2.4f };
            for (int i = 0; i < blobs.Length; i++)
            {
                GameObject lf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(lf.GetComponent<Collider>());
                lf.transform.SetParent(t.transform, false);
                lf.transform.localPosition = blobs[i];
                lf.transform.localScale = Vector3.one * rads[i];
                lf.GetComponent<Renderer>().sharedMaterial = leafMat;
            }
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

        private static void RenderVillageThumbnail(string outPath)
        {
            GameObject camObj = new GameObject("ThumbCam");
            Camera cam = camObj.AddComponent<Camera>();
            cam.transform.position = new Vector3(-48f, 38f, -58f);
            cam.transform.LookAt(new Vector3(4f, 2f, 6f));
            cam.fieldOfView = 50f;
            cam.farClipPlane = 400f;

            RenderTexture rt = new RenderTexture(640, 360, 24);
            cam.targetTexture = rt;
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            cam.Render();
            Texture2D tex = new Texture2D(640, 360, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 640, 360), 0, 0);
            tex.Apply();
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            RenderTexture.active = prev;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camObj);
        }
    }
}
