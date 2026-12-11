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

        public static readonly string[] MapSceneNames = { "ArenaDepot", "DesertOutpost", "MegaOutpost" };

        public bool LastMatchWon { get; private set; }

        public int SwatScore { get; private set; }
        public int HostileScore { get; private set; }
        public float MatchTimeRemaining { get; private set; }
        public int TargetKills => targetKills;

        public int PlayerCash { get; private set; }
        public int PlayerKills { get; private set; }
        public int PlayerHeadshots { get; private set; }
        public int PlayerDeaths { get; private set; }
        public int ShotsFired { get; private set; }
        public int ShotsHit { get; private set; }

        public float AccuracyPercent => ShotsFired > 0 ? (100f * ShotsHit / ShotsFired) : 0f;
        public int MatchScore => Mathf.Max(0, PlayerKills * 150 + PlayerHeadshots * 75 + (LastMatchWon ? 500 : 0) - PlayerDeaths * 25);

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
            SelectedMode = (GameModeType)PlayerPrefs.GetInt("StrikeZone_Mode", (int)GameModeType.TeamDeathmatch);
            SelectedDifficulty = (DifficultyLevel)Mathf.Clamp(PlayerPrefs.GetInt("StrikeZone_Difficulty", (int)DifficultyLevel.Medium), 0, 2);
            int savedTeam = PlayerPrefs.GetInt("StrikeZone_Team", (int)TeamSide.Swat);
            PlayerTeam = savedTeam == (int)TeamSide.Hostile ? TeamSide.Hostile : TeamSide.Swat;
            SelectedDurationSeconds = PlayerPrefs.GetFloat("StrikeZone_Duration", matchDurationSeconds);
            SelectedMapIndex = Mathf.Clamp(PlayerPrefs.GetInt("StrikeZone_Map", 0), 0, MapSceneNames.Length - 1);
            SelectedPrimaryIndex = Mathf.Clamp(PlayerPrefs.GetInt("StrikeZone_Primary", 0), 0, 4);
            SelectedSecondaryIndex = Mathf.Clamp(PlayerPrefs.GetInt("StrikeZone_Secondary", 0), 0, 1);
            UnlockedStoryEpisode = Mathf.Clamp(PlayerPrefs.GetInt("StrikeZone_StoryUnlocked", 0), 0, StoryMissionManager.Episodes.Length - 1);
            SelectedStoryEpisode = Mathf.Clamp(PlayerPrefs.GetInt("StrikeZone_StoryEpisode", 0), 0, UnlockedStoryEpisode);
            MatchTimeRemaining = SelectedDurationSeconds;
            PlayerCash = SelectedMode == GameModeType.StoryCampaign ? 450 : startingCash;
            StoreManager.EnsureExists();
            AdManager.EnsureExists();
        }

        private System.Collections.IEnumerator Start()
        {
            if (PlayerPrefs.GetInt("StrikeZone_AutoStart", 0) == 1)
            {
                PlayerPrefs.DeleteKey("StrikeZone_AutoStart");
                yield return null;
                StartRun();
            }
        }

        public void SetLobbyOptions(GameModeType mode, TeamSide team, float durationSeconds, int mapIndex = -1, int primaryIndex = -1, int secondaryIndex = -1, int difficultyIndex = -1)
        {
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
            PlayerRegistered?.Invoke(player);
        }

        private void Update()
        {
            if (State != GameState.Playing) return;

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
            PlayerCash = SelectedMode == GameModeType.StoryCampaign ? (vip ? 1000 : 450) : startingCash;
            MatchTimeRemaining = SelectedMode == GameModeType.StoryCampaign
                ? Mathf.Max(SelectedDurationSeconds, 360f)
                : SelectedDurationSeconds;
            JustUnlockedNextEpisode = false;
            KillFeed.Clear();

            ConfigureSceneForMatch();
            SetState(GameState.Playing);
            ScoresChanged?.Invoke();

            StoryEpisodeDef ep = StoryMissionManager.GetEpisode(SelectedStoryEpisode);
            string banner = SelectedMode switch
            {
                GameModeType.StoryCampaign => vip
                    ? $"{ep.code}: {ep.title} — VIP ARSENAL ACTIVE!"
                    : $"{ep.code}: {ep.title} — PISTOL START! BUY GUNS IN SHOP",
                GameModeType.ZombieSurvival => "ZOMBIE SURVIVAL — GIANT MUTANT BOSS DEPLOYED!",
                _ => PlayerTeam == TeamSide.Hostile ? "PLAYING AS HOSTILE — ELIMINATE SWAT" : "PLAYING AS SWAT — ELIMINATE HOSTILES"
            };
            Color bCol = SelectedMode == GameModeType.ZombieSurvival ? Palette.BossCrimson : Palette.Accent;
            FloatingBannerRequested?.Invoke(banner, bCol);
        }

        private void ConfigureSceneForMatch()
        {
            if (SelectedMode == GameModeType.StoryCampaign)
            {
                bool vip = StoreManager.Instance != null && StoreManager.Instance.HasVipPass;
                if (Player != null)
                {
                    Player.ConfigureForMatch(TeamSide.Swat);
                    if (vip)
                        Player.Arsenal?.ApplyLoadout(CreateSelectedPrimary(), CreateSelectedSecondary());
                    else
                        Player.Arsenal?.ApplyPistolOnlyLoadout(CreateSelectedSecondary());
                }
                StoryMissionManager.EnsureExists().BeginMission(SelectedStoryEpisode);
                return;
            }

            if (Player != null)
            {
                Player.ConfigureForMatch(PlayerTeam);
                Player.Arsenal?.ApplyLoadout(CreateSelectedPrimary(), CreateSelectedSecondary());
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
                PlayerPrefs.Save();
            }
            SetState(GameState.Ended);
            AudioManager.Instance?.PlayMilestone(won);
            if (won && Player != null)
                VfxPool.Instance?.SpawnCelebrationBurst(Player.transform.position + Player.transform.forward * 4f);
            LiveServiceBridge.Instance?.SubmitMatchEnd(PlayerKills, PlayerHeadshots, MatchScore, won);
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
            RestartMatch();
        }

        public void RecordShotFired() => ShotsFired++;
        public void RecordShotHit() => ShotsHit++;

        public void RegisterKill(TeamSide killerTeam, string killerName, string victimName, string weaponName, bool headshot, bool killerIsPlayer, bool victimIsPlayer)
        {
            if (State != GameState.Playing) return;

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
                if (SelectedMode == GameModeType.StoryCampaign)
                {
                    int earned = victimName.Contains("BOSS") ? 400 : (victimName.Contains("ZOMBIE") ? 90 : 120);
                    if (headshot) earned += 50;
                    PlayerCash += earned;
                    FloatingBannerRequested?.Invoke(headshot ? $"HEADSHOT +${earned}" : $"KILL +${earned}", headshot ? Palette.Accent : Palette.HealthGreen);
                }
                else
                {
                    FloatingBannerRequested?.Invoke(headshot ? "HEADSHOT +225 PTS" : "ELIMINATED +150 PTS", headshot ? Palette.Accent : Palette.HealthGreen);
                }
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

        public void AddStoryCash(int amount, string bannerText = null)
        {
            PlayerCash = Mathf.Max(0, PlayerCash + amount);
            ScoresChanged?.Invoke();
            if (!string.IsNullOrEmpty(bannerText))
                FloatingBannerRequested?.Invoke(bannerText, Palette.Accent);
        }

        public bool TryPurchaseStoryItem(string itemId, out string message)
        {
            int price;
            WeaponConfig weapon = null;
            switch (itemId)
            {
                case "smg_mp": price = 500; weapon = WeaponConfig.CreateCompactSmg(); break;
                case "shotgun_m870": price = 650; weapon = WeaponConfig.CreateShotgunM870(); break;
                case "hk416": price = 850; weapon = WeaponConfig.CreateHK416(); break;
                case "ak_heavy": price = 1000; weapon = WeaponConfig.CreateHeavyRifle(); break;
                case "awp_sniper": price = 1350; weapon = WeaponConfig.CreateSniperAwp(); break;
                case "deagle_gold": price = 450; weapon = WeaponConfig.CreateDesertEagle(); break;
                case "armor_med": price = 250; break;
                case "ammo_frag": price = 200; break;
                default:
                    message = "UNKNOWN ITEM";
                    return false;
            }

            if (StoreManager.Instance != null && StoreManager.Instance.HasVipPass)
                price = 0;

            if (PlayerCash < price)
            {
                message = $"NEED ${price - PlayerCash} MORE CASH!";
                return false;
            }

            PlayerCash -= price;
            if (weapon != null)
            {
                Player?.Arsenal?.EquipWeaponConfig(weapon, true);
                message = $"BOUGHT {weapon.displayName} (-${price})";
            }
            else if (itemId == "armor_med")
            {
                Player?.RefillArmorAndHealth();
                message = $"FULL KEVLAR + MEDKIT (-${price})";
            }
            else
            {
                Player?.Arsenal?.RefillAllAmmo();
                message = $"FULL AMMO + FRAGS (-${price})";
            }

            AudioManager.Instance?.PlayBuyConfirm();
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
