using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace StrikeZone
{
    public static class MapAndLobbyBuilder
    {
        [MenuItem("StrikeZone/Build Map 3 (MegaOutpost 220x220) + Lab Core + Lobby Thumbnails")]
        public static void BuildAll()
        {
            BuildMegaOutpostScene();
            BuildStoryCampaignScene();
            BuildSecretLabCoreScene();
            GenerateLobbyThumbnails();
            AssetDatabase.Refresh();
            Debug.Log("[MapAndLobbyBuilder] MegaOutpost, StoryCampaign, SecretLabCore & LobbyUI thumbnails built cleanly!");
        }

        [MenuItem("StrikeZone/Build Map 3 (MegaOutpost) Only")]
        public static void BuildMegaOutpostScene()
        {
            string depotPath = "Assets/Scenes/ArenaDepot.unity";
            string desertPath = "Assets/Scenes/DesertOutpost.unity";
            string megaPath = "Assets/Scenes/MegaOutpost.unity";
            if (!File.Exists(depotPath))
            {
                Debug.LogError("[MapAndLobbyBuilder] Missing ArenaDepot.unity!");
                return;
            }

            File.Copy(depotPath, megaPath, true);
            AssetDatabase.ImportAsset(megaPath);
            Scene scene = EditorSceneManager.OpenScene(megaPath, OpenSceneMode.Single);

            // Bright crisp coastal airbase daylight
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.68f, 0.78f, 0.94f);
            RenderSettings.ambientEquatorColor = new Color(0.54f, 0.56f, 0.58f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.31f, 0.28f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.62f, 0.72f, 0.84f);
            RenderSettings.fogDensity = 0.0020f;

            Light sun = Object.FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.color = new Color(1.0f, 0.96f, 0.88f);
                sun.intensity = 1.60f;
                sun.transform.rotation = Quaternion.Euler(44f, -42f, 0f);
            }

            GameObject oldGeo = GameObject.Find("ArenaGeometry");
            if (oldGeo != null) Object.DestroyImmediate(oldGeo);

            GameObject arena = new GameObject("ArenaGeometry");
            Directory.CreateDirectory("Assets/Materials/Mega");

            Material tarmacMat = MakeSavedMat("Assets/Materials/Mega/MegaTarmac.mat", new Color(0.24f, 0.26f, 0.29f), 0.1f, 0.28f);
            Material earthMat = MakeSavedMat("Assets/Materials/Mega/MegaEarth.mat", new Color(0.46f, 0.43f, 0.36f), 0.04f, 0.14f);
            Material concMat = MakeSavedMat("Assets/Materials/Mega/MegaConcrete.mat", new Color(0.58f, 0.57f, 0.54f), 0.12f, 0.25f);
            Material steelMat = MakeSavedMat("Assets/Materials/Mega/MegaSteel.mat", new Color(0.20f, 0.28f, 0.36f), 0.55f, 0.45f);
            Material wallMat = MakeSavedMat("Assets/Materials/Mega/MegaPerimeterWall.mat", new Color(0.42f, 0.40f, 0.38f), 0.08f, 0.22f);
            Material stripeMat = MakeSavedMat("Assets/Materials/Mega/MegaStripe.mat", Palette.Accent, 0.15f, 0.38f);

            // Huge 220m x 220m base ground
            SpawnBlock(arena.transform, "MegaGround", new Vector3(0f, -0.5f, 0f), new Vector3(224f, 1f, 224f), earthMat);

            // Central Grand Runway (North-South) & Cross Avenue (East-West)
            SpawnBlock(arena.transform, "MainRunwayNS", new Vector3(0f, 0.02f, 0f), new Vector3(36f, 0.05f, 200f), tarmacMat);
            SpawnBlock(arena.transform, "CrossAvenueEW", new Vector3(0f, 0.025f, 0f), new Vector3(196f, 0.05f, 26f), tarmacMat);
            for (int z = -80; z <= 80; z += 20)
                SpawnBlock(arena.transform, $"RunwayDash_{z}", new Vector3(0f, 0.055f, z), new Vector3(1.6f, 0.02f, 9f), stripeMat);

            // Central Raised Helipad Command Hub
            SpawnBlock(arena.transform, "CentralPadRim", new Vector3(0f, 0.05f, 0f), new Vector3(22f, 0.06f, 22f), stripeMat);
            SpawnBlock(arena.transform, "CentralPadDeck", new Vector3(0f, 0.07f, 0f), new Vector3(19.5f, 0.06f, 19.5f), concMat);

            // Perimeter Fortress Walls (110m radius -> 220m x 220m arena)
            SpawnBlock(arena.transform, "WallNorth", new Vector3(0f, 5f, 110f), new Vector3(224f, 10f, 3f), wallMat);
            SpawnBlock(arena.transform, "WallSouth", new Vector3(0f, 5f, -110f), new Vector3(224f, 10f, 3f), wallMat);
            SpawnBlock(arena.transform, "WallEast", new Vector3(110f, 5f, 0f), new Vector3(3f, 10f, 224f), wallMat);
            SpawnBlock(arena.transform, "WallWest", new Vector3(-110f, 5f, 0f), new Vector3(3f, 10f, 224f), wallMat);

            // Twin Open-Bay Industrial Hangars flanking mid (walk-through interiors!)
            BuildOpenHangar(arena.transform, "WestHangar", new Vector3(-44f, 0f, 0f), concMat, steelMat);
            BuildOpenHangar(arena.transform, "EastHangar", new Vector3(44f, 0f, 0f), concMat, steelMat);

            // Four Tall Walkable Sniper Overwatches / Watchtowers with dual ramps
            BuildWatchtower(arena.transform, "TowerNW", new Vector3(-56f, 0f, 52f), concMat, steelMat);
            BuildWatchtower(arena.transform, "TowerNE", new Vector3(56f, 0f, 52f), concMat, steelMat);
            BuildWatchtower(arena.transform, "TowerSW", new Vector3(-56f, 0f, -52f), concMat, steelMat);
            BuildWatchtower(arena.transform, "TowerSE", new Vector3(56f, 0f, -52f), concMat, steelMat);

            // North & South Spawn Guard Bunkers
            BuildSpawnBunker(arena.transform, "SouthBunker", new Vector3(0f, 0f, -76f), concMat);
            BuildSpawnBunker(arena.transform, "NorthBunker", new Vector3(0f, 0f, 76f), concMat);

            // Prefab Cover Props across Cargo Yards, Runway & Flanking Lanes
            GameObject containerPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/ShippingContainerCover.prefab");
            GameObject barricadePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/ConcreteBarricadeCover.prefab");
            GameObject blockPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/ConcreteBlockCover.prefab");
            GameObject cratePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/MilitaryCrateCover.prefab");
            GameObject barrelPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/WoodenBarrelCover.prefab");

            Vector3[] containers = {
                // Mid tactical lanes
                new Vector3(-14f, 0f, 22f), new Vector3(14f, 0f, -22f),
                new Vector3(-15f, 0f, -24f), new Vector3(15f, 0f, 24f),
                new Vector3(-28f, 0f, 38f), new Vector3(28f, 0f, -38f),
                new Vector3(-28f, 0f, -38f), new Vector3(28f, 0f, 38f),
                // West industrial cargo yard
                new Vector3(-76f, 0f, 24f), new Vector3(-86f, 0f, 6f), new Vector3(-78f, 0f, -18f),
                new Vector3(-82f, 0f, -44f), new Vector3(-76f, 0f, 64f), new Vector3(-34f, 0f, 74f),
                // East industrial cargo yard
                new Vector3(76f, 0f, -24f), new Vector3(86f, 0f, -6f), new Vector3(78f, 0f, 18f),
                new Vector3(82f, 0f, 44f), new Vector3(76f, 0f, -64f), new Vector3(34f, 0f, -74f),
                // Base outer yards
                new Vector3(-26f, 0f, -82f), new Vector3(26f, 0f, -82f),
                new Vector3(-26f, 0f, 82f), new Vector3(26f, 0f, 82f)
            };
            for (int i = 0; i < containers.Length; i++)
                PlaceProp(containerPf, arena.transform, containers[i], (i % 3 == 0) ? 90f : (i % 2 == 0 ? 15f : 0f));

            Vector3[] barricades = {
                new Vector3(-8f, 0f, 10f), new Vector3(8f, 0f, -10f),
                new Vector3(8f, 0f, 10f), new Vector3(-8f, 0f, -10f),
                new Vector3(-10f, 0f, 48f), new Vector3(10f, 0f, 48f),
                new Vector3(-10f, 0f, -48f), new Vector3(10f, 0f, -48f),
                new Vector3(-44f, 0f, 24f), new Vector3(44f, 0f, -24f),
                new Vector3(-44f, 0f, -24f), new Vector3(44f, 0f, 24f)
            };
            for (int i = 0; i < barricades.Length; i++)
                PlaceProp(barricadePf, arena.transform, barricades[i], (i % 2 == 0) ? 25f : -25f);

            Vector3[] blocks = {
                new Vector3(-20f, 0f, 0f), new Vector3(20f, 0f, 0f),
                new Vector3(0f, 0f, 34f), new Vector3(0f, 0f, -34f),
                new Vector3(-66f, 0f, 0f), new Vector3(66f, 0f, 0f),
                new Vector3(-40f, 0f, 64f), new Vector3(40f, 0f, -64f)
            };
            foreach (var bp in blocks) PlaceProp(blockPf, arena.transform, bp, 18f);

            Vector3[] crates = {
                new Vector3(-44f, 0f, 0f), new Vector3(44f, 0f, 0f),
                new Vector3(-56f, 3.8f, 52f), new Vector3(56f, 3.8f, 52f),
                new Vector3(-56f, 3.8f, -52f), new Vector3(56f, 3.8f, -52f),
                new Vector3(-12f, 0f, -64f), new Vector3(12f, 0f, 64f)
            };
            foreach (var cp in crates) PlaceProp(cratePf, arena.transform, cp, 30f);

            Vector3[] barrels = {
                new Vector3(-22f, 0f, 16f), new Vector3(22f, 0f, -16f),
                new Vector3(-70f, 0f, 34f), new Vector3(70f, 0f, -34f),
                new Vector3(-70f, 0f, -34f), new Vector3(70f, 0f, 34f)
            };
            foreach (var br in barrels) PlaceProp(barrelPf, arena.transform, br, 0f);

            // Bake full NavMesh across entire 220m compound
            var nav = arena.AddComponent<NavMeshSurface>();
            nav.collectObjects = CollectObjects.All;
            nav.BuildNavMesh();

            // Spread Pickups across huge map
            GameObject pickupsRoot = new GameObject("MegaPickups");
            Vector3[] medSpots = {
                new Vector3(0f, 0.5f, 0f), new Vector3(-44f, 0.5f, 4f), new Vector3(44f, 0.5f, -4f),
                new Vector3(-56f, 4.3f, 52f), new Vector3(56f, 4.3f, -52f), new Vector3(0f, 0.5f, -66f), new Vector3(0f, 0.5f, 66f)
            };
            Vector3[] ammoSpots = {
                new Vector3(-24f, 0.5f, 0f), new Vector3(24f, 0.5f, 0f), new Vector3(-78f, 0.5f, 0f),
                new Vector3(78f, 0.5f, 0f), new Vector3(56f, 4.3f, 52f), new Vector3(-56f, 4.3f, -52f)
            };
            foreach (var mp in medSpots)
            {
                var p = new GameObject("MedkitPickup").AddComponent<PickupItem>();
                p.transform.SetParent(pickupsRoot.transform);
                p.transform.position = mp;
                p.pickupType = PickupType.Medkit;
            }
            foreach (var ap in ammoSpots)
            {
                var p = new GameObject("AmmoPickup").AddComponent<PickupItem>();
                p.transform.SetParent(pickupsRoot.transform);
                p.transform.position = ap;
                p.pickupType = PickupType.Ammo;
            }

            // Expand Patrol Waypoints across all 220m zones
            GameObject wpRoot = GameObject.Find("Waypoints");
            if (wpRoot != null)
            {
                Vector3[] wps = {
                    new Vector3(0f, 0f, 0f), new Vector3(-44f, 0f, 0f), new Vector3(44f, 0f, 0f),
                    new Vector3(-24f, 0f, -42f), new Vector3(24f, 0f, -42f),
                    new Vector3(-24f, 0f, 42f), new Vector3(24f, 0f, 42f),
                    new Vector3(-74f, 0f, 18f), new Vector3(74f, 0f, -18f),
                    new Vector3(-56f, 3.8f, 52f), new Vector3(56f, 3.8f, -52f),
                    new Vector3(0f, 0f, 62f)
                };
                for (int i = 0; i < wps.Length; i++)
                {
                    Transform wt = i < wpRoot.transform.childCount
                        ? wpRoot.transform.GetChild(i)
                        : new GameObject($"Waypoint_{i}").transform;
                    if (wt.parent != wpRoot.transform) wt.SetParent(wpRoot.transform);
                    wt.position = wps[i];
                }
            }

            // Spread Player & Bots into North/South HQ Spawns
            var player = Object.FindFirstObjectByType<PlayerFPSController>();
            if (player != null)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = new Vector3(0f, 0.1f, -92f);
                player.transform.rotation = Quaternion.identity;
                if (cc != null) cc.enabled = true;
            }

            Vector3[] swatSpawns = {
                new Vector3(-16f, 0f, -90f), new Vector3(16f, 0f, -90f), new Vector3(-34f, 0f, -86f)
            };
            Vector3[] hostileSpawns = {
                new Vector3(-20f, 0f, 90f), new Vector3(0f, 0f, 92f), new Vector3(20f, 0f, 90f), new Vector3(38f, 0f, 84f)
            };
            int si = 0, hi = 0;
            foreach (var bot in Object.FindObjectsByType<SoldierBot>(FindObjectsSortMode.None))
            {
                Vector3 sp = bot.Team == TeamSide.Swat ? swatSpawns[si++ % swatSpawns.Length] : hostileSpawns[hi++ % hostileSpawns.Length];
                Quaternion rot = Quaternion.LookRotation((Vector3.zero - sp).normalized);
                bot.transform.position = sp;
                bot.transform.rotation = rot;
            }

            GameObject orbitCam = GameObject.Find("TitleOrbitCam");
            if (orbitCam != null)
            {
                orbitCam.transform.position = new Vector3(0f, 34f, -76f);
                orbitCam.transform.LookAt(new Vector3(0f, 2f, 0f));
            }

            EditorSceneManager.SaveScene(scene, megaPath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(depotPath, true),
                new EditorBuildSettingsScene(desertPath, true),
                new EditorBuildSettingsScene(megaPath, true),
                new EditorBuildSettingsScene("Assets/Scenes/StoryCampaign.unity", true)
            };

            EditorSceneManager.OpenScene(depotPath, OpenSceneMode.Single);
        }

        [MenuItem("StrikeZone/Build Story Campaign Scene")]
        public static void BuildStoryCampaignScene()
        {
            string depotPath = "Assets/Scenes/ArenaDepot.unity";
            string storyPath = "Assets/Scenes/StoryCampaign.unity";
            if (!File.Exists(depotPath))
            {
                Debug.LogError("[MapAndLobbyBuilder] Missing ArenaDepot.unity!");
                return;
            }

            File.Copy(depotPath, storyPath, true);
            AssetDatabase.ImportAsset(storyPath);
            Scene scene = EditorSceneManager.OpenScene(storyPath, OpenSceneMode.Single);

            GameObject oldGeo = GameObject.Find("ArenaGeometry");
            if (oldGeo != null) Object.DestroyImmediate(oldGeo);
            foreach (var oldP in Object.FindObjectsByType<PickupItem>(FindObjectsSortMode.None))
                if (oldP != null) Object.DestroyImmediate(oldP.gameObject);

            GameObject arena = new GameObject("ArenaGeometry");
            Directory.CreateDirectory("Assets/Materials/Story");

            Material tarmacMat = MakeSavedMat("Assets/Materials/Mega/MegaTarmac.mat", new Color(0.24f, 0.26f, 0.29f), 0.1f, 0.28f);
            Material concMat = MakeSavedMat("Assets/Materials/Mega/MegaConcrete.mat", new Color(0.58f, 0.57f, 0.54f), 0.12f, 0.25f);
            Material wallMat = MakeSavedMat("Assets/Materials/Mega/MegaPerimeterWall.mat", new Color(0.38f, 0.38f, 0.40f), 0.10f, 0.22f);
            Material steelMat = MakeSavedMat("Assets/Materials/Mega/MegaSteel.mat", new Color(0.20f, 0.28f, 0.36f), 0.55f, 0.45f);
            Material stripeMat = MakeSavedMat("Assets/Materials/Mega/MegaStripe.mat", Palette.Accent, 0.15f, 0.38f);
            Material redGlowMat = MakeSavedMat("Assets/Materials/Story/GateRedGlow.mat", Palette.DangerRed, 0.1f, 0.5f);
            redGlowMat.EnableKeyword("_EMISSION");
            redGlowMat.SetColor("_EmissionColor", Palette.DangerRed * 1.6f);
            Material bioGlowMat = MakeSavedMat("Assets/Materials/Story/BioGreenGlow.mat", Palette.ZombieBrightSkin, 0.1f, 0.45f);
            bioGlowMat.EnableKeyword("_EMISSION");
            bioGlowMat.SetColor("_EmissionColor", Palette.ZombieEmission * 1.8f);

            // Guided 280m linear Mission Route (x: -22..+22, z: -130..+142)
            SpawnBlock(arena.transform, "StoryFloorBase", new Vector3(0f, -0.5f, 6f), new Vector3(48f, 1f, 276f), concMat);
            SpawnBlock(arena.transform, "StoryMainLane", new Vector3(0f, 0.02f, 6f), new Vector3(12f, 0.05f, 260f), tarmacMat);
            for (int z = -114; z <= 114; z += 16)
                SpawnBlock(arena.transform, $"RouteArrow_{z}", new Vector3(0f, 0.055f, z), new Vector3(1.2f, 0.02f, 4.5f), stripeMat);

            // Corridor Outer Perimeter Walls
            SpawnBlock(arena.transform, "WallSouth", new Vector3(0f, 5f, -130f), new Vector3(48f, 10f, 3f), wallMat);
            SpawnBlock(arena.transform, "WallNorth", new Vector3(0f, 5f, 142f), new Vector3(48f, 10f, 3f), wallMat);
            SpawnBlock(arena.transform, "WallWest", new Vector3(-22.5f, 5f, 6f), new Vector3(3f, 10f, 276f), wallMat);
            SpawnBlock(arena.transform, "WallEast", new Vector3(22.5f, 5f, 6f), new Vector3(3f, 10f, 276f), wallMat);

            // Sector Chokepoint Flanking Walls sealed tightly into outer perimeter walls leaving 14m doorway for Blast Gates
            float[] gateZs = { -56f, 14f, 78f };
            for (int i = 0; i < gateZs.Length; i++)
            {
                float gz = gateZs[i];
                SpawnBlock(arena.transform, $"GateFlankW_{i + 1}", new Vector3(-16f, 4.5f, gz), new Vector3(18f, 9f, 2.6f), wallMat);
                SpawnBlock(arena.transform, $"GateFlankE_{i + 1}", new Vector3(16f, 4.5f, gz), new Vector3(18f, 9f, 2.6f), wallMat);
                SpawnBlock(arena.transform, $"GateLintol_{i + 1}", new Vector3(0f, 8.2f, gz), new Vector3(16f, 2.2f, 2.6f), steelMat);
            }

            // Sector 2 Armory Supply Booth (Visual landmark for Field Shop)
            SpawnBlock(arena.transform, "ArmoryBoothBack", new Vector3(-16f, 2.0f, -38f), new Vector3(0.8f, 4f, 8f), steelMat);
            SpawnBlock(arena.transform, "ArmoryBoothRoof", new Vector3(-14f, 4.1f, -38f), new Vector3(5f, 0.5f, 8.4f), stripeMat);

            // Sector 3 Quarantine Tunnel Arches & Toxic Green Strips
            for (int z = 24; z <= 70; z += 15)
            {
                SpawnBlock(arena.transform, $"BioArchL_{z}", new Vector3(-19.5f, 3.2f, z), new Vector3(2.2f, 6.4f, 2.2f), steelMat);
                SpawnBlock(arena.transform, $"BioArchR_{z}", new Vector3(19.5f, 3.2f, z), new Vector3(2.2f, 6.4f, 2.2f), steelMat);
                SpawnBlock(arena.transform, $"BioBeam_{z}", new Vector3(0f, 6.6f, z), new Vector3(41f, 0.8f, 2.2f), steelMat);
                SpawnBlock(arena.transform, $"BioStrip_{z}", new Vector3(0f, 6.1f, z), new Vector3(16f, 0.25f, 0.6f), bioGlowMat);
            }

            // Sector 4 Extraction Helipad ("H") at z = +122
            GameObject extPad = new GameObject("StoryExtractionPad");
            extPad.transform.position = new Vector3(0f, 0f, 122f);
            GameObject extRim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            extRim.name = "ExtractionRim";
            extRim.transform.SetParent(extPad.transform, false);
            extRim.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            extRim.transform.localScale = new Vector3(13f, 0.08f, 13f);
            extRim.GetComponent<Renderer>().sharedMaterial = redGlowMat;
            SpawnBlock(extPad.transform, "ExtractionDeck", new Vector3(0f, 0.08f, 122f), new Vector3(11.4f, 0.08f, 11.4f), concMat);
            SpawnBlock(extPad.transform, "HeliH_L", new Vector3(-2.0f, 0.13f, 122f), new Vector3(0.9f, 0.04f, 6.2f), stripeMat);
            SpawnBlock(extPad.transform, "HeliH_R", new Vector3(2.0f, 0.13f, 122f), new Vector3(0.9f, 0.04f, 6.2f), stripeMat);
            SpawnBlock(extPad.transform, "HeliH_Mid", new Vector3(0f, 0.13f, 122f), new Vector3(4.0f, 0.04f, 0.9f), stripeMat);

            // Cover Props along all 4 Sectors
            GameObject containerPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/ShippingContainerCover.prefab");
            GameObject barricadePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/ConcreteBarricadeCover.prefab");
            GameObject blockPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/ConcreteBlockCover.prefab");
            GameObject cratePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/MilitaryCrateCover.prefab");
            GameObject barrelPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/WoodenBarrelCover.prefab");

            Vector3[] containers = {
                new Vector3(-11f, 0f, -96f), new Vector3(11f, 0f, -78f),
                new Vector3(-12f, 0f, -28f), new Vector3(11f, 0f, -14f), new Vector3(-10f, 0f, 2f),
                new Vector3(12f, 0f, 34f), new Vector3(-12f, 0f, 54f),
                new Vector3(-13f, 0f, 98f), new Vector3(13f, 0f, 98f)
            };
            for (int i = 0; i < containers.Length; i++)
                PlaceProp(containerPf, arena.transform, containers[i], i % 2 == 0 ? 12f : -12f);

            Vector3[] barricades = {
                new Vector3(0f, 0f, -104f), new Vector3(-5f, 0f, -84f), new Vector3(5f, 0f, -70f),
                new Vector3(0f, 0f, -38f), new Vector3(-6f, 0f, -20f), new Vector3(6f, 0f, -4f),
                new Vector3(0f, 0f, 28f), new Vector3(-5f, 0f, 44f), new Vector3(5f, 0f, 64f),
                new Vector3(0f, 0f, 90f), new Vector3(-6f, 0f, 108f), new Vector3(6f, 0f, 108f)
            };
            foreach (var b in barricades) PlaceProp(barricadePf, arena.transform, b, 0f);

            PlaceProp(blockPf, arena.transform, new Vector3(8f, 0f, -94f), 20f);
            PlaceProp(blockPf, arena.transform, new Vector3(-8f, 0f, -66f), -20f);
            PlaceProp(blockPf, arena.transform, new Vector3(0f, 0f, 4f), 0f);
            PlaceProp(cratePf, arena.transform, new Vector3(-14f, 0f, -38f), 0f);
            PlaceProp(cratePf, arena.transform, new Vector3(14f, 0f, 48f), 25f);
            PlaceProp(barrelPf, arena.transform, new Vector3(9f, 0f, 24f), 0f);
            PlaceProp(barrelPf, arena.transform, new Vector3(-9f, 0f, 66f), 0f);

            // Bake continuous NavMesh before spawning dynamic Blast Gates
            var nav = arena.AddComponent<NavMeshSurface>();
            nav.collectObjects = CollectObjects.All;
            nav.BuildNavMesh();

            // Dynamic Blast Gates with NavMeshObstacle carving (physically seals doorway until Sector cleared)
            for (int i = 0; i < gateZs.Length; i++)
            {
                GameObject gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                gate.name = $"StoryGate_{i + 1}";
                gate.transform.position = new Vector3(0f, 3.5f, gateZs[i]);
                gate.transform.localScale = new Vector3(15.5f, 7f, 1.8f);
                gate.GetComponent<Renderer>().sharedMaterial = steelMat;
                var obs = gate.AddComponent<NavMeshObstacle>();
                obs.shape = NavMeshObstacleShape.Box;
                obs.size = Vector3.one;
                obs.carving = true;
                obs.carveOnlyStationary = false;

                GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Cube);
                beacon.name = "GateBeacon";
                Object.DestroyImmediate(beacon.GetComponent<Collider>());
                beacon.transform.SetParent(gate.transform, false);
                beacon.transform.localPosition = new Vector3(0f, 0.25f, -0.58f);
                beacon.transform.localScale = new Vector3(0.65f, 0.14f, 0.15f);
                beacon.GetComponent<Renderer>().sharedMaterial = redGlowMat;
            }

            // Pickups along route (Medkits, Ammo, Bonus Cash Crates)
            GameObject pickupsRoot = new GameObject("StoryPickups");
            Vector3[] medSpots = { new Vector3(-13f, 0.5f, -44f), new Vector3(13f, 0.5f, 18f), new Vector3(-12f, 0.5f, 82f) };
            Vector3[] ammoSpots = { new Vector3(-13f, 0.5f, -36f), new Vector3(-13f, 0.5f, 22f), new Vector3(13f, 0.5f, 82f) };
            Vector3[] cashSpots = { new Vector3(14f, 0.5f, -96f), new Vector3(14f, 0.5f, -20f), new Vector3(-14f, 0.5f, 52f), new Vector3(14f, 0.5f, 102f) };
            foreach (var p in medSpots) CreateStoryPickup(pickupsRoot.transform, "Medkit", PickupType.Medkit, p);
            foreach (var p in ammoSpots) CreateStoryPickup(pickupsRoot.transform, "Ammo", PickupType.Ammo, p);
            foreach (var p in cashSpots) CreateStoryPickup(pickupsRoot.transform, "CashCrate", PickupType.Cash, p);

            // Configure Player Start
            var player = Object.FindFirstObjectByType<PlayerFPSController>();
            if (player != null)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = new Vector3(0f, 0.1f, -118f);
                player.transform.rotation = Quaternion.identity;
                if (cc != null) cc.enabled = true;
            }

            // Place 17 Story Enemies across Sectors 1..4 using Hostile bot template
            SoldierBot[] existingBots = Object.FindObjectsByType<SoldierBot>(FindObjectsSortMode.None);
            SoldierBot enemyTemplate = null;
            foreach (var b in existingBots)
            {
                if (b.Team == TeamSide.Hostile && enemyTemplate == null)
                    enemyTemplate = b;
                else if (b.Team == TeamSide.Swat)
                    Object.DestroyImmediate(b.gameObject);
            }

            Vector3[] enemySpawns = {
                // Sector 1: 3 Outpost Guards
                new Vector3(-7f, 0f, -90f), new Vector3(8f, 0f, -78f), new Vector3(0f, 0f, -66f),
                // Sector 2: 4 Warehouse Guards
                new Vector3(-10f, 0f, -34f), new Vector3(10f, 0f, -24f), new Vector3(-6f, 0f, -6f), new Vector3(8f, 0f, 4f),
                // Sector 3: 5 Quarantine Zombies
                new Vector3(-7f, 0f, 30f), new Vector3(7f, 0f, 38f), new Vector3(0f, 0f, 48f), new Vector3(-8f, 0f, 60f), new Vector3(8f, 0f, 66f),
                // Sector 4: 2 Guards + 2 Zombies + 1 Giant Mutant Boss
                new Vector3(-10f, 0f, 92f), new Vector3(10f, 0f, 94f), new Vector3(-6f, 0f, 102f), new Vector3(6f, 0f, 102f), new Vector3(0f, 0f, 110f)
            };

            if (enemyTemplate != null)
            {
                var allHostiles = new System.Collections.Generic.List<SoldierBot>();
                foreach (var b in Object.FindObjectsByType<SoldierBot>(FindObjectsSortMode.None))
                    if (b != null) allHostiles.Add(b);

                while (allHostiles.Count < enemySpawns.Length)
                {
                    SoldierBot clone = Object.Instantiate(enemyTemplate);
                    clone.name = $"StoryEnemy_{allHostiles.Count + 1}";
                    allHostiles.Add(clone);
                }
                for (int i = enemySpawns.Length; i < allHostiles.Count; i++)
                    Object.DestroyImmediate(allHostiles[i].gameObject);

                for (int i = 0; i < enemySpawns.Length; i++)
                {
                    SoldierBot eb = allHostiles[i];
                    eb.gameObject.name = i == enemySpawns.Length - 1 ? "StoryBoss_Mutant"
                        : (i >= 7 && i <= 11) || i == 14 || i == 15 ? $"StoryZombie_{i}" : $"StoryGuard_{i}";
                    eb.transform.position = enemySpawns[i];
                    eb.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                }
            }

            // Story Title Camera view looking straight down the fortified corridor
            GameObject orbitCam = GameObject.Find("TitleOrbitCam");
            if (orbitCam != null)
            {
                orbitCam.transform.position = new Vector3(0f, 14f, -124f);
                orbitCam.transform.LookAt(new Vector3(0f, 2f, -40f));
            }

            // Waypoints near Player start so bots stay crisp
            GameObject wpRoot = GameObject.Find("Waypoints");
            if (wpRoot != null)
            {
                Vector3[] wps = {
                    new Vector3(0f, 0f, -80f), new Vector3(0f, 0f, -14f), new Vector3(0f, 0f, 48f), new Vector3(0f, 0f, 102f)
                };
                for (int i = 0; i < wps.Length && i < wpRoot.transform.childCount; i++)
                    wpRoot.transform.GetChild(i).position = wps[i];
            }

            EditorSceneManager.SaveScene(scene, storyPath);
            BuildSecretLabCoreScene();
            EditorSceneManager.OpenScene(depotPath, OpenSceneMode.Single);
        }

        [MenuItem("StrikeZone/Build Secret Lab Core Scene Only")]
        public static void BuildSecretLabCoreScene()
        {
            string depotPath = "Assets/Scenes/ArenaDepot.unity";
            string labPath = "Assets/Scenes/SecretLabCore.unity";
            if (!File.Exists(depotPath))
            {
                Debug.LogError("[MapAndLobbyBuilder] Missing ArenaDepot.unity!");
                return;
            }

            File.Copy(depotPath, labPath, true);
            AssetDatabase.ImportAsset(labPath);
            Scene scene = EditorSceneManager.OpenScene(labPath, OpenSceneMode.Single);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.24f, 0.42f, 0.48f);
            RenderSettings.ambientEquatorColor = new Color(0.32f, 0.16f, 0.20f);
            RenderSettings.ambientGroundColor = new Color(0.14f, 0.18f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.08f, 0.18f, 0.20f);
            RenderSettings.fogDensity = 0.0085f;

            Light sun = Object.FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.color = new Color(0.75f, 0.90f, 1.0f);
                sun.intensity = 1.15f;
                sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            }

            GameObject oldGeo = GameObject.Find("ArenaGeometry");
            if (oldGeo != null) Object.DestroyImmediate(oldGeo);

            GameObject arena = new GameObject("ArenaGeometry");
            Directory.CreateDirectory("Assets/Materials/Lab");

            Material labFloorMat = MakeSavedMat("Assets/Materials/Lab/LabFloor.mat", new Color(0.12f, 0.15f, 0.18f), 0.35f, 0.65f);
            Material labWallMat = MakeSavedMat("Assets/Materials/Lab/LabWall.mat", new Color(0.18f, 0.21f, 0.26f), 0.55f, 0.45f);
            Material serverMat = MakeSavedMat("Assets/Materials/Lab/LabServer.mat", new Color(0.09f, 0.11f, 0.14f), 0.65f, 0.55f);
            Material cyanGlowMat = MakeSavedMat("Assets/Materials/Lab/LabCyanGlow.mat", new Color(0.10f, 0.88f, 0.96f), 0.1f, 0.9f);
            cyanGlowMat.EnableKeyword("_EMISSION");
            cyanGlowMat.SetColor("_EmissionColor", new Color(0.10f, 1.0f, 1.15f) * 2.1f);
            Material bioTubeMat = MakeSavedMat("Assets/Materials/Lab/LabBioTube.mat", new Color(0.16f, 0.92f, 0.48f), 0.1f, 0.95f);
            bioTubeMat.EnableKeyword("_EMISSION");
            bioTubeMat.SetColor("_EmissionColor", new Color(0.14f, 0.95f, 0.42f) * 1.9f);
            Material redAlarmMat = MakeSavedMat("Assets/Materials/Lab/LabRedAlarm.mat", new Color(0.95f, 0.18f, 0.14f), 0.1f, 0.7f);
            redAlarmMat.EnableKeyword("_EMISSION");
            redAlarmMat.SetColor("_EmissionColor", new Color(1.2f, 0.18f, 0.14f) * 1.8f);
            Material hazardMat = MakeSavedMat("Assets/Materials/Lab/LabHazard.mat", new Color(0.92f, 0.72f, 0.12f), 0.1f, 0.4f);

            // 96m x 96m Underground Bio-Lab Floor + Ceiling Framework
            SpawnBlock(arena.transform, "LabFloor", new Vector3(0f, -0.5f, 0f), new Vector3(96f, 1f, 96f), labFloorMat);
            SpawnBlock(arena.transform, "WalkwayNS", new Vector3(0f, 0.02f, 0f), new Vector3(8f, 0.04f, 88f), hazardMat);
            SpawnBlock(arena.transform, "WalkwayNS_Core", new Vector3(0f, 0.03f, 0f), new Vector3(6.4f, 0.04f, 88f), serverMat);
            SpawnBlock(arena.transform, "WalkwayEW", new Vector3(0f, 0.02f, 0f), new Vector3(88f, 0.04f, 8f), hazardMat);
            SpawnBlock(arena.transform, "WalkwayEW_Core", new Vector3(0f, 0.03f, 0f), new Vector3(88f, 0.04f, 6.4f), serverMat);

            // Central Antidote Lab Core Platform
            SpawnBlock(arena.transform, "CoreAltarRim", new Vector3(0f, 0.08f, 0f), new Vector3(13f, 0.16f, 13f), cyanGlowMat);
            SpawnBlock(arena.transform, "CoreAltarDeck", new Vector3(0f, 0.18f, 0f), new Vector3(11.4f, 0.16f, 11.4f), labWallMat);
            SpawnBlock(arena.transform, "CorePedestal", new Vector3(0f, 0.55f, 0f), new Vector3(2.4f, 0.9f, 2.4f), serverMat);
            SpawnBlock(arena.transform, "CoreHaloN", new Vector3(0f, 7.6f, 6.2f), new Vector3(12f, 0.35f, 0.6f), cyanGlowMat);
            SpawnBlock(arena.transform, "CoreHaloS", new Vector3(0f, 7.6f, -6.2f), new Vector3(12f, 0.35f, 0.6f), cyanGlowMat);

            // Lab Extraction Rim for Story Antidote pad reuse
            GameObject extPad = new GameObject("StoryExtractionPad");
            extPad.transform.SetParent(arena.transform, false);
            extPad.transform.position = Vector3.zero;
            GameObject extRim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            extRim.name = "ExtractionRim";
            Object.DestroyImmediate(extRim.GetComponent<Collider>());
            extRim.transform.SetParent(extPad.transform, false);
            extRim.transform.localPosition = new Vector3(0f, 0.28f, 0f);
            extRim.transform.localScale = new Vector3(8.2f, 0.06f, 8.2f);
            extRim.GetComponent<Renderer>().sharedMaterial = cyanGlowMat;

            // Enclosed Laboratory Fortress Walls with Glowing Telemetry Strips & Roof Trusses
            SpawnBlock(arena.transform, "LabWallN", new Vector3(0f, 6f, 47f), new Vector3(96f, 12f, 2.4f), labWallMat);
            SpawnBlock(arena.transform, "LabWallS", new Vector3(0f, 6f, -47f), new Vector3(96f, 12f, 2.4f), labWallMat);
            SpawnBlock(arena.transform, "LabWallE", new Vector3(47f, 6f, 0f), new Vector3(2.4f, 12f, 96f), labWallMat);
            SpawnBlock(arena.transform, "LabWallW", new Vector3(-47f, 6f, 0f), new Vector3(2.4f, 12f, 96f), labWallMat);
            SpawnBlock(arena.transform, "AlarmStripN", new Vector3(0f, 9.2f, 45.6f), new Vector3(88f, 0.35f, 0.25f), redAlarmMat);
            SpawnBlock(arena.transform, "AlarmStripS", new Vector3(0f, 9.2f, -45.6f), new Vector3(88f, 0.35f, 0.25f), redAlarmMat);
            SpawnBlock(arena.transform, "AlarmStripE", new Vector3(45.6f, 9.2f, 0f), new Vector3(0.25f, 0.35f, 88f), redAlarmMat);
            SpawnBlock(arena.transform, "AlarmStripW", new Vector3(-45.6f, 9.2f, 0f), new Vector3(0.25f, 0.35f, 88f), redAlarmMat);

            for (int z = -32; z <= 32; z += 16)
            {
                SpawnBlock(arena.transform, $"RoofBeam_{z}", new Vector3(0f, 11.4f, z), new Vector3(92f, 1.0f, 1.4f), serverMat);
                SpawnBlock(arena.transform, $"RoofLight_{z}", new Vector3(0f, 10.8f, z), new Vector3(36f, 0.22f, 0.5f), z == 0 ? redAlarmMat : cyanGlowMat);
            }

            // 8 Bio-Containment Specimen Tubes around Core Lab
            Vector3[] tubeSpots = {
                new Vector3(-16f, 0f, -16f), new Vector3(16f, 0f, -16f),
                new Vector3(-16f, 0f, 16f), new Vector3(16f, 0f, 16f),
                new Vector3(-28f, 0f, -8f), new Vector3(28f, 0f, -8f),
                new Vector3(-28f, 0f, 8f), new Vector3(28f, 0f, 8f)
            };
            for (int i = 0; i < tubeSpots.Length; i++)
                BuildBioContainmentPod(arena.transform, $"BioPod_{i + 1}", tubeSpots[i], serverMat, bioTubeMat, i % 2 == 0 ? cyanGlowMat : redAlarmMat);

            // 4 Server & Cryo Vault Bays
            Vector3[] serverSpots = {
                new Vector3(-30f, 0f, -28f), new Vector3(30f, 0f, -28f),
                new Vector3(-30f, 0f, 28f), new Vector3(30f, 0f, 28f)
            };
            for (int i = 0; i < serverSpots.Length; i++)
            {
                Vector3 p = serverSpots[i];
                SpawnBlock(arena.transform, $"ServerBankA_{i}", p + new Vector3(-3f, 2.1f, 0f), new Vector3(2.4f, 4.2f, 6.2f), serverMat);
                SpawnBlock(arena.transform, $"ServerBankB_{i}", p + new Vector3(3f, 2.1f, 0f), new Vector3(2.4f, 4.2f, 6.2f), serverMat);
                SpawnBlock(arena.transform, $"ServerGlow_{i}", p + new Vector3(-1.7f, 2.5f, 0f), new Vector3(0.15f, 2.8f, 4.8f), cyanGlowMat);
            }

            // Lab Cover Barricades & Crates
            GameObject barricadePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/ConcreteBarricadeCover.prefab");
            GameObject blockPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/ConcreteBlockCover.prefab");
            GameObject cratePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/MilitaryCrateCover.prefab");

            Vector3[] labCover = {
                new Vector3(0f, 0f, -22f), new Vector3(-9f, 0f, -12f), new Vector3(9f, 0f, -12f),
                new Vector3(0f, 0f, 22f), new Vector3(-9f, 0f, 12f), new Vector3(9f, 0f, 12f),
                new Vector3(-20f, 0f, 0f), new Vector3(20f, 0f, 0f)
            };
            foreach (var c in labCover) PlaceProp(barricadePf, arena.transform, c, 0f);
            PlaceProp(cratePf, arena.transform, new Vector3(-12f, 0f, -28f), 25f);
            PlaceProp(cratePf, arena.transform, new Vector3(12f, 0f, -28f), -25f);
            PlaceProp(blockPf, arena.transform, new Vector3(-12f, 0f, 28f), 15f);
            PlaceProp(blockPf, arena.transform, new Vector3(12f, 0f, 28f), -15f);

            // Bake NavMesh over Lab floor
            var nav = arena.AddComponent<NavMeshSurface>();
            nav.collectObjects = CollectObjects.All;
            nav.BuildNavMesh();

            // Place Player & Squad / Hostiles
            var player = Object.FindFirstObjectByType<PlayerFPSController>();
            if (player != null)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = new Vector3(0f, 0.1f, -36f);
                player.transform.rotation = Quaternion.identity;
                if (cc != null) cc.enabled = true;
            }

            SoldierBot[] bots = Object.FindObjectsByType<SoldierBot>(FindObjectsSortMode.None);
            Vector3[] swatSpawns = { new Vector3(-5f, 0f, -35f), new Vector3(5f, 0f, -35f), new Vector3(-8f, 0f, -31f), new Vector3(8f, 0f, -31f) };
            Vector3[] hostileSpawns = { new Vector3(-6f, 0f, 34f), new Vector3(6f, 0f, 34f), new Vector3(-14f, 0f, 24f), new Vector3(14f, 0f, 24f), new Vector3(0f, 0f, 36f) };
            int si = 0, hi = 0;
            foreach (var b in bots)
            {
                if (b.Team == TeamSide.Swat)
                    b.transform.position = swatSpawns[si++ % swatSpawns.Length];
                else
                {
                    b.transform.position = hostileSpawns[hi++ % hostileSpawns.Length];
                    b.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                }
            }

            GameObject wpRoot = GameObject.Find("Waypoints");
            if (wpRoot != null)
            {
                Vector3[] labWps = {
                    new Vector3(-18f, 0f, -18f), new Vector3(18f, 0f, -18f), new Vector3(-18f, 0f, 18f), new Vector3(18f, 0f, 18f),
                    new Vector3(0f, 0f, 28f), new Vector3(-28f, 0f, 0f), new Vector3(28f, 0f, 0f), new Vector3(0f, 0f, -16f)
                };
                for (int i = 0; i < labWps.Length && i < wpRoot.transform.childCount; i++)
                    wpRoot.transform.GetChild(i).position = labWps[i];
            }

            GameObject orbitCam = GameObject.Find("TitleOrbitCam");
            if (orbitCam != null)
            {
                orbitCam.transform.position = new Vector3(-22f, 11f, -28f);
                orbitCam.transform.LookAt(new Vector3(0f, 2.2f, 0f));
            }

            EditorSceneManager.SaveScene(scene, labPath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/ArenaDepot.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/DesertOutpost.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/MegaOutpost.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/StoryCampaign.unity", true),
                new EditorBuildSettingsScene(labPath, true)
            };
        }

        private static void BuildBioContainmentPod(Transform parent, string name, Vector3 pos, Material frameMat, Material fluidMat, Material trimMat)
        {
            GameObject pod = new GameObject(name);
            pod.transform.SetParent(parent, false);
            pod.transform.position = pos;

            SpawnBlock(pod.transform, "Base", pos + new Vector3(0f, 0.45f, 0f), new Vector3(2.8f, 0.9f, 2.8f), frameMat);
            SpawnBlock(pod.transform, "Cap", pos + new Vector3(0f, 5.1f, 0f), new Vector3(2.8f, 0.7f, 2.8f), frameMat);
            SpawnBlock(pod.transform, "Trim", pos + new Vector3(0f, 0.96f, 0f), new Vector3(2.9f, 0.14f, 2.9f), trimMat);

            GameObject tube = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tube.name = "BioCoreTube";
            tube.transform.SetParent(pod.transform, false);
            tube.transform.position = pos + new Vector3(0f, 2.85f, 0f);
            tube.transform.localScale = new Vector3(1.85f, 1.95f, 1.85f);
            tube.isStatic = true;
            tube.GetComponent<Renderer>().sharedMaterial = fluidMat;
        }

        private static void CreateStoryPickup(Transform parent, string name, PickupType type, Vector3 pos)
        {
            var p = new GameObject(name).AddComponent<PickupItem>();
            p.transform.SetParent(parent);
            p.transform.position = pos;
            p.pickupType = type;
        }

        [MenuItem("StrikeZone/Generate Lobby Preview Thumbnails")]
        public static void GenerateLobbyThumbnails()
        {
            string outDir = "Assets/Resources/LobbyUI";
            Directory.CreateDirectory(outDir);

            // 1. Capture live 3D arena thumbnails for all 4 Maps + Story Bunker
            CaptureSceneThumb("Assets/Scenes/ArenaDepot.unity", Path.Combine(outDir, "Map_0.png"), new Vector3(-14f, 9.5f, -15f), new Vector3(2f, 1.5f, 4f));
            CaptureSceneThumb("Assets/Scenes/DesertOutpost.unity", Path.Combine(outDir, "Map_1.png"), new Vector3(-24f, 15f, -32f), new Vector3(0f, 1.5f, 0f));
            CaptureSceneThumb("Assets/Scenes/MegaOutpost.unity", Path.Combine(outDir, "Map_2.png"), new Vector3(-42f, 28f, -68f), new Vector3(0f, 2f, 0f));
            CaptureSceneThumb("Assets/Scenes/SecretLabCore.unity", Path.Combine(outDir, "Map_3.png"), new Vector3(-22f, 11f, -26f), new Vector3(0f, 2f, 0f));
            CaptureSceneThumb("Assets/Scenes/StoryCampaign.unity", Path.Combine(outDir, "Map_Story.png"), new Vector3(0f, 12f, -118f), new Vector3(0f, 2.2f, -52f));

            // 2. Capture studio 3D weapon thumbnails using actual weapon prefabs & variants
            EditorSceneManager.OpenScene("Assets/Scenes/ArenaDepot.unity", OpenSceneMode.Single);
            RenderWeaponThumb("hk416", Path.Combine(outDir, "Wep_HK416.png"));
            RenderWeaponThumb("ak_heavy", Path.Combine(outDir, "Wep_AK47.png"));
            RenderWeaponThumb("smg_mp", Path.Combine(outDir, "Wep_SMG.png"));
            RenderWeaponThumb("awp_sniper", Path.Combine(outDir, "Wep_AWP.png"));
            RenderWeaponThumb("shotgun_m870", Path.Combine(outDir, "Wep_Shotgun.png"));
            RenderWeaponThumb("m1911", Path.Combine(outDir, "Wep_M1911.png"));
            RenderWeaponThumb("deagle_gold", Path.Combine(outDir, "Wep_Deagle.png"));

            AssetDatabase.Refresh();
            string[] allFiles = Directory.GetFiles(outDir, "*.png");
            foreach (string f in allFiles)
            {
                string ap = f.Replace("\\", "/");
                var imp = AssetImporter.GetAtPath(ap) as TextureImporter;
                if (imp != null)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.alphaIsTransparency = true;
                    imp.mipmapEnabled = false;
                    imp.SaveAndReimport();
                }
            }
            Debug.Log($"[MapAndLobbyBuilder] Generated and imported {allFiles.Length} LobbyUI sprites.");
        }

        private static void CaptureSceneThumb(string scenePath, string outPng, Vector3 camPos, Vector3 lookAt)
        {
            if (!File.Exists(scenePath)) return;
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameObject camObj = new GameObject("TempThumbCam");
            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.farClipPlane = 400f;
            cam.transform.position = camPos;
            cam.transform.LookAt(lookAt);
            RenderToPng(cam, 512, 288, outPng, false);
            Object.DestroyImmediate(camObj);
        }

        private static void RenderWeaponThumb(string weaponId, string outPng)
        {
            bool isPistol = weaponId == "m1911" || weaponId == "deagle_gold";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                isPistol ? "Assets/Prefabs/Weapons/Pistol_M1911_FPS.prefab" : "Assets/Prefabs/Weapons/Rifle_HK416_FPS.prefab");
            if (prefab == null) return;

            GameObject studio = new GameObject("TempWeaponStudio");
            studio.transform.position = new Vector3(0f, 500f, 0f);

            GameObject wep = Object.Instantiate(prefab, studio.transform);
            wep.transform.localPosition = Vector3.zero;
            wep.transform.localRotation = isPistol ? Quaternion.Euler(0f, -72f, 6f) : Quaternion.Euler(4f, 18f, -4f);

            if (weaponId == "ak_heavy")
            {
                TintObj(wep, Palette.WeaponDarkSteel);
                AddStudioPart(wep.transform, PrimitiveType.Cube, new Vector3(-0.105f, -0.008f, -0.005f), new Vector3(0.110f, 0.036f, 0.018f), Vector3.zero, Palette.WoodStock);
                AddStudioPart(wep.transform, PrimitiveType.Cube, new Vector3(0.155f, 0.008f, -0.005f), new Vector3(0.115f, 0.024f, 0.019f), Vector3.zero, Palette.WoodStock);
                AddStudioPart(wep.transform, PrimitiveType.Cube, new Vector3(0.068f, -0.058f, -0.005f), new Vector3(0.026f, 0.092f, 0.014f), new Vector3(0f, 0f, 18f), Palette.WeaponGold);
            }
            else if (weaponId == "smg_mp")
            {
                TintObj(wep, Palette.WeaponOlive);
                wep.transform.localScale = new Vector3(0.80f, 0.96f, 1f);
                AddStudioPart(wep.transform, PrimitiveType.Cylinder, new Vector3(0.335f, 0.016f, -0.005f), new Vector3(0.017f, 0.045f, 0.017f), new Vector3(0f, 0f, 90f), Palette.WeaponSuppressor);
            }
            else if (weaponId == "awp_sniper")
            {
                TintObj(wep, Palette.WeaponOlive);
                wep.transform.localScale = new Vector3(1.12f, 1.04f, 1f);
                AddStudioPart(wep.transform, PrimitiveType.Cylinder, new Vector3(0.360f, 0.016f, -0.005f), new Vector3(0.010f, 0.075f, 0.010f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel);
                AddStudioPart(wep.transform, PrimitiveType.Cylinder, new Vector3(0.035f, 0.062f, -0.005f), new Vector3(0.016f, 0.065f, 0.016f), new Vector3(0f, 0f, 90f), Palette.Shadow);
                AddStudioPart(wep.transform, PrimitiveType.Cube, new Vector3(0.000f, 0.048f, -0.005f), new Vector3(0.012f, 0.018f, 0.014f), Vector3.zero, Palette.WeaponOlive);
                AddStudioPart(wep.transform, PrimitiveType.Cube, new Vector3(0.070f, 0.048f, -0.005f), new Vector3(0.012f, 0.018f, 0.014f), Vector3.zero, Palette.WeaponOlive);
            }
            else if (weaponId == "shotgun_m870")
            {
                foreach (Renderer r in wep.GetComponentsInChildren<Renderer>(true))
                    r.enabled = false;
                wep.transform.localScale = new Vector3(1.05f, 1.08f, 1.08f);
                AddStudioPart(wep.transform, PrimitiveType.Cube, new Vector3(0.015f, 0.018f, -0.005f), new Vector3(0.145f, 0.048f, 0.030f), Vector3.zero, Palette.WeaponDarkSteel);
                AddStudioPart(wep.transform, PrimitiveType.Cube, new Vector3(0.025f, 0.024f, 0.010f), new Vector3(0.044f, 0.016f, 0.004f), Vector3.zero, Palette.TextMuted);
                AddStudioPart(wep.transform, PrimitiveType.Cube, new Vector3(-0.125f, -0.004f, -0.005f), new Vector3(0.145f, 0.040f, 0.024f), new Vector3(0f, 0f, 12f), Palette.WoodStock);
                AddStudioPart(wep.transform, PrimitiveType.Cube, new Vector3(-0.194f, -0.018f, -0.005f), new Vector3(0.014f, 0.052f, 0.026f), new Vector3(0f, 0f, 12f), Palette.Shadow);
                AddStudioPart(wep.transform, PrimitiveType.Cube, new Vector3(-0.048f, -0.026f, -0.005f), new Vector3(0.028f, 0.062f, 0.022f), new Vector3(0f, 0f, 26f), Palette.WoodStock);
                AddStudioPart(wep.transform, PrimitiveType.Cube, new Vector3(-0.015f, -0.016f, -0.005f), new Vector3(0.036f, 0.020f, 0.010f), Vector3.zero, Palette.Shadow);
                AddStudioPart(wep.transform, PrimitiveType.Cylinder, new Vector3(0.245f, 0.032f, -0.005f), new Vector3(0.017f, 0.175f, 0.017f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel);
                AddStudioPart(wep.transform, PrimitiveType.Cylinder, new Vector3(0.215f, 0.011f, -0.005f), new Vector3(0.015f, 0.145f, 0.015f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel);
                AddStudioPart(wep.transform, PrimitiveType.Cube, new Vector3(0.340f, 0.022f, -0.005f), new Vector3(0.016f, 0.034f, 0.020f), Vector3.zero, Palette.Shadow);
                AddStudioPart(wep.transform, PrimitiveType.Sphere, new Vector3(0.410f, 0.043f, -0.005f), new Vector3(0.007f, 0.007f, 0.007f), Vector3.zero, Palette.Accent);
                AddStudioPart(wep.transform, PrimitiveType.Cylinder, new Vector3(0.180f, 0.008f, -0.005f), new Vector3(0.028f, 0.068f, 0.028f), new Vector3(0f, 0f, 90f), Palette.WoodStock);
                for (int r = 0; r < 4; r++)
                    AddStudioPart(wep.transform, PrimitiveType.Cylinder, new Vector3(0.138f + r * 0.026f, 0.008f, -0.005f), new Vector3(0.030f, 0.005f, 0.030f), new Vector3(0f, 0f, 90f), Palette.Shadow);
                for (int s = 0; s < 4; s++)
                {
                    AddStudioPart(wep.transform, PrimitiveType.Cylinder, new Vector3(-0.012f + s * 0.016f, 0.018f, -0.021f), new Vector3(0.009f, 0.012f, 0.009f), Vector3.zero, Palette.DangerRed);
                    AddStudioPart(wep.transform, PrimitiveType.Cylinder, new Vector3(-0.012f + s * 0.016f, 0.007f, -0.021f), new Vector3(0.010f, 0.003f, 0.010f), Vector3.zero, Palette.WeaponGold);
                }
            }
            else if (weaponId == "deagle_gold")
            {
                TintObj(wep, Palette.WeaponGold);
                AddStudioPart(wep.transform, PrimitiveType.Cube, new Vector3(0f, 0.082f, 0.145f), new Vector3(0.020f, 0.026f, 0.115f), Vector3.zero, Palette.WeaponGold);
                AddStudioPart(wep.transform, PrimitiveType.Cube, new Vector3(0f, 0.122f, 0.090f), new Vector3(0.015f, 0.008f, 0.185f), Vector3.zero, Palette.WeaponDarkSteel);
            }

            // Compute fitted bounds center so weapon fills the frame cleanly
            Bounds b = new Bounds(wep.transform.position, Vector3.zero);
            bool hasBounds = false;
            foreach (Renderer r in wep.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled) continue;
                if (!hasBounds) { b = r.bounds; hasBounds = true; }
                else b.Encapsulate(r.bounds);
            }

            GameObject lightObj = new GameObject("StudioKeyLight");
            lightObj.transform.SetParent(studio.transform);
            lightObj.transform.position = b.center + new Vector3(0.8f, 1.0f, -1.2f);
            Light kl = lightObj.AddComponent<Light>();
            kl.type = LightType.Point;
            kl.intensity = 4.2f;
            kl.range = 10f;
            kl.color = new Color(1f, 0.97f, 0.90f);

            GameObject rimObj = new GameObject("StudioRimLight");
            rimObj.transform.SetParent(studio.transform);
            rimObj.transform.position = b.center + new Vector3(-0.7f, 0.6f, 1.0f);
            Light rl = rimObj.AddComponent<Light>();
            rl.type = LightType.Point;
            rl.intensity = 3.0f;
            rl.range = 10f;
            rl.color = new Color(0.55f, 0.80f, 1f);

            GameObject camObj = new GameObject("StudioCam");
            camObj.transform.SetParent(studio.transform);
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.orthographic = true;
            float extent = Mathf.Max(b.extents.x, b.extents.z, b.extents.y * 1.9f);
            cam.orthographicSize = extent * 0.72f;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 20f;
            camObj.transform.position = b.center + new Vector3(0f, 0.04f, -2.5f);
            camObj.transform.LookAt(b.center);

            RenderToPng(cam, 512, 256, outPng, true);
            Object.DestroyImmediate(studio);
        }

        private static void RenderToPng(Camera cam, int width, int height, string outPng, bool transparent)
        {
            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            cam.Render();

            Texture2D tex = new Texture2D(width, height, transparent ? TextureFormat.RGBA32 : TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            File.WriteAllBytes(outPng, tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = prev;
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }

        private static void AddStudioPart(Transform parent, PrimitiveType shape, Vector3 localPos, Vector3 localScale, Vector3 localEuler, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(shape);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.55f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.5f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void TintObj(GameObject root, Color tint)
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                Material m = new Material(r.sharedMaterial);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
                if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
                r.sharedMaterial = m;
            }
        }

        private static void BuildOpenHangar(Transform parent, string name, Vector3 center, Material wallMat, Material roofMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = center;
            // Side walls leaving North & South openings wide open
            SpawnBlock(root.transform, "SideL", center + new Vector3(-9.5f, 3.2f, 0f), new Vector3(1.2f, 6.4f, 24f), wallMat);
            SpawnBlock(root.transform, "SideR", center + new Vector3(9.5f, 3.2f, 0f), new Vector3(1.2f, 6.4f, 24f), wallMat);
            SpawnBlock(root.transform, "Roof", center + new Vector3(0f, 6.6f, 0f), new Vector3(21f, 0.7f, 25f), roofMat);
        }

        private static void BuildWatchtower(Transform parent, string name, Vector3 pos, Material concMat, Material steelMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            SpawnBlock(root.transform, "Deck", pos + new Vector3(0f, 1.9f, 0f), new Vector3(10f, 3.8f, 10f), concMat);
            SpawnBlock(root.transform, "ParapetN", pos + new Vector3(0f, 4.35f, 4.6f), new Vector3(10f, 1.1f, 0.6f), steelMat);
            SpawnBlock(root.transform, "ParapetS", pos + new Vector3(0f, 4.35f, -4.6f), new Vector3(10f, 1.1f, 0.6f), steelMat);
            SpawnSlope(root.transform, "RampW", pos + new Vector3(-8.8f, 1.85f, 0f), new Vector3(9.5f, 0.45f, 4.2f), new Vector3(0f, 0f, 23f), concMat);
            SpawnSlope(root.transform, "RampE", pos + new Vector3(8.8f, 1.85f, 0f), new Vector3(9.5f, 0.45f, 4.2f), new Vector3(0f, 0f, -23f), concMat);
        }

        private static void BuildSpawnBunker(Transform parent, string name, Vector3 pos, Material mat)
        {
            SpawnBlock(parent, name + "_L", pos + new Vector3(-11f, 1.6f, 0f), new Vector3(10f, 3.2f, 2f), mat);
            SpawnBlock(parent, name + "_R", pos + new Vector3(11f, 1.6f, 0f), new Vector3(10f, 3.2f, 2f), mat);
            SpawnBlock(parent, name + "_Cover", pos, new Vector3(6f, 1.4f, 1.8f), mat);
        }

        private static Material MakeSavedMat(string assetPath, Color color, float metallic, float smoothness)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                AssetDatabase.CreateAsset(m, assetPath);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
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

        private static void SpawnSlope(Transform parent, string name, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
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
