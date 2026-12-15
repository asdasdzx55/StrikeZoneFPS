using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StrikeZone
{
    public enum GameState
    {
        Title,
        Playing,
        Paused,
        Ended
    }

    public enum TeamSide
    {
        Swat,
        Hostile,
        Zombie
    }

    public enum GameModeType
    {
        TeamDeathmatch,
        ZombieSurvival,
        StoryCampaign
    }

    public enum DifficultyLevel
    {
        Easy = 0,
        Medium = 1,
        Hard = 2
    }

    public struct KillFeedEntry
    {
        public string killer;
        public string victim;
        public string weapon;
        public bool headshot;
        public TeamSide killerTeam;
        public float timestamp;
    }

    /// <summary>
    /// Single owner of match state, shell state (Title/Playing/Paused/Ended), economy, and kill feed.
    /// </summary>
    public class GameLoop : MonoBehaviour
    {
        public static GameLoop Instance { get; private set; }

        [Header("Match Rules")]
        [SerializeField] private int targetKills = 15;
        [SerializeField] private float matchDurationSeconds = 180f;
        [SerializeField] private int startingCash = 450;

        public GameState State { get; private set; } = GameState.Title;
        public GameModeType SelectedMode { get; private set; } = GameModeType.TeamDeathmatch;
        public DifficultyLevel SelectedDifficulty { get; private set; } = DifficultyLevel.Medium;
        public TeamSide PlayerTeam { get; private set; } = TeamSide.Swat;
        public float SelectedDurationSeconds { get; private set; } = 180f;
        public int SelectedMapIndex { get; private set; }
        public int SelectedPrimaryIndex { get; private set; }
        public int SelectedSecondaryIndex { get; private set; }
        public int SelectedStoryEpisode { get; private set; }
        public int UnlockedStoryEpisode { get; private set; }
        public bool JustUnlockedNextEpisode { get; private set; }
        public int ZombieWave { get; private set; } = 1;
        public int ZombieKills { get; private set; }
        public int ZombieScore { get; private set; }

        public static readonly string[] MapSceneNames = { "ArenaDepot", "DesertOutpost", "MegaOutpost", "SecretLabCore" };

        public const int MaxRevivesPerMatch = 3;
        public const int PointsPerKill = 150;
        public const int PointsPerHeadshot = 75;

        public bool LastMatchWon { get; private set; }

        public int SwatScore { get; private set; }
        public int HostileScore { get; private set; }
        public float MatchTimeRemaining { get; private set; }
        public int TargetKills => targetKills;

        public int WalletCash { get; private set; }
        public int RevivesRemaining { get; private set; } = MaxRevivesPerMatch;
        public int BonusPoints { get; private set; }
        public int LastMatchPoints { get; private set; }
        public int LastCashConverted { get; private set; }
        private int _onlineAssignedSlot;

        public int PlayerKills { get; private set; }
        public int PlayerHeadshots { get; private set; }
        public int PlayerDeaths { get; private set; }
        public int ShotsFired { get; private set; }
        public int ShotsHit { get; private set; }

        public bool AreSkirmishModesUnlocked => UnlockedStoryEpisode >= 1 || (StoreManager.Instance != null && StoreManager.Instance.HasVipPass);
        public bool HasUnlockedAnyPrimary
        {
            get
            {
                if (StoreManager.Instance != null && StoreManager.Instance.HasVipPass) return true;
                return _unlockedWeapons.Contains("smg_mp")
                    || _unlockedWeapons.Contains("shotgun_m870")
                    || _unlockedWeapons.Contains("hk416")
                    || _unlockedWeapons.Contains("ak_heavy")
                    || _unlockedWeapons.Contains("awp_sniper");
            }
        }

        private readonly HashSet<string> _unlockedWeapons = new HashSet<string>();

        public float AccuracyPercent => ShotsFired > 0 ? (100f * ShotsHit / ShotsFired) : 0f;
        public int MatchScore => Mathf.Max(0, PlayerKills * PointsPerKill + PlayerHeadshots * PointsPerHeadshot + BonusPoints + (LastMatchWon ? 500 : 0) - PlayerDeaths * 25);

        public readonly List<KillFeedEntry> KillFeed = new List<KillFeedEntry>();

        public event Action<GameState> StateChanged;
        public event Action ScoresChanged;
        public event Action<KillFeedEntry> KillLogged;
        public event Action<string, Color> FloatingBannerRequested;
        public event Action<PlayerFPSController> PlayerRegistered;
        public event Action LobbyOptionsChanged;

        public PlayerFPSController Player { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;
            StoreManager.EnsureExists();
            AdManager.EnsureExists();

            WalletCash = Mathf.Max(0, PlayerPrefs.GetInt("StrikeZone_WalletCash", 0));
            LoadUnlockedWeapons();

            SelectedMode = (GameModeType)PlayerPrefs.GetInt("StrikeZone_Mode", (int)GameModeType.StoryCampaign);
            SelectedDifficulty = (DifficultyLevel)Mathf.Clamp(PlayerPrefs.GetInt("StrikeZone_Difficulty", (int)DifficultyLevel.Medium), 0, 2);
            int savedTeam = PlayerPrefs.GetInt("StrikeZone_Team", (int)TeamSide.Swat);
            PlayerTeam = savedTeam == (int)TeamSide.Hostile ? TeamSide.Hostile : TeamSide.Swat;
            SelectedDurationSeconds = PlayerPrefs.GetFloat("StrikeZone_Duration", matchDurationSeconds);
            SelectedMapIndex = Mathf.Clamp(PlayerPrefs.GetInt("StrikeZone_Map", 0), 0, MapSceneNames.Length - 1);
            SelectedPrimaryIndex = Mathf.Clamp(PlayerPrefs.GetInt("StrikeZone_Primary", 2), 0, 4);
            SelectedSecondaryIndex = Mathf.Clamp(PlayerPrefs.GetInt("StrikeZone_Secondary", 0), 0, 1);
            UnlockedStoryEpisode = Mathf.Clamp(PlayerPrefs.GetInt("StrikeZone_StoryUnlocked", 0), 0, StoryMissionManager.Episodes.Length - 1);
            SelectedStoryEpisode = Mathf.Clamp(PlayerPrefs.GetInt("StrikeZone_StoryEpisode", 0), 0, UnlockedStoryEpisode);
            if (!AreSkirmishModesUnlocked)
                SelectedMode = GameModeType.StoryCampaign;
            MatchTimeRemaining = SelectedDurationSeconds;
            RevivesRemaining = MaxRevivesPerMatch;
        }

        private void LoadUnlockedWeapons()
        {
            _unlockedWeapons.Clear();
            _unlockedWeapons.Add("m1911");
            string raw = PlayerPrefs.GetString("StrikeZone_UnlockedWeapons", "m1911");
            if (!string.IsNullOrEmpty(raw))
            {
                string[] parts = raw.Split(',');
                for (int i = 0; i < parts.Length; i++)
                {
                    string id = parts[i].Trim();
                    if (!string.IsNullOrEmpty(id)) _unlockedWeapons.Add(id);
                }
            }
        }

        private void SaveUnlockedWeapons()
        {
            PlayerPrefs.SetString("StrikeZone_UnlockedWeapons", string.Join(",", _unlockedWeapons));
            PlayerPrefs.SetInt("StrikeZone_WalletCash", WalletCash);
            PlayerPrefs.Save();
        }

        public bool IsWeaponUnlocked(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId) || weaponId == "m1911" || weaponId == "knife") return true;
            if (StoreManager.Instance != null && StoreManager.Instance.HasVipPass) return true;
            return _unlockedWeapons.Contains(weaponId);
        }

        public bool TryPurchaseWeaponInLobby(WeaponConfig cfg, out string message)
        {
            if (cfg == null)
            {
                message = "INVALID WEAPON";
                return false;
            }
            if (IsWeaponUnlocked(cfg.id))
            {
                SelectWeaponIfUnlocked(cfg);
                message = $"{cfg.displayName} EQUIPPED";
                return true;
            }
            if (WalletCash < cfg.cost)
            {
                message = $"NEED ${cfg.cost - WalletCash:N0} MORE";
                return false;
            }

            WalletCash -= cfg.cost;
            _unlockedWeapons.Add(cfg.id);
            SaveUnlockedWeapons();
            SelectWeaponIfUnlocked(cfg);
            AudioManager.Instance?.PlayBuyConfirm();
            LobbyOptionsChanged?.Invoke();
            message = $"UNLOCKED {cfg.displayName}!";
            return true;
        }

        public void SelectWeaponIfUnlocked(WeaponConfig cfg)
        {
            if (cfg == null || !IsWeaponUnlocked(cfg.id)) return;
            if (cfg.slotIndex == 1)
            {
                SelectedSecondaryIndex = cfg.id == "deagle_gold" ? 1 : 0;
                PlayerPrefs.SetInt("StrikeZone_Secondary", SelectedSecondaryIndex);
            }
            else if (cfg.slotIndex == 0)
            {
                SelectedPrimaryIndex = cfg.id switch
                {
                    "ak_heavy" => 1,
                    "smg_mp" => 2,
                    "awp_sniper" => 3,
                    "shotgun_m870" => 4,
                    _ => 0
                };
                PlayerPrefs.SetInt("StrikeZone_Primary", SelectedPrimaryIndex);
            }
            PlayerPrefs.Save();
            LobbyOptionsChanged?.Invoke();
        }

        public void AddWalletCash(int amount, string reasonBanner = null)
        {
            if (amount <= 0) return;
            WalletCash += amount;
            PlayerPrefs.SetInt("StrikeZone_WalletCash", WalletCash);
            PlayerPrefs.Save();
            LobbyOptionsChanged?.Invoke();
            if (!string.IsNullOrEmpty(reasonBanner))
                FloatingBannerRequested?.Invoke(reasonBanner, Palette.Accent);
        }

        private System.Collections.IEnumerator Start()
        {
            if (PlayerPrefs.GetInt("StrikeZone_AutoStart", 0) == 1)
            {
                PlayerPrefs.DeleteKey("StrikeZone_AutoStart");
                yield return null;
                StartRun();
                yield break;
            }
            yield return null;
            if (NetworkSessionService.IsPureClient && NetworkMatchSync.Instance != null && NetworkMatchSync.Instance.NetMatchPhase.Value == 1 && State == GameState.Title)
            {
                BeginOnlineMatchFromNetwork(
                    (GameModeType)NetworkMatchSync.Instance.NetMode.Value,
                    NetworkMatchSync.Instance.NetMapIndex.Value,
                    NetworkMatchSync.Instance.NetMatchTime.Value,
                    NetworkMatchSync.Instance.NetBotCount.Value);
            }
        }

        public void SetLobbyOptions(GameModeType mode, TeamSide team, float durationSeconds, int mapIndex = -1, int primaryIndex = -1, int secondaryIndex = -1, int difficultyIndex = -1)
        {
            if (!AreSkirmishModesUnlocked && mode != GameModeType.StoryCampaign)
                mode = GameModeType.StoryCampaign;
            SelectedMode = mode;
            PlayerTeam = team == TeamSide.Hostile ? TeamSide.Hostile : TeamSide.Swat;
            SelectedDurationSeconds = Mathf.Clamp(durationSeconds, 60f, 600f);
            if (mapIndex >= 0 && mapIndex < MapSceneNames.Length)
                SelectedMapIndex = mapIndex;
            if (primaryIndex >= 0 && primaryIndex <= 4)
                SelectedPrimaryIndex = primaryIndex;
            if (secondaryIndex >= 0 && secondaryIndex <= 1)
                SelectedSecondaryIndex = secondaryIndex;
            if (difficultyIndex >= 0 && difficultyIndex <= 2)
                SelectedDifficulty = (DifficultyLevel)difficultyIndex;
            MatchTimeRemaining = SelectedDurationSeconds;
            PlayerPrefs.SetInt("StrikeZone_Mode", (int)SelectedMode);
            PlayerPrefs.SetInt("StrikeZone_Team", (int)PlayerTeam);
            PlayerPrefs.SetFloat("StrikeZone_Duration", SelectedDurationSeconds);
            PlayerPrefs.SetInt("StrikeZone_Map", SelectedMapIndex);
            PlayerPrefs.SetInt("StrikeZone_Primary", SelectedPrimaryIndex);
            PlayerPrefs.SetInt("StrikeZone_Secondary", SelectedSecondaryIndex);
            PlayerPrefs.SetInt("StrikeZone_Difficulty", (int)SelectedDifficulty);
            LobbyOptionsChanged?.Invoke();
        }

        public float DifficultyHealthMult => SelectedDifficulty == DifficultyLevel.Easy ? 0.75f : (SelectedDifficulty == DifficultyLevel.Hard ? 1.35f : 1.0f);
        public float DifficultyDamageMult => SelectedDifficulty == DifficultyLevel.Easy ? 0.60f : (SelectedDifficulty == DifficultyLevel.Hard ? 1.45f : 1.0f);
        public float DifficultySpreadMult => SelectedDifficulty == DifficultyLevel.Easy ? 1.90f : (SelectedDifficulty == DifficultyLevel.Hard ? 0.45f : 1.0f);
        public float DifficultyFireIntervalMult => SelectedDifficulty == DifficultyLevel.Easy ? 1.45f : (SelectedDifficulty == DifficultyLevel.Hard ? 0.68f : 1.0f);
        public float DifficultySpeedMult => SelectedDifficulty == DifficultyLevel.Easy ? 0.85f : (SelectedDifficulty == DifficultyLevel.Hard ? 1.18f : 1.0f);
        public float DifficultyDetectMult => SelectedDifficulty == DifficultyLevel.Easy ? 0.82f : (SelectedDifficulty == DifficultyLevel.Hard ? 1.30f : 1.0f);
        public float DifficultyReactionDelay => SelectedDifficulty == DifficultyLevel.Easy ? 0.55f : (SelectedDifficulty == DifficultyLevel.Hard ? 0.05f : 0.24f);

        public WeaponConfig CreateSelectedPrimary()
        {
            return SelectedPrimaryIndex switch
            {
                1 => WeaponConfig.CreateHeavyRifle(),
                2 => WeaponConfig.CreateCompactSmg(),
                3 => WeaponConfig.CreateSniperAwp(),
                4 => WeaponConfig.CreateShotgunM870(),
                _ => WeaponConfig.CreateHK416()
            };
        }

        public WeaponConfig CreateSelectedSecondary()
        {
            return SelectedSecondaryIndex == 1
                ? WeaponConfig.CreateDesertEagle()
                : WeaponConfig.CreateM1911();
        }

        public void SetStoryEpisode(int episodeIndex)
        {
            episodeIndex = Mathf.Clamp(episodeIndex, 0, StoryMissionManager.Episodes.Length - 1);
            if (episodeIndex > UnlockedStoryEpisode) return;
            SelectedStoryEpisode = episodeIndex;
            PlayerPrefs.SetInt("StrikeZone_StoryEpisode", SelectedStoryEpisode);
            LobbyOptionsChanged?.Invoke();
        }

        public bool IsEpisodeUnlocked(int episodeIndex) => episodeIndex >= 0 && episodeIndex <= UnlockedStoryEpisode;

        public void BeginMatchFromLobby()
        {
            string targetScene = SelectedMode == GameModeType.StoryCampaign
                ? StoryMissionManager.GetEpisode(SelectedStoryEpisode).sceneName
                : MapSceneNames[Mathf.Clamp(SelectedMapIndex, 0, MapSceneNames.Length - 1)];
            if (SceneManager.GetActiveScene().name != targetScene && Application.CanStreamedLevelBeLoaded(targetScene))
            {
                PlayerPrefs.SetInt("StrikeZone_AutoStart", 1);
                PlayerPrefs.Save();
                SceneManager.LoadScene(targetScene);
                return;
            }
            StartRun();
        }

        public void LaunchSelectedStoryEpisode()
        {
            Time.timeScale = 1f;
            SetState(GameState.Title);
            BeginMatchFromLobby();
        }

        public void RegisterPlayer(PlayerFPSController player)
        {
            Player = player;
            if (State == GameState.Playing && NetworkSessionService.IsOnlineActive && Player != null)
            {
                ConfigureSceneForOnlineMatch(NetworkMatchSync.Instance != null ? NetworkMatchSync.Instance.NetBotCount.Value : 0);
                NetworkPlayerAvatar.LocalAvatar?.SyncPositionAndLoadoutImmediate();
                NetworkPlayerAvatar.RefreshAllRemoteIndicators();
            }
            PlayerRegistered?.Invoke(player);
        }

        private void Update()
        {
            if (State == GameState.Title && NetworkSessionService.IsPureClient && NetworkMatchSync.Instance != null && NetworkMatchSync.Instance.NetMatchPhase.Value == 1)
            {
                BeginOnlineMatchFromNetwork(
                    (GameModeType)NetworkMatchSync.Instance.NetMode.Value,
                    NetworkMatchSync.Instance.NetMapIndex.Value,
                    NetworkMatchSync.Instance.NetMatchTime.Value,
                    NetworkMatchSync.Instance.NetBotCount.Value);
                return;
            }
            if (State != GameState.Playing) return;
            if (NetworkSessionService.IsPureClient) return;

            MatchTimeRemaining -= Time.deltaTime;
            if (MatchTimeRemaining <= 0f)
            {
                MatchTimeRemaining = 0f;
                bool won = SelectedMode switch
                {
                    GameModeType.ZombieSurvival => true,
                    GameModeType.StoryCampaign => StoryMissionManager.Instance != null && StoryMissionManager.Instance.MissionCompleted,
                    _ => PlayerTeam == TeamSide.Swat ? SwatScore >= HostileScore : HostileScore >= SwatScore
                };
                EndMatch(won);
            }
        }

        public void GetDeterministicTeamSpawn(TeamSide team, int slotIndex, out Vector3 spawnPos, out Quaternion spawnRot)
        {
            var swatAnchors = new List<Vector3>();
            var hostileAnchors = new List<Vector3>();
            Vector3 playerInitial = Player != null ? Player.InitialSceneSpawnPos : new Vector3(0f, 0.1f, -38f);

            var allBots = FindObjectsByType<SoldierBot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allBots.Length; i++)
            {
                SoldierBot b = allBots[i];
                if (b == null) continue;
                Vector3 anchorPos = b.InitialSceneSpawnPos != Vector3.zero ? b.InitialSceneSpawnPos : b.transform.position;
                if (b.OriginalTeam == TeamSide.Hostile)
                    hostileAnchors.Add(anchorPos);
                else
                    swatAnchors.Add(anchorPos);
            }

            // Include scene's default Player start inside SWAT anchors (sorted so Team Slot 0 gets dedicated HQ point)
            swatAnchors.Sort((a, b) => a.z.CompareTo(b.z));
            swatAnchors.Insert(0, playerInitial);

            hostileAnchors.Sort((a, b) => b.z.CompareTo(a.z));
            if (hostileAnchors.Count == 0)
            {
                Vector3 opposite = new Vector3(-playerInitial.x, playerInitial.y, -playerInitial.z);
                hostileAnchors.Add(opposite);
            }

            List<Vector3> pool = team == TeamSide.Hostile ? hostileAnchors : swatAnchors;
            int idx = Mathf.Abs(slotIndex) % pool.Count;
            int wrapTier = Mathf.Abs(slotIndex) / pool.Count;
            Vector3 anchor = pool[idx];

            // Look from own base toward enemy base center
            Vector3 enemyRef = team == TeamSide.Hostile ? swatAnchors[0] : hostileAnchors[0];
            Vector3 lookFlat = enemyRef - anchor;
            lookFlat.y = 0f;
            spawnRot = lookFlat.sqrMagnitude > 0.25f ? Quaternion.LookRotation(lookFlat.normalized) : Quaternion.Euler(0f, team == TeamSide.Hostile ? 180f : 0f, 0f);

            float[] latOffsets = { 0f, 2.8f, -2.8f, 5.2f, -5.2f };
            float lateral = wrapTier > 0 ? latOffsets[wrapTier % latOffsets.Length] : 0f;
            Vector3 rightDir = spawnRot * Vector3.right;
            Vector3 candidate = anchor + rightDir * lateral;

            if (UnityEngine.AI.NavMesh.SamplePosition(candidate, out UnityEngine.AI.NavMeshHit nh, 8f, UnityEngine.AI.NavMesh.AllAreas))
                spawnPos = new Vector3(nh.position.x, Mathf.Max(0.08f, nh.position.y + 0.05f), nh.position.z);
            else
                spawnPos = new Vector3(candidate.x, Mathf.Max(0.08f, candidate.y), candidate.z);
        }

        public void ApplyOnlineAssignedTeam(TeamSide assigned, int slotIndex = -1)
        {
            if (SelectedMode == GameModeType.ZombieSurvival) assigned = TeamSide.Swat;
            PlayerTeam = assigned;
            if (slotIndex >= 0) _onlineAssignedSlot = slotIndex;

            if (State == GameState.Playing && Player != null)
            {
                GetDeterministicTeamSpawn(PlayerTeam, _onlineAssignedSlot, out Vector3 spPos, out Quaternion spRot);
                Player.ConfigureForMatch(PlayerTeam, 2.5f);
                Player.SetRespawnPoint(spPos, spRot);
                Player.TeleportTo(spPos, spRot);
                NetworkPlayerAvatar.LocalAvatar?.SyncPositionAndLoadoutImmediate();
                NetworkPlayerAvatar.RefreshAllRemoteIndicators();
                ScoresChanged?.Invoke();
            }
        }

        public void BeginOnlineMatchFromNetwork(GameModeType mode, int mapIndex, float durationSeconds, int onlineBotCount = -1, TeamSide? authoritativeTeam = null, int authoritativeSlot = -1)
        {
            SelectedMode = mode == GameModeType.ZombieSurvival ? GameModeType.ZombieSurvival : GameModeType.TeamDeathmatch;
            SelectedMapIndex = Mathf.Clamp(mapIndex, 0, MapSceneNames.Length - 1);
            if (SelectedMode == GameModeType.ZombieSurvival)
            {
                PlayerTeam = TeamSide.Swat;
            }
            else if (authoritativeTeam.HasValue)
            {
                PlayerTeam = authoritativeTeam.Value;
            }
            else if (NetworkPlayerAvatar.LocalAvatar != null)
            {
                PlayerTeam = (TeamSide)NetworkPlayerAvatar.LocalAvatar.NetTeam.Value;
            }
            else if (NetworkSessionService.Instance != null)
            {
                PlayerTeam = NetworkSessionService.Instance.OnlinePreferredSide;
            }

            if (authoritativeSlot >= 0)
                _onlineAssignedSlot = authoritativeSlot;
            else if (NetworkPlayerAvatar.LocalAvatar != null)
                _onlineAssignedSlot = NetworkPlayerAvatar.LocalAvatar.NetTeamSlot.Value;

            int botCount = onlineBotCount >= 0
                ? Mathf.Clamp(onlineBotCount, 0, 10)
                : (NetworkMatchSync.Instance != null ? Mathf.Clamp(NetworkMatchSync.Instance.NetBotCount.Value, 0, 10) : 0);

            SwatScore = 0;
            HostileScore = 0;
            ZombieWave = 1;
            ZombieKills = 0;
            ZombieScore = 0;
            PlayerKills = 0;
            PlayerHeadshots = 0;
            PlayerDeaths = 0;
            ShotsFired = 0;
            ShotsHit = 0;
            BonusPoints = 0;
            LastMatchPoints = 0;
            LastCashConverted = 0;
            RevivesRemaining = MaxRevivesPerMatch;
            MatchTimeRemaining = Mathf.Clamp(durationSeconds, 60f, 600f);
            JustUnlockedNextEpisode = false;
            KillFeed.Clear();

            ConfigureSceneForOnlineMatch(botCount);
            NetworkPlayerAvatar.LocalAvatar?.SyncPositionAndLoadoutImmediate();
            NetworkPlayerAvatar.RefreshAllRemoteIndicators();
            SetState(GameState.Playing);
            ScoresChanged?.Invoke();

            string botTag = botCount == 0 ? "PLAYERS ONLY (0 BOTS)" : $"{botCount} BOTS";
            string sideTag = PlayerTeam == TeamSide.Hostile ? "HOSTILE RED" : "SWAT BLUE";
            string banner = SelectedMode == GameModeType.ZombieSurvival
                ? $"ONLINE CO-OP ZOMBIE SURVIVAL ({botCount} ZOMBIES) — SURVIVE TOGETHER!"
                : $"ONLINE TEAM MATCH ({botTag}) — YOUR SIDE: {sideTag}!";
            FloatingBannerRequested?.Invoke(banner, SelectedMode == GameModeType.ZombieSurvival ? Palette.BossCrimson : (PlayerTeam == TeamSide.Hostile ? Palette.DangerRed : Palette.ArmorBlue));
        }

        private void ConfigureSceneForOnlineMatch(int botCount)
        {
            if (NetworkMatchSync.Instance != null)
                NetworkMatchSync.Instance.EnsureDeterministicOnlineBotPool(botCount);

            var orderedBots = NetworkMatchSync.Instance != null && NetworkMatchSync.Instance.SceneBots.Count > 0
                ? NetworkMatchSync.Instance.SceneBots
                : SoldierBot.ActiveBots;

            WeaponConfig unlockedPrimary = ResolveUnlockedPrimary();
            WeaponConfig unlockedSecondary = ResolveUnlockedSecondary();
            if (Player != null)
            {
                GetDeterministicTeamSpawn(PlayerTeam, _onlineAssignedSlot, out Vector3 spPos, out Quaternion spRot);
                Player.ConfigureForMatch(PlayerTeam, SelectedMode == GameModeType.ZombieSurvival ? 3.0f : 2.5f);
                Player.SetRespawnPoint(spPos, spRot);
                Player.TeleportTo(spPos, spRot);

                if (unlockedPrimary != null)
                    Player.Arsenal?.ApplyLoadout(unlockedPrimary, unlockedSecondary);
                else
                    Player.Arsenal?.ApplyPistolOnlyLoadout(unlockedSecondary);
            }

            if (NetworkSessionService.IsPureClient)
            {
                for (int i = 0; i < orderedBots.Count; i++)
                {
                    SoldierBot b = orderedBots[i];
                    if (b == null) continue;
                    bool keep = i < botCount;
                    b.DisableRespawn = true;
                    b.SetStandby(!keep);
                    b.gameObject.SetActive(keep);
                }
                return;
            }

            TeamSide opposingTeam = PlayerTeam == TeamSide.Swat ? TeamSide.Hostile : TeamSide.Swat;
            bool bossAssigned = false;
            for (int i = 0; i < orderedBots.Count; i++)
            {
                SoldierBot b = orderedBots[i];
                if (b == null) continue;

                if (i >= botCount)
                {
                    b.DisableRespawn = true;
                    b.SetStandby(true);
                    b.gameObject.SetActive(false);
                    continue;
                }

                b.gameObject.SetActive(true);
                b.DisableRespawn = false;
                b.SetStandby(false);

                if (SelectedMode == GameModeType.ZombieSurvival)
                {
                    bool makeBoss = !bossAssigned && botCount >= 4 && i == 0;
                    if (makeBoss) bossAssigned = true;
                    b.ApplyMatchRole(TeamSide.Zombie, true, 1, makeBoss);
                }
                else
                {
                    // Even indices favor opposing team first so 1 bot = 1 enemy, even counts = balanced squads
                    TeamSide botSide = (i % 2 == 0) ? opposingTeam : PlayerTeam;
                    b.ApplyMatchRole(botSide, false, 1, false);
                }
            }
        }

        public void SyncOnlineScoresFromNetwork(int swat, int hostile, int zKills, int zWave)
        {
            if (!NetworkSessionService.IsPureClient) return;
            SwatScore = swat;
            HostileScore = hostile;
            ZombieKills = zKills;
            ZombieWave = zWave;
            ScoresChanged?.Invoke();
        }

        public void SyncOnlineTimeFromNetwork(float timeRem)
        {
            if (!NetworkSessionService.IsPureClient) return;
            MatchTimeRemaining = timeRem;
        }

        public void ReceiveNetworkKillFeed(TeamSide killerTeam, string killerName, string victimName, string weaponName, bool headshot, bool isLocalKiller)
        {
            if (isLocalKiller)
            {
                PlayerKills++;
                if (headshot) PlayerHeadshots++;
                int pts = victimName.Contains("TITAN") || victimName.Contains("BOSS") ? 450 : 150;
                if (headshot) pts += 75;
                FloatingBannerRequested?.Invoke(headshot ? $"HEADSHOT +{pts} PTS" : $"ELIMINATED +{pts} PTS", headshot ? Palette.Accent : Palette.HealthGreen);
            }
            KillFeedEntry entry = new KillFeedEntry
            {
                killer = killerName,
                victim = victimName,
                weapon = weaponName,
                headshot = headshot,
                killerTeam = killerTeam,
                timestamp = Time.unscaledTime
            };
            KillFeed.Insert(0, entry);
            if (KillFeed.Count > 4) KillFeed.RemoveAt(KillFeed.Count - 1);
            KillLogged?.Invoke(entry);
            ScoresChanged?.Invoke();
        }

        public void ReceiveNetworkPlayerLeft(string playerName)
        {
            if (State != GameState.Playing) return;
            string who = string.IsNullOrEmpty(playerName) ? "PLAYER" : playerName;
            FloatingBannerRequested?.Invoke($"{who} LEFT THE MATCH", Palette.Accent);
        }

        public void FinishOnlineMatchOnClient(int wonFlag)
        {
            bool won = wonFlag == 2 || (wonFlag == 0 && PlayerTeam == TeamSide.Swat) || (wonFlag == 1 && PlayerTeam == TeamSide.Hostile);
            EndMatch(won);
        }

        public void StartRun()
        {
            if (State != GameState.Title) return;
            SwatScore = 0;
            HostileScore = 0;
            ZombieWave = 1;
            ZombieKills = 0;
            ZombieScore = 0;
            PlayerKills = 0;
            PlayerHeadshots = 0;
            PlayerDeaths = 0;
            ShotsFired = 0;
            ShotsHit = 0;
            bool vip = StoreManager.Instance != null && StoreManager.Instance.HasVipPass;
            BonusPoints = 0;
            LastMatchPoints = 0;
            LastCashConverted = 0;
            RevivesRemaining = MaxRevivesPerMatch;
            MatchTimeRemaining = SelectedMode == GameModeType.StoryCampaign
                ? Mathf.Max(SelectedDurationSeconds, 360f)
                : SelectedDurationSeconds;
            JustUnlockedNextEpisode = false;
            KillFeed.Clear();

            ConfigureSceneForMatch();
            SetState(GameState.Playing);
            ScoresChanged?.Invoke();

            StoryEpisodeDef ep = StoryMissionManager.GetEpisode(SelectedStoryEpisode);
            bool hasPrimary = HasUnlockedAnyPrimary && IsWeaponUnlocked(CreateSelectedPrimary().id);
            string banner = SelectedMode switch
            {
                GameModeType.StoryCampaign => vip
                    ? $"{ep.code}: {ep.title} — VIP ARSENAL ACTIVE!"
                    : (hasPrimary ? $"{ep.code}: {ep.title}" : $"{ep.code}: {ep.title} — EARN POINTS TO UNLOCK RIFLES"),
                GameModeType.ZombieSurvival => "ZOMBIE SURVIVAL — GIANT MUTANT BOSS DEPLOYED!",
                _ => PlayerTeam == TeamSide.Hostile ? "PLAYING AS HOSTILE — ELIMINATE SWAT" : "PLAYING AS SWAT — ELIMINATE HOSTILES"
            };
            Color bCol = SelectedMode == GameModeType.ZombieSurvival ? Palette.BossCrimson : Palette.Accent;
            FloatingBannerRequested?.Invoke(banner, bCol);
        }

        private WeaponConfig ResolveUnlockedPrimary()
        {
            WeaponConfig sel = CreateSelectedPrimary();
            if (IsWeaponUnlocked(sel.id)) return sel;

            WeaponConfig[] order = {
                WeaponConfig.CreateSniperAwp(),
                WeaponConfig.CreateHeavyRifle(),
                WeaponConfig.CreateHK416(),
                WeaponConfig.CreateShotgunM870(),
                WeaponConfig.CreateCompactSmg()
            };
            for (int i = 0; i < order.Length; i++)
                if (IsWeaponUnlocked(order[i].id)) return order[i];
            return null;
        }

        private WeaponConfig ResolveUnlockedSecondary()
        {
            WeaponConfig sel = CreateSelectedSecondary();
            return IsWeaponUnlocked(sel.id) ? sel : WeaponConfig.CreateM1911();
        }

        private void ConfigureSceneForMatch()
        {
            WeaponConfig unlockedPrimary = ResolveUnlockedPrimary();
            WeaponConfig unlockedSecondary = ResolveUnlockedSecondary();

            if (SelectedMode == GameModeType.StoryCampaign)
            {
                if (Player != null)
                {
                    Player.ConfigureForMatch(TeamSide.Swat);
                    if (unlockedPrimary != null)
                        Player.Arsenal?.ApplyLoadout(unlockedPrimary, unlockedSecondary);
                    else
                        Player.Arsenal?.ApplyPistolOnlyLoadout(unlockedSecondary);
                }
                StoryMissionManager.EnsureExists().BeginMission(SelectedStoryEpisode);
                return;
            }

            if (Player != null)
            {
                Player.ConfigureForMatch(PlayerTeam);
                if (unlockedPrimary != null)
                    Player.Arsenal?.ApplyLoadout(unlockedPrimary, unlockedSecondary);
                else
                    Player.Arsenal?.ApplyPistolOnlyLoadout(unlockedSecondary);
            }

            var bots = SoldierBot.ActiveBots;
            if (SelectedMode == GameModeType.ZombieSurvival)
            {
                int allyRemaining = 1;
                bool bossAssigned = false;
                for (int i = 0; i < bots.Count; i++)
                {
                    SoldierBot bot = bots[i];
                    if (bot == null) continue;
                    bot.DisableRespawn = false;
                    bot.HoldInStandby = false;
                    if (bot.OriginalTeam == PlayerTeam && allyRemaining > 0)
                    {
                        allyRemaining--;
                        bot.ApplyMatchRole(PlayerTeam, false, 1, false);
                    }
                    else
                    {
                        bool makeBoss = !bossAssigned;
                        bossAssigned = true;
                        bot.ApplyMatchRole(TeamSide.Zombie, true, 1, makeBoss);
                    }
                }
            }
            else
            {
                // Swap player with first Hostile bot if user chose Hostile side
                if (PlayerTeam == TeamSide.Hostile && Player != null)
                {
                    for (int i = 0; i < bots.Count; i++)
                    {
                        if (bots[i] != null && bots[i].OriginalTeam == TeamSide.Hostile)
                        {
                            Player.SwapSpawnWithBot(bots[i]);
                            break;
                        }
                    }
                }
                for (int i = 0; i < bots.Count; i++)
                {
                    if (bots[i] != null)
                    {
                        bots[i].DisableRespawn = false;
                        bots[i].HoldInStandby = false;
                        bots[i].ApplyMatchRole(bots[i].OriginalTeam, false, 1, false);
                    }
                }
            }
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            Time.timeScale = 0f;
            SetState(GameState.Paused);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        public void ForceWin() => EndMatch(true);
        public void ForceLose() => EndMatch(false);

        public void EndMatch(bool won)
        {
            if (State == GameState.Ended) return;
            Time.timeScale = 1f;
            LastMatchWon = won;
            if (NetworkSessionService.IsHostOrServer && NetworkMatchSync.Instance != null)
            {
                int wonFlag = SelectedMode == GameModeType.ZombieSurvival
                    ? (won ? 2 : -1)
                    : (won ? (PlayerTeam == TeamSide.Swat ? 0 : 1) : (PlayerTeam == TeamSide.Swat ? 1 : 0));
                NetworkMatchSync.Instance.EndMatchOnServer(wonFlag);
            }
            LastMatchPoints = MatchScore;
            LastCashConverted = LastMatchPoints > 0 ? Mathf.Max(won ? 200 : 35, LastMatchPoints / 2) : (won ? 200 : 0);
            if (LastCashConverted > 0)
            {
                WalletCash += LastCashConverted;
                PlayerPrefs.SetInt("StrikeZone_WalletCash", WalletCash);
            }

            if (won && SelectedMode == GameModeType.StoryCampaign)
            {
                int nextEp = SelectedStoryEpisode + 1;
                if (nextEp < StoryMissionManager.Episodes.Length && nextEp > UnlockedStoryEpisode)
                {
                    UnlockedStoryEpisode = nextEp;
                    JustUnlockedNextEpisode = true;
                    PlayerPrefs.SetInt("StrikeZone_StoryUnlocked", UnlockedStoryEpisode);
                }
                if (nextEp < StoryMissionManager.Episodes.Length)
                {
                    SelectedStoryEpisode = nextEp;
                    PlayerPrefs.SetInt("StrikeZone_StoryEpisode", SelectedStoryEpisode);
                }
            }
            PlayerPrefs.Save();
            LobbyOptionsChanged?.Invoke();
            SetState(GameState.Ended);
            AudioManager.Instance?.PlayMilestone(won);
            if (won && Player != null)
                VfxPool.Instance?.SpawnCelebrationBurst(Player.transform.position + Player.transform.forward * 4f);
            LiveServiceBridge.Instance?.SubmitMatchEnd(PlayerKills, PlayerHeadshots, LastMatchPoints, won);
        }

        public void RestartMatch()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToTitle()
        {
            if (NetworkSessionService.Instance != null && NetworkSessionService.Instance.IsInRoom)
                _ = NetworkSessionService.Instance.LeaveRoomAsync();
            RestartMatch();
        }

        public void RecordShotFired() => ShotsFired++;
        public void RecordShotHit() => ShotsHit++;

        public void RegisterKill(TeamSide killerTeam, string killerName, string victimName, string weaponName, bool headshot, bool killerIsPlayer, bool victimIsPlayer, ulong killerClientId = ulong.MaxValue)
        {
            if (State != GameState.Playing) return;
            if (NetworkSessionService.IsPureClient) return;

            if (SelectedMode == GameModeType.ZombieSurvival)
            {
                if (killerTeam != TeamSide.Zombie) ZombieKills++;
                else ZombieScore++;
            }
            else
            {
                if (killerTeam == TeamSide.Swat) SwatScore++;
                else HostileScore++;
            }

            if (killerIsPlayer)
            {
                PlayerKills++;
                if (headshot) PlayerHeadshots++;
                int pts = victimName.Contains("TITAN") || victimName.Contains("BOSS") ? 450 : 150;
                if (headshot) pts += 75;
                FloatingBannerRequested?.Invoke(headshot ? $"HEADSHOT +{pts} PTS" : $"ELIMINATED +{pts} PTS", headshot ? Palette.Accent : Palette.HealthGreen);
            }

            if (victimIsPlayer)
                PlayerDeaths++;

            KillFeedEntry entry = new KillFeedEntry
            {
                killer = killerName,
                victim = victimName,
                weapon = weaponName,
                headshot = headshot,
                killerTeam = killerTeam,
                timestamp = Time.unscaledTime
            };
            KillFeed.Insert(0, entry);
            if (KillFeed.Count > 4) KillFeed.RemoveAt(KillFeed.Count - 1);

            KillLogged?.Invoke(entry);
            ScoresChanged?.Invoke();

            if (NetworkSessionService.IsHostOrServer && NetworkMatchSync.Instance != null)
            {
                ulong effectiveClientId = killerClientId != ulong.MaxValue
                    ? killerClientId
                    : (killerIsPlayer ? Unity.Netcode.NetworkManager.ServerClientId : ulong.MaxValue);
                NetworkMatchSync.Instance.ReportKillOnServer(killerTeam, killerName, victimName, weaponName, headshot, effectiveClientId);
                return;
            }

            if (SelectedMode == GameModeType.StoryCampaign)
                return;

            if (SelectedMode == GameModeType.ZombieSurvival)
            {
                if (killerTeam != TeamSide.Zombie && ZombieKills > 0 && ZombieKills % 8 == 0)
                {
                    ZombieWave++;
                    Player?.HealBonus(25);
                    FloatingBannerRequested?.Invoke($"WAVE {ZombieWave} — ZOMBIES FASTER & STRONGER!", Palette.Accent);
                    ScoresChanged?.Invoke();
                }
            }
            else
            {
                int playerTeamScore = PlayerTeam == TeamSide.Swat ? SwatScore : HostileScore;
                int enemyTeamScore = PlayerTeam == TeamSide.Swat ? HostileScore : SwatScore;
                if (playerTeamScore >= targetKills)
                    EndMatch(true);
                else if (enemyTeamScore >= targetKills)
                    EndMatch(false);
            }
        }

        public void AddBotScore(TeamSide team)
        {
            if (State != GameState.Playing) return;
            if (team == TeamSide.Swat) SwatScore++;
            else HostileScore++;
            ScoresChanged?.Invoke();
        }

        public void AddBonusPoints(int pts, string bannerText = null)
        {
            if (pts > 0) BonusPoints += pts;
            ScoresChanged?.Invoke();
            if (!string.IsNullOrEmpty(bannerText))
                FloatingBannerRequested?.Invoke(bannerText, Palette.Accent);
        }

        public bool TryConsumeRevive()
        {
            if (RevivesRemaining <= 0) return false;
            RevivesRemaining--;
            ScoresChanged?.Invoke();
            return true;
        }

        public void NotifyPickup(string msg, Color color)
        {
            FloatingBannerRequested?.Invoke(msg, color);
        }

        private void SetState(GameState next)
        {
            State = next;
            UpdateCursorLock();
            StateChanged?.Invoke(next);
        }

        private void UpdateCursorLock()
        {
            bool lockCursor = State == GameState.Playing;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
        }
    }
}
