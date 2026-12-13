using System;

namespace StrikeZone
{
    public enum WeaponKind
    {
        Rifle = 0,
        Pistol = 1,
        Knife = 2
    }

    [Serializable]
    public class WeaponConfig
    {
        public string id;
        public string displayName;
        public WeaponKind kind;
        public int slotIndex;
        public int cost;
        public int damage;
        public float headshotMultiplier;
        public float fireInterval;
        public int magSize;
        public int reserveMax;
        public float reloadDuration;
        public float baseSpread;
        public float moveSpread;
        public float recoilPitch;
        public float recoilYaw;
        public float range;
        public bool automatic;
        public float moveSpeedMult;
        public float audioPitch = 1f;
        public float audioVolume = 1f;
        public float zoomFov = 0f;
        public int pellets = 1;
        public float pelletSpread = 0f;

        public static WeaponConfig CreateHK416() => new WeaponConfig
        {
            id = "hk416",
            displayName = "HK416 TACTICAL",
            kind = WeaponKind.Rifle,
            slotIndex = 0,
            cost = 2500,
            damage = 30,
            headshotMultiplier = 3.0f,
            fireInterval = 0.105f,
            magSize = 30,
            reserveMax = 120,
            reloadDuration = 1.55f,
            baseSpread = 0.0045f,
            moveSpread = 0.018f,
            recoilPitch = 0.85f,
            recoilYaw = 0.32f,
            range = 125f,
            automatic = true,
            moveSpeedMult = 0.95f,
            zoomFov = 46f
        };

        public static WeaponConfig CreateHeavyRifle() => new WeaponConfig
        {
            id = "ak_heavy",
            displayName = "VANGUARD AK-47",
            kind = WeaponKind.Rifle,
            slotIndex = 0,
            cost = 3200,
            damage = 38,
            headshotMultiplier = 3.2f,
            fireInterval = 0.115f,
            magSize = 30,
            reserveMax = 120,
            reloadDuration = 1.7f,
            baseSpread = 0.006f,
            moveSpread = 0.022f,
            recoilPitch = 1.15f,
            recoilYaw = 0.45f,
            range = 125f,
            automatic = true,
            moveSpeedMult = 0.93f,
            audioPitch = 0.84f,
            audioVolume = 1.08f,
            zoomFov = 48f
        };

        public static WeaponConfig CreateCompactSmg() => new WeaponConfig
        {
            id = "smg_mp",
            displayName = "SPECTRE SUPPRESSED SMG",
            kind = WeaponKind.Rifle,
            slotIndex = 0,
            cost = 1200,
            damage = 24,
            headshotMultiplier = 2.5f,
            fireInterval = 0.072f,
            magSize = 35,
            reserveMax = 140,
            reloadDuration = 1.3f,
            baseSpread = 0.0065f,
            moveSpread = 0.012f,
            recoilPitch = 0.52f,
            recoilYaw = 0.24f,
            range = 85f,
            automatic = true,
            moveSpeedMult = 1.05f,
            audioPitch = 1.32f,
            audioVolume = 0.65f,
            zoomFov = 50f
        };

        public static WeaponConfig CreateSniperAwp() => new WeaponConfig
        {
            id = "awp_sniper",
            displayName = "PHANTOM AWP SNIPER",
            kind = WeaponKind.Rifle,
            slotIndex = 0,
            cost = 4500,
            damage = 120,
            headshotMultiplier = 2.6f,
            fireInterval = 1.0f,
            magSize = 8,
            reserveMax = 32,
            reloadDuration = 2.0f,
            baseSpread = 0.0005f,
            moveSpread = 0.030f,
            recoilPitch = 2.4f,
            recoilYaw = 0.2f,
            range = 175f,
            automatic = false,
            moveSpeedMult = 0.88f,
            audioPitch = 0.65f,
            audioVolume = 1.25f,
            zoomFov = 20f
        };

        public static WeaponConfig CreateShotgunM870() => new WeaponConfig
        {
            id = "shotgun_m870",
            displayName = "M870 TACTICAL SHOTGUN",
            kind = WeaponKind.Rifle,
            slotIndex = 0,
            cost = 1800,
            damage = 19,
            headshotMultiplier = 1.85f,
            fireInterval = 0.82f,
            magSize = 8,
            reserveMax = 40,
            reloadDuration = 1.95f,
            baseSpread = 0.012f,
            moveSpread = 0.025f,
            recoilPitch = 2.6f,
            recoilYaw = 0.55f,
            range = 52f,
            automatic = false,
            moveSpeedMult = 0.96f,
            audioPitch = 0.72f,
            audioVolume = 1.30f,
            zoomFov = 54f,
            pellets = 8,
            pelletSpread = 0.048f
        };

        public static WeaponConfig CreateDesertEagle() => new WeaponConfig
        {
            id = "deagle_gold",
            displayName = "GOLDEN DESERT EAGLE",
            kind = WeaponKind.Pistol,
            slotIndex = 1,
            cost = 1400,
            damage = 56,
            headshotMultiplier = 3.0f,
            fireInterval = 0.32f,
            magSize = 7,
            reserveMax = 42,
            reloadDuration = 1.35f,
            baseSpread = 0.003f,
            moveSpread = 0.015f,
            recoilPitch = 1.8f,
            recoilYaw = 0.38f,
            range = 105f,
            automatic = false,
            moveSpeedMult = 1.0f,
            audioPitch = 0.78f,
            audioVolume = 1.15f,
            zoomFov = 54f
        };

        public static WeaponConfig CreateM1911() => new WeaponConfig
        {
            id = "m1911",
            displayName = "M1911 SIDEARM",
            kind = WeaponKind.Pistol,
            slotIndex = 1,
            cost = 0,
            damage = 28,
            headshotMultiplier = 2.8f,
            fireInterval = 0.20f,
            magSize = 12,
            reserveMax = 60,
            reloadDuration = 1.2f,
            baseSpread = 0.004f,
            moveSpread = 0.014f,
            recoilPitch = 0.95f,
            recoilYaw = 0.20f,
            range = 90f,
            automatic = false,
            moveSpeedMult = 1.02f,
            zoomFov = 54f
        };

        public static WeaponConfig CreateKnife() => new WeaponConfig
        {
            id = "knife",
            displayName = "COMBAT KNIFE",
            kind = WeaponKind.Knife,
            slotIndex = 2,
            cost = 0,
            damage = 50,
            headshotMultiplier = 1.5f,
            fireInterval = 0.45f,
            magSize = 0,
            reserveMax = 0,
            reloadDuration = 0f,
            baseSpread = 0f,
            moveSpread = 0f,
            recoilPitch = 0.6f,
            recoilYaw = 0.2f,
            range = 2.5f,
            automatic = false,
            moveSpeedMult = 1.12f
        };
    }
}
