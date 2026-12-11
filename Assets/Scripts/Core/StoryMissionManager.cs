using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace StrikeZone
{
    [Serializable]
    public class StoryEpisodeDef
    {
        public int index;
        public string code;
        public string title;
        public string sceneName;
        public bool isCorridorSectors;
        public int soldiers;
        public int zombies;
        public int bosses;
        public bool requiresExtraction;
        public float enemyHpScale;
        public float enemySpeedScale;
        public int completionBonusCash;
        public string shortDesc;
    }

    /// <summary>
    /// Controls all 10 sequential unlockable Story Campaign Episodes across corridor & arena maps,
    /// with mixed Soldiers, Zombies, Mutant Bosses, Blast Gates, Extraction Pads, and Waypoint Beacons.
    /// </summary>
    public class StoryMissionManager : MonoBehaviour
    {
        public static StoryMissionManager Instance { get; private set; }

        public static readonly StoryEpisodeDef[] Episodes =
        {
            new StoryEpisodeDef { index = 0, code = "EP 01", title = "OPERATION BREACH", sceneName = "StoryCampaign", isCorridorSectors = true, soldiers = 9, zombies = 7, bosses = 1, requiresExtraction = true, enemyHpScale = 0.90f, enemySpeedScale = 0.95f, completionBonusCash = 300, shortDesc = "4-SECTOR ROUTE • GUARDS + ZOMBIES + BOSS" },
            new StoryEpisodeDef { index = 1, code = "EP 02", title = "DEPOT LOCKDOWN", sceneName = "ArenaDepot", isCorridorSectors = false, soldiers = 10, zombies = 0, bosses = 0, requiresExtraction = false, enemyHpScale = 1.00f, enemySpeedScale = 1.00f, completionBonusCash = 350, shortDesc = "CQB ARENA • 10 COMMANDO SOLDIERS" },
            new StoryEpisodeDef { index = 2, code = "EP 03", title = "DESERT CONVOY", sceneName = "DesertOutpost", isCorridorSectors = false, soldiers = 6, zombies = 5, bosses = 0, requiresExtraction = true, enemyHpScale = 1.05f, enemySpeedScale = 1.02f, completionBonusCash = 400, shortDesc = "DESERT RAID • GUARDS + ZOMBIES + EXTRACT" },
            new StoryEpisodeDef { index = 3, code = "EP 04", title = "BIOHAZARD CORRIDOR", sceneName = "StoryCampaign", isCorridorSectors = true, soldiers = 3, zombies = 12, bosses = 2, requiresExtraction = true, enemyHpScale = 1.08f, enemySpeedScale = 1.08f, completionBonusCash = 450, shortDesc = "QUARANTINE ROUTE • 12 ZOMBIES + 2 BOSSES" },
            new StoryEpisodeDef { index = 4, code = "EP 05", title = "BOUNTY: RED VIPER", sceneName = "DesertOutpost", isCorridorSectors = false, soldiers = 8, zombies = 0, bosses = 1, requiresExtraction = false, enemyHpScale = 1.15f, enemySpeedScale = 1.05f, completionBonusCash = 500, shortDesc = "ASSASSINATION • WARLORD BOSS + 8 GUARDS" },
            new StoryEpisodeDef { index = 5, code = "EP 06", title = "HANGAR SIEGE", sceneName = "ArenaDepot", isCorridorSectors = false, soldiers = 7, zombies = 7, bosses = 1, requiresExtraction = false, enemyHpScale = 1.15f, enemySpeedScale = 1.08f, completionBonusCash = 550, shortDesc = "MIXED SIEGE • 7 GUARDS + 7 ZOMBIES + BOSS" },
            new StoryEpisodeDef { index = 6, code = "EP 07", title = "RECON OVERWATCH", sceneName = "MegaOutpost", isCorridorSectors = false, soldiers = 12, zombies = 0, bosses = 0, requiresExtraction = true, enemyHpScale = 1.18f, enemySpeedScale = 1.08f, completionBonusCash = 600, shortDesc = "220x220 BASE • 12 PATROLS + HELIPAD EXTRACT" },
            new StoryEpisodeDef { index = 7, code = "EP 08", title = "DEAD AIRFIELD", sceneName = "MegaOutpost", isCorridorSectors = false, soldiers = 0, zombies = 14, bosses = 2, requiresExtraction = true, enemyHpScale = 1.22f, enemySpeedScale = 1.12f, completionBonusCash = 650, shortDesc = "MEGA SWARM • 14 ZOMBIES + 2 MUTANT BOSSES" },
            new StoryEpisodeDef { index = 8, code = "EP 09", title = "IRON GAUNTLET", sceneName = "StoryCampaign", isCorridorSectors = true, soldiers = 10, zombies = 6, bosses = 2, requiresExtraction = true, enemyHpScale = 1.28f, enemySpeedScale = 1.12f, completionBonusCash = 750, shortDesc = "ELITE ROUTE • ARMORED GUARDS + 2 BOSSES" },
            new StoryEpisodeDef { index = 9, code = "EP 10", title = "ZERO HOUR FINALE", sceneName = "MegaOutpost", isCorridorSectors = false, soldiers = 8, zombies = 8, bosses = 2, requiresExtraction = true, enemyHpScale = 1.38f, enemySpeedScale = 1.16f, completionBonusCash = 1000, shortDesc = "GRAND FINALE • ELITE SQUAD + HORDE + 2 BOSSES" }
        };

        public static StoryEpisodeDef GetEpisode(int index) => Episodes[Mathf.Clamp(index, 0, Episodes.Length - 1)];

        public StoryEpisodeDef ActiveEpisode { get; private set; }
        public int CurrentSector { get; private set; }
        public int TotalSectors { get; private set; } = 4;
        public bool ExtractionUnlocked { get; private set; }
        public bool MissionCompleted { get; private set; }
        public string ObjectiveText { get; private set; } = "ELIMINATE HOSTILES";
        public float ObjectiveDistanceMeters { get; private set; }
        public int RemainingEnemies { get; private set; }

        private readonly List<SoldierBot>[] _sectorEnemies = {
            new List<SoldierBot>(), new List<SoldierBot>(), new List<SoldierBot>(), new List<SoldierBot>()
        };
        private readonly List<SoldierBot> _arenaEnemies = new List<SoldierBot>();
        private readonly GameObject[] _gates = new GameObject[3];
        private readonly Renderer[] _gateBeacons = new Renderer[3];
        private readonly Vector3[] _gateTargetPositions = {
            new Vector3(0f, 0.1f, -56f),
            new Vector3(0f, 0.1f, 14f),
            new Vector3(0f, 0.1f, 78f)
        };
        private readonly Vector3[] _checkpoints = {
            new Vector3(0f, 0.1f, -118f),
            new Vector3(0f, 0.1f, -46f),
            new Vector3(0f, 0.1f, 22f),
            new Vector3(0f, 0.1f, 84f)
        };
        private Vector3 _extractionPos = new Vector3(0f, 0.1f, 122f);

        private Renderer _extractionRing;
        private Transform _beaconPillar;
        private Renderer _beaconRenderer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public static StoryMissionManager EnsureExists()
        {
            if (Instance != null) return Instance;
            GameObject host = GameLoop.Instance != null ? GameLoop.Instance.gameObject : new GameObject("StoryMissionManager");
            return host.AddComponent<StoryMissionManager>();
        }

        public void BeginMission(int episodeIndex = 0)
        {
            ActiveEpisode = GetEpisode(episodeIndex);
            CurrentSector = 0;
            TotalSectors = ActiveEpisode.isCorridorSectors ? 4 : 1;
            ExtractionUnlocked = false;
            MissionCompleted = false;

            for (int i = 0; i < 4; i++) _sectorEnemies[i].Clear();
            _arenaEnemies.Clear();

            if (ActiveEpisode.isCorridorSectors)
                SetupCorridorMission();
            else
                SetupArenaMission();

            UpdateObjectiveState();
        }

        private void SetupCorridorMission()
        {
            _extractionPos = new Vector3(0f, 0.1f, 122f);
            for (int i = 0; i < 3; i++)
            {
                _gates[i] = GameObject.Find($"StoryGate_{i + 1}");
                if (_gates[i] != null)
                {
                    Transform b = _gates[i].transform.Find("GateBeacon");
                    _gateBeacons[i] = b != null ? b.GetComponent<Renderer>() : null;
                }
            }
            GameObject extObj = GameObject.Find("StoryExtractionPad");
            if (extObj != null)
            {
                Transform r = extObj.transform.Find("ExtractionRim");
                _extractionRing = r != null ? r.GetComponent<Renderer>() : null;
            }
            EnsureBeaconVisual();

            PlayerFPSController player = GameLoop.Instance?.Player;
            if (player != null)
            {
                player.SetRespawnPoint(_checkpoints[0], Quaternion.identity);
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = _checkpoints[0];
                player.transform.rotation = Quaternion.identity;
                if (cc != null) cc.enabled = true;
            }

            // Distribute episode's custom enemy mix across the 17 corridor slots
            var bots = new List<SoldierBot>(SoldierBot.ActiveBots);
            bots.Sort((a, b) => a.SpawnPos.z.CompareTo(b.SpawnPos.z));

            int soldiersLeft = ActiveEpisode.soldiers;
            int zombiesLeft = ActiveEpisode.zombies;
            int bossesLeft = ActiveEpisode.bosses;

            // Place bosses near end (from back to front), then zombies in later sectors, soldiers in front
            var roles = new (bool zombie, bool boss)[bots.Count];
            for (int i = bots.Count - 1; i >= 0; i--)
            {
                if (bossesLeft > 0)
                {
                    roles[i] = (true, true);
                    bossesLeft--;
                }
                else if (zombiesLeft > 0 && (bots[i].SpawnPos.z >= 14f || soldiersLeft <= 0))
                {
                    roles[i] = (true, false);
                    zombiesLeft--;
                }
                else if (soldiersLeft > 0)
                {
                    roles[i] = (false, false);
                    soldiersLeft--;
                }
                else if (zombiesLeft > 0)
                {
                    roles[i] = (true, false);
                    zombiesLeft--;
                }
                else
                {
                    roles[i] = (false, false);
                }
            }

            for (int i = 0; i < bots.Count; i++)
            {
                SoldierBot bot = bots[i];
                if (bot == null) continue;
                float z = bot.SpawnPos.z;
                int sec = z < -56f ? 0 : (z < 14f ? 1 : (z < 78f ? 2 : 3));
                bot.DisableRespawn = true;
                bot.HoldInStandby = sec > 0;
                bot.ApplyMatchRole(roles[i].zombie ? TeamSide.Zombie : TeamSide.Hostile, roles[i].zombie, ActiveEpisode.index >= 7 ? 2 : 1, roles[i].boss);
                _sectorEnemies[sec].Add(bot);
            }
        }

        private void SetupArenaMission()
        {
            _extractionPos = new Vector3(0f, 0.1f, 0f);
            if (ActiveEpisode.requiresExtraction)
                EnsureArenaExtractionPad();
            EnsureBeaconVisual();

            // Gather template & clear allied SWAT bots for solo campaign mission
            var existing = new List<SoldierBot>(SoldierBot.ActiveBots);
            SoldierBot template = null;
            foreach (var b in existing)
            {
                if (b == null) continue;
                if (b.OriginalTeam == TeamSide.Hostile && template == null)
                    template = b;
                else if (b.OriginalTeam == TeamSide.Swat)
                    b.gameObject.SetActive(false);
            }

            int total = Mathf.Max(1, ActiveEpisode.soldiers + ActiveEpisode.zombies + ActiveEpisode.bosses);
            var spawned = new List<SoldierBot>();
            foreach (var b in existing)
            {
                if (b != null && b.gameObject.activeSelf && b.OriginalTeam == TeamSide.Hostile)
                    spawned.Add(b);
            }
            while (spawned.Count < total && template != null)
            {
                SoldierBot clone = Instantiate(template);
                clone.name = $"StoryEpBot_{spawned.Count + 1}";
                spawned.Add(clone);
            }
            for (int i = total; i < spawned.Count; i++)
                spawned[i].gameObject.SetActive(false);

            // Spread enemies cleanly across scene Waypoints or tactical perimeter ring
            var spawnPoints = new List<Vector3>();
            GameObject wpRoot = GameObject.Find("Waypoints");
            if (wpRoot != null)
            {
                for (int i = 0; i < wpRoot.transform.childCount; i++)
                    spawnPoints.Add(wpRoot.transform.GetChild(i).position);
            }
            if (spawnPoints.Count == 0)
                spawnPoints.Add(new Vector3(0f, 0f, 18f));

            Vector3 playerPos = GameLoop.Instance?.Player != null ? GameLoop.Instance.Player.transform.position : Vector3.zero;
            int sLeft = ActiveEpisode.soldiers;
            int zLeft = ActiveEpisode.zombies;
            int bLeft = ActiveEpisode.bosses;

            for (int i = 0; i < total && i < spawned.Count; i++)
            {
                SoldierBot bot = spawned[i];
                Vector3 anchor = spawnPoints[i % spawnPoints.Count];
                Vector2 jitter = UnityEngine.Random.insideUnitCircle * 4.5f;
                Vector3 candidate = anchor + new Vector3(jitter.x, 0f, jitter.y);
                if (Vector3.Distance(candidate, playerPos) < 18f)
                    candidate += (candidate - playerPos).normalized * 16f;
                if (NavMesh.SamplePosition(candidate, out NavMeshHit nh, 8f, NavMesh.AllAreas))
                    bot.SetSpawnPoint(nh.position, Quaternion.LookRotation((playerPos - nh.position).normalized));

                bool makeBoss = bLeft > 0 && i >= total - bLeft;
                bool makeZombie = makeBoss || (sLeft <= 0 && zLeft > 0) || (zLeft > 0 && i % 2 == 1 && sLeft > 0);
                if (makeBoss) bLeft--;
                else if (makeZombie) zLeft--;
                else sLeft--;

                bot.DisableRespawn = true;
                bot.HoldInStandby = false;
                bot.ApplyMatchRole(makeZombie ? TeamSide.Zombie : TeamSide.Hostile, makeZombie, ActiveEpisode.index >= 6 ? 2 : 1, makeBoss);
                _arenaEnemies.Add(bot);
            }
        }

        private void EnsureArenaExtractionPad()
        {
            GameObject pad = GameObject.Find("StoryExtractionPad");
            if (pad == null)
            {
                pad = new GameObject("StoryExtractionPad");
                pad.transform.position = _extractionPos;
                GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rim.name = "ExtractionRim";
                Destroy(rim.GetComponent<Collider>());
                rim.transform.SetParent(pad.transform, false);
                rim.transform.localPosition = new Vector3(0f, 0.05f, 0f);
                rim.transform.localScale = new Vector3(11f, 0.08f, 11f);
                _extractionRing = rim.GetComponent<Renderer>();
                Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _extractionRing.sharedMaterial = new Material(lit);
                SetRendererGlow(_extractionRing, Palette.DangerRed);
            }
            else
            {
                Transform r = pad.transform.Find("ExtractionRim");
                _extractionRing = r != null ? r.GetComponent<Renderer>() : null;
            }
        }

        private void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != GameState.Playing) return;
            if (GameLoop.Instance.SelectedMode != GameModeType.StoryCampaign || MissionCompleted || ActiveEpisode == null) return;

            if (ActiveEpisode.isCorridorSectors)
                TickCorridorMission();
            else
                TickArenaMission();
        }

        private void TickCorridorMission()
        {
            int aliveInSector = CountAliveInList(_sectorEnemies[CurrentSector]);
            RemainingEnemies = CountAllAliveCorridor();

            if (!ExtractionUnlocked && aliveInSector == 0)
            {
                if (CurrentSector < 3)
                {
                    UnlockNextSector();
                }
                else
                {
                    ExtractionUnlocked = true;
                    SetRendererGlow(_extractionRing, Palette.HealthGreen);
                    GameLoop.Instance.AddStoryCash(300, "BOSS DEFEATED +$300 — REACH EXTRACTION!");
                    AudioManager.Instance?.PlayMilestone(true);
                }
            }

            PlayerFPSController player = GameLoop.Instance.Player;
            if (player != null && !player.IsDead)
            {
                if (ExtractionUnlocked)
                {
                    ObjectiveDistanceMeters = FlatDist(player.transform.position, _extractionPos);
                    if (ObjectiveDistanceMeters <= 6.2f)
                    {
                        CompleteEpisodeSuccess();
                        return;
                    }
                }
                else
                {
                    Vector3 targetPos = GetAliveEnemyPos(_sectorEnemies[CurrentSector], CurrentSector < 3 ? _gateTargetPositions[CurrentSector] : _extractionPos);
                    ObjectiveDistanceMeters = FlatDist(player.transform.position, targetPos);
                }
            }

            UpdateObjectiveState();
            UpdateBeaconVisual(ExtractionUnlocked ? _extractionPos : (CurrentSector < 3 ? _gateTargetPositions[CurrentSector] : _extractionPos));
        }

        private void TickArenaMission()
        {
            RemainingEnemies = CountAliveInList(_arenaEnemies);
            if (!ExtractionUnlocked && RemainingEnemies == 0)
            {
                if (!ActiveEpisode.requiresExtraction)
                {
                    CompleteEpisodeSuccess();
                    return;
                }
                ExtractionUnlocked = true;
                SetRendererGlow(_extractionRing, Palette.HealthGreen);
                GameLoop.Instance.AddStoryCash(200, $"{ActiveEpisode.code} CLEAR — REACH EXTRACTION BEACON!");
                AudioManager.Instance?.PlayMilestone(true);
            }

            PlayerFPSController player = GameLoop.Instance.Player;
            if (player != null && !player.IsDead)
            {
                if (ExtractionUnlocked)
                {
                    ObjectiveDistanceMeters = FlatDist(player.transform.position, _extractionPos);
                    if (ObjectiveDistanceMeters <= 6.2f)
                    {
                        CompleteEpisodeSuccess();
                        return;
                    }
                }
                else
                {
                    Vector3 targetPos = GetAliveEnemyPos(_arenaEnemies, _extractionPos);
                    ObjectiveDistanceMeters = FlatDist(player.transform.position, targetPos);
                }
            }

            UpdateObjectiveState();
            UpdateBeaconVisual(ExtractionUnlocked ? _extractionPos : GetAliveEnemyPos(_arenaEnemies, _extractionPos));
        }

        private void CompleteEpisodeSuccess()
        {
            MissionCompleted = true;
            ObjectiveText = $"{ActiveEpisode.code} COMPLETE!";
            int bonus = ActiveEpisode.completionBonusCash;
            GameLoop.Instance.AddStoryCash(bonus, $"{ActiveEpisode.code} COMPLETE +${bonus}!");
            GameLoop.Instance.EndMatch(true);
        }

        private void UnlockNextSector()
        {
            int gateIdx = CurrentSector;
            if (gateIdx >= 0 && gateIdx < _gates.Length && _gates[gateIdx] != null)
            {
                SetRendererGlow(_gateBeacons[gateIdx], Palette.HealthGreen);
                StartCoroutine(SlideGateOpenRoutine(_gates[gateIdx].transform));
            }

            CurrentSector++;
            int bonus = CurrentSector == 1 ? 180 : (CurrentSector == 2 ? 220 : 250);
            string label = CurrentSector switch
            {
                1 => $"GATE 1 OPEN +${bonus} — PRESS [B] OR SHOP FOR WEAPONS!",
                2 => $"GATE 2 OPEN +${bonus} — ENTERING BIOHAZARD SECTOR!",
                _ => $"FINAL GATE OPEN +${bonus} — DEFEAT BOSS & EXTRACT!"
            };
            GameLoop.Instance?.AddStoryCash(bonus, label);
            AudioManager.Instance?.PlayBuyConfirm();

            if (GameLoop.Instance?.Player != null && CurrentSector < _checkpoints.Length)
                GameLoop.Instance.Player.SetRespawnPoint(_checkpoints[CurrentSector], Quaternion.identity);

            foreach (SoldierBot bot in _sectorEnemies[CurrentSector])
                if (bot != null) bot.HoldInStandby = false;
        }

        private int CountAllAliveCorridor()
        {
            int c = 0;
            for (int s = CurrentSector; s < 4; s++) c += CountAliveInList(_sectorEnemies[s]);
            return c;
        }

        private static int CountAliveInList(List<SoldierBot> list)
        {
            int count = 0;
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && !list[i].IsDead) count++;
            return count;
        }

        private static Vector3 GetAliveEnemyPos(List<SoldierBot> list, Vector3 fallback)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && !list[i].IsDead) return list[i].transform.position;
            return fallback;
        }

        private static float FlatDist(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        private void UpdateObjectiveState()
        {
            if (ActiveEpisode == null) return;
            if (ExtractionUnlocked)
            {
                ObjectiveText = $"{ActiveEpisode.code}: REACH EXTRACTION PAD ({ObjectiveDistanceMeters:F0}m)";
                return;
            }
            if (ActiveEpisode.isCorridorSectors)
            {
                int alive = CountAliveInList(_sectorEnemies[CurrentSector]);
                ObjectiveText = $"{ActiveEpisode.code} • SEC {CurrentSector + 1}/4: CLEAR ENEMIES ({alive} LEFT • {ObjectiveDistanceMeters:F0}m)";
            }
            else
            {
                ObjectiveText = $"{ActiveEpisode.code} • {ActiveEpisode.title}: {RemainingEnemies} ENEMIES LEFT ({ObjectiveDistanceMeters:F0}m)";
            }
        }

        private void EnsureBeaconVisual()
        {
            if (_beaconPillar != null) return;
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "StoryObjectiveBeacon";
            Destroy(go.GetComponent<Collider>());
            go.transform.localScale = new Vector3(0.45f, 9f, 0.45f);
            _beaconRenderer = go.GetComponent<Renderer>();
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(lit);
            mat.color = Palette.Accent;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Palette.Accent);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Palette.Accent * 1.4f);
            _beaconRenderer.sharedMaterial = mat;
            _beaconPillar = go.transform;
        }

        private void UpdateBeaconVisual(Vector3 target)
        {
            if (_beaconPillar == null) return;
            _beaconPillar.position = new Vector3(target.x, 9f + Mathf.Sin(Time.time * 3f) * 0.6f, target.z);
            Color col = ExtractionUnlocked ? Palette.HealthGreen : Palette.Accent;
            if (_beaconRenderer != null && _beaconRenderer.sharedMaterial != null)
            {
                Material m = _beaconRenderer.sharedMaterial;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", col * 1.5f);
            }
        }

        private static IEnumerator SlideGateOpenRoutine(Transform gate)
        {
            if (gate == null) yield break;
            Vector3 start = gate.position;
            Vector3 end = start + new Vector3(0f, 7.6f, 0f);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 1.4f;
                gate.position = Vector3.Lerp(start, end, Ease.OutCubic(Mathf.Clamp01(t)));
                yield return null;
            }
            gate.gameObject.SetActive(false);
        }

        private static void SetRendererGlow(Renderer rend, Color col)
        {
            if (rend == null || rend.sharedMaterial == null) return;
            Material m = new Material(rend.sharedMaterial);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", col * 1.8f);
            rend.sharedMaterial = m;
        }
    }
}
