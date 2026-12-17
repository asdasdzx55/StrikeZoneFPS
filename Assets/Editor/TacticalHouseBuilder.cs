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
    /// Builds TacticalHouse.unity: a multi-room 2-story enterable Tactical Villa Compound with:
    /// - 5 Ground-Floor interconnected rooms (Foyer, Living Room, Kitchen/Dining, Study, Stairwell Hall)
    /// - Smooth walkable 23.7 deg interior staircase rising cleanly to Floor 2 (Y = 3.60m)
    /// - 3 Second-Floor rooms + Front Sniper Balcony Overlook with shooting parapet & wide tactical windows
    /// - Detailed indoor cover furniture (sofas, tables, kitchen island counter, desks, bookcases, crates)
    /// - Outdoor Courtyard with tight-collider Jeep Renegade 2016s, containers, barricades & perimeter walls
    /// - Indoor vs Outdoor team spawns + full multi-floor baked NavMeshSurface + LobbyUI/Map_5.png
    /// </summary>
    public static class TacticalHouseBuilder
    {
        private const float Floor2Y = 3.60f;
        private const float RoofY = 7.10f;
        private const float WallThick = 0.28f;

        [MenuItem("StrikeZone/Build Map 6 (TacticalHouse — Multi-Room Enterable Villa)")]
        public static void BuildAll()
        {
            BuildHouseScene();
            AddSceneToBuildSettings("Assets/Scenes/TacticalHouse.unity");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TacticalHouseBuilder] TacticalHouse scene & Map_5 thumbnail built cleanly!");
        }

        public static void BuildHouseScene()
        {
            string depotPath = "Assets/Scenes/ArenaDepot.unity";
            string outPath = "Assets/Scenes/TacticalHouse.unity";
            if (!File.Exists(depotPath))
            {
                Debug.LogError("[TacticalHouseBuilder] Missing ArenaDepot.unity!");
                return;
            }

            File.Copy(depotPath, outPath, true);
            AssetDatabase.ImportAsset(outPath);
            Scene scene = EditorSceneManager.OpenScene(outPath, OpenSceneMode.Single);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.70f, 0.78f, 0.90f);
            RenderSettings.ambientEquatorColor = new Color(0.54f, 0.54f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.30f, 0.26f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.62f, 0.70f, 0.78f);
            RenderSettings.fogDensity = 0.0022f;

            Light sun = null;
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional) { sun = l; break; }
            }
            if (sun != null)
            {
                sun.color = new Color(1.0f, 0.96f, 0.90f);
                sun.intensity = 1.48f;
                sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            }

            GameObject oldGeo = GameObject.Find("ArenaGeometry");
            if (oldGeo != null) Object.DestroyImmediate(oldGeo);

            GameObject arena = new GameObject("ArenaGeometry");
            Directory.CreateDirectory("Assets/Materials/House");

            Material yardGroundMat = MakeMat("Assets/Materials/House/YardEarth.mat", new Color(0.46f, 0.44f, 0.36f), 0.04f, 0.16f);
            Material asphaltMat = MakeMat("Assets/Materials/House/DrivewayAsphalt.mat", new Color(0.24f, 0.26f, 0.30f), 0.10f, 0.28f);
            Material wallOutMat = MakeMat("Assets/Materials/House/StuccoWallOut.mat", new Color(0.84f, 0.80f, 0.72f), 0.04f, 0.20f);
            Material wallInMat = MakeMat("Assets/Materials/House/InteriorPlaster.mat", new Color(0.76f, 0.74f, 0.69f), 0.04f, 0.22f);
            Material trimMat = MakeMat("Assets/Materials/House/TrimDark.mat", new Color(0.20f, 0.22f, 0.25f), 0.55f, 0.42f);
            Material woodFloorMat = MakeMat("Assets/Materials/House/WoodFloor.mat", new Color(0.52f, 0.36f, 0.22f), 0.08f, 0.38f);
            Material tileFloorMat = MakeMat("Assets/Materials/House/FoyerTile.mat", new Color(0.68f, 0.66f, 0.62f), 0.14f, 0.48f);
            Material sofaMat = MakeMat("Assets/Materials/House/SofaFabric.mat", new Color(0.22f, 0.30f, 0.40f), 0.04f, 0.18f);
            Material darkWoodMat = MakeMat("Assets/Materials/House/FurnitureWood.mat", new Color(0.36f, 0.22f, 0.12f), 0.08f, 0.36f);
            Material marbleMat = MakeMat("Assets/Materials/House/MarbleTop.mat", new Color(0.86f, 0.86f, 0.88f), 0.22f, 0.64f);
            Material periWallMat = MakeMat("Assets/Materials/House/PerimeterConcrete.mat", new Color(0.42f, 0.41f, 0.39f), 0.08f, 0.20f);

            // 1. COMPOUND YARD + DRIVEWAY + COURTYARD + PERIMETER WALLS (88m x 88m)
            SpawnBlock(arena.transform, "StrongholdGround", new Vector3(0f, -0.5f, 0f), new Vector3(96f, 1f, 96f), yardGroundMat);
            SpawnBlock(arena.transform, "SouthDrivewayRoad", new Vector3(0f, 0.02f, -23f), new Vector3(76f, 0.04f, 10f), asphaltMat);
            SpawnBlock(arena.transform, "WestDrivewayRoad", new Vector3(-22f, 0.025f, 2f), new Vector3(11f, 0.04f, 64f), asphaltMat);
            SpawnBlock(arena.transform, "EastYardWalk", new Vector3(21f, 0.025f, 2f), new Vector3(9f, 0.04f, 56f), tileFloorMat);

            SpawnBlock(arena.transform, "WallNorth", new Vector3(0f, 4.2f, 44f), new Vector3(90f, 8.4f, 2.2f), periWallMat);
            SpawnBlock(arena.transform, "WallSouth", new Vector3(0f, 4.2f, -44f), new Vector3(90f, 8.4f, 2.2f), periWallMat);
            SpawnBlock(arena.transform, "WallEast", new Vector3(44f, 4.2f, 0f), new Vector3(2.2f, 8.4f, 90f), periWallMat);
            SpawnBlock(arena.transform, "WallWest", new Vector3(-44f, 4.2f, 0f), new Vector3(2.2f, 8.4f, 90f), periWallMat);

            // 2. MULTI-ROOM 2-STORY ENTERABLE VILLA ("VillaHouse" root prevents EnvironmentRealismEnhancer overwrite!)
            GameObject house = new GameObject("VillaHouse");
            house.transform.SetParent(arena.transform, false);

            BuildGroundFloor(house.transform, tileFloorMat, woodFloorMat, wallOutMat, wallInMat, trimMat);
            BuildSecondFloorAndStairs(house.transform, woodFloorMat, wallOutMat, wallInMat, trimMat);
            BuildInteriorFurnitureAndLights(house.transform, sofaMat, darkWoodMat, marbleMat, trimMat);

            // 3. OUTSIDE YARD JEEP RENEGADE 2016 FLEET (TIGHT UNROTATED COLLIDERS) + CONTAINERS + BARRICADES
            const string jeepObj = "Assets/Models/Vehicles/JeepRenegade2016/Jeep_Renegade_2016.obj";
            Material jeepSwat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Stronghold/JeepSwatNavy.mat");
            Material jeepDesert = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Stronghold/JeepDesert.mat");
            Material jeepOlive = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Stronghold/JeepOlive.mat");
            Material jeepUnder = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Stronghold/JeepUnderbody.mat");

            CreateTightJeep(arena.transform, "ArmoredSUV_WestDrive", jeepObj, 4.65f, new Vector3(-21f, 0f, 2f), 14f, jeepSwat, jeepUnder);
            CreateTightJeep(arena.transform, "ArmoredSUV_SouthYard", jeepObj, 4.65f, new Vector3(9.5f, 0f, -20.5f), -72f, jeepDesert, jeepUnder);
            CreateTightJeep(arena.transform, "ArmoredSUV_NorthYard", jeepObj, 4.65f, new Vector3(-11f, 0f, 24f), 108f, jeepOlive, jeepUnder);

            GameObject containerPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/ShippingContainerCover.prefab");
            GameObject barricadePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/ConcreteBarricadeCover.prefab");
            GameObject cratePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/MilitaryCrateCover.prefab");

            PlaceProp(containerPf, arena.transform, new Vector3(25f, 0f, -8f), 90f);
            PlaceProp(containerPf, arena.transform, new Vector3(14f, 0f, 25f), 0f);
            PlaceProp(containerPf, arena.transform, new Vector3(-29f, 0f, -22f), 32f);
            PlaceProp(barricadePf, arena.transform, new Vector3(-6.5f, 0f, -15f), 0f);
            PlaceProp(barricadePf, arena.transform, new Vector3(6.5f, 0f, -15f), 0f);
            PlaceProp(barricadePf, arena.transform, new Vector3(0f, 0f, 20f), 180f);
            PlaceProp(cratePf, house.transform, new Vector3(-6.2f, 0f, 6.2f), 12f);
            PlaceProp(cratePf, house.transform, new Vector3(-6.2f, Floor2Y, 5.8f), -18f);
            PlaceProp(cratePf, house.transform, new Vector3(1.5f, Floor2Y, -7.2f), 8f);

            // 4. BAKE FULL MULTI-FLOOR + YARD NAVMESH (INSIDE & OUTSIDE ROOMS + STAIRS!)
            var nav = arena.AddComponent<NavMeshSurface>();
            nav.collectObjects = CollectObjects.All;
            nav.BuildNavMesh();

            // 5. INDOOR SQUAD vs OUTDOOR SQUAD SPAWN DISTRIBUTION
            var player = Object.FindFirstObjectByType<PlayerFPSController>();
            if (player != null)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = new Vector3(0f, 0.12f, -2.5f); // Inside Foyer facing South yard entrance!
                player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                if (cc != null) cc.enabled = true;
            }

            Vector3[] indoorSwatAnchors = {
                new Vector3(-7.2f, 0.12f, -1.8f),       // 1F West Living Room
                new Vector3(6.4f, 0.12f, -3.2f),        // 1F East Kitchen
                new Vector3(-1.2f, Floor2Y + 0.12f, -7.2f), // 2F Front Sniper Balcony
                new Vector3(-6.8f, Floor2Y + 0.12f, 5.5f)   // 2F North Watch Room
            };
            Vector3[] outdoorHostileAnchors = {
                new Vector3(0f, 0.12f, -27f),           // Main Front Yard Gate
                new Vector3(-24f, 0.12f, -16f),         // West Driveway near Jeep
                new Vector3(22f, 0.12f, -19f),          // East Yard near Container
                new Vector3(-17f, 0.12f, 26f),          // Back North-West Yard
                new Vector3(16f, 0.12f, 23f)            // Back North-East Yard
            };

            int si = 0, hi = 0;
            foreach (var bot in Object.FindObjectsByType<SoldierBot>(FindObjectsSortMode.None))
            {
                Vector3 sp = bot.Team == TeamSide.Swat
                    ? indoorSwatAnchors[si++ % indoorSwatAnchors.Length]
                    : outdoorHostileAnchors[hi++ % outdoorHostileAnchors.Length];
                Vector3 lookDir = (new Vector3(0f, sp.y, 1f) - sp);
                lookDir.y = 0f;
                if (bot.Team == TeamSide.Swat) lookDir = new Vector3(0f, 0f, -1f);
                bot.transform.position = sp;
                bot.transform.rotation = lookDir.sqrMagnitude > 0.05f ? Quaternion.LookRotation(lookDir.normalized) : Quaternion.identity;
            }

            // Patrol waypoints span both indoor rooms (1F & 2F) and outdoor yard so bots breach, climb stairs, and flank!
            GameObject wpRoot = GameObject.Find("Waypoints");
            if (wpRoot != null)
            {
                Vector3[] wps = {
                    new Vector3(0f, 0.1f, 0f),                // 1F Foyer Center
                    new Vector3(-7.0f, 0.1f, -2.0f),          // 1F Living Room
                    new Vector3(6.5f, 0.1f, -2.5f),           // 1F Kitchen
                    new Vector3(-7.0f, 0.1f, 6.0f),           // 1F NW Study
                    new Vector3(0f, Floor2Y + 0.1f, -7.2f),   // 2F Front Balcony
                    new Vector3(-6.0f, Floor2Y + 0.1f, 1.0f), // 2F Master Room
                    new Vector3(-20f, 0.1f, -8f),             // Outdoor West Driveway
                    new Vector3(16f, 0.1f, -16f)              // Outdoor South-East Yard
                };
                for (int i = 0; i < wpRoot.transform.childCount && i < wps.Length; i++)
                    wpRoot.transform.GetChild(i).position = wps[i];
            }

            GameObject orbitCam = GameObject.Find("TitleOrbitCam");
            if (orbitCam != null)
            {
                orbitCam.transform.position = new Vector3(-26f, 15f, -32f);
                orbitCam.transform.LookAt(new Vector3(0f, 2.5f, 2f));
            }

            AssetDatabase.SaveAssets();
            CaptureHouseThumbnail();

            EditorSceneManager.SaveScene(scene, outPath);
            Debug.Log("[TacticalHouseBuilder] Saved " + outPath);
        }

        private static void BuildGroundFloor(Transform house, Material tileMat, Material woodMat, Material wallOut, Material wallIn, Material trimMat)
        {
            // Main Interior Floor & Front Porch Slab
            SpawnBlock(house, "HouseGroundSlab", new Vector3(0f, 0.04f, 2f), new Vector3(22.4f, 0.08f, 16.4f), tileMat);
            SpawnBlock(house, "HouseFrontPorch", new Vector3(0f, 0.06f, -7.8f), new Vector3(10.6f, 0.12f, 3.6f), tileMat);
            SpawnBlock(house, "LivingRoomRugFloor", new Vector3(-7.2f, 0.085f, -1.6f), new Vector3(6.2f, 0.02f, 6.2f), woodMat);
            SpawnBlock(house, "StudyWoodFloor", new Vector3(-7.2f, 0.085f, 6.2f), new Vector3(6.2f, 0.02f, 5.8f), woodMat);

            float h = Floor2Y; // 3.60m ceiling

            // FRONT EXTERIOR WALL (Z = -6.0): Center 3.0m Double Doorway [-1.5..+1.5], Living Window [-9.2..-5.2], Kitchen Window [+5.2..+9.2]
            BuildWallWithOpening(house, "FrontWall_DoorCenter", new Vector3(-1.5f, 0f, -6f), new Vector3(1.5f, 0f, -6f), h, WallThick, 0f, 2.85f, wallOut); // top lintel above door
            BuildSolidWall(house, "FrontWall_PillarL", new Vector3(-5.2f, 0f, -6f), new Vector3(-1.5f, 0f, -6f), h, WallThick, wallOut);
            BuildSolidWall(house, "FrontWall_PillarR", new Vector3(1.5f, 0f, -6f), new Vector3(5.2f, 0f, -6f), h, WallThick, wallOut);
            BuildWallWithOpening(house, "FrontWall_LivingWin", new Vector3(-9.2f, 0f, -6f), new Vector3(-5.2f, 0f, -6f), h, WallThick, 0.95f, 2.68f, wallOut);
            BuildWallWithOpening(house, "FrontWall_KitchenWin", new Vector3(5.2f, 0f, -6f), new Vector3(9.2f, 0f, -6f), h, WallThick, 0.95f, 2.68f, wallOut);
            BuildSolidWall(house, "FrontWall_CornerW", new Vector3(-11f, 0f, -6f), new Vector3(-9.2f, 0f, -6f), h, WallThick, wallOut);
            BuildSolidWall(house, "FrontWall_CornerE", new Vector3(9.2f, 0f, -6f), new Vector3(11f, 0f, -6f), h, WallThick, wallOut);

            // BACK EXTERIOR WALL (Z = +10.0): Center Back Door [-1.4..+1.4], NW Window [-9.2..-5.2], East Back Door [+4.8..+7.2]
            BuildSolidWall(house, "BackWall_CornerW", new Vector3(-11f, 0f, 10f), new Vector3(-9.2f, 0f, 10f), h, WallThick, wallOut);
            BuildWallWithOpening(house, "BackWall_StudyWin", new Vector3(-9.2f, 0f, 10f), new Vector3(-5.2f, 0f, 10f), h, WallThick, 0.95f, 2.68f, wallOut);
            BuildSolidWall(house, "BackWall_PillarL", new Vector3(-5.2f, 0f, 10f), new Vector3(-1.4f, 0f, 10f), h, WallThick, wallOut);
            BuildWallWithOpening(house, "BackWall_MainDoor", new Vector3(-1.4f, 0f, 10f), new Vector3(1.4f, 0f, 10f), h, WallThick, 0f, 2.85f, wallOut);
            BuildSolidWall(house, "BackWall_PillarM", new Vector3(1.4f, 0f, 10f), new Vector3(4.8f, 0f, 10f), h, WallThick, wallOut);
            BuildWallWithOpening(house, "BackWall_EastDoor", new Vector3(4.8f, 0f, 10f), new Vector3(7.2f, 0f, 10f), h, WallThick, 0f, 2.85f, wallOut);
            BuildSolidWall(house, "BackWall_CornerE", new Vector3(7.2f, 0f, 10f), new Vector3(11f, 0f, 10f), h, WallThick, wallOut);

            // WEST EXTERIOR WALL (X = -11.0): Living Window [Z -4.2..-0.2], Side Driveway Door [Z +4.2..+6.6]
            BuildSolidWall(house, "WestWall_S", new Vector3(-11f, 0f, -6f), new Vector3(-11f, 0f, -4.2f), h, WallThick, wallOut);
            BuildWallWithOpening(house, "WestWall_LivingWin", new Vector3(-11f, 0f, -4.2f), new Vector3(-11f, 0f, -0.2f), h, WallThick, 0.95f, 2.68f, wallOut);
            BuildSolidWall(house, "WestWall_M", new Vector3(-11f, 0f, -0.2f), new Vector3(-11f, 0f, 4.2f), h, WallThick, wallOut);
            BuildWallWithOpening(house, "WestWall_SideDoor", new Vector3(-11f, 0f, 4.2f), new Vector3(-11f, 0f, 6.6f), h, WallThick, 0f, 2.85f, wallOut);
            BuildSolidWall(house, "WestWall_N", new Vector3(-11f, 0f, 6.6f), new Vector3(-11f, 0f, 10f), h, WallThick, wallOut);

            // EAST EXTERIOR WALL (X = +11.0): Kitchen Side Door [Z -4.0..-1.6], East Window [Z +2.0..+6.2]
            BuildSolidWall(house, "EastWall_S", new Vector3(11f, 0f, -6f), new Vector3(11f, 0f, -4.0f), h, WallThick, wallOut);
            BuildWallWithOpening(house, "EastWall_SideDoor", new Vector3(11f, 0f, -4.0f), new Vector3(11f, 0f, -1.6f), h, WallThick, 0f, 2.85f, wallOut);
            BuildSolidWall(house, "EastWall_M", new Vector3(11f, 0f, -1.6f), new Vector3(11f, 0f, 2.0f), h, WallThick, wallOut);
            BuildWallWithOpening(house, "EastWall_Win", new Vector3(11f, 0f, 2.0f), new Vector3(11f, 0f, 6.2f), h, WallThick, 0.95f, 2.68f, wallOut);
            BuildSolidWall(house, "EastWall_N", new Vector3(11f, 0f, 6.2f), new Vector3(11f, 0f, 10f), h, WallThick, wallOut);

            // INTERIOR GROUND ROOM DIVIDERS WITH WIDE 2.4m ARCHWAYS
            // West Hallway Wall (X = -3.5): Archways [Z -3.2..-0.8] and [Z +4.2..+6.6]
            BuildSolidWall(house, "IntWallW_S", new Vector3(-3.5f, 0f, -6f), new Vector3(-3.5f, 0f, -3.2f), h, 0.22f, wallIn);
            BuildWallWithOpening(house, "IntWallW_Arch1", new Vector3(-3.5f, 0f, -3.2f), new Vector3(-3.5f, 0f, -0.8f), h, 0.22f, 0f, 2.75f, wallIn);
            BuildSolidWall(house, "IntWallW_M", new Vector3(-3.5f, 0f, -0.8f), new Vector3(-3.5f, 0f, 4.2f), h, 0.22f, wallIn);
            BuildWallWithOpening(house, "IntWallW_Arch2", new Vector3(-3.5f, 0f, 4.2f), new Vector3(-3.5f, 0f, 6.6f), h, 0.22f, 0f, 2.75f, wallIn);
            BuildSolidWall(house, "IntWallW_N", new Vector3(-3.5f, 0f, 6.6f), new Vector3(-3.5f, 0f, 10f), h, 0.22f, wallIn);

            // Living <-> Study Horizontal Divider (Z = +2.5, X: -11..-3.5): Doorway [X -8.2..-5.8]
            BuildSolidWall(house, "IntWallMidW_L", new Vector3(-11f, 0f, 2.5f), new Vector3(-8.2f, 0f, 2.5f), h, 0.22f, wallIn);
            BuildWallWithOpening(house, "IntWallMidW_Arch", new Vector3(-8.2f, 0f, 2.5f), new Vector3(-5.8f, 0f, 2.5f), h, 0.22f, 0f, 2.75f, wallIn);
            BuildSolidWall(house, "IntWallMidW_R", new Vector3(-5.8f, 0f, 2.5f), new Vector3(-3.5f, 0f, 2.5f), h, 0.22f, wallIn);

            // East Hallway Wall (X = +3.5): Wide Archways [Z -3.4..-0.6] (Kitchen) and [Z +3.2..+6.4] (Stairwell Hall)
            BuildSolidWall(house, "IntWallE_S", new Vector3(3.5f, 0f, -6f), new Vector3(3.5f, 0f, -3.4f), h, 0.22f, wallIn);
            BuildWallWithOpening(house, "IntWallE_Arch1", new Vector3(3.5f, 0f, -3.4f), new Vector3(3.5f, 0f, -0.6f), h, 0.22f, 0f, 2.75f, wallIn);
            BuildSolidWall(house, "IntWallE_M", new Vector3(3.5f, 0f, -0.6f), new Vector3(3.5f, 0f, 3.2f), h, 0.22f, wallIn);
            BuildWallWithOpening(house, "IntWallE_Arch2", new Vector3(3.5f, 0f, 3.2f), new Vector3(3.5f, 0f, 6.4f), h, 0.22f, 0f, 2.75f, wallIn);
            BuildSolidWall(house, "IntWallE_N", new Vector3(3.5f, 0f, 6.4f), new Vector3(3.5f, 0f, 10f), h, 0.22f, wallIn);

            // Front Porch Pillars supporting 2F Balcony
            SpawnBlock(house, "PorchColL", new Vector3(-5.0f, 1.8f, -8.8f), new Vector3(0.42f, 3.6f, 0.42f), trimMat);
            SpawnBlock(house, "PorchColR", new Vector3(4.0f, 1.8f, -8.8f), new Vector3(0.42f, 3.6f, 0.42f), trimMat);
        }

        private static void BuildSecondFloorAndStairs(Transform house, Material woodMat, Material wallOut, Material wallIn, Material trimMat)
        {
            // SECOND FLOOR SLABS (Leaves East Stairwell X: +6.5..+11.0, Z: -0.8..+7.9 completely open for walking up!)
            SpawnBlock(house, "Floor2_MainWest", new Vector3(-2.25f, Floor2Y - 0.14f, 2f), new Vector3(17.5f, 0.28f, 16.0f), woodMat);
            SpawnBlock(house, "Floor2_EastSouth", new Vector3(8.75f, Floor2Y - 0.14f, -3.4f), new Vector3(4.5f, 0.28f, 5.2f), woodMat);
            SpawnBlock(house, "Floor2_EastLanding", new Vector3(8.75f, Floor2Y - 0.14f, 8.95f), new Vector3(4.5f, 0.28f, 2.1f), woodMat);
            SpawnBlock(house, "Floor2_FrontBalcony", new Vector3(-0.5f, Floor2Y - 0.14f, -7.6f), new Vector3(10.0f, 0.28f, 3.2f), wallOut);

            // SMOOTH WALKABLE STAIRCASE (23.7 deg, 2.5m wide, Ground Z=-0.4 -> Landing Z=+8.0 at Y=3.60m!)
            float run = 8.4f;
            float rise = Floor2Y;
            float len = Mathf.Sqrt(run * run + rise * rise) + 0.35f;
            float pitch = -Mathf.Atan2(rise, run) * Mathf.Rad2Deg; // climbing +Z goes up!
            SpawnBlockRot(house, "HouseStairRamp", new Vector3(8.6f, rise * 0.5f - 0.14f, 3.8f), new Vector3(2.6f, 0.30f, len), new Vector3(pitch, 0f, 0f), woodMat);
            SpawnBlockRot(house, "StairRailW", new Vector3(7.25f, rise * 0.5f + 0.48f, 3.8f), new Vector3(0.14f, 0.90f, len), new Vector3(pitch, 0f, 0f), trimMat);
            SpawnBlockRot(house, "StairRailE", new Vector3(9.95f, rise * 0.5f + 0.48f, 3.8f), new Vector3(0.14f, 0.90f, len), new Vector3(pitch, 0f, 0f), trimMat);

            // Front 2F Sniper Balcony Waist-High Parapet Walls (1.05m tall)
            SpawnBlock(house, "BalconyParapetF", new Vector3(-0.5f, Floor2Y + 0.52f, -9.05f), new Vector3(10.0f, 1.04f, 0.24f), wallOut);
            SpawnBlock(house, "BalconyParapetTop", new Vector3(-0.5f, Floor2Y + 1.06f, -9.05f), new Vector3(10.1f, 0.08f, 0.30f), trimMat);
            SpawnBlock(house, "BalconyParapetW", new Vector3(-5.38f, Floor2Y + 0.52f, -7.6f), new Vector3(0.24f, 1.04f, 3.0f), wallOut);
            SpawnBlock(house, "BalconyParapetE", new Vector3(4.38f, Floor2Y + 0.52f, -7.6f), new Vector3(0.24f, 1.04f, 3.0f), wallOut);

            float y0 = Floor2Y;
            float h2 = RoofY - Floor2Y; // 3.50m

            // 2F EXTERIOR FRONT WALL (Z = -6.0): Balcony Sliding Doorway [-1.6..+1.6], Windows [-9.0..-5.0] and [+5.0..+9.0]
            BuildSolidWall(house, "F2_FrontW", new Vector3(-11f, y0, -6f), new Vector3(-9.0f, y0, -6f), h2, WallThick, wallOut);
            BuildWallWithOpening(house, "F2_FrontWinW", new Vector3(-9.0f, y0, -6f), new Vector3(-5.0f, y0, -6f), h2, WallThick, 0.95f, 2.65f, wallOut);
            BuildSolidWall(house, "F2_FrontPillarL", new Vector3(-5.0f, y0, -6f), new Vector3(-1.6f, y0, -6f), h2, WallThick, wallOut);
            BuildWallWithOpening(house, "F2_BalconyDoor", new Vector3(-1.6f, y0, -6f), new Vector3(1.6f, y0, -6f), h2, WallThick, 0f, 2.80f, wallOut);
            BuildSolidWall(house, "F2_FrontPillarR", new Vector3(1.6f, y0, -6f), new Vector3(5.0f, y0, -6f), h2, WallThick, wallOut);
            BuildWallWithOpening(house, "F2_FrontWinE", new Vector3(5.0f, y0, -6f), new Vector3(9.0f, y0, -6f), h2, WallThick, 0.95f, 2.65f, wallOut);
            BuildSolidWall(house, "F2_FrontE", new Vector3(9.0f, y0, -6f), new Vector3(11f, y0, -6f), h2, WallThick, wallOut);

            // 2F EXTERIOR BACK WALL (Z = +10.0): Two North Watch Windows
            BuildSolidWall(house, "F2_BackW", new Vector3(-11f, y0, 10f), new Vector3(-8.5f, y0, 10f), h2, WallThick, wallOut);
            BuildWallWithOpening(house, "F2_BackWinW", new Vector3(-8.5f, y0, 10f), new Vector3(-3.5f, y0, 10f), h2, WallThick, 0.95f, 2.65f, wallOut);
            BuildSolidWall(house, "F2_BackM", new Vector3(-3.5f, y0, 10f), new Vector3(2.5f, y0, 10f), h2, WallThick, wallOut);
            BuildWallWithOpening(house, "F2_BackWinE", new Vector3(2.5f, y0, 10f), new Vector3(6.8f, y0, 10f), h2, WallThick, 0.95f, 2.65f, wallOut);
            BuildSolidWall(house, "F2_BackE", new Vector3(6.8f, y0, 10f), new Vector3(11f, y0, 10f), h2, WallThick, wallOut);

            // 2F EXTERIOR SIDE WALLS (West X=-11 & East X=+11 with sniper lookout windows)
            BuildSolidWall(house, "F2_WestS", new Vector3(-11f, y0, -6f), new Vector3(-11f, y0, -2.5f), h2, WallThick, wallOut);
            BuildWallWithOpening(house, "F2_WestWin", new Vector3(-11f, y0, -2.5f), new Vector3(-11f, y0, 3.5f), h2, WallThick, 0.95f, 2.65f, wallOut);
            BuildSolidWall(house, "F2_WestN", new Vector3(-11f, y0, 3.5f), new Vector3(-11f, y0, 10f), h2, WallThick, wallOut);

            BuildSolidWall(house, "F2_EastS", new Vector3(11f, y0, -6f), new Vector3(11f, y0, -2.0f), h2, WallThick, wallOut);
            BuildWallWithOpening(house, "F2_EastWin", new Vector3(11f, y0, -2.0f), new Vector3(11f, y0, 4.0f), h2, WallThick, 0.95f, 2.65f, wallOut);
            BuildSolidWall(house, "F2_EastN", new Vector3(11f, y0, 4.0f), new Vector3(11f, y0, 10f), h2, WallThick, wallOut);

            // 2F INTERIOR ROOM DIVIDERS WITH WIDE OPEN ARCHWAYS
            // Horizontal Master Suite <-> North Watch Divider (Z = +2.5, X: -11..+3.5): Open Door [-2.0..+0.6] & [-8.2..-5.8]
            BuildSolidWall(house, "F2_IntMid1", new Vector3(-11f, y0, 2.5f), new Vector3(-8.2f, y0, 2.5f), h2, 0.22f, wallIn);
            BuildWallWithOpening(house, "F2_IntMidArchW", new Vector3(-8.2f, y0, 2.5f), new Vector3(-5.8f, y0, 2.5f), h2, 0.22f, 0f, 2.70f, wallIn);
            BuildSolidWall(house, "F2_IntMid2", new Vector3(-5.8f, y0, 2.5f), new Vector3(-2.0f, y0, 2.5f), h2, 0.22f, wallIn);
            BuildWallWithOpening(house, "F2_IntMidArchE", new Vector3(-2.0f, y0, 2.5f), new Vector3(0.6f, y0, 2.5f), h2, 0.22f, 0f, 2.70f, wallIn);
            BuildSolidWall(house, "F2_IntMid3", new Vector3(0.6f, y0, 2.5f), new Vector3(3.5f, y0, 2.5f), h2, 0.22f, wallIn);

            // 2F Stairwell Guard Rail along X=+6.5 (Z: -0.8..+7.6) so nobody walks off stairwell ledge sideways
            SpawnBlock(house, "F2_StairGuardRail", new Vector3(6.48f, y0 + 0.52f, 3.4f), new Vector3(0.18f, 1.04f, 8.2f), trimMat);

            // ROOF DECK (Covers the villa neatly with architectural overhang & skylight trim)
            SpawnBlock(house, "VillaRoofMain", new Vector3(0f, RoofY + 0.14f, 2.0f), new Vector3(23.2f, 0.28f, 17.2f), trimMat);
            SpawnBlock(house, "VillaRoofTrim", new Vector3(0f, RoofY + 0.34f, 2.0f), new Vector3(23.6f, 0.16f, 17.6f), wallOut);
        }

        private static void BuildInteriorFurnitureAndLights(Transform house, Material sofaMat, Material woodMat, Material marbleMat, Material trimMat)
        {
            // Foyer center reception cover pedestal
            SpawnBlock(house, "Furniture_FoyerIsland", new Vector3(0f, 0.52f, 3.2f), new Vector3(2.2f, 1.04f, 0.9f), marbleMat);

            // Living Room L-Sofa + Coffee Table (crouch cover against front & west window shots!)
            SpawnBlock(house, "Furniture_SofaBase", new Vector3(-7.4f, 0.28f, 0.2f), new Vector3(3.0f, 0.56f, 1.05f), sofaMat);
            SpawnBlock(house, "Furniture_SofaBack", new Vector3(-7.4f, 0.68f, 0.62f), new Vector3(3.0f, 0.55f, 0.24f), sofaMat);
            SpawnBlock(house, "Furniture_CoffeeTable", new Vector3(-7.4f, 0.24f, -1.35f), new Vector3(1.8f, 0.48f, 0.85f), woodMat);

            // Kitchen Granite Island Counter (East wing indoor cover!)
            SpawnBlock(house, "Furniture_KitchenIsland", new Vector3(6.8f, 0.48f, -1.8f), new Vector3(2.5f, 0.96f, 1.15f), woodMat);
            SpawnBlock(house, "Furniture_KitchenMarble", new Vector3(6.8f, 0.99f, -1.8f), new Vector3(2.65f, 0.08f, 1.30f), marbleMat);

            // North-West Study Heavy Desk
            SpawnBlock(house, "Furniture_StudyDesk", new Vector3(-7.8f, 0.46f, 6.2f), new Vector3(2.2f, 0.92f, 1.0f), woodMat);

            // Floor 2 Master Bed/Tactical Cover Block & Desk
            SpawnBlock(house, "Furniture_2F_Bed", new Vector3(-7.2f, Floor2Y + 0.38f, -1.6f), new Vector3(2.6f, 0.76f, 2.2f), sofaMat);
            SpawnBlock(house, "Furniture_2F_CmdDesk", new Vector3(0.5f, Floor2Y + 0.46f, 6.2f), new Vector3(2.4f, 0.92f, 1.0f), woodMat);

            // Warm interior ceiling lights so every room & stairwell is well-lit and crystal readable
            Vector3[] lightPts = {
                new Vector3(0f, 3.1f, 0f),          // 1F Foyer
                new Vector3(-7.2f, 3.1f, -1.8f),    // 1F Living Room
                new Vector3(6.8f, 3.1f, -2.0f),     // 1F Kitchen
                new Vector3(-7.2f, 3.1f, 6.2f),     // 1F NW Study
                new Vector3(8.5f, 5.2f, 4.5f),      // Stairwell bright ceiling
                new Vector3(-4.5f, 6.5f, -1.5f),    // 2F Master Suite
                new Vector3(-3.5f, 6.5f, 6.2f),     // 2F North Watch
                new Vector3(0f, 3.1f, -7.8f)        // Front Porch warm lantern
            };
            for (int i = 0; i < lightPts.Length; i++)
            {
                GameObject lo = new GameObject($"HouseLight_{i}");
                lo.transform.SetParent(house, false);
                lo.transform.position = lightPts[i];
                Light l = lo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1.0f, 0.91f, 0.78f);
                l.range = 15f;
                l.intensity = 2.6f;
            }
        }

        private static void BuildSolidWall(Transform parent, string name, Vector3 a, Vector3 b, float height, float thick, Material mat)
        {
            Vector3 mid = (a + b) * 0.5f;
            Vector3 delta = b - a;
            float len = Mathf.Max(0.1f, delta.magnitude);
            float yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(mid.x, a.y + height * 0.5f, mid.z);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = new Vector3(thick, height, len);
            go.isStatic = true;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void BuildWallWithOpening(Transform parent, string name, Vector3 a, Vector3 b, float wallHeight, float thick, float openBottomY, float openTopY, Material mat)
        {
            if (openBottomY > 0.05f)
                BuildSolidWall(parent, name + "_Sill", a, b, openBottomY, thick, mat);
            float topH = wallHeight - openTopY;
            if (topH > 0.05f)
            {
                Vector3 raisedA = new Vector3(a.x, a.y + openTopY, a.z);
                Vector3 raisedB = new Vector3(b.x, b.y + openTopY, b.z);
                BuildSolidWall(parent, name + "_Header", raisedA, raisedB, topH, thick, mat);
            }
        }

        private static void CreateTightJeep(Transform parent, string name, string objPath, float targetLength, Vector3 pos, float yaw, Material bodyMat, Material underMat)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(objPath);
            if (asset == null) return;
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            inst.name = "VehicleMesh";
            inst.transform.SetParent(root.transform, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            foreach (Camera c in inst.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c.gameObject);
            foreach (Light l in inst.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l.gameObject);

            Bounds comb = new Bounds();
            bool init = false;
            foreach (MeshRenderer mr in inst.GetComponentsInChildren<MeshRenderer>(true))
            {
                mr.gameObject.isStatic = true;
                Material[] cur = mr.sharedMaterials;
                Material[] mats = new Material[Mathf.Max(1, cur.Length)];
                for (int i = 0; i < mats.Length; i++)
                {
                    string sn = i < cur.Length && cur[i] != null ? cur[i].name : "";
                    mats[i] = sn.Contains("FrontColor") && underMat != null ? underMat : bodyMat;
                }
                mr.sharedMaterials = mats;
                if (!init) { comb = mr.bounds; init = true; }
                else comb.Encapsulate(mr.bounds);
            }

            if (init)
            {
                float rawHoriz = Mathf.Max(0.2f, Mathf.Max(comb.size.x, comb.size.z));
                inst.transform.localScale = Vector3.one * (targetLength / rawHoriz);

                Bounds sb = new Bounds();
                bool sInit = false;
                foreach (MeshRenderer mr in inst.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!sInit) { sb = mr.bounds; sInit = true; }
                    else sb.Encapsulate(mr.bounds);
                }
                if (sInit)
                {
                    inst.transform.localPosition = new Vector3(-sb.center.x, -sb.min.y, -sb.center.z);
                    Bounds fb = new Bounds();
                    bool fInit = false;
                    foreach (MeshRenderer mr in inst.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (!fInit) { fb = mr.bounds; fInit = true; }
                        else fb.Encapsulate(mr.bounds);
                    }
                    BoxCollider lowerHull = root.AddComponent<BoxCollider>();
                    lowerHull.center = new Vector3(fb.center.x, fb.size.y * 0.27f, fb.center.z);
                    lowerHull.size = new Vector3(fb.size.x * 0.88f, fb.size.y * 0.54f, fb.size.z * 0.92f);

                    BoxCollider upperCab = root.AddComponent<BoxCollider>();
                    upperCab.center = new Vector3(fb.center.x, fb.size.y * 0.72f, fb.center.z - fb.size.z * 0.04f);
                    upperCab.size = new Vector3(fb.size.x * 0.82f, fb.size.y * 0.40f, fb.size.z * 0.54f);
                }
            }
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private static void CaptureHouseThumbnail()
        {
            Directory.CreateDirectory("Assets/Resources/LobbyUI");
            GameObject camObj = new GameObject("HouseThumbCam");
            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 56f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.transform.position = new Vector3(-24f, 14f, -31f);
            cam.transform.LookAt(new Vector3(0f, 2.5f, 1f));

            int w = 760, h = 360;
            RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            cam.Render();
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes("Assets/Resources/LobbyUI/Map_5.png", tex.EncodeToPNG());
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

        private static void SpawnBlockRot(Transform parent, string name, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(euler);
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
