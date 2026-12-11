using System;
using UnityEngine;

namespace StrikeZone
{
    public enum AdKind
    {
        Rewarded,
        Interstitial
    }

    /// <summary>
    /// Centralized monetization and ad controller supporting Google Play Unity Ads / AdMob hooks
    /// and a built-in interactive Test Ad player fallback when no live Game ID is configured yet.
    /// </summary>
    public class AdManager : MonoBehaviour
    {
        public static AdManager Instance { get; private set; }

        [Header("Live SDK Configuration (Leave empty for built-in Test Ad Preview)")]
        [SerializeField] private string androidGameId = "";
        [SerializeField] private string rewardedPlacementId = "Rewarded_Android";
        [SerializeField] private string interstitialPlacementId = "Interstitial_Android";
        [SerializeField] private float minInterstitialCooldown = 90f;

        public bool IsTestMode => string.IsNullOrEmpty(androidGameId);
        public bool IsAdShowing { get; private set; }
        public int TotalAdsWatched { get; private set; }
        public string ConfiguredPlacementSummary => IsTestMode
            ? "TEST AD MODE (Configure Android Game ID in AdManager for live revenue)"
            : $"LIVE SDK ({androidGameId})";

        public event Action<AdKind, string, float, Action<bool>> AdRequested;

        private float _nextInterstitialTime;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            TotalAdsWatched = PlayerPrefs.GetInt("StrikeZone_AdsWatched", 0);
            _nextInterstitialTime = Time.unscaledTime + 25f;
        }

        public static AdManager EnsureExists()
        {
            if (Instance != null) return Instance;
            GameObject host = GameLoop.Instance != null ? GameLoop.Instance.gameObject : new GameObject("AdManager");
            return host.AddComponent<AdManager>();
        }

        public bool CanShowInterstitial()
        {
            if (StoreManager.Instance != null && StoreManager.Instance.HasVipPass) return false;
            return !IsAdShowing && Time.unscaledTime >= _nextInterstitialTime;
        }

        public void ShowRewarded(string rewardLabel, Action onRewardEarned, Action onAborted = null)
        {
            if (StoreManager.Instance != null && StoreManager.Instance.HasVipPass)
            {
                onRewardEarned?.Invoke();
                return;
            }
            if (IsAdShowing)
            {
                onAborted?.Invoke();
                return;
            }

            IsAdShowing = true;
            float duration = 4.0f;

#if UNITY_ADS
            if (!IsTestMode)
            {
                // Live UnityEngine.Advertisements.Advertisement.Show(rewardedPlacementId, ...) hook goes here
                // when com.unity.ads is installed and androidGameId is filled.
            }
#endif

            if (AdRequested != null)
            {
                AdRequested.Invoke(AdKind.Rewarded, rewardLabel, duration, completed =>
                {
                    IsAdShowing = false;
                    if (completed)
                    {
                        TotalAdsWatched++;
                        PlayerPrefs.SetInt("StrikeZone_AdsWatched", TotalAdsWatched);
                        onRewardEarned?.Invoke();
                    }
                    else
                    {
                        onAborted?.Invoke();
                    }
                });
            }
            else
            {
                IsAdShowing = false;
                onRewardEarned?.Invoke();
            }
        }

        public void ShowInterstitial(Action onClosed = null)
        {
            if (!CanShowInterstitial())
            {
                onClosed?.Invoke();
                return;
            }

            IsAdShowing = true;
            _nextInterstitialTime = Time.unscaledTime + minInterstitialCooldown;
            float duration = 3.0f;

#if UNITY_ADS
            if (!IsTestMode)
            {
                // Live UnityEngine.Advertisements.Advertisement.Show(interstitialPlacementId, ...) hook.
            }
#endif

            if (AdRequested != null)
            {
                AdRequested.Invoke(AdKind.Interstitial, "SPONSORED BREAK", duration, _ =>
                {
                    IsAdShowing = false;
                    TotalAdsWatched++;
                    PlayerPrefs.SetInt("StrikeZone_AdsWatched", TotalAdsWatched);
                    onClosed?.Invoke();
                });
            }
            else
            {
                IsAdShowing = false;
                onClosed?.Invoke();
            }
        }
    }
}
