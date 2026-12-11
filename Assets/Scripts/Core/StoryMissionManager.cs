using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Controls linear Story Campaign progression across 4 sectors with placed Soldiers, Zombies,
    /// Boss Mutant, locked Blast Gates, checkpoints, objective beacon, and Extraction Helipad finish.
    /// </summary>
    public class StoryMissionManager : MonoBehaviour
    {
        public static StoryMissionManager Instance { get; private set; }

        public int CurrentSector { get; private set; }
        public bool ExtractionUnlocked { get; private set; }
        public bool MissionCompleted { get; private set; }
        public string ObjectiveText { get; private set; } = "SECTOR 1: CLEAR OUTPOST GUARDS";
        public float ObjectiveDistanceMeters { get; private set; }

        private readonly List<SoldierBot>[] _sectorEnemies = {
            new List<SoldierBot>(), new List<SoldierBot>(), new List<SoldierBot>(), new List<SoldierBot>()
        };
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
        private readonly Vector3 _extractionPos = new Vector3(0f, 0.1f, 122f);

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

        public void BeginMission()
        {
            CurrentSector = 0;
            ExtractionUnlocked = false;
            MissionCompleted = false;

            for (int i = 0; i < 4; i++) _sectorEnemies[i].Clear();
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

            // Place Player at Campaign Start Checkpoint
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

            // Configure all placed Story Enemies across Sectors 0..3
            var bots = SoldierBot.ActiveBots;
            bool bossPlaced = false;
            for (int i = 0; i < bots.Count; i++)
            {
                SoldierBot bot = bots[i];
                if (bot == null) continue;

                float z = bot.SpawnPos.z;
                int sec = z < -56f ? 0 : (z < 14f ? 1 : (z < 78f ? 2 : 3));

                bot.DisableRespawn = true;
                bot.HoldInStandby = sec > 0;

                if (sec == 2)
                {
                    bot.ApplyMatchRole(TeamSide.Zombie, true, 1, false);
                }
                else if (sec == 3)
                {
                    if (!bossPlaced && z >= 102f)
                    {
                        bossPlaced = true;
                        bot.ApplyMatchRole(TeamSide.Zombie, true, 2, true);
                    }
                    else if (bot.OriginalTeam == TeamSide.Zombie || bot.name.Contains("Zombie"))
                    {
                        bot.ApplyMatchRole(TeamSide.Zombie, true, 1, false);
                    }
                    else
                    {
                        bot.ApplyMatchRole(TeamSide.Hostile, false, 1, false);
                    }
                }
                else
                {
                    bot.ApplyMatchRole(TeamSide.Hostile, false, 1, false);
                }

                _sectorEnemies[sec].Add(bot);
            }

            // Failsafe if final sector had no explicit Boss tag: promote the last enemy in Sector 3
            if (!bossPlaced && _sectorEnemies[3].Count > 0)
            {
                SoldierBot last = _sectorEnemies[3][_sectorEnemies[3].Count - 1];
                last?.ApplyMatchRole(TeamSide.Zombie, true, 2, true);
            }

            UpdateObjectiveState();
        }

        private void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != GameState.Playing) return;
            if (GameLoop.Instance.SelectedMode != GameModeType.StoryCampaign || MissionCompleted) return;

            int aliveInSector = CountAliveInSector(CurrentSector);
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
                    Vector3 flatPlayer = new Vector3(player.transform.position.x, 0f, player.transform.position.z);
                    Vector3 flatExt = new Vector3(_extractionPos.x, 0f, _extractionPos.z);
                    ObjectiveDistanceMeters = Vector3.Distance(flatPlayer, flatExt);
                    if (ObjectiveDistanceMeters <= 6.2f)
                    {
                        MissionCompleted = true;
                        ObjectiveText = "EXTRACTION COMPLETE!";
                        GameLoop.Instance.AddStoryCash(500, "MISSION COMPLETE +$500");
                        GameLoop.Instance.EndMatch(true);
                        return;
                    }
                }
                else
                {
                    Vector3 targetPos = GetCurrentObjectiveWorldPos(aliveInSector);
                    ObjectiveDistanceMeters = Vector3.Distance(
                        new Vector3(player.transform.position.x, 0f, player.transform.position.z),
                        new Vector3(targetPos.x, 0f, targetPos.z));
                }
            }

            UpdateObjectiveState();
            UpdateBeaconVisual();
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
                2 => $"GATE 2 OPEN +${bonus} — ENTERING ZOMBIE QUARANTINE!",
                _ => $"FINAL GATE OPEN +${bonus} — DEFEAT GIANT BOSS & EXTRACT!"
            };
            GameLoop.Instance?.AddStoryCash(bonus, label);
            AudioManager.Instance?.PlayBuyConfirm();

            if (GameLoop.Instance?.Player != null && CurrentSector < _checkpoints.Length)
                GameLoop.Instance.Player.SetRespawnPoint(_checkpoints[CurrentSector], Quaternion.identity);

            foreach (SoldierBot bot in _sectorEnemies[CurrentSector])
            {
                if (bot != null) bot.HoldInStandby = false;
            }
        }

        private int CountAliveInSector(int sec)
        {
            if (sec < 0 || sec >= _sectorEnemies.Length) return 0;
            int count = 0;
            var list = _sectorEnemies[sec];
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && !list[i].IsDead) count++;
            }
            return count;
        }

        private void UpdateObjectiveState()
        {
            if (ExtractionUnlocked)
            {
                ObjectiveText = $"REACH EXTRACTION HELIPAD ({ObjectiveDistanceMeters:F0}m)";
                return;
            }

            int alive = CountAliveInSector(CurrentSector);
            ObjectiveText = CurrentSector switch
            {
                0 => $"SECTOR 1: CLEAR OUTPOST GUARDS ({alive} LEFT)",
                1 => $"SECTOR 2: CLEAR WAREHOUSE AMBUSH ({alive} LEFT) • [B] SHOP",
                2 => $"SECTOR 3: SURVIVE ZOMBIE TUNNEL ({alive} LEFT)",
                _ => $"FINAL SECTOR: ELIMINATE BOSS & GUARDS ({alive} LEFT)"
            };
        }

        private Vector3 GetCurrentObjectiveWorldPos(int aliveInSector)
        {
            if (ExtractionUnlocked) return _extractionPos;
            if (aliveInSector > 0)
            {
                var list = _sectorEnemies[CurrentSector];
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null && !list[i].IsDead) return list[i].transform.position;
                }
            }
            return CurrentSector < 3 ? _gateTargetPositions[CurrentSector] : _extractionPos;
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
            mat.color = new Color(Palette.Accent.r, Palette.Accent.g, Palette.Accent.b, 0.55f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Palette.Accent);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Palette.Accent * 1.4f);
            _beaconRenderer.sharedMaterial = mat;
            _beaconPillar = go.transform;
        }

        private void UpdateBeaconVisual()
        {
            if (_beaconPillar == null) return;
            Vector3 target = ExtractionUnlocked ? _extractionPos : (CurrentSector < 3 ? _gateTargetPositions[CurrentSector] : _extractionPos);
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
