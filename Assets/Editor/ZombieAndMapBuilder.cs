using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace StrikeZone
{
    /// <summary>
    /// Editor utility that configures imported CC0 Zombie &amp; Boss Monster prefabs,
    /// sets the game AppIcon, and builds + bakes the second wide Desert Outpost arena scene.
    /// </summary>
    public static class ZombieAndMapBuilder
    {
        public static void BuildAll()
        {
            SetupAppIcon();
            SetupZombiePrefabs();
            BuildWideDesertScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ZombieAndMapBuilder] BuildAll completed cleanly.");
        }

        private static void SetupAppIcon()
        {
            string iconPath = "Assets/Textures/AppIcon.png";
            var imp = AssetImporter.GetAtPath(iconPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Default;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.isReadable = true;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
            BatchApkBuilder.ApplyGameIcons();
            Debug.Log("[ZombieAndMapBuilder] AppIcon configured for Android & Desktop.");
        }

        private static void SetupZombiePrefabs()
        {
            Directory.CreateDirectory("Assets/Resources/Zombies");

            Material walkerMat = CreateAtlasMaterial("Assets/Resources/Zombies/ZombieAtlasMat.mat", "Assets/Models/Zombies/Zombie_Atlas.png", Palette.TextLight, Color.black);
            Material bossMat = CreateAtlasMaterial("Assets/Resources/Zombies/MonsterAtlasMat.mat", "Assets/Models/Zombies/Atlas_Monsters.png", Palette.TextLight, new Color(0.25f, 0.03f, 0.02f));

            ConfigureLoopClips("Assets/Models/Zombies/Zombie_Basic.fbx");
            ConfigureLoopClips("Assets/Models/Zombies/Demon.fbx");

            var walkerCtrl = BuildZombieController(
                "Assets/Resources/Zombies/ZombieAnimController.controller",
                "Assets/Models/Zombies/Zombie_Basic.fbx",
                "CharacterArmature|Idle", "CharacterArmature|Run_Arms", "CharacterArmature|Run_Arms_Attack", "CharacterArmature|Death");

            var bossCtrl = BuildZombieController(
                "Assets/Resources/Zombies/BossAnimController.controller",
                "Assets/Models/Zombies/Demon.fbx",
                "CharacterArmature|Idle", "CharacterArmature|Run", "CharacterArmature|Punch", "CharacterArmature|Death");

            SaveZombiePrefab("Assets/Models/Zombies/Zombie_Basic.fbx", "Assets/Resources/Zombies/ZombieWalker.prefab", walkerMat, walkerCtrl, 1.72f);
            SaveZombiePrefab("Assets/Models/Zombies/Demon.fbx", "Assets/Resources/Zombies/ZombieBoss.prefab", bossMat, bossCtrl, 0.66f);
        }

        private static Material CreateAtlasMaterial(string matPath, string texPath, Color tint, Color emission)
        {
            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(urp);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (emission.maxColorComponent > 0.01f)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ConfigureLoopClips(string fbxPath)
        {
            var imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (imp == null) return;
            var clips = imp.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;

            for (int i = 0; i < clips.Length; i++)
            {
                string n = clips[i].name.ToLowerInvariant();
                clips[i].loopTime = n.Contains("idle") || n.Contains("walk") || n.Contains("run");
            }
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
        }

        private static AnimatorController BuildZombieController(string ctrlPath, string fbxPath, string idleName, string runName, string attackName, string deathName)
        {
            if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Dead", AnimatorControllerParameterType.Bool);

            var clips = new Dictionary<string, AnimationClip>();
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (o is AnimationClip ac && !ac.name.StartsWith("__preview__"))
                    clips[ac.name] = ac;
            }

            var sm = ctrl.layers[0].stateMachine;
            var idleSt = sm.AddState("Idle");
            idleSt.motion = clips.TryGetValue(idleName, out var ic) ? ic : null;
            var runSt = sm.AddState("Run");
            runSt.motion = clips.TryGetValue(runName, out var rc) ? rc : idleSt.motion;
            var atkSt = sm.AddState("Attack");
            atkSt.motion = clips.TryGetValue(attackName, out var acClip) ? acClip : runSt.motion;
            var deadSt = sm.AddState("Dead");
            deadSt.motion = clips.TryGetValue(deathName, out var dc) ? dc : idleSt.motion;
            sm.defaultState = idleSt;

            var tRun = idleSt.AddTransition(runSt);
            tRun.AddCondition(AnimatorConditionMode.Greater, 0.25f, "Speed");
            tRun.hasExitTime = false;
            tRun.duration = 0.12f;

            var tIdle = runSt.AddTransition(idleSt);
            tIdle.AddCondition(AnimatorConditionMode.Less, 0.2f, "Speed");
            tIdle.hasExitTime = false;
            tIdle.duration = 0.15f;

            var tAtk = sm.AddAnyStateTransition(atkSt);
            tAtk.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            tAtk.duration = 0.08f;

            var tAtkBack = atkSt.AddTransition(runSt);
            tAtkBack.hasExitTime = true;
            tAtkBack.exitTime = 0.88f;
            tAtkBack.duration = 0.12f;

            var tDead = sm.AddAnyStateTransition(deadSt);
            tDead.AddCondition(AnimatorConditionMode.If, 0f, "Dead");
            tDead.canTransitionToSelf = false;
            tDead.duration = 0.1f;

            var tRevive = deadSt.AddTransition(idleSt);
            tRevive.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");
            tRevive.hasExitTime = false;
            tRevive.duration = 0.1f;

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static void SaveZombiePrefab(string fbxPath, string prefabPath, Material mat, AnimatorController ctrl, float scale)
        {
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (src == null) return;
            GameObject inst = Object.Instantiate(src);
            inst.transform.localScale = Vector3.one * scale;
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterial = mat;
            Animator anim = inst.GetComponentInChildren<Animator>(true);
            if (anim != null)
            {
                anim.runtimeAnimatorController = ctrl;
                anim.applyRootMotion = false;
            }
            PrefabUtility.SaveAsPrefabAsset(inst, prefabPath);
            Object.DestroyImmediate(inst);
        }

        private static void BuildWideDesertScene()
        {
            string depotPath = "Assets/Scenes/ArenaDepot.unity";
            string desertPath = "Assets/Scenes/DesertOutpost.unity";
            if (!File.Exists(depotPath)) return;

            File.Copy(depotPath, desertPath, true);
            AssetDatabase.ImportAsset(desertPath);
            Scene scene = EditorSceneManager.OpenScene(desertPath, OpenSceneMode.Single);

            // 1. Bright desert sky + sunlight
            RenderSettings.ambientLight = new Color(0.55f, 0.50f, 0.42f);
            RenderSettings.fogColor = Palette.DesertSkyHorizon;
            RenderSettings.fogDensity = 0.0055f;
            Light sun = Object.FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.color = new Color(1.0f, 0.94f, 0.82f);
                sun.intensity = 1.45f;
                sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            }

            // 2. Replace indoor hangar with spacious 92m x 92m Desert Military Compound
            GameObject oldGeo = GameObject.Find("ArenaGeometry");
            if (oldGeo != null) Object.DestroyImmediate(oldGeo);

            GameObject arena = new GameObject("ArenaGeometry");
            Directory.CreateDirectory("Assets/Materials/Desert");
            Material sandMat = MakeSavedMat("Assets/Materials/Desert/DesertSand.mat", Palette.DesertSand, 0.05f, 0.15f);
            Material concMat = MakeSavedMat("Assets/Materials/Desert/DesertConcrete.mat", Palette.DesertConcrete, 0.12f, 0.25f);
            Material wallMat = MakeSavedMat("Assets/Materials/Desert/DesertWall.mat", Palette.DesertWall, 0.08f, 0.2f);
            Material padMat = MakeSavedMat("Assets/Materials/Desert/DesertPadAccent.mat", Palette.Accent, 0.15f, 0.35f);

            // Wide ground 92 x 92
            SpawnBlock(arena.transform, "DesertGround", new Vector3(0f, -0.5f, 0f), new Vector3(96f, 1f, 96f), sandMat);
            // Center asphalt/concrete lane & helipad circle square
            SpawnBlock(arena.transform, "CenterRoadNS", new Vector3(0f, 0.02f, 0f), new Vector3(14f, 0.05f, 84f), concMat);
            SpawnBlock(arena.transform, "CenterRoadEW", new Vector3(0f, 0.02f, 0f), new Vector3(84f, 0.05f, 14f), concMat);
            SpawnBlock(arena.transform, "HelipadTrim", new Vector3(0f, 0.04f, 0f), new Vector3(12f, 0.04f, 12f), padMat);
            SpawnBlock(arena.transform, "HelipadInner", new Vector3(0f, 0.05f, 0f), new Vector3(10.5f, 0.04f, 10.5f), concMat);

            // Outer Compound Walls (46m radius)
            SpawnBlock(arena.transform, "WallNorth", new Vector3(0f, 4f, 46f), new Vector3(94f, 8f, 2f), wallMat);
            SpawnBlock(arena.transform, "WallSouth", new Vector3(0f, 4f, -46f), new Vector3(94f, 8f, 2f), wallMat);
            SpawnBlock(arena.transform, "WallEast", new Vector3(46f, 4f, 0f), new Vector3(2f, 8f, 94f), wallMat);
            SpawnBlock(arena.transform, "WallWest", new Vector3(-46f, 4f, 0f), new Vector3(2f, 8f, 94f), wallMat);

            // Two elevated sniper catwalks with clean walkable ramps
            SpawnBlock(arena.transform, "WestOverwatch", new Vector3(-34f, 1.3f, 0f), new Vector3(8f, 2.6f, 22f), concMat);
            SpawnSlope(arena.transform, "WestRampN", new Vector3(-34f, 0.7f, 14f), new Vector3(6f, 0.4f, 8.5f), new Vector3(-24f, 0f, 0f), concMat);
            SpawnSlope(arena.transform, "WestRampS", new Vector3(-34f, 0.7f, -14f), new Vector3(6f, 0.4f, 8.5f), new Vector3(24f, 0f, 0f), concMat);

            SpawnBlock(arena.transform, "EastOverwatch", new Vector3(34f, 1.3f, 0f), new Vector3(8f, 2.6f, 22f), concMat);
            SpawnSlope(arena.transform, "EastRampN", new Vector3(34f, 0.7f, 14f), new Vector3(6f, 0.4f, 8.5f), new Vector3(-24f, 0f, 0f), concMat);
            SpawnSlope(arena.transform, "EastRampS", new Vector3(34f, 0.7f, -14f), new Vector3(6f, 0.4f, 8.5f), new Vector3(24f, 0f, 0f), concMat);

            // Containers, concrete bunkers, crates & barrels spread across wide compound
            GameObject containerPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/ShippingContainerCover.prefab");
            GameObject barricadePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/ConcreteBarricadeCover.prefab");
            GameObject blockPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/ConcreteBlockCover.prefab");
            GameObject cratePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/MilitaryCrateCover.prefab");
            GameObject barrelPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/WoodenBarrelCover.prefab");

            Vector3[] containerPos = {
                new Vector3(-16f, 0f, 12f), new Vector3(16f, 0f, -12f),
                new Vector3(-18f, 0f, -18f), new Vector3(18f, 0f, 18f),
                new Vector3(0f, 0f, 25f), new Vector3(0f, 0f, -25f)
            };
            float[] containerYaw = { 0f, 0f, 90f, 90f, 0f, 0f };
            for (int i = 0; i < containerPos.Length; i++)
                PlaceProp(containerPf, arena.transform, containerPos[i], containerYaw[i]);

            Vector3[] barPos = {
                new Vector3(-9f, 0f, 6f), new Vector3(9f, 0f, -6f),
                new Vector3(9f, 0f, 6f), new Vector3(-9f, 0f, -6f),
                new Vector3(-24f, 0f, 26f), new Vector3(24f, 0f, -26f),
                new Vector3(-24f, 0f, -26f), new Vector3(24f, 0f, 26f)
            };
            for (int i = 0; i < barPos.Length; i++)
                PlaceProp(barricadePf, arena.transform, barPos[i], (i % 2 == 0) ? 35f : -35f);

            Vector3[] blkPos = { new Vector3(-22f, 0f, 0f), new Vector3(22f, 0f, 0f), new Vector3(-14f, 0f, 34f), new Vector3(14f, 0f, -34f) };
            foreach (var bp in blkPos) PlaceProp(blockPf, arena.transform, bp, 15f);

            Vector3[] cratePos = { new Vector3(-6f, 0f, 16f), new Vector3(6f, 0f, -16f), new Vector3(-34f, 2.6f, 4f), new Vector3(34f, 2.6f, -4f) };
            foreach (var cp in cratePos) PlaceProp(cratePf, arena.transform, cp, 22f);

            Vector3[] brlPos = { new Vector3(-12f, 0f, 10f), new Vector3(12f, 0f, -10f), new Vector3(25f, 0f, 10f), new Vector3(-25f, 0f, -10f) };
            foreach (var vp in brlPos) PlaceProp(barrelPf, arena.transform, vp, 0f);

            var nav = arena.AddComponent<NavMeshSurface>();
            nav.collectObjects = CollectObjects.All;
            nav.BuildNavMesh();

            // 3. Spread Waypoints across 80m compound
            GameObject wpRoot = GameObject.Find("Waypoints");
            if (wpRoot != null)
            {
                Vector3[] wps = {
                    new Vector3(0f, 0f, 0f), new Vector3(-22f, 0f, 0f), new Vector3(22f, 0f, 0f),
                    new Vector3(-16f, 0f, -22f), new Vector3(16f, 0f, -22f),
                    new Vector3(-16f, 0f, 22f), new Vector3(16f, 0f, 22f),
                    new Vector3(34f, 2.6f, 0f)
                };
                for (int i = 0; i < wpRoot.transform.childCount && i < wps.Length; i++)
                    wpRoot.transform.GetChild(i).position = wps[i];
            }

            // 4. Spread Player & Bots into wide team spawns
            var player = Object.FindFirstObjectByType<PlayerFPSController>();
            if (player != null)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = new Vector3(0f, 0.08f, -38f);
                player.transform.rotation = Quaternion.identity;
                if (cc != null) cc.enabled = true;
            }

            Vector3[] swatSpawns = { new Vector3(-14f, 0f, -36f), new Vector3(14f, 0f, -36f), new Vector3(-26f, 0f, -32f) };
            Vector3[] hostileSpawns = { new Vector3(-16f, 0f, 36f), new Vector3(0f, 0f, 37f), new Vector3(16f, 0f, 36f), new Vector3(28f, 0f, 32f) };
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
                orbitCam.transform.position = new Vector3(0f, 16f, -34f);
                orbitCam.transform.LookAt(Vector3.zero);
            }

            EditorSceneManager.SaveScene(scene, desertPath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(depotPath, true),
                new EditorBuildSettingsScene(desertPath, true)
            };

            EditorSceneManager.OpenScene(depotPath, OpenSceneMode.Single);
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
