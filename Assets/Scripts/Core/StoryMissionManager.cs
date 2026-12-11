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
        public bool useHorrorTitanBoss;
        public bool requiresExtraction;
        public bool isAntidoteFinale;
        public bool staggerReinforcements;
        public float enemyHpScale;
        public float enemySpeedScale;
        public int completionBonusCash;
        public string shortDesc;
        public string storyNarrative;
    }

    /// <summary>
    /// Controls all 10 sequential unlockable Story Campaign Episodes across corridor &amp; arena maps,
    /// with connected narrative briefings, mixed Soldiers, ground-emerging Zombies, the Omega Hammer Titan Boss,
    /// NavMesh-carved Blast Gates, and the Episode 10 Antidote Serum finale.
    /// </summary>
    public class StoryMissionManager : MonoBehaviour
    {
        public static StoryMissionManager Instance { get; private set; }

        public static readonly StoryEpisodeDef[] Episodes =
        {
            new StoryEpisodeDef {
                index = 0, code = "EP 01", title = "THE SECRET DEPOT", sceneName = "StoryCampaign", isCorridorSectors = true,
                soldiers = 8, zombies = 5, bosses = 1, useHorrorTitanBoss = false, requiresExtraction = true,
                enemyHpScale = 0.88f, enemySpeedScale = 0.94f, completionBonusCash = 300,
                shortDesc = "4-SECTOR BUNKER • GUARDS + FIRST INFECTED",
                storyNarrative = "Encrypted Syndicate radio led you to a hidden underground bunker. Heavy blast doors seal illicit weapon crates—and rumors of biological smugglers deep inside. Breach with your pistol and uncover their secret."
            },
            new StoryEpisodeDef {
                index = 1, code = "EP 02", title = "DEPOT LOCKDOWN", sceneName = "ArenaDepot", isCorridorSectors = false,
                soldiers = 6, zombies = 0, bosses = 0, useHorrorTitanBoss = false, requiresExtraction = false, staggerReinforcements = true,
                enemyHpScale = 0.95f, enemySpeedScale = 0.98f, completionBonusCash = 350,
                shortDesc = "CQB ARENA • 6 COMMANDOS (2 WAVES)",
                storyNarrative = "Inside the seized Warehouse Depot, cargo manifests expose a mercenary Syndicate locking down stolen military tech. Eliminate both waves of Syndicate commandos holding the cargo bay."
            },
            new StoryEpisodeDef {
                index = 2, code = "EP 03", title = "DESERT CONVOY", sceneName = "DesertOutpost", isCorridorSectors = false,
                soldiers = 5, zombies = 4, bosses = 0, useHorrorTitanBoss = false, requiresExtraction = true,
                enemyHpScale = 1.00f, enemySpeedScale = 1.00f, completionBonusCash = 400,
                shortDesc = "DESERT RAID • 5 GUARDS + 4 ZOMBIES + EXTRACT",
                storyNarrative = "Tracking the convoy into the scorched canyons reveals shattered bio-pods in the sand. Mutated test subjects crawl from the earth alongside rogue escorts—clear the ambush and reach extraction."
            },
            new StoryEpisodeDef {
                index = 3, code = "EP 04", title = "SECRET LAB TUNNEL", sceneName = "StoryCampaign", isCorridorSectors = true,
                soldiers = 4, zombies = 9, bosses = 1, useHorrorTitanBoss = false, requiresExtraction = true,
                enemyHpScale = 1.05f, enemySpeedScale = 1.04f, completionBonusCash = 450,
                shortDesc = "QUARANTINE ROUTE • 9 ZOMBIES + LAB BOSS",
                storyNarrative = "Beneath the outpost lies Quarantine Corridor B. Leaked server logs confirm PROJECT OMEGA: illegal secret lab experiments turning captives into relentless mutants. Push through the tunnel alive."
            },
            new StoryEpisodeDef {
                index = 4, code = "EP 05", title = "KEYCARD: RED VIPER", sceneName = "DesertOutpost", isCorridorSectors = false,
                soldiers = 6, zombies = 0, bosses = 1, useHorrorTitanBoss = false, requiresExtraction = false, staggerReinforcements = true,
                enemyHpScale = 1.10f, enemySpeedScale = 1.04f, completionBonusCash = 500,
                shortDesc = "BOUNTY HUNT • VIPER BOSS + 6 BODYGUARDS",
                storyNarrative = "Warlord 'Red Viper' holds the encrypted Master Keycard to the Black-Site Secret Lab. Hunt him down in the canyon outpost through his bodyguard detail and claim the keycard."
            },
            new StoryEpisodeDef {
                index = 5, code = "EP 06", title = "HANGAR PURGE", sceneName = "ArenaDepot", isCorridorSectors = false,
                soldiers = 4, zombies = 4, bosses = 1, useHorrorTitanBoss = false, requiresExtraction = false, staggerReinforcements = true,
                enemyHpScale = 1.12f, enemySpeedScale = 1.06f, completionBonusCash = 550,
                shortDesc = "MIXED SIEGE • 4 GUARDS + 4 ZOMBIES + BOSS",
                storyNarrative = "Using Viper's keycard, you trace the main staging hangar—where mercenaries unleash feral lab mutants to destroy the research mainframe before SWAT backup arrives."
            },
            new StoryEpisodeDef {
                index = 6, code = "EP 07", title = "BLACK-SITE AIRFIELD", sceneName = "MegaOutpost", isCorridorSectors = false,
                soldiers = 10, zombies = 0, bosses = 0, useHorrorTitanBoss = false, requiresExtraction = true,
                enemyHpScale = 1.15f, enemySpeedScale = 1.06f, completionBonusCash = 600,
                shortDesc = "220x220 BASE • 10 TOWER PATROLS + EXTRACT",
                storyNarrative = "You breach the massive 220x220 Black-Site Airfield concealing the Secret Lab Core. Neutralize the watchtower patrols and cross the tarmac to reach the underground lab elevator."
            },
            new StoryEpisodeDef {
                index = 7, code = "EP 08", title = "GRAVEYARD BREACH", sceneName = "MegaOutpost", isCorridorSectors = false,
                soldiers = 0, zombies = 11, bosses = 1, useHorrorTitanBoss = false, requiresExtraction = true, staggerReinforcements = true,
                enemyHpScale = 1.20f, enemySpeedScale = 1.10f, completionBonusCash = 650,
                shortDesc = "LAB SWARM • 11 ZOMBIES + 1 MUTANT BOSS",
                storyNarrative = "Bio-alarms blare across the airfield! Containment vents rupture as dozens of failed Omega test subjects erupt straight from the burial soil. Survive the outbreak and unlock the inner vault."
            },
            new StoryEpisodeDef {
                index = 8, code = "EP 09", title = "INNER LAB GAUNTLET", sceneName = "StoryCampaign", isCorridorSectors = true,
                soldiers = 8, zombies = 6, bosses = 1, useHorrorTitanBoss = true, requiresExtraction = true,
                enemyHpScale = 1.25f, enemySpeedScale = 1.10f, completionBonusCash = 750,
                shortDesc = "ELITE ROUTE • ARMORED GUARDS + HORROR TITAN",
                storyNarrative = "Inside the Inner Secret Lab Corridor, Syndicate elites release their deadliest prototype—a horned Horror Titan wielding a spiked war hammer—to stall you before reaching the Antidote Chamber."
            },
            new StoryEpisodeDef {
                index = 9, code = "EP 10", title = "LAB CORE: THE ANTIDOTE", sceneName = "MegaOutpost", isCorridorSectors = false,
                soldiers = 4, zombies = 6, bosses = 1, useHorrorTitanBoss = true, requiresExtraction = true, isAntidoteFinale = true, staggerReinforcements = true,
                enemyHpScale = 1.32f, enemySpeedScale = 1.12f, completionBonusCash = 1000,
                shortDesc = "FINALE • DEFEAT HAMMER TITAN & CLAIM ANTIDOTE",
                storyNarrative = "THE SECRET LAB CORE: Humanity's only cure sits on the central altar. Slay the terrifying OMEGA HAMMER TITAN and his mutated horde, then grab the glowing ANTIDOTE SERUM to end the nightmare forever!"
            }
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
        private readonly List<SoldierBot> _reinforcementWave = new List<SoldierBot>();
        private bool _reinforcementsReleased;
        private bool _antidoteSpawned;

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
            _reinforcementsReleased = false;
            _antidoteSpawned = false;

            for (int i = 0; i < 4; i++) _sectorEnemies[i].Clear();
            _arenaEnemies.Clear();
            _reinforcementWave.Clear();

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
            EnsureBeaconVisual(false);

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

            // Use up to target episode enemy total (max 17 corridor slots) so rooms stay crisp, never overcrowded
            var bots = new List<SoldierBot>(SoldierBot.ActiveBots);
            bots.Sort((a, b) => a.SpawnPos.z.CompareTo(b.SpawnPos.z));

            int soldiersLeft = ActiveEpisode.soldiers;
            int zombiesLeft = ActiveEpisode.zombies;
            int bossesLeft = ActiveEpisode.bosses;
            int needed = Mathf.Clamp(soldiersLeft + zombiesLeft + bossesLeft, 4, bots.Count);

            // Pick evenly across the 4 sectors (keeping bosses at end)
            for (int i = 0; i < bots.Count; i++)
            {
                SoldierBot bot = bots[i];
                if (bot == null) continue;
                if (i >= needed)
                {
                    bot.gameObject.SetActive(false);
                    continue;
                }

                float z = bot.SpawnPos.z;
                int sec = z < -56f ? 0 : (z < 14f ? 1 : (z < 78f ? 2 : 3));

                bool makeBoss = bossesLeft > 0 && i >= needed - bossesLeft;
                bool makeZombie = makeBoss || (zombiesLeft > 0 && (sec >= 2 || soldiersLeft <= 0));
                if (makeBoss) bossesLeft--;
                else if (makeZombie) zombiesLeft--;
                else soldiersLeft--;

                bot.DisableRespawn = true;
                bot.HoldInStandby = sec > 0;
                bot.ApplyMatchRole(
                    makeZombie ? TeamSide.Zombie : TeamSide.Hostile,
                    makeZombie,
                    ActiveEpisode.index >= 7 ? 2 : 1,
                    makeBoss,
                    makeBoss && ActiveEpisode.useHorrorTitanBoss);
                _sectorEnemies[sec].Add(bot);
            }
        }

        private void SetupArenaMission()
        {
            _extractionPos = new Vector3(0f, 0.1f, 0f);
            if (ActiveEpisode.requiresExtraction)
                EnsureArenaExtractionPad();
            EnsureBeaconVisual(false);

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

            var spawnPoints = new List<Vector3>();
            GameObject wpRoot = GameObject.Find("Waypoints");
            if (wpRoot != null)
            {
                for (int i = 0; i < wpRoot.transform.childCount; i++)
                    spawnPoints.Add(wpRoot.transform.GetChild(i).position);
            }
            if (spawnPoints.Count == 0)
                spawnPoints.Add(new Vector3(0f, 0f, 22f));

            Vector3 playerPos = GameLoop.Instance?.Player != null ? GameLoop.Instance.Player.transform.position : Vector3.zero;
            int sLeft = ActiveEpisode.soldiers;
            int zLeft = ActiveEpisode.zombies;
            int bLeft = ActiveEpisode.bosses;
            int wave1Limit = ActiveEpisode.staggerReinforcements ? Mathf.CeilToInt(total * 0.52f) : total;

            for (int i = 0; i < total && i < spawned.Count; i++)
            {
                SoldierBot bot = spawned[i];
                bool makeBoss = bLeft > 0 && i >= total - bLeft;
                bool makeZombie = makeBoss || (sLeft <= 0 && zLeft > 0) || (zLeft > 0 && i % 2 == 1 && sLeft > 0);
                if (makeBoss) bLeft--;
                else if (makeZombie) zLeft--;
                else sLeft--;

                Vector3 anchor = spawnPoints[i % spawnPoints.Count];
                Vector2 jitter = UnityEngine.Random.insideUnitCircle * 5.0f;
                Vector3 candidate = makeBoss ? new Vector3(0f, 0f, 34f) : (anchor + new Vector3(jitter.x, 0f, jitter.y));
                if (!makeBoss && Vector3.Distance(candidate, playerPos) < 24f)
                    candidate = playerPos + (candidate - playerPos).normalized * 26f;
                if (NavMesh.SamplePosition(candidate, out NavMeshHit nh, 10f, NavMesh.AllAreas))
                    bot.SetSpawnPoint(nh.position, Quaternion.LookRotation((playerPos - nh.position).normalized));

                bool isWave2 = i >= wave1Limit;
                bot.DisableRespawn = true;
                bot.HoldInStandby = isWave2;
                bot.ApplyMatchRole(
                    makeZombie ? TeamSide.Zombie : TeamSide.Hostile,
                    makeZombie,
                    ActiveEpisode.index >= 6 ? 2 : 1,
                    makeBoss,
                    makeBoss && ActiveEpisode.useHorrorTitanBoss);
                if (isWave2)
                {
                    bot.gameObject.SetActive(false);
                    _reinforcementWave.Add(bot);
                }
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

        public void CollectAntidote()
        {
            if (MissionCompleted) return;
            AudioManager.Instance?.PlayMilestone(true);
            CompleteEpisodeSuccess();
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
                    EnsureBeaconVisual(true);
                    UpdateBeaconVisual(_extractionPos);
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
                    UpdateBeaconVisual(_extractionPos);
                    if (ObjectiveDistanceMeters <= 6.2f)
                    {
                        CompleteEpisodeSuccess();
                        return;
                    }
                }
                else
                {
                    Vector3 gatePos = CurrentSector < 3 ? _gateTargetPositions[CurrentSector] : _extractionPos;
                    ObjectiveDistanceMeters = FlatDist(player.transform.position, gatePos);
                }
            }

            UpdateObjectiveState();
        }

        private void TickArenaMission()
        {
            // Release staggered Wave 2 reinforcements once Wave 1 is cleared (prevents tiny-room crowding!)
            if (!_reinforcementsReleased && _reinforcementWave.Count > 0)
            {
                int activeAlive = 0;
                for (int i = 0; i < _arenaEnemies.Count; i++)
                {
                    SoldierBot b = _arenaEnemies[i];
                    if (b != null && b.gameObject.activeInHierarchy && !b.IsDead) activeAlive++;
                }
                if (activeAlive == 0)
                {
                    _reinforcementsReleased = true;
                    for (int i = 0; i < _reinforcementWave.Count; i++)
                    {
                        SoldierBot rb = _reinforcementWave[i];
                        if (rb == null) continue;
                        rb.gameObject.SetActive(true);
                        rb.HoldInStandby = false;
                        if (rb.IsZombie) rb.TriggerEmergeFromGround();
                    }
                    string warn = ActiveEpisode.useHorrorTitanBoss
                        ? "WARNING: OMEGA HAMMER TITAN HAS ENTERED THE LAB!"
                        : "ENEMY REINFORCEMENTS INCOMING!";
                    GameLoop.Instance?.NotifyPickup(warn, Palette.BossCrimson);
                }
            }

            RemainingEnemies = CountAliveInList(_arenaEnemies);
            if (!ExtractionUnlocked && RemainingEnemies == 0)
            {
                if (!ActiveEpisode.requiresExtraction)
                {
                    CompleteEpisodeSuccess();
                    return;
                }
                ExtractionUnlocked = true;
                SetRendererGlow(_extractionRing, ActiveEpisode.isAntidoteFinale ? new Color(0.06f, 0.38f, 0.34f) : Palette.HealthGreen, 0.45f);
                EnsureBeaconVisual(true);
                UpdateBeaconVisual(_extractionPos);

                if (ActiveEpisode.isAntidoteFinale && !_antidoteSpawned)
                {
                    _antidoteSpawned = true;
                    PickupItem.SpawnRuntimeDrop(PickupType.Antidote, _extractionPos);
                    GameLoop.Instance.AddStoryCash(400, "TITAN DEFEATED! PICK UP THE ANTIDOTE AT THE LAB CORE!");
                }
                else
                {
                    GameLoop.Instance.AddStoryCash(200, $"{ActiveEpisode.code} CLEAR — REACH EXTRACTION BEACON!");
                }
                AudioManager.Instance?.PlayMilestone(true);
            }

            PlayerFPSController player = GameLoop.Instance.Player;
            if (player != null && !player.IsDead)
            {
                if (ExtractionUnlocked)
                {
                    ObjectiveDistanceMeters = FlatDist(player.transform.position, _extractionPos);
                    UpdateBeaconVisual(_extractionPos);
                    if (!ActiveEpisode.isAntidoteFinale && ObjectiveDistanceMeters <= 6.2f)
                    {
                        CompleteEpisodeSuccess();
                        return;
                    }
                }
                else
                {
                    ObjectiveDistanceMeters = FlatDist(player.transform.position, _extractionPos);
                }
            }

            UpdateObjectiveState();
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
                2 => $"GATE 2 OPEN +${bonus} — ZOMBIES RISING FROM THE GROUND!",
                _ => $"FINAL GATE OPEN +${bonus} — DEFEAT LAB BOSS & EXTRACT!"
            };
            GameLoop.Instance?.AddStoryCash(bonus, label);
            AudioManager.Instance?.PlayBuyConfirm();

            if (GameLoop.Instance?.Player != null && CurrentSector < _checkpoints.Length)
                GameLoop.Instance.Player.SetRespawnPoint(_checkpoints[CurrentSector], Quaternion.identity);

            foreach (SoldierBot bot in _sectorEnemies[CurrentSector])
            {
                if (bot == null) continue;
                bot.HoldInStandby = false;
                if (bot.IsZombie) bot.TriggerEmergeFromGround();
            }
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

        private static float FlatDist(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        private void UpdateObjectiveState()
        {
            if (ActiveEpisode == null) return;
            if (ExtractionUnlocked)
            {
                ObjectiveText = ActiveEpisode.isAntidoteFinale
                    ? $"{ActiveEpisode.code}: CLAIM ANTIDOTE SERUM ({ObjectiveDistanceMeters:F0}m)"
                    : $"{ActiveEpisode.code}: REACH EXTRACTION PAD ({ObjectiveDistanceMeters:F0}m)";
                return;
            }
            if (ActiveEpisode.isCorridorSectors)
            {
                int alive = CountAliveInList(_sectorEnemies[CurrentSector]);
                ObjectiveText = $"{ActiveEpisode.code} • SEC {CurrentSector + 1}/4: CLEAR ENEMIES ({alive} LEFT)";
            }
            else
            {
                ObjectiveText = $"{ActiveEpisode.code} • {ActiveEpisode.title}: {RemainingEnemies} ENEMIES LEFT";
            }
        }

        private void EnsureBeaconVisual(bool visible)
        {
            if (_beaconPillar == null)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "StoryExtractionBeacon";
                Destroy(go.GetComponent<Collider>());
                go.transform.localScale = new Vector3(0.35f, 8f, 0.35f);
                _beaconRenderer = go.GetComponent<Renderer>();
                Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material mat = new Material(lit);
                Color col = ActiveEpisode != null && ActiveEpisode.isAntidoteFinale ? new Color(0.15f, 0.95f, 0.85f) : Palette.HealthGreen;
                mat.color = col;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", col * 1.6f);
                _beaconRenderer.sharedMaterial = mat;
                _beaconPillar = go.transform;
            }
            _beaconPillar.gameObject.SetActive(visible);
        }

        private void UpdateBeaconVisual(Vector3 target)
        {
            if (_beaconPillar == null || !_beaconPillar.gameObject.activeSelf) return;
            _beaconPillar.position = new Vector3(target.x, 8f + Mathf.Sin(Time.time * 3f) * 0.5f, target.z);
        }

        private static IEnumerator SlideGateOpenRoutine(Transform gate)
        {
            if (gate == null) yield break;
            var obs = gate.GetComponent<NavMeshObstacle>();
            if (obs != null) obs.enabled = false;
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

        private static void SetRendererGlow(Renderer rend, Color col, float emissionMult = 1.6f)
        {
            if (rend == null || rend.sharedMaterial == null) return;
            Material m = new Material(rend.sharedMaterial);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", col * emissionMult);
            rend.sharedMaterial = m;
        }
    }
}
