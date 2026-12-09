using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Leaderboards;
using UnityEngine;

namespace StrikeZone
{
    [Serializable]
    public class StrikeZoneProgress
    {
        public int totalKills;
        public int totalHeadshots;
        public int matchesPlayed;
        public int matchesWon;
        public int bestScore;
    }

    /// <summary>
    /// Live floor bridge: verifies anonymous identity, respects Remote Config liveops_enabled,
    /// persists player progress via Cloud Save, and submits match scores to Leaderboards.
    /// </summary>
    public class LiveServiceBridge : MonoBehaviour
    {
        public static LiveServiceBridge Instance { get; private set; }

        public const string LeaderboardId = "strikezone_score";

        public bool IdentityReady { get; private set; }
        public bool LiveOpsEnabled { get; private set; } = true;
        public string PlayerId { get; private set; } = "";
        public string LastRankDisplay { get; private set; } = "Rank: pending...";
        public string LastSaveStatus { get; private set; } = "Save: local";
        public StrikeZoneProgress Progress { get; private set; } = new StrikeZoneProgress();

        public event Action LiveInfoUpdated;

        private float _lastConfigFetchTime = -999f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private async void Start()
        {
            await RefreshLiveStateAsync();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus)
                _ = RefreshConfigIfStaleAsync();
        }

        public async Task RefreshLiveStateAsync()
        {
            bool signedIn = await PlayerAuthentication.SignedIn;
            IdentityReady = signedIn
                && UnityServices.State == ServicesInitializationState.Initialized
                && AuthenticationService.Instance.IsSignedIn
                && !string.IsNullOrEmpty(AuthenticationService.Instance.PlayerId);

            if (!IdentityReady)
            {
                LastSaveStatus = "Save: offline (local cache)";
                LastRankDisplay = "Rank: offline";
                LoadLocalFallback();
                return;
            }

            PlayerId = AuthenticationService.Instance.PlayerId;
            LiveOpsEnabled = await LiveOps.IsEnabledAsync();
            _lastConfigFetchTime = Time.realtimeSinceStartup;

            if (!LiveOpsEnabled)
            {
                LastSaveStatus = "Save: paused (LiveOps off)";
                LastRankDisplay = "Rank: paused (LiveOps off)";
                LoadLocalFallback();
                return;
            }

            Progress = await PlayerSave.LoadAsync<StrikeZoneProgress>(null) ?? new StrikeZoneProgress();
            LastSaveStatus = $"Cloud Sync Ready (Best: {Progress.bestScore})";
            await FetchRankAsync();
            LiveInfoUpdated?.Invoke();
        }

        private async Task RefreshConfigIfStaleAsync()
        {
            if (!IdentityReady) return;
            if (Time.realtimeSinceStartup - _lastConfigFetchTime < 30f) return;
            LiveOpsEnabled = await LiveOps.IsEnabledAsync();
            _lastConfigFetchTime = Time.realtimeSinceStartup;
        }

        public async void SubmitMatchEnd(int matchKills, int matchHeadshots, int matchScore, bool won)
        {
            Progress.totalKills += matchKills;
            Progress.totalHeadshots += matchHeadshots;
            Progress.matchesPlayed++;
            if (won) Progress.matchesWon++;
            if (matchScore > Progress.bestScore) Progress.bestScore = matchScore;
            SaveLocalFallback();

            // Always re-fetch kill switch at match end before any live write.
            if (IdentityReady)
                LiveOpsEnabled = await LiveOps.IsEnabledAsync();

            if (!IdentityReady || !LiveOpsEnabled)
            {
                LastSaveStatus = !IdentityReady ? "Save: local only" : "Save: disabled by LiveOps";
                LastRankDisplay = !IdentityReady ? "Rank: offline" : "Rank: disabled by LiveOps";
                return;
            }

            bool saved = await PlayerSave.SaveAsync(Progress);
            LastSaveStatus = saved ? $"Cloud Saved (Best: {Progress.bestScore})" : "Save: local fallback";

            try
            {
                var entry = await LeaderboardsService.Instance.AddPlayerScoreAsync(LeaderboardId, matchScore);
                LastRankDisplay = $"Global Rank: #{entry.Rank + 1} ({entry.Score} pts)";
            }
            catch (Exception)
            {
                LastRankDisplay = "Rank: unavailable (deploy leaderboard in UGS)";
            }
            LiveInfoUpdated?.Invoke();
        }

        private async Task FetchRankAsync()
        {
            if (!IdentityReady || !LiveOpsEnabled) return;
            try
            {
                var entry = await LeaderboardsService.Instance.GetPlayerScoreAsync(LeaderboardId);
                LastRankDisplay = $"Global Rank: #{entry.Rank + 1} ({entry.Score} pts)";
            }
            catch (Exception)
            {
                LastRankDisplay = "Rank: unavailable (unranked)";
            }
        }

        private void SaveLocalFallback()
        {
            PlayerPrefs.SetString("StrikeZone_Progress", JsonUtility.ToJson(Progress));
        }

        private void LoadLocalFallback()
        {
            string json = PlayerPrefs.GetString("StrikeZone_Progress", "");
            if (!string.IsNullOrEmpty(json))
                Progress = JsonUtility.FromJson<StrikeZoneProgress>(json) ?? new StrikeZoneProgress();
        }
    }
}
