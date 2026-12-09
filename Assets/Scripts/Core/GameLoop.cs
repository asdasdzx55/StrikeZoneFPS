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
        Hostile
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
        [SerializeField] private int startingCash = 800;

        public GameState State { get; private set; } = GameState.Title;
        public bool BuyMenuOpen { get; private set; }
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
        public event Action<bool> BuyMenuToggled;
        public event Action<string, Color> FloatingBannerRequested;
        public event Action<PlayerFPSController> PlayerRegistered;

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
            MatchTimeRemaining = matchDurationSeconds;
            PlayerCash = startingCash;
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
                bool won = SwatScore >= HostileScore;
                EndMatch(won);
            }
        }

        public void StartRun()
        {
            if (State != GameState.Title) return;
            SwatScore = 0;
            HostileScore = 0;
            PlayerKills = 0;
            PlayerHeadshots = 0;
            PlayerDeaths = 0;
            ShotsFired = 0;
            ShotsHit = 0;
            PlayerCash = startingCash;
            MatchTimeRemaining = matchDurationSeconds;
            KillFeed.Clear();
            SetBuyMenu(false);
            SetState(GameState.Playing);
            ScoresChanged?.Invoke();
            FloatingBannerRequested?.Invoke("ROUND START — ELIMINATE HOSTILES", Palette.Accent);
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            SetBuyMenu(false);
            Time.timeScale = 0f;
            SetState(GameState.Paused);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        public void ToggleBuyMenu()
        {
            if (State != GameState.Playing) return;
            SetBuyMenu(!BuyMenuOpen);
        }

        public void SetBuyMenu(bool open)
        {
            BuyMenuOpen = open && State == GameState.Playing;
            BuyMenuToggled?.Invoke(BuyMenuOpen);
            UpdateCursorLock();
        }

        public void ForceWin() => EndMatch(true);
        public void ForceLose() => EndMatch(false);

        public void EndMatch(bool won)
        {
            if (State == GameState.Ended) return;
            SetBuyMenu(false);
            Time.timeScale = 1f;
            LastMatchWon = won;
            SetState(GameState.Ended);
            AudioManager.Instance?.PlayMilestone(won);
            if (won && Player != null)
                VfxPool.Instance?.SpawnCelebrationBurst(Player.transform.position + Player.transform.forward * 4f);
            LiveServiceBridge.Instance?.SubmitMatchEnd(PlayerKills, PlayerHeadshots, MatchScore, won);
        }

        public void RestartMatch()
        {
            Time.timeScale = 1f;
            BuyMenuOpen = false;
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

        public bool TrySpendCash(int amount)
        {
            if (PlayerCash < amount) return false;
            PlayerCash -= amount;
            ScoresChanged?.Invoke();
            return true;
        }

        public void RegisterKill(TeamSide killerTeam, string killerName, string victimName, string weaponName, bool headshot, bool killerIsPlayer, bool victimIsPlayer)
        {
            if (State != GameState.Playing) return;

            if (killerTeam == TeamSide.Swat) SwatScore++;
            else HostileScore++;

            if (killerIsPlayer)
            {
                PlayerKills++;
                if (headshot) PlayerHeadshots++;
                int bounty = headshot ? 450 : 300;
                PlayerCash += bounty;
                FloatingBannerRequested?.Invoke(headshot ? $"HEADSHOT +${bounty}" : $"ELIMINATED +${bounty}", headshot ? Palette.Accent : Palette.HealthGreen);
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

            if (SwatScore >= targetKills)
                EndMatch(true);
            else if (HostileScore >= targetKills)
                EndMatch(false);
        }

        public void AddBotScore(TeamSide team)
        {
            if (State != GameState.Playing) return;
            if (team == TeamSide.Swat) SwatScore++;
            else HostileScore++;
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
            bool lockCursor = State == GameState.Playing && !BuyMenuOpen;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
        }
    }
}
