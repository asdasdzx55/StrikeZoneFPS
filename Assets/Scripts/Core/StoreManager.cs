using System;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Manages the optional VIP Pass (No Ads + All Weapons Unlocked) and Google Play Billing hooks
    /// with a built-in interactive Test Store preview when Unity IAP is not yet configured.
    /// </summary>
    public class StoreManager : MonoBehaviour
    {
        public static StoreManager Instance { get; private set; }

        public const string VipProductId = "strikezone_vip_noads_allguns";
        public const string VipPriceText = "$1.99";
        private const string PrefKey = "StrikeZone_VipPass";

        public bool HasVipPass { get; private set; }

        public event Action VipStatusChanged;
        public event Action<string, string, Action<bool>> PurchaseModalRequested;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            HasVipPass = PlayerPrefs.GetInt(PrefKey, 0) == 1;
        }

        public static StoreManager EnsureExists()
        {
            if (Instance != null) return Instance;
            GameObject host = GameLoop.Instance != null ? GameLoop.Instance.gameObject : new GameObject("StoreManager");
            return host.AddComponent<StoreManager>();
        }

        public void RequestPurchaseVip(Action<bool> onComplete = null)
        {
            if (HasVipPass)
            {
                onComplete?.Invoke(true);
                return;
            }

#if UNITY_PURCHASING
            // Live Unity IAP StoreController.InitiatePurchase(VipProductId) hook goes here
            // once com.unity.purchasing + Google Play Merchant product IDs are configured.
#endif

            if (PurchaseModalRequested != null)
            {
                string title = $"VIP PASS — {VipPriceText}";
                string desc =
                    "• REMOVE ALL ADS FOREVER (ZERO INTERSTITIALS)\n" +
                    "• ALL WEAPONS UNLOCKED & FREE ($0) IN STORY MODE\n" +
                    "• START STORY WITH YOUR PRIMARY RIFLE + $1000 CASH\n\n" +
                    "(Test Mode Preview — Connect Google Play Billing for live $1.99 checkout)";
                PurchaseModalRequested.Invoke(title, desc, accepted =>
                {
                    if (accepted) GrantVipPass();
                    onComplete?.Invoke(accepted);
                });
            }
            else
            {
                GrantVipPass();
                onComplete?.Invoke(true);
            }
        }

        public void GrantVipPass()
        {
            HasVipPass = true;
            PlayerPrefs.SetInt(PrefKey, 1);
            PlayerPrefs.Save();
            VipStatusChanged?.Invoke();
        }

        public void RevokeVipPassForTest()
        {
            HasVipPass = false;
            PlayerPrefs.SetInt(PrefKey, 0);
            PlayerPrefs.Save();
            VipStatusChanged?.Invoke();
        }
    }
}
