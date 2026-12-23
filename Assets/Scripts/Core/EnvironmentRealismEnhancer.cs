using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StrikeZone
{
    /// <summary>
    /// Upgrades static flat-colored arenas at load time into textured PBR environments with curved Quonset hangar roofs,
    /// 360-degree mountain horizon ridges, drifting sky clouds, fuel silos, sculpted boulders, sandbag bunkers,
    /// spinning radar dishes, and blinking warning beacons so worlds feel alive rather than boxy/static.
    /// </summary>
    public static class EnvironmentRealismEnhancer
    {
        private class EnvAnimator : MonoBehaviour
        {
            public readonly List<Transform> radars = new List<Transform>();
            public Transform cloudDome;
            public readonly List<Light> beacons = new List<Light>();

            private void Update()
            {
                float dt = Time.deltaTime;
                for (int i = 0; i < radars.Count; i++)
                    if (radars[i] != null) radars[i].Rotate(Vector3.up, 28f * dt, Space.World);

                if (cloudDome != null)
                    cloudDome.Rotate(Vector3.up, 0.45f * dt, Space.World);

                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 3.4f);
                for (int i = 0; i < beacons.Count; i++)
                {
                    if (beacons[i] != null)
                        beacons[i].intensity = Mathf.Lerp(0.35f, 3.2f, pulse * pulse);
                }
            }
        }

        public static void EnhanceScene(Scene scene)
        {
            if (GameObject.Find("StrikeZone_EnvRealism") != null) return;

            GameObject root = new GameObject("StrikeZone_EnvRealism");
            EnvAnimator anim = root.AddComponent<EnvAnimator>();

            string sName = scene.name;
            bool isMega = sName == "MegaOutpost";
            bool isDesert = sName == "DesertOutpost";
            bool isLab = sName == "SecretLabCore";
            bool isStory = sName == "StoryCampaign";
            bool isStronghold = sName == "TacticalStronghold";
            bool isHouse = sName == "TacticalHouse";
            bool isIndustrial = sName == "IndustrialDistrict" || sName == "FactoryYard" || sName == "PubgVillage" || sName == "CountryHouse";

            if (!isIndustrial)
                ApplyPbrSurfaceTextures(isMega, isDesert, isLab, isStory || isStronghold || isHouse);

            if (isMega)
            {
                UpgradeHangarsToQuonset(root.transform, anim);
                BuildHorizonMountains(root.transform, 138f, 225f, 320f, 48f, new Color(0.56f, 0.50f, 0.44f));
                BuildDriftingCloudLayer(root.transform, anim, 72f);
                AddFuelDepotCluster(root.transform, new Vector3(-92f, 0f, -88f));
                AddFuelDepotCluster(root.transform, new Vector3(92f, 0f, 88f));
                AddTowerRadars(root.transform, anim, new[]
                {
                    new Vector3(-56f, 4.4f, 52f),
                    new Vector3(56f, 4.4f, -52f)
                });
                ScatterOuterRocksAndSandbags(root.transform, 96f, 28);
            }
            else if (isDesert)
            {
                BuildHorizonMountains(root.transform, 64f, 128f, 210f, 34f, new Color(0.68f, 0.52f, 0.38f));
                BuildDriftingCloudLayer(root.transform, anim, 58f);
                AddFuelDepotCluster(root.transform, new Vector3(-37f, 0f, 37f));
                AddTowerRadars(root.transform, anim, new[]
                {
                    new Vector3(-34f, 3.2f, 0f),
                    new Vector3(34f, 3.2f, 0f)
                });
                ScatterOuterRocksAndSandbags(root.transform, 42f, 16);
            }
            else if (isStronghold)
            {
                BuildHorizonMountains(root.transform, 70f, 138f, 225f, 36f, new Color(0.50f, 0.47f, 0.43f));
                BuildDriftingCloudLayer(root.transform, anim, 62f);
                AddTowerRadars(root.transform, anim, new[]
                {
                    new Vector3(-25f, 7.1f, -12f),
                    new Vector3(25f, 7.1f, 12f)
                });
                ScatterOuterRocksAndSandbags(root.transform, 46f, 18);
            }
            else if (isHouse)
            {
                BuildHorizonMountains(root.transform, 72f, 138f, 225f, 34f, new Color(0.46f, 0.50f, 0.42f));
                BuildDriftingCloudLayer(root.transform, anim, 64f);
                ScatterOuterRocksAndSandbags(root.transform, 42f, 14);
            }
            else if (isIndustrial)
            {
                // IndustrialDistrict preserves its native coastal mountain skybox (Skybox_v5) and URP-converted textures cleanly
            }
            else if (!isLab && !isStory) // ArenaDepot
            {
                BuildHorizonMountains(root.transform, 55f, 110f, 185f, 26f, new Color(0.32f, 0.36f, 0.42f));
                BuildDriftingCloudLayer(root.transform, anim, 52f);
            }
        }

        private static void ApplyPbrSurfaceTextures(bool isMega, bool isDesert, bool isLab, bool isStory)
        {
            GameObject arenaGeo = GameObject.Find("ArenaGeometry");
            if (arenaGeo == null) return;

            foreach (MeshRenderer mr in arenaGeo.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr == null || IsInsideVehicleRoot(mr.transform)) continue;
                string n = mr.gameObject.name;
                Material mat = mr.sharedMaterial != null ? new Material(mr.sharedMaterial) : new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));

                Vector3 sz = mr.bounds.size;
                float spanX = Mathf.Max(2f, Mathf.Max(sz.x, sz.z));
                float spanY = Mathf.Max(2f, sz.y);

                if (n.Contains("Ground") || n.Contains("MegaEarth") || n.Contains("DesertGround"))
                {
                    Vector2 tile = new Vector2(spanX / 11f, Mathf.Max(2f, sz.z) / 11f);
                    Color c = isDesert ? new Color(0.80f, 0.68f, 0.50f) : (isMega ? new Color(0.60f, 0.54f, 0.46f) : new Color(0.45f, 0.46f, 0.48f));
                    ProceduralPbrTextures.ApplyToMaterial(mat, PbrSurfaceKind.DesertSand, tile, c, 0.03f, 0.14f, 0.72f);
                }
                else if (n.Contains("Runway") || n.Contains("Avenue") || n.Contains("MainLane") || n.Contains("Floor"))
                {
                    Vector2 tile = new Vector2(Mathf.Max(2f, sz.x) / 5.5f, Mathf.Max(2f, sz.z) / 5.5f);
                    Color c = isLab ? new Color(0.16f, 0.19f, 0.23f) : new Color(0.28f, 0.30f, 0.34f);
                    ProceduralPbrTextures.ApplyToMaterial(mat, isLab ? PbrSurfaceKind.Concrete : PbrSurfaceKind.Asphalt, tile, c, isLab ? 0.25f : 0.08f, isLab ? 0.52f : 0.24f, 1.15f);
                }
                else if (n.Contains("Deck") || n.Contains("Overwatch") || n.Contains("Ramp") || n.Contains("Bunker") || n.Contains("Road") || n.Contains("Side") || n.Contains("Concrete") || n.Contains("StoryFloor"))
                {
                    Vector2 tile = new Vector2(Mathf.Max(2f, sz.x) / 4.2f, Mathf.Max(2f, sz.z) / 4.2f);
                    Color c = isDesert ? new Color(0.68f, 0.64f, 0.58f) : new Color(0.60f, 0.59f, 0.56f);
                    ProceduralPbrTextures.ApplyToMaterial(mat, PbrSurfaceKind.Concrete, tile, c, 0.10f, 0.26f, 1.1f);
                }
                else if (n.Contains("Hangar") && n.Contains("Wall"))
                {
                    Vector2 tile = new Vector2(spanX / 4.5f, spanY / 2.8f);
                    ProceduralPbrTextures.ApplyToMaterial(mat, PbrSurfaceKind.Concrete, tile, new Color(0.58f, 0.56f, 0.52f), 0.08f, 0.22f, 1.0f);
                }
                else if (n.Contains("Wall") || n.Contains("Roof") || n.Contains("Hangar") || n.Contains("GateFlank"))
                {
                    Vector2 tile = new Vector2(spanX / 5f, spanY / 3.5f);
                    Color c = isLab ? new Color(0.22f, 0.26f, 0.32f) : (isDesert ? new Color(0.58f, 0.50f, 0.42f) : new Color(0.36f, 0.40f, 0.46f));
                    ProceduralPbrTextures.ApplyToMaterial(mat, PbrSurfaceKind.CorrugatedSteel, tile, c, 0.45f, 0.40f, 1.25f);
                }
                else
                {
                    continue;
                }

                // Soften flat box silhouettes with chamfered box mesh on freestanding structural blocks (bunkers, ramps untouched)
                if ((n.Contains("Cover") || n.Contains("Parapet")) && mr.GetComponent<MeshFilter>() != null)
                    mr.GetComponent<MeshFilter>().sharedMesh = ProceduralMeshFactory.GetChamferedBox();

                mr.sharedMaterial = mat;
            }
        }

        private static bool IsInsideVehicleRoot(Transform t)
        {
            while (t != null)
            {
                if (t.name.StartsWith("ArmoredSUV") || t.name.StartsWith("TacticalVehicle") || t.name.StartsWith("VillaHouse") || t.name.StartsWith("IndustrialWorld") || t.name.StartsWith("VillageHouses") || t.name.StartsWith("Jeep_") || t.name.StartsWith("Tree_") || t.name.StartsWith("Fence_") || t.name.StartsWith("Hill_"))
                    return true;
                t = t.parent;
            }
            return false;
        }

        private static void UpgradeHangarsToQuonset(Transform root, EnvAnimator anim)
        {
            string[] hangarNames = { "WestHangar", "EastHangar" };
            Material roofMat = ProceduralPbrTextures.CreatePbrMaterial(
                PbrSurfaceKind.CorrugatedSteel,
                new Vector2(6f, 6f),
                new Color(0.28f, 0.35f, 0.42f),
                0.62f,
                0.48f,
                1.4f);

            for (int i = 0; i < hangarNames.Length; i++)
            {
                GameObject hangar = GameObject.Find(hangarNames[i]);
                if (hangar == null) continue;
                Transform roof = hangar.transform.Find("Roof");
                if (roof == null) continue;

                MeshFilter mf = roof.GetComponent<MeshFilter>();
                MeshRenderer mr = roof.GetComponent<MeshRenderer>();
                if (mf != null && mr != null)
                {
                    Vector3 centerPos = roof.position;
                    roof.localScale = Vector3.one;
                    roof.position = new Vector3(centerPos.x, 6.25f, centerPos.z);
                    mf.sharedMesh = ProceduralMeshFactory.GetQuonsetArchRoof(21.6f, 3.6f, 25.4f);
                    mr.sharedMaterial = roofMat;

                    // Remove any oversized box collider or fit clean collider at roof ridge height
                    BoxCollider bc = roof.GetComponent<BoxCollider>();
                    if (bc != null)
                    {
                        bc.center = new Vector3(0f, 1.4f, 0f);
                        bc.size = new Vector3(21f, 3.2f, 25f);
                    }
                }

                // Warm overhead industrial hangar worklight pool
                GameObject lightObj = new GameObject($"{hangarNames[i]}_WorkLight");
                lightObj.transform.SetParent(root, false);
                lightObj.transform.position = new Vector3(hangar.transform.position.x, 7.6f, hangar.transform.position.z);
                Light l = lightObj.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1.0f, 0.84f, 0.62f);
                l.range = 24f;
                l.intensity = 2.6f;

                // Tactile stacked rounded sandbags at hangar side columns (pure decorative edge accent)
                Material bagMat = ProceduralPbrTextures.CreatePbrMaterial(
                    PbrSurfaceKind.SandbagFabric,
                    new Vector2(2f, 2f),
                    new Color(0.62f, 0.56f, 0.42f),
                    0.04f,
                    0.18f,
                    1.2f);
                PlaceSandbagStack(root, new Vector3(hangar.transform.position.x + (i == 0 ? 7.2f : -7.2f), 0f, 11.4f), bagMat);
                PlaceSandbagStack(root, new Vector3(hangar.transform.position.x + (i == 0 ? 7.2f : -7.2f), 0f, -11.4f), bagMat);
            }
        }

        private static void BuildHorizonMountains(Transform parent, float innerR, float ridgeR, float outerR, float peakH, Color rockTint)
        {
            GameObject mtn = new GameObject("HorizonMountains");
            mtn.transform.SetParent(parent, false);
            MeshFilter mf = mtn.AddComponent<MeshFilter>();
            mf.sharedMesh = ProceduralMeshFactory.GetMountainHorizonRing(innerR, ridgeR, outerR, peakH, 19);
            MeshRenderer mr = mtn.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ProceduralPbrTextures.CreatePbrMaterial(
                PbrSurfaceKind.DesertRock,
                new Vector2(18f, 3f),
                rockTint,
                0.04f,
                0.16f,
                1.5f);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void BuildDriftingCloudLayer(Transform parent, EnvAnimator anim, float altitude)
        {
            GameObject cloudRoot = new GameObject("DriftingCloudCanopy");
            cloudRoot.transform.SetParent(parent, false);
            anim.cloudDome = cloudRoot.transform;

            Shader cloudShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
            if (cloudShader == null) return;
            Material cloudMat = new Material(cloudShader);
            Color c = new Color(0.96f, 0.97f, 1.00f, 1f);
            cloudMat.color = c;
            if (cloudMat.HasProperty("_BaseColor")) cloudMat.SetColor("_BaseColor", c);
            if (cloudMat.HasProperty("_Metallic")) cloudMat.SetFloat("_Metallic", 0f);
            if (cloudMat.HasProperty("_Smoothness")) cloudMat.SetFloat("_Smoothness", 0.02f);
            cloudMat.EnableKeyword("_EMISSION");
            if (cloudMat.HasProperty("_EmissionColor")) cloudMat.SetColor("_EmissionColor", new Color(0.66f, 0.72f, 0.82f));

            for (int i = 0; i < 14; i++)
            {
                float ang = (i / 14f) * Mathf.PI * 2f;
                float dist = 215f + (i % 3) * 45f;
                GameObject cluster = new GameObject($"CloudCluster_{i}");
                cluster.transform.SetParent(cloudRoot.transform, false);
                cluster.transform.position = new Vector3(Mathf.Cos(ang) * dist, altitude + (i % 3) * 8f, Mathf.Sin(ang) * dist);
                cluster.transform.rotation = Quaternion.Euler(0f, ang * Mathf.Rad2Deg, 0f);

                for (int p = 0; p < 3; p++)
                {
                    GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    puff.name = $"Puff_{p}";
                    Object.Destroy(puff.GetComponent<Collider>());
                    puff.transform.SetParent(cluster.transform, false);
                    puff.transform.localPosition = new Vector3((p - 1) * 18f, (p == 1 ? 1.8f : 0f), (p % 2) * 5f);
                    puff.transform.localScale = new Vector3(44f - p * 4f, 4.2f, 22f);
                    var pr = puff.GetComponent<Renderer>();
                    pr.sharedMaterial = cloudMat;
                    pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    pr.receiveShadows = false;
                }
            }
        }

        private static void AddFuelDepotCluster(Transform parent, Vector3 pos)
        {
            GameObject depot = new GameObject("FuelSiloDepot");
            depot.transform.SetParent(parent, false);
            depot.transform.position = pos;

            Material steel = ProceduralPbrTextures.CreatePbrMaterial(
                PbrSurfaceKind.CorrugatedSteel, new Vector2(2f, 2f), new Color(0.54f, 0.56f, 0.58f), 0.55f, 0.45f);
            Material accent = ProceduralPbrTextures.CreatePbrMaterial(
                PbrSurfaceKind.GunMetal, new Vector2(1f, 1f), Palette.Accent, 0.35f, 0.4f);

            for (int i = 0; i < 2; i++)
            {
                float xOff = (i - 0.5f) * 5.2f;
                GameObject tank = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tank.transform.SetParent(depot.transform, false);
                tank.transform.localPosition = new Vector3(xOff, 3.2f, 0f);
                tank.transform.localScale = new Vector3(3.8f, 3.2f, 3.8f);
                tank.isStatic = true;
                tank.GetComponent<Renderer>().sharedMaterial = steel;

                GameObject dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(dome.GetComponent<Collider>());
                dome.transform.SetParent(depot.transform, false);
                dome.transform.localPosition = new Vector3(xOff, 6.2f, 0f);
                dome.transform.localScale = new Vector3(3.8f, 1.4f, 3.8f);
                dome.GetComponent<Renderer>().sharedMaterial = steel;

                GameObject band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.Destroy(band.GetComponent<Collider>());
                band.transform.SetParent(depot.transform, false);
                band.transform.localPosition = new Vector3(xOff, 4.8f, 0f);
                band.transform.localScale = new Vector3(3.9f, 0.25f, 3.9f);
                band.GetComponent<Renderer>().sharedMaterial = accent;
            }

            // Connecting overhead pipeline manifold
            GameObject pipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(pipe.GetComponent<Collider>());
            pipe.transform.SetParent(depot.transform, false);
            pipe.transform.localPosition = new Vector3(0f, 5.4f, 0f);
            pipe.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            pipe.transform.localScale = new Vector3(0.45f, 3.6f, 0.45f);
            pipe.GetComponent<Renderer>().sharedMaterial = accent;
        }

        private static void AddTowerRadars(Transform parent, EnvAnimator anim, Vector3[] towerTops)
        {
            Material steel = ProceduralPbrTextures.CreatePbrMaterial(
                PbrSurfaceKind.GunMetal, new Vector2(1f, 1f), new Color(0.28f, 0.34f, 0.40f), 0.72f, 0.55f);

            for (int i = 0; i < towerTops.Length; i++)
            {
                GameObject mast = new GameObject($"RadarMast_{i}");
                mast.transform.SetParent(parent, false);
                mast.transform.position = towerTops[i];

                GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.Destroy(pole.GetComponent<Collider>());
                pole.transform.SetParent(mast.transform, false);
                pole.transform.localPosition = new Vector3(0f, 2.4f, 0f);
                pole.transform.localScale = new Vector3(0.24f, 2.4f, 0.24f);
                pole.GetComponent<Renderer>().sharedMaterial = steel;

                GameObject spinHead = new GameObject("RadarDishSpinner");
                spinHead.transform.SetParent(mast.transform, false);
                spinHead.transform.localPosition = new Vector3(0f, 4.9f, 0f);

                GameObject dish = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.Destroy(dish.GetComponent<Collider>());
                dish.transform.SetParent(spinHead.transform, false);
                dish.transform.localRotation = Quaternion.Euler(65f, 0f, 0f);
                dish.transform.localScale = new Vector3(2.2f, 0.14f, 1.4f);
                dish.GetComponent<Renderer>().sharedMaterial = steel;
                anim.radars.Add(spinHead.transform);

                GameObject beaconObj = new GameObject("TowerBeaconLight");
                beaconObj.transform.SetParent(mast.transform, false);
                beaconObj.transform.localPosition = new Vector3(0f, 5.6f, 0f);
                Light bl = beaconObj.AddComponent<Light>();
                bl.type = LightType.Point;
                bl.color = Palette.DangerRed;
                bl.range = 12f;
                bl.intensity = 2f;
                anim.beacons.Add(bl);
            }
        }

        private static void ScatterOuterRocksAndSandbags(Transform parent, float edgeRadius, int count)
        {
            Material rockMat = ProceduralPbrTextures.CreatePbrMaterial(
                PbrSurfaceKind.DesertRock, new Vector2(2f, 2f), new Color(0.58f, 0.50f, 0.42f), 0.04f, 0.16f, 1.4f);

            for (int i = 0; i < count; i++)
            {
                float ang = (i / (float)count) * Mathf.PI * 2f + 0.15f;
                float r = edgeRadius - ((i % 3) * 2.2f);
                float x = Mathf.Clamp(Mathf.Cos(ang) * r, -edgeRadius, edgeRadius);
                float z = Mathf.Clamp(Mathf.Sin(ang) * r, -edgeRadius, edgeRadius);
                // Keep central North/South runway paths & spawns clean
                if (Mathf.Abs(x) < 18f) continue;

                GameObject boulder = new GameObject($"PerimeterRock_{i}");
                boulder.transform.SetParent(parent, false);
                boulder.transform.position = new Vector3(x, 0.45f, z);
                boulder.transform.rotation = Quaternion.Euler(0f, i * 47f, 0f);
                float s = 1.6f + (i % 4) * 0.85f;
                boulder.transform.localScale = new Vector3(s * 1.25f, s * 0.78f, s);
                boulder.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshFactory.GetBoulderMesh(i % 4);
                boulder.AddComponent<MeshRenderer>().sharedMaterial = rockMat;
            }
        }

        private static void PlaceSandbagStack(Transform parent, Vector3 basePos, Material bagMat)
        {
            Mesh bagMesh = ProceduralMeshFactory.GetSandbagPillow();
            for (int row = 0; row < 2; row++)
            {
                int cols = 3 - row;
                for (int col = 0; col < cols; col++)
                {
                    GameObject bag = new GameObject("Sandbag");
                    bag.transform.SetParent(parent, false);
                    float xOff = (col - (cols - 1) * 0.5f) * 0.86f;
                    bag.transform.position = basePos + new Vector3(xOff, 0.18f + row * 0.28f, 0f);
                    bag.transform.localScale = new Vector3(0.84f, 0.30f, 0.44f);
                    bag.AddComponent<MeshFilter>().sharedMesh = bagMesh;
                    bag.AddComponent<MeshRenderer>().sharedMaterial = bagMat;
                }
            }
        }
    }
}
