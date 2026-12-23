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
        StoryCampaign,
        BombDefusal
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
        public GrenadeType SelectedGrenadeType { get; private set; } = GrenadeType.Frag;
        public int BonusGrenades { get; private set; }
        public int ArmorTier { get; private set; } // 0..3 (Lv1=25AP Free, Lv2=55AP, Lv3=85AP, Lv4=100AP+55% absorb)
        public static readonly int[] ArmorTierValues = { 25, 55, 85, 100 };
        public static readonly float[] ArmorTierAbsorb = { 0.35f, 0.42f, 0.48f, 0.55f };
        public static readonly int[] ArmorTierCosts = { 0, 700, 1250, 1950 };
        public static readonly string[] ArmorTierLabels = { "KEVLAR LV1", "TACTICAL LV2", "HEAVY OPS LV3", "JUGGERNAUT LV4" };
        public int StartingArmor => ArmorTierValues[Mathf.Clamp(ArmorTier, 0, ArmorTierValues.Length - 1)];
        public float ArmorAbsorbRatio => ArmorTierAbsorb[Mathf.Clamp(ArmorTier, 0, ArmorTierAbsorb.Length - 1)];

        public string ActiveSkinId { get; private set; } = "standard";
        private readonly HashSet<string> _unlockedSkins = new HashSet<string>();
        public int UnlockedSkinCount => _unlockedSkins.Count;
        public event Action<string> SkinChanged;

        public string ActivePlayerSkinId { get; private set; } = "swat_default";
        private readonly HashSet<string> _unlockedPlayerSkins = new HashSet<string>();
        public int UnlockedPlayerSkinCount => _unlockedPlayerSkins.Count;
        public event Action<string> PlayerSkinChanged;

        // Career Progress & Level System
        public int TotalXp { get; private set; }
        public int CareerKills { get; private set; }
        public int CareerHeadshots { get; private set; }
        public int CareerMatches { get; private set; }
        public int CareerWins { get; private set; }
        public int CareerBestZombieWave { get; private set; }
        public int LastMatchXpEarned { get; private set; }
        public bool LastMatchLeveledUp { get; private set; }
        private int _matchXpAccum;

        public int PlayerLevel => GetLevelFromXp(TotalXp, out _, out _);
        public int CurrentLevelXp { get { GetLevelFromXp(TotalXp, out int cur, out _); return cur; } }
        public int NextLevelXp { get { GetLevelFromXp(TotalXp, out _, out int req); return req; } }
        public float CareerWinRate => CareerMatches > 0 ? (100f * CareerWins / CareerMatches) : 0f;
        public int OwnedWeaponCount => _unlockedWeapons.Count;

        public static int GetLevelFromXp(int xp, out int intoLevel, out int reqForNext)
        {
            int lvl = 1;
            int rem = Mathf.Max(0, xp);
            while (lvl < 99)
            {
                int need = 250 + (lvl - 1) * 140;
                if (rem < need) { intoLevel = rem; reqForNext = need; return lvl; }
                rem -= need;
                lvl++;
            }
            intoLevel = 0; reqForNext = 1;
            return 99;
        }

        public static (string en, string ar) GetRankForLevel(int lvl)
        {
            if (lvl >= 25) return ("OMEGA LEGEND", "أسطورة أوميجا");
            if (lvl >= 20) return ("GENERAL", "لواء");
            if (lvl >= 16) return ("COLONEL", "عقيد");
            if (lvl >= 12) return ("MAJOR", "رائد");
            if (lvl >= 9)  return ("CAPTAIN", "نقيب");
            if (lvl >= 6)  return ("LIEUTENANT", "ملازم");
            if (lvl >= 4)  return ("SERGEANT", "رقيب");
            if (lvl >= 2)  return ("PRIVATE", "جندي أول");
            return ("RECRUIT", "مجند جديد");
        }

        public float ZombieGraceUntil { get; private set; }
        public bool IsZombieGraceActive => Time.time < ZombieGraceUntil;
        public void TriggerZombieGracePeriod(float seconds = 3.0f) { ZombieGraceUntil = Mathf.Max(ZombieGraceUntil, Time.time + seconds); }
        private readonly HashSet<int> _unlockedGrenades = new HashSet<int>();
        public int SelectedStoryEpisode { get; private set; }
        public int UnlockedStoryEpisode { get; private set; }
        public bool JustUnlockedNextEpisode { get; private set; }
        public int SelectedPlayersPerTeam { get; private set; } = 4; // 1..5 per team (1v1 .. 5v5)
        public int SelectedZombieAllies { get; private set; } = 1;   // 0..3 allied bots in Zombie Survival
        public int SelectedZombieEnemies { get; private set; } = 7;  // 4..12 zombies in Zombie Survival
        public int ZombieWave { get; private set; } = 1;
        public int ZombieKills { get; private set; }
        public int ZombieScore { get; private set; }

        public Vector3 ActiveRallyPos { get; private set; }
        public float ActiveRallyUntil { get; private set; }
        public bool HasActiveRally => Time.time < ActiveRallyUntil;
        private float _lastRallyCallTime = -10f;
        public bool CanTriggerRally => State == GameState.Playing && Player != null && !Player.IsDead && SelectedMode != GameModeType.StoryCampaign && Time.time - _lastRallyCallTime >= 3.5f;

        public static readonly string[] MapSceneNames = { "ArenaDepot", "DesertOutpost", "MegaOutpost", "SecretLabCore", "TacticalStronghold", "PubgVillage", "IndustrialDistrict", "FactoryYard", "CountryHouse" };

        public const int MaxRevivesPerMatch = 3;
        public bool UsesLimitedRevives => !NetworkSessionService.IsOnlineActive && (SelectedMode == GameModeType.StoryCampaign || SelectedMode == GameModeType.ZombieSurvival);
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
                    || _unlockedWeapons.Contains("aug_bullpup")
                    || _unlockedWeapons.Contains("hk416")
                    || _unlockedWeapons.Contains("ak_heavy")
                    || _unlockedWeapons.Contains("nf8_tactical")
                    || _unlockedWeapons.Contains("m249_lmg")
                    || _unlockedWeapons.Contains("hybrid_sniper_ar")
                    || _unlockedWeapons.Contains("minigun_500")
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
            SelectedPlayersPerTeam = Mathf.Clamp(PlayerPrefs.GetInt("StrikeZone_TeamSize", 4), 1, 5);
            SelectedZombieAllies = Mathf.Clamp(PlayerPrefs.GetInt("StrikeZone_ZombieAllies", 1), 0, 3);
            SelectedZombieEnemies = Mathf.Clamp(PlayerPrefs.GetInt("StrikeZone_ZombieEnemies", 7), 4, 12);
            SelectedPrimaryIndex = Mathf.Clamp(PlayerPrefs.GetInt("StrikeZone_Primary", 2), 0, 11);
            SelectedSecondaryIndex = Mathf.Clamp(PlayerPrefs.GetInt("StrikeZone_Secondary", 0), 0, 2);
            SelectedGrenadeType = (GrenadeType)Mathf.Clamp(PlayerPrefs.GetInt("StrikeZone_GrenadeType", 0), 0, 2);
            BonusGrenades = Mathf.Clamp(PlayerPrefs.GetInt("StrikeZone_BonusGrenades", 0), 0, 2);
            ArmorTier = Mathf.Clamp(PlayerPrefs.GetInt("StrikeZone_ArmorTier", 0), 0, ArmorTierValues.Length - 1);
            _unlockedSkins.Clear();
            _unlockedSkins.Add("standard");
            string us = PlayerPrefs.GetString("StrikeZone_UnlockedSkins", "standard");
            foreach (string s in us.Split(','))
            {
                string trimmed = s.Trim();
                if (!string.IsNullOrEmpty(trimmed)) _unlockedSkins.Add(trimmed);
            }
            ActiveSkinId = PlayerPrefs.GetString("StrikeZone_ActiveSkin", "standard");
            if (!_unlockedSkins.Contains(ActiveSkinId)) ActiveSkinId = "standard";

            _unlockedPlayerSkins.Clear();
            _unlockedPlayerSkins.Add("swat_default");
            string ups = PlayerPrefs.GetString("StrikeZone_UnlockedPlayerSkins", "swat_default");
            foreach (string s in ups.Split(','))
            {
                string trimmed = s.Trim();
                if (!string.IsNullOrEmpty(trimmed)) _unlockedPlayerSkins.Add(trimmed);
            }
            ActivePlayerSkinId = PlayerPrefs.GetString("StrikeZone_ActivePlayerSkin", "swat_default");
            if (!_unlockedPlayerSkins.Contains(ActivePlayerSkinId)) ActivePlayerSkinId = "swat_default";

            TotalXp = Mathf.Max(0, PlayerPrefs.GetInt("StrikeZone_TotalXp", 0));
            CareerKills = Mathf.Max(0, PlayerPrefs.GetInt("StrikeZone_CareerKills", 0));
            CareerHeadshots = Mathf.Max(0, PlayerPrefs.GetInt("StrikeZone_CareerHS", 0));
            CareerMatches = Mathf.Max(0, PlayerPrefs.GetInt("StrikeZone_CareerMatches", 0));
            CareerWins = Mathf.Max(0, PlayerPrefs.GetInt("StrikeZone_CareerWins", 0));
            CareerBestZombieWave = Mathf.Max(0, PlayerPrefs.GetInt("StrikeZone_BestWave", 0));

            _unlockedGrenades.Clear();
            _unlockedGrenades.Add(0);
            string ug = PlayerPrefs.GetString("StrikeZone_UnlockedGrenades", "0");
            foreach (string s in ug.Split(','))
                if (int.TryParse(s, out int gid)) _unlockedGrenades.Add(gid);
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

        public bool IsGrenadeUnlocked(GrenadeType type)
        {
            if (type == GrenadeType.Frag) return true;
            if (StoreManager.Instance != null && StoreManager.Instance.HasVipPass) return true;
            return _unlockedGrenades.Contains((int)type);
        }

        public bool BuyOrEquipGrenade(GrenadeType type)
        {
            if (IsGrenadeUnlocked(type))
            {
                SelectedGrenadeType = type;
                PlayerPrefs.SetInt("StrikeZone_GrenadeType", (int)type);
                PlayerPrefs.Save();
                LobbyOptionsChanged?.Invoke();
                return true;
            }
            GrenadeSpec spec = FragGrenade.GetSpec(type);
            if (WalletCash < spec.cost) return false;
            WalletCash -= spec.cost;
            _unlockedGrenades.Add((int)type);
            SelectedGrenadeType = type;
            PlayerPrefs.SetInt("StrikeZone_WalletCash", WalletCash);
            PlayerPrefs.SetInt("StrikeZone_GrenadeType", (int)type);
            PlayerPrefs.SetString("StrikeZone_UnlockedGrenades", string.Join(",", _unlockedGrenades));
            PlayerPrefs.Save();
            LobbyOptionsChanged?.Invoke();
            return true;
        }

        public const int GrenadeBeltUpgradeCost = 600;
        public bool BuyGrenadeBeltUpgrade()
        {
            if (BonusGrenades >= 2 || WalletCash < GrenadeBeltUpgradeCost) return false;
            WalletCash -= GrenadeBeltUpgradeCost;
            BonusGrenades++;
            PlayerPrefs.SetInt("StrikeZone_WalletCash", WalletCash);
            PlayerPrefs.SetInt("StrikeZone_BonusGrenades", BonusGrenades);
            PlayerPrefs.Save();
            LobbyOptionsChanged?.Invoke();
            return true;
        }

        public bool BuyArmorUpgrade()
        {
            int next = ArmorTier + 1;
            if (next >= ArmorTierValues.Length) return false;
            int cost = ArmorTierCosts[next];
            if (WalletCash < cost) return false;
            WalletCash -= cost;
            ArmorTier = next;
            PlayerPrefs.SetInt("StrikeZone_WalletCash", WalletCash);
            PlayerPrefs.SetInt("StrikeZone_ArmorTier", ArmorTier);
            PlayerPrefs.Save();
            LobbyOptionsChanged?.Invoke();
            return true;
        }

        public bool IsSkinUnlocked(string skinId)
        {
            if (string.IsNullOrEmpty(skinId) || skinId == "standard") return true;
            if (StoreManager.Instance != null && StoreManager.Instance.HasVipPass) return true;
            return _unlockedSkins.Contains(skinId);
        }

        public bool BuyOrEquipSkin(string skinId)
        {
            WeaponSkinDef sk = WeaponSkinCatalog.GetSkin(skinId);
            if (IsSkinUnlocked(sk.id))
            {
                ActiveSkinId = sk.id;
                PlayerPrefs.SetString("StrikeZone_ActiveSkin", ActiveSkinId);
                PlayerPrefs.Save();
                SkinChanged?.Invoke(ActiveSkinId);
                LobbyOptionsChanged?.Invoke();
                return true;
            }
            if (WalletCash < sk.cost) return false;
            WalletCash -= sk.cost;
            _unlockedSkins.Add(sk.id);
            ActiveSkinId = sk.id;
            PlayerPrefs.SetInt("StrikeZone_WalletCash", WalletCash);
            PlayerPrefs.SetString("StrikeZone_UnlockedSkins", string.Join(",", _unlockedSkins));
            PlayerPrefs.SetString("StrikeZone_ActiveSkin", ActiveSkinId);
            PlayerPrefs.Save();
            SkinChanged?.Invoke(ActiveSkinId);
            LobbyOptionsChanged?.Invoke();
            return true;
        }

        public bool IsPlayerSkinUnlocked(string skinId)
        {
            if (string.IsNullOrEmpty(skinId) || skinId == "swat_default") return true;
            if (StoreManager.Instance != null && StoreManager.Instance.HasVipPass) return true;
            return _unlockedPlayerSkins.Contains(skinId);
        }

        public bool BuyOrEquipPlayerSkin(string skinId)
        {
            PlayerSkinDef sk = PlayerSkinCatalog.GetSkin(skinId);
            if (IsPlayerSkinUnlocked(sk.id))
            {
                ActivePlayerSkinId = sk.id;
                PlayerPrefs.SetString("StrikeZone_ActivePlayerSkin", ActivePlayerSkinId);
                PlayerPrefs.Save();
                PlayerSkinChanged?.Invoke(ActivePlayerSkinId);
                LobbyOptionsChanged?.Invoke();
                return true;
            }
            if (WalletCash < sk.cost) return false;
            WalletCash -= sk.cost;
            _unlockedPlayerSkins.Add(sk.id);
            ActivePlayerSkinId = sk.id;
            PlayerPrefs.SetInt("StrikeZone_WalletCash", WalletCash);
            PlayerPrefs.SetString("StrikeZone_UnlockedPlayerSkins", string.Join(",", _unlockedPlayerSkins));
            PlayerPrefs.SetString("StrikeZone_ActivePlayerSkin", ActivePlayerSkinId);
            PlayerPrefs.Save();
            PlayerSkinChanged?.Invoke(ActivePlayerSkinId);
            LobbyOptionsChanged?.Invoke();
            return true;
        }

        public bool AwardXp(int amount)
        {
            if (amount <= 0) return false;
            int beforeLvl = PlayerLevel;
            TotalXp += amount;
            _matchXpAccum += amount;
            int afterLvl = PlayerLevel;
            PlayerPrefs.SetInt("StrikeZone_TotalXp", TotalXp);
            bool leveled = afterLvl > beforeLvl;
            if (leveled)
            {
                int reward = (afterLvl - beforeLvl) * 250;
                WalletCash += reward;
                PlayerPrefs.SetInt("StrikeZone_WalletCash", WalletCash);
                FloatingBannerRequested?.Invoke($"LEVEL UP! LVL {afterLvl}  (+${reward})", Palette.Accent);
            }
            return leveled;
        }

        public void SelectWeaponIfUnlocked(WeaponConfig cfg)
        {
            if (cfg == null || !IsWeaponUnlocked(cfg.id)) return;
            if (cfg.slotIndex == 1)
            {
                SelectedSecondaryIndex = cfg.id switch
                {
                    "deagle_gold" => 1,
                    "glock18_auto" => 2,
                    _ => 0
                };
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
                    "aug_bullpup" => 5,
                    "nf8_tactical" => 6,
                    "m249_lmg" => 7,
                    "hybrid_sniper_ar" => 8,
                    "minigun_500" => 9,
                    "plasma_laser_x" => 10,
                    "barrett_m82_50" => 11,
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
                    NetworkMatchSync.Instance.NetBotCount.Value,
                    null, -1,
                    NetworkMatchSync.Instance.NetZombieAllies.Value);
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
            if (primaryIndex >= 0 && primaryIndex <= 11)
                SelectedPrimaryIndex = primaryIndex;
            if (secondaryIndex >= 0 && secondaryIndex <= 2)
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
                5 => WeaponConfig.CreateAug(),
                6 => WeaponConfig.CreateNF8Tactical(),
                7 => WeaponConfig.CreateM249Lmg(),
                8 => WeaponConfig.CreateOmniHybrid(),
                9 => WeaponConfig.CreateVulcanMinigun500(),
                10 => WeaponConfig.CreatePulsarLaser(),
                11 => WeaponConfig.CreateBarrettM82(),
                _ => WeaponConfig.CreateHK416()
            };
        }

        public WeaponConfig CreateSelectedSecondary()
        {
            return SelectedSecondaryIndex switch
            {
                1 => WeaponConfig.CreateDesertEagle(),
                2 => WeaponConfig.CreateGlock18Auto(),
                _ => WeaponConfig.CreateM1911()
            };
        }

        public void SetStoryEpisode(int episodeIndex)
        {
            episodeIndex = Mathf.Clamp(episodeIndex, 0, StoryMissionManager.Episodes.Length - 1);
            if (episodeIndex > UnlockedStoryEpisode) return;
            SelectedStoryEpisode = episodeIndex;
            PlayerPrefs.SetInt("StrikeZone_StoryEpisode", SelectedStoryEpisode);
            LobbyOptionsChanged?.Invoke();
        }

        public void SetSkirmishCounts(int playersPerTeam, int zombieAllies, int zombieEnemies)
        {
            SelectedPlayersPerTeam = Mathf.Clamp(playersPerTeam, 1, 5);
            SelectedZombieAllies = Mathf.Clamp(zombieAllies, 0, 3);
            SelectedZombieEnemies = Mathf.Clamp(zombieEnemies, 4, 12);
            PlayerPrefs.SetInt("StrikeZone_TeamSize", SelectedPlayersPerTeam);
            PlayerPrefs.SetInt("StrikeZone_ZombieAllies", SelectedZombieAllies);
            PlayerPrefs.SetInt("StrikeZone_ZombieEnemies", SelectedZombieEnemies);
            LobbyOptionsChanged?.Invoke();
        }

        public void TriggerTeamRally()
        {
            if (State != GameState.Playing || Player == null || Player.IsDead) return;
            if (Time.time - _lastRallyCallTime < 3.5f) return;
            _lastRallyCallTime = Time.time;

            Vector3 pos = Player.transform.position;
            AudioManager.Instance?.PlayTeamAlertPing();

            if (NetworkSessionService.IsOnlineActive && NetworkMatchSync.Instance != null && NetworkMatchSync.Instance.IsSpawned)
            {
                string myLabel = NetworkManagerIdLabel();
                NetworkMatchSync.Instance.SendTeamAlertServerRpc(pos, (int)Player.Team, new Unity.Collections.FixedString32Bytes(myLabel));
            }
            else
            {
                ApplyLocalTacticalRally(pos, Player.Team, "COMMANDER", true);
            }
        }

        private static string NetworkManagerIdLabel()
        {
            if (Unity.Netcode.NetworkManager.Singleton != null)
                return $"P-{Unity.Netcode.NetworkManager.Singleton.LocalClientId + 1}";
            return "ALLY";
        }

        public void ReceiveNetworkTeamAlert(TeamSide senderTeam, Vector3 worldPos, string callerName)
        {
            if (State != GameState.Playing || Player == null) return;
            if (!SoldierBot.AreAllied(senderTeam, Player.Team)) return;
            ApplyLocalTacticalRally(worldPos, senderTeam, callerName, false);
        }

        private void ApplyLocalTacticalRally(Vector3 worldPos, TeamSide senderTeam, string callerName, bool localTriggered)
        {
            ActiveRallyPos = worldPos;
            ActiveRallyUntil = Time.time + 11f;
            if (!localTriggered)
                AudioManager.Instance?.PlayTeamAlertPing();

            int summoned = 0;
            if (!NetworkSessionService.IsPureClient)
            {
                var bots = SoldierBot.ActiveBots;
                for (int i = 0; i < bots.Count; i++)
                {
                    SoldierBot b = bots[i];
                    if (b == null || b.IsDead || b.HoldInStandby || b.IsZombie) continue;
                    if (!SoldierBot.AreAllied(b.Team, senderTeam)) continue;
                    b.ReceiveAllySupportCall(worldPos, summoned++);
                }
            }

            string msg = NetworkSessionService.IsOnlineActive
                ? $"[TEAM ALERT] {callerName} CALLING FOR BACKUP!{(summoned > 0 ? $" ({summoned} BOTS)" : "")}"
                : (summoned > 0 ? $"SUPPORT CALL SENT — {summoned} ALLIES MOVING TO YOU!" : "RALLY SIGNAL SENT — NO LIVING ALLIED BOTS NEARBY");
            FloatingBannerRequested?.Invoke(msg, Palette.ArmorBlue);
        }

        public bool IsEpisodeUnlocked(int episodeIndex) => episodeIndex >= 0 && episodeIndex <= UnlockedStoryEpisode;

        public void BeginMatchFromLobby()
        {
            string targetScene = SelectedMode == GameModeType.StoryCampaign
                ? StoryMissionManager.GetEpisode(SelectedStoryEpisode).sceneName
                : MapSceneNames[Mathf.Clamp(SelectedMapIndex, 0, MapSceneNames.Length - 1)];
            if (SceneManager.GetActiveScene().name != targetScene || State != GameState.Title)
            {
                if (Application.CanStreamedLevelBeLoaded(targetScene))
                {
                    Time.timeScale = 1f;
                    PlayerPrefs.SetInt("StrikeZone_AutoStart", 1);
                    PlayerPrefs.Save();
                    SceneManager.LoadScene(targetScene);
                    return;
                }
                SetState(GameState.Title);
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
                int bots = NetworkMatchSync.Instance != null ? NetworkMatchSync.Instance.NetBotCount.Value : 0;
                int allies = NetworkMatchSync.Instance != null ? NetworkMatchSync.Instance.NetZombieAllies.Value : 0;
                ConfigureSceneForOnlineMatch(bots, allies);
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
                    NetworkMatchSync.Instance.NetBotCount.Value,
                    null, -1,
                    NetworkMatchSync.Instance.NetZombieAllies.Value);
                return;
            }
            if (State != GameState.Playing) return;
            if (NetworkSessionService.IsPureClient) return;

            if (SelectedMode == GameModeType.BombDefusal && BombObjectiveController.Instance != null &&
                (BombObjectiveController.Instance.State == BombSiteState.Planted || BombObjectiveController.Instance.IsDetonationSequencePlaying))
            {
                // Keep match alive while C4 fuse is burning or detonating in center site
                return;
            }

            MatchTimeRemaining -= Time.deltaTime;
            if (MatchTimeRemaining <= 0f)
            {
                MatchTimeRemaining = 0f;
                bool won = SelectedMode switch
                {
                    GameModeType.ZombieSurvival => true,
                    GameModeType.StoryCampaign => StoryMissionManager.Instance != null && StoryMissionManager.Instance.MissionCompleted,
                    GameModeType.BombDefusal => PlayerTeam == TeamSide.Swat, // Defense wins if bomb never planted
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

            // Include scene's default Player start inside SWAT anchors and STRICTLY reject mid-street anchors
            // whenever both sides have opposite bases (so one team spawns at one end, enemy at the opposite end!)
            swatAnchors.Sort((a, b) => a.z.CompareTo(b.z));
            if (playerInitial.z < -8f || swatAnchors.Count == 0)
                swatAnchors.Insert(0, playerInitial);
            hostileAnchors.Sort((a, b) => b.z.CompareTo(a.z));

            // Keep only genuine back-base anchors per side (far from z=0 center street / bomb site!)
            var cleanSwat = new List<Vector3>();
            var cleanHostile = new List<Vector3>();
            float minZ = swatAnchors.Count > 0 ? swatAnchors[0].z : playerInitial.z;
            float maxZ = hostileAnchors.Count > 0 ? hostileAnchors[0].z : -minZ;
            if (maxZ - minZ >= 24f)
            {
                float midZ = (minZ + maxZ) * 0.5f;
                float swatCeiling = midZ - Mathf.Max(8f, (maxZ - minZ) * 0.18f);
                float hostileFloor = midZ + Mathf.Max(8f, (maxZ - minZ) * 0.18f);
                foreach (var a in swatAnchors) if (a.z <= swatCeiling) cleanSwat.Add(a);
                foreach (var a in hostileAnchors) if (a.z >= hostileFloor) cleanHostile.Add(a);
            }
            if (cleanSwat.Count > 0) swatAnchors = cleanSwat;
            if (cleanHostile.Count > 0) hostileAnchors = cleanHostile;

            if (hostileAnchors.Count == 0)
            {
                Vector3 opposite = new Vector3(-playerInitial.x, playerInitial.y, -playerInitial.z);
                hostileAnchors.Add(opposite);
            }

            List<Vector3> pool = team == TeamSide.Hostile ? hostileAnchors : swatAnchors;
            Vector3 enemyRef = team == TeamSide.Hostile ? swatAnchors[0] : hostileAnchors[0];
            Vector3 primaryAnchor = pool[0];
            Vector3 lookFlat = enemyRef - primaryAnchor;
            lookFlat.y = 0f;
            spawnRot = lookFlat.sqrMagnitude > 0.25f ? Quaternion.LookRotation(lookFlat.normalized) : Quaternion.Euler(0f, team == TeamSide.Hostile ? 180f : 0f, 0f);

            // Intentional Tactical Lane Spread (center pointman, left/right flanks, rear support) so squads never clump!
            int safeSlot = Mathf.Abs(slotIndex);
            Vector3 candidate;
            if (safeSlot < pool.Count && (safeSlot == 0 || Vector3.Distance(pool[safeSlot], primaryAnchor) >= 3.2f))
            {
                candidate = pool[safeSlot];
            }
            else
            {
                float[] laneOffsets = { 0f, -6.5f, 6.5f, -12.5f, 12.5f, -4.0f, 4.0f };
                float[] depthStagger = { 0f, -2.0f, -2.0f, -4.5f, -4.5f, -6.5f, -6.5f };
                int lIdx = safeSlot % laneOffsets.Length;
                int tier = safeSlot / laneOffsets.Length;
                Vector3 fwdDir = spawnRot * Vector3.forward;
                Vector3 rightDir = spawnRot * Vector3.right;
                candidate = primaryAnchor + rightDir * laneOffsets[lIdx] + fwdDir * (depthStagger[lIdx] - tier * 3.5f);
            }

            bool usingExplicitAnchor = safeSlot < pool.Count && (safeSlot == 0 || Vector3.Distance(pool[safeSlot], primaryAnchor) >= 3.2f);
            float floorRefY = usingExplicitAnchor ? candidate.y : primaryAnchor.y;
            Vector3 playerRef = Player != null ? Player.InitialSceneSpawnPos : primaryAnchor;
            if (TryFindReachableGroundSpawn(candidate, enemyRef, floorRefY, 2.5f, 10f, 0f, null, out Vector3 foundPos))
                spawnPos = foundPos;
            else if (TryFindReachableGroundSpawn(primaryAnchor, playerRef, primaryAnchor.y, 2.8f, 10f, 0f, null, out Vector3 fbPos))
                spawnPos = fbPos;
            else if (UnityEngine.AI.NavMesh.SamplePosition(primaryAnchor, out UnityEngine.AI.NavMeshHit fb, 8f, UnityEngine.AI.NavMesh.AllAreas))
                spawnPos = new Vector3(fb.position.x, fb.position.y + 0.06f, fb.position.z);
            else
                spawnPos = new Vector3(candidate.x, Mathf.Max(0.08f, candidate.y), candidate.z);
        }

        private readonly List<Vector3> _usedMatchSpawns = new List<Vector3>();
        private UnityEngine.AI.NavMeshPath _spawnCheckPath;

        public bool TryFindReachableGroundSpawn(
            Vector3 desired,
            Vector3 reachableTarget,
            float targetFloorY,
            float maxHeightDelta,
            float maxSearchRadius,
            float minDistFromTarget,
            List<Vector3> avoidSpots,
            out Vector3 validPos)
        {
            validPos = desired;
            if (_spawnCheckPath == null) _spawnCheckPath = new UnityEngine.AI.NavMeshPath();
            int mask = ~(1 << 2);

            bool hasReachTarget = UnityEngine.AI.NavMesh.SamplePosition(reachableTarget, out UnityEngine.AI.NavMeshHit tgtHit, 5.0f, UnityEngine.AI.NavMesh.AllAreas);
            Vector3 navTarget = hasReachTarget ? tgtHit.position : reachableTarget;

            float[] radii = { 0f, 2.5f, 5.0f, 7.5f, 10.5f, 14f };
            for (int r = 0; r < radii.Length; r++)
            {
                float rad = radii[r];
                if (rad > maxSearchRadius && r > 0) break;
                int steps = rad < 0.5f ? 1 : 10;
                for (int s = 0; s < steps; s++)
                {
                    float ang = (s / (float)steps) * Mathf.PI * 2f;
                    Vector3 probe = new Vector3(desired.x + Mathf.Cos(ang) * rad, targetFloorY, desired.z + Mathf.Sin(ang) * rad);
                    if (!UnityEngine.AI.NavMesh.SamplePosition(probe, out UnityEngine.AI.NavMeshHit hit, 3.2f, UnityEngine.AI.NavMesh.AllAreas))
                        continue;

                    // Reject rooftops, containers, oil tanks, and deep pits!
                    if (Mathf.Abs(hit.position.y - targetFloorY) > maxHeightDelta)
                        continue;

                    // Keep minimum distance from target (e.g. player in Zombie Survival)
                    if (minDistFromTarget > 0f && Vector3.Distance(hit.position, reachableTarget) < minDistFromTarget)
                        continue;

                    // Reject points right on top of other spawns
                    if (avoidSpots != null)
                    {
                        bool tooClose = false;
                        for (int i = 0; i < avoidSpots.Count; i++)
                        {
                            if (Vector3.Distance(hit.position, avoidSpots[i]) < 2.2f) { tooClose = true; break; }
                        }
                        if (tooClose) continue;
                    }

                    Vector3 candidate = hit.position + Vector3.up * 0.06f;
                    if (Physics.CheckCapsule(candidate + Vector3.up * 0.48f, candidate + Vector3.up * 1.65f, 0.34f, mask, QueryTriggerInteraction.Ignore))
                        continue;

                    // Guarantee bot is NOT trapped on an isolated NavMesh island or fenced pocket!
                    if (hasReachTarget)
                    {
                        if (!UnityEngine.AI.NavMesh.CalculatePath(hit.position, navTarget, UnityEngine.AI.NavMesh.AllAreas, _spawnCheckPath)
                            || _spawnCheckPath.status != UnityEngine.AI.NavMeshPathStatus.PathComplete)
                            continue;
                    }

                    validPos = candidate;
                    return true;
                }
            }
            return false;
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

        public void BeginOnlineMatchFromNetwork(GameModeType mode, int mapIndex, float durationSeconds, int onlineBotCount = -1, TeamSide? authoritativeTeam = null, int authoritativeSlot = -1, int onlineZombieAllies = -1)
        {
            SelectedMode = (mode == GameModeType.ZombieSurvival || mode == GameModeType.BombDefusal) ? mode : GameModeType.TeamDeathmatch;
            SelectedMapIndex = Mathf.Clamp(mapIndex, 0, MapSceneNames.Length - 1);
            if (SelectedMode == GameModeType.ZombieSurvival)
            {
                _usedMatchSpawns.Clear();
                TriggerZombieGracePeriod(3.0f);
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
                ? Mathf.Clamp(onlineBotCount, 0, 12)
                : (NetworkMatchSync.Instance != null ? Mathf.Clamp(NetworkMatchSync.Instance.NetBotCount.Value, 0, 12) : 0);
            int allyCount = onlineZombieAllies >= 0
                ? Mathf.Clamp(onlineZombieAllies, 0, 3)
                : (NetworkMatchSync.Instance != null ? Mathf.Clamp(NetworkMatchSync.Instance.NetZombieAllies.Value, 0, 3) : 0);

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
            ActiveRallyUntil = 0f;
            RevivesRemaining = MaxRevivesPerMatch;
            MatchTimeRemaining = Mathf.Clamp(durationSeconds, 60f, 600f);
            JustUnlockedNextEpisode = false;
            KillFeed.Clear();

            if (SelectedMode == GameModeType.BombDefusal)
                BombObjectiveController.EnsureInScene().ResetForMatch();

            ConfigureSceneForOnlineMatch(botCount, allyCount);
            NetworkPlayerAvatar.LocalAvatar?.SyncPositionAndLoadoutImmediate();
            NetworkPlayerAvatar.RefreshAllRemoteIndicators();
            SetState(GameState.Playing);
            ScoresChanged?.Invoke();

            string botTag = botCount == 0 ? "PLAYERS ONLY (0 BOTS)" : $"{botCount} BOTS";
            string sideTag = PlayerTeam == TeamSide.Hostile ? "HOSTILE RED" : "SWAT BLUE";
            string banner = SelectedMode switch
            {
                GameModeType.ZombieSurvival => $"ONLINE CO-OP ZOMBIES ({botCount} ZOMBIES + {allyCount} AI ALLIES) — SURVIVE!",
                GameModeType.BombDefusal => PlayerTeam == TeamSide.Hostile
                    ? "ONLINE BOMB DEFUSAL — PLANT C4 AT CENTER ZONE!"
                    : "ONLINE BOMB DEFUSAL — DEFEND CENTER & DEFUSE C4!",
                _ => $"ONLINE TEAM MATCH ({botTag}) — YOUR SIDE: {sideTag}!"
            };
            FloatingBannerRequested?.Invoke(banner, SelectedMode == GameModeType.ZombieSurvival ? Palette.BossCrimson : (PlayerTeam == TeamSide.Hostile ? Palette.DangerRed : Palette.ArmorBlue));
        }

        private void ConfigureSceneForOnlineMatch(int botCount, int onlineZombieAllies = 0)
        {
            int totalNeeded = SelectedMode == GameModeType.ZombieSurvival ? (botCount + onlineZombieAllies) : botCount;
            if (NetworkMatchSync.Instance != null)
                NetworkMatchSync.Instance.EnsureDeterministicOnlineBotPool(totalNeeded);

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
                    bool keep = i < totalNeeded;
                    b.DisableRespawn = true;
                    b.SetStandby(!keep);
                    b.gameObject.SetActive(keep);
                }
                return;
            }

            TeamSide opposingTeam = PlayerTeam == TeamSide.Swat ? TeamSide.Hostile : TeamSide.Swat;
            bool bossAssigned = false;
            int alliesLeft = SelectedMode == GameModeType.ZombieSurvival ? onlineZombieAllies : 0;
            int swatSlot = 2, hostileSlot = 2, zombieSlot = 0;

            for (int i = 0; i < orderedBots.Count; i++)
            {
                SoldierBot b = orderedBots[i];
                if (b == null) continue;

                if (i >= totalNeeded)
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
                    if (alliesLeft > 0)
                    {
                        alliesLeft--;
                        GetDeterministicTeamSpawn(TeamSide.Swat, swatSlot++, out Vector3 aPos, out Quaternion aRot);
                        b.SetSpawnPoint(aPos, aRot);
                        b.ApplyMatchRole(TeamSide.Swat, false, 1, false);
                    }
                    else
                    {
                        bool makeBoss = !bossAssigned && botCount >= 4;
                        if (makeBoss) bossAssigned = true;
                        bool makeExplosive = !makeBoss && (zombieSlot % 3 == 1);
                        GetDistributedZombiePerimeterSpawn(zombieSlot++, Mathf.Max(1, botCount), out Vector3 zPos, out Quaternion zRot);
                        b.SetSpawnPoint(zPos, zRot);
                        b.ApplyMatchRole(TeamSide.Zombie, true, 1, makeBoss, false, makeExplosive);
                    }
                }
                else
                {
                    TeamSide botSide = (i % 2 == 0) ? opposingTeam : PlayerTeam;
                    int bSlot = botSide == TeamSide.Swat ? swatSlot++ : hostileSlot++;
                    GetDeterministicTeamSpawn(botSide, bSlot, out Vector3 bPos, out Quaternion bRot);
                    b.SetSpawnPoint(bPos, bRot);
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
            ActiveRallyUntil = 0f;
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
                GameModeType.ZombieSurvival => $"ZOMBIE SURVIVAL ({SelectedZombieEnemies} ZOMBIES • {SelectedZombieAllies} ALLIES) — SURVIVE!",
                GameModeType.BombDefusal => PlayerTeam == TeamSide.Hostile
                    ? $"BOMB DEFUSAL ({SelectedPlayersPerTeam}v{SelectedPlayersPerTeam}) — PLANT C4 AT CENTER ZONE!"
                    : $"BOMB DEFUSAL ({SelectedPlayersPerTeam}v{SelectedPlayersPerTeam}) — STOP HOSTILES & DEFUSE C4!",
                _ => PlayerTeam == TeamSide.Hostile
                    ? $"TEAM MATCH ({SelectedPlayersPerTeam}v{SelectedPlayersPerTeam}) — PLAYING AS HOSTILE"
                    : $"TEAM MATCH ({SelectedPlayersPerTeam}v{SelectedPlayersPerTeam}) — PLAYING AS SWAT"
            };
            Color bCol = SelectedMode == GameModeType.ZombieSurvival ? Palette.BossCrimson : Palette.Accent;
            FloatingBannerRequested?.Invoke(banner, bCol);
        }

        private WeaponConfig ResolveUnlockedPrimary()
        {
            WeaponConfig sel = CreateSelectedPrimary();
            if (IsWeaponUnlocked(sel.id)) return sel;

            WeaponConfig[] order = {
                WeaponConfig.CreateBarrettM82(),
                WeaponConfig.CreatePulsarLaser(),
                WeaponConfig.CreateVulcanMinigun500(),
                WeaponConfig.CreateOmniHybrid(),
                WeaponConfig.CreateSniperAwp(),
                WeaponConfig.CreateM249Lmg(),
                WeaponConfig.CreateHeavyRifle(),
                WeaponConfig.CreateNF8Tactical(),
                WeaponConfig.CreateAug(),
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

        private readonly List<Vector3> _recentZombieSpawns = new List<Vector3>();
        private int _zombieSpawnPattern = -1;
        private int _zombieSpawnSeq;
        public int CurrentZombieSpawnPattern => _zombieSpawnPattern;

        private void RollNewZombieSpawnPattern()
        {
            int next = UnityEngine.Random.Range(0, 5);
            if (next == _zombieSpawnPattern) next = (next + 1) % 5;
            _zombieSpawnPattern = next;
            _zombieSpawnSeq = 0;
        }

        private void RememberZombieSpawn(Vector3 p)
        {
            _recentZombieSpawns.Add(p);
            if (_recentZombieSpawns.Count > 14)
                _recentZombieSpawns.RemoveAt(0);
        }

        private void GetDistributedZombiePerimeterSpawn(int index, int totalZombies, out Vector3 pos, out Quaternion rot)
        {
            if (_zombieSpawnPattern < 0 || index == 0)
                RollNewZombieSpawnPattern();

            Vector3 playerPos = Player != null ? Player.transform.position : Vector3.zero;
            float baseFloorY = playerPos.y;
            float phase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            // Vary spawn geometry across 5 distinct ambush patterns so zombies NEVER come from the exact same spot!
            float baseAngle = _zombieSpawnPattern switch
            {
                0 => ((index / (float)Mathf.Max(1, totalZombies)) * Mathf.PI * 2f) + phase, // Rotated surround ring
                1 => (Mathf.PI * 0.25f) + UnityEngine.Random.Range(-0.85f, 0.85f),          // NE ambush cluster
                2 => (Mathf.PI * 1.25f) + UnityEngine.Random.Range(-0.85f, 0.85f),          // SW flank pack
                3 => ((index % 2 == 0 ? 0f : Mathf.PI) + phase + UnityEngine.Random.Range(-0.55f, 0.55f)), // Split pincer
                _ => UnityEngine.Random.Range(0f, Mathf.PI * 2f)                            // Random scatter / waypoint surge
            };

            bool found = false;
            pos = playerPos;
            var avoidList = new List<Vector3>(_usedMatchSpawns);
            avoidList.AddRange(_recentZombieSpawns);

            // Pattern 4 prioritizes shuffled scene waypoints spread across the map first!
            if (_zombieSpawnPattern == 4)
            {
                GameObject wpRoot = GameObject.Find("Waypoints");
                if (wpRoot != null && wpRoot.transform.childCount > 0)
                {
                    int wc = wpRoot.transform.childCount;
                    int startIdx = UnityEngine.Random.Range(0, wc);
                    for (int w = 0; w < wc && !found; w++)
                    {
                        Vector3 wp = wpRoot.transform.GetChild((startIdx + w * 3 + index) % wc).position;
                        Vector2 j = UnityEngine.Random.insideUnitCircle * 5.0f;
                        Vector3 cand = wp + new Vector3(j.x, 0f, j.y);
                        if (TryFindReachableGroundSpawn(cand, playerPos, baseFloorY, 2.5f, 10f, 12.5f, avoidList, out Vector3 wpOk))
                        {
                            pos = wpOk;
                            found = true;
                        }
                    }
                }
            }

            float[] ringRadii = { 24f, 30f, 36f, 20f, 42f };
            for (int r = 0; r < ringRadii.Length && !found; r++)
            {
                int rIdx = (r + UnityEngine.Random.Range(0, 2)) % ringRadii.Length;
                for (int aTry = 0; aTry < 6 && !found; aTry++)
                {
                    float ang = baseAngle + aTry * (Mathf.PI / 3f) + UnityEngine.Random.Range(-0.22f, 0.22f);
                    float rad = ringRadii[rIdx] + UnityEngine.Random.Range(-1.5f, 4.5f);
                    Vector3 centerBias = Vector3.Lerp(Vector3.zero, playerPos, 0.55f);
                    Vector3 desired = new Vector3(centerBias.x + Mathf.Cos(ang) * rad, baseFloorY, centerBias.z + Mathf.Sin(ang) * rad);
                    if (TryFindReachableGroundSpawn(desired, playerPos, baseFloorY, 2.4f, 9f, 20.0f, avoidList, out Vector3 okPos))
                    {
                        pos = okPos;
                        found = true;
                    }
                }
            }

            // Relaxed fallback without recent-spawn history (still enforces safe >=16m distance + ground + PathComplete!)
            if (!found)
            {
                GameObject wpRoot = GameObject.Find("Waypoints");
                if (wpRoot != null && wpRoot.transform.childCount > 0)
                {
                    int wc = wpRoot.transform.childCount;
                    int offset = UnityEngine.Random.Range(0, wc);
                    for (int w = 0; w < wc && !found; w++)
                    {
                        Vector3 wp = wpRoot.transform.GetChild((offset + w) % wc).position;
                        if (TryFindReachableGroundSpawn(wp, playerPos, baseFloorY, 2.5f, 10f, 16.0f, _usedMatchSpawns, out Vector3 wpOk))
                        {
                            pos = wpOk;
                            found = true;
                        }
                    }
                }
            }

            if (!found && TryFindReachableGroundSpawn(Vector3.zero, playerPos, baseFloorY, 2.6f, 16f, 14.0f, null, out Vector3 finalOk))
                pos = finalOk;
            else if (!found && UnityEngine.AI.NavMesh.SamplePosition(playerPos + new Vector3(Mathf.Cos(phase) * 20f, 0f, Mathf.Sin(phase) * 20f), out UnityEngine.AI.NavMeshHit lastHit, 12f, UnityEngine.AI.NavMesh.AllAreas))
                pos = new Vector3(lastHit.position.x, lastHit.position.y + 0.06f, lastHit.position.z);

            _usedMatchSpawns.Add(pos);
            RememberZombieSpawn(pos);
            _zombieSpawnSeq++;
            Vector3 look = playerPos - pos;
            look.y = 0f;
            rot = look.sqrMagnitude > 0.25f ? Quaternion.LookRotation(look.normalized) : Quaternion.identity;
        }

        public bool GetDynamicZombieRespawn(SoldierBot zombie, out Vector3 pos, out Quaternion rot)
        {
            pos = zombie != null ? zombie.SpawnPos : Vector3.zero;
            rot = Quaternion.identity;
            if (Player == null) return false;

            if (_zombieSpawnSeq >= 6)
                RollNewZombieSpawnPattern();

            _usedMatchSpawns.Clear();
            // Keep currently alive zombies spaced nicely apart
            foreach (SoldierBot b in SoldierBot.ActiveBots)
                if (b != null && b != zombie && !b.IsDead && b.IsZombie)
                    _usedMatchSpawns.Add(b.transform.position);

            GetDistributedZombiePerimeterSpawn(_zombieSpawnSeq, Mathf.Clamp(SelectedZombieEnemies, 4, 12), out pos, out rot);
            return true;
        }

        private List<SoldierBot> EnsureTotalBotPoolForMatch(int requiredBots)
        {
            var pool = new List<SoldierBot>();
            foreach (SoldierBot b in SoldierBot.ActiveBots)
                if (b != null) pool.Add(b);
            pool.Sort((a, b) => string.CompareOrdinal(a.gameObject.name, b.gameObject.name));

            int baseCount = pool.Count;
            if (baseCount > 0 && pool.Count < requiredBots)
            {
                for (int i = baseCount; i < requiredBots; i++)
                {
                    SoldierBot template = pool[i % baseCount];
                    if (template == null) continue;
                    GameObject cloneGo = Instantiate(template.gameObject);
                    cloneGo.name = $"ZZ_SquadBot_{i:D2}";
                    cloneGo.SetActive(true);
                    SoldierBot cloneBot = cloneGo.GetComponent<SoldierBot>();
                    if (cloneBot != null) pool.Add(cloneBot);
                }
            }
            return pool;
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

            if (SelectedMode == GameModeType.BombDefusal)
                BombObjectiveController.EnsureInScene().ResetForMatch();

            if (SelectedMode == GameModeType.ZombieSurvival)
            {
                _usedMatchSpawns.Clear();
                TriggerZombieGracePeriod(3.0f);
                PlayerTeam = TeamSide.Swat;
                if (Player != null)
                {
                    GetDeterministicTeamSpawn(TeamSide.Swat, 0, out Vector3 pPos, out Quaternion pRot);
                    Player.ConfigureForMatch(TeamSide.Swat);
                    Player.SetRespawnPoint(pPos, pRot);
                    Player.TeleportTo(pPos, pRot);
                    if (unlockedPrimary != null)
                        Player.Arsenal?.ApplyLoadout(unlockedPrimary, unlockedSecondary);
                    else
                        Player.Arsenal?.ApplyPistolOnlyLoadout(unlockedSecondary);
                }

                int alliesNeeded = Mathf.Clamp(SelectedZombieAllies, 0, 3);
                int zombiesNeeded = Mathf.Clamp(SelectedZombieEnemies, 4, 12);
                int totalNeeded = alliesNeeded + zombiesNeeded;
                List<SoldierBot> pool = EnsureTotalBotPoolForMatch(totalNeeded);

                bool bossAssigned = false;
                for (int i = 0; i < pool.Count; i++)
                {
                    SoldierBot bot = pool[i];
                    if (bot == null) continue;
                    if (i >= totalNeeded)
                    {
                        bot.DisableRespawn = true;
                        bot.SetStandby(true);
                        bot.gameObject.SetActive(false);
                        continue;
                    }

                    bot.gameObject.SetActive(true);
                    bot.DisableRespawn = false;
                    bot.SetStandby(false);

                    if (i < alliesNeeded)
                    {
                        GetDeterministicTeamSpawn(TeamSide.Swat, i + 1, out Vector3 aPos, out Quaternion aRot);
                        bot.SetSpawnPoint(aPos, aRot);
                        bot.ApplyMatchRole(TeamSide.Swat, false, 1, false);
                    }
                    else
                    {
                        int zIdx = i - alliesNeeded;
                        bool makeBoss = !bossAssigned;
                        bossAssigned = true;
                        bool makeExplosive = !makeBoss && (zIdx % 3 == 1);
                        GetDistributedZombiePerimeterSpawn(zIdx, zombiesNeeded, out Vector3 zPos, out Quaternion zRot);
                        bot.SetSpawnPoint(zPos, zRot);
                        bot.ApplyMatchRole(TeamSide.Zombie, true, 1, makeBoss, false, makeExplosive);
                    }
                }
                return;
            }

            // TeamDeathmatch or BombDefusal: Thoughtful balanced tactical lane distribution for SelectedPlayersPerTeam vs SelectedPlayersPerTeam!
            int perTeam = Mathf.Clamp(SelectedPlayersPerTeam, 1, 5);
            TeamSide allySide = PlayerTeam;
            TeamSide enemySide = allySide == TeamSide.Swat ? TeamSide.Hostile : TeamSide.Swat;

            if (Player != null)
            {
                GetDeterministicTeamSpawn(allySide, 0, out Vector3 spPos, out Quaternion spRot);
                Player.ConfigureForMatch(allySide);
                Player.SetRespawnPoint(spPos, spRot);
                Player.TeleportTo(spPos, spRot);
                if (unlockedPrimary != null)
                    Player.Arsenal?.ApplyLoadout(unlockedPrimary, unlockedSecondary);
                else
                    Player.Arsenal?.ApplyPistolOnlyLoadout(unlockedSecondary);
            }

            int alliesToSpawn = perTeam - 1;
            int enemiesToSpawn = perTeam;
            int totalBotsNeeded = alliesToSpawn + enemiesToSpawn;
            List<SoldierBot> sqPool = EnsureTotalBotPoolForMatch(totalBotsNeeded);

            int allySlot = 1;
            int enemySlot = 0;
            for (int i = 0; i < sqPool.Count; i++)
            {
                SoldierBot bot = sqPool[i];
                if (bot == null) continue;
                if (i >= totalBotsNeeded)
                {
                    bot.DisableRespawn = true;
                    bot.SetStandby(true);
                    bot.gameObject.SetActive(false);
                    continue;
                }

                bot.gameObject.SetActive(true);
                bot.DisableRespawn = false;
                bot.SetStandby(false);

                bool makeEnemy = i < enemiesToSpawn;
                TeamSide bTeam = makeEnemy ? enemySide : allySide;
                int bSlot = makeEnemy ? enemySlot++ : allySlot++;
                GetDeterministicTeamSpawn(bTeam, bSlot, out Vector3 bPos, out Quaternion bRot);
                bot.SetSpawnPoint(bPos, bRot);
                bot.ApplyMatchRole(bTeam, false, 1, false);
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

            // Record Lifetime Career Stats & Award Match XP
            CareerMatches++;
            if (won) CareerWins++;
            if (SelectedMode == GameModeType.ZombieSurvival && ZombieWave > CareerBestZombieWave)
                CareerBestZombieWave = ZombieWave;
            PlayerPrefs.SetInt("StrikeZone_CareerMatches", CareerMatches);
            PlayerPrefs.SetInt("StrikeZone_CareerWins", CareerWins);
            PlayerPrefs.SetInt("StrikeZone_BestWave", CareerBestZombieWave);
            int endBonusXp = 60 + (won ? 200 : 0) + (won && SelectedMode == GameModeType.StoryCampaign ? 180 : 0);
            int prevLvl = GetLevelFromXp(Mathf.Max(0, TotalXp - _matchXpAccum), out _, out _);
            AwardXp(endBonusXp);
            LastMatchXpEarned = _matchXpAccum;
            LastMatchLeveledUp = PlayerLevel > prevLvl;
            _matchXpAccum = 0;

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
                CareerKills++;
                if (headshot) { PlayerHeadshots++; CareerHeadshots++; }
                bool isBossVictim = victimName.Contains("TITAN") || victimName.Contains("BOSS");
                int pts = isBossVictim ? 450 : 150;
                if (headshot) pts += 75;
                AwardXp((isBossVictim ? 70 : 25) + (headshot ? 15 : 0));
                PlayerPrefs.SetInt("StrikeZone_CareerKills", CareerKills);
                PlayerPrefs.SetInt("StrikeZone_CareerHS", CareerHeadshots);
                AudioManager.Instance?.PlayKillConfirm(headshot, isBossVictim);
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

            if (SelectedMode == GameModeType.StoryCampaign || SelectedMode == GameModeType.BombDefusal)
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
            if (!UsesLimitedRevives) return true;
            if (RevivesRemaining <= 0) return false;
            RevivesRemaining--;
            ScoresChanged?.Invoke();
            return true;
        }

        public void GrantBonusRevive(int amount = 1)
        {
            RevivesRemaining = Mathf.Clamp(RevivesRemaining + Mathf.Max(1, amount), 0, MaxRevivesPerMatch + 2);
            ScoresChanged?.Invoke();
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
