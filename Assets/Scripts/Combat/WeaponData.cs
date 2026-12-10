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

        public static WeaponConfig CreateHK416() => new WeaponConfig
        {
            id = "hk416",
            displayName = "HK416 TACTICAL",
            kind = WeaponKind.Rifle,
            slotIndex = 0,
            cost = 2700,
            damage = 28,
            headshotMultiplier = 3.0f,
            fireInterval = 0.105f,
            magSize = 30,
            reserveMax = 90,
            reloadDuration = 1.65f,
            baseSpread = 0.008f,
            moveSpread = 0.036f,
            recoilPitch = 1.35f,
            recoilYaw = 0.55f,
            range = 120f,
            automatic = true,
            moveSpeedMult = 0.94f
        };

        public static WeaponConfig CreateHeavyRifle() => new WeaponConfig
        {
            id = "ak_heavy",
            displayName = "VANGUARD AK-47",
            kind = WeaponKind.Rifle,
            slotIndex = 0,
            cost = 2500,
            damage = 36,
            headshotMultiplier = 3.2f,
            fireInterval = 0.115f,
            magSize = 30,
            reserveMax = 90,
            reloadDuration = 1.8f,
            baseSpread = 0.011f,
            moveSpread = 0.045f,
            recoilPitch = 1.85f,
            recoilYaw = 0.85f,
            range = 120f,
            automatic = true,
            moveSpeedMult = 0.92f,
            audioPitch = 0.84f,
            audioVolume = 1.08f
        };

        public static WeaponConfig CreateCompactSmg() => new WeaponConfig
        {
            id = "smg_mp",
            displayName = "SPECTRE SUPPRESSED SMG",
            kind = WeaponKind.Rifle,
            slotIndex = 0,
            cost = 1400,
            damage = 22,
            headshotMultiplier = 2.4f,
            fireInterval = 0.072f,
            magSize = 35,
            reserveMax = 140,
            reloadDuration = 1.35f,
            baseSpread = 0.012f,
            moveSpread = 0.020f,
            recoilPitch = 0.82f,
            recoilYaw = 0.42f,
            range = 75f,
            automatic = true,
            moveSpeedMult = 1.04f,
            audioPitch = 1.32f,
            audioVolume = 0.65f
        };

        public static WeaponConfig CreateSniperAwp() => new WeaponConfig
        {
            id = "awp_sniper",
            displayName = "PHANTOM AWP SNIPER",
            kind = WeaponKind.Rifle,
            slotIndex = 0,
            cost = 3600,
            damage = 115,
            headshotMultiplier = 2.6f,
            fireInterval = 1.05f,
            magSize = 8,
            reserveMax = 24,
            reloadDuration = 2.15f,
            baseSpread = 0.001f,
            moveSpread = 0.065f,
            recoilPitch = 3.8f,
            recoilYaw = 0.4f,
            range = 160f,
            automatic = false,
            moveSpeedMult = 0.86f,
            audioPitch = 0.65f,
            audioVolume = 1.25f,
            zoomFov = 28f
        };

        public static WeaponConfig CreateDesertEagle() => new WeaponConfig
        {
            id = "deagle_gold",
            displayName = "GOLDEN DESERT EAGLE",
            kind = WeaponKind.Pistol,
            slotIndex = 1,
            cost = 700,
            damage = 54,
            headshotMultiplier = 2.9f,
            fireInterval = 0.34f,
            magSize = 7,
            reserveMax = 35,
            reloadDuration = 1.45f,
            baseSpread = 0.005f,
            moveSpread = 0.026f,
            recoilPitch = 2.9f,
            recoilYaw = 0.65f,
            range = 100f,
            automatic = false,
            moveSpeedMult = 0.99f,
            audioPitch = 0.78f,
            audioVolume = 1.15f
        };

        public static WeaponConfig CreateM1911() => new WeaponConfig
        {
            id = "m1911",
            displayName = "M1911 SIDEARM",
            kind = WeaponKind.Pistol,
            slotIndex = 1,
            cost = 0,
            damage = 24,
            headshotMultiplier = 2.8f,
            fireInterval = 0.21f,
            magSize = 12,
            reserveMax = 48,
            reloadDuration = 1.25f,
            baseSpread = 0.007f,
            moveSpread = 0.024f,
            recoilPitch = 1.6f,
            recoilYaw = 0.35f,
            range = 85f,
            automatic = false,
            moveSpeedMult = 1.0f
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
