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
        public float adsSpeed = 14f;
        public float swayWeight = 1.0f;
        public float sprintCant = 7.5f;
        public float eyeReliefZ = 0.24f;
        public float sustainRecoilMult = 1.10f;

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
            zoomFov = 34f,
            adsSpeed = 16f,
            swayWeight = 0.95f,
            sprintCant = 7.5f,
            eyeReliefZ = 0.44f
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
            zoomFov = 36f,
            adsSpeed = 14f,
            swayWeight = 1.15f,
            sprintCant = 8.5f,
            eyeReliefZ = 0.46f,
            sustainRecoilMult = 1.18f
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
            zoomFov = 40f,
            adsSpeed = 19f,
            swayWeight = 0.68f,
            sprintCant = 6.0f,
            eyeReliefZ = 0.42f,
            sustainRecoilMult = 1.05f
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
            zoomFov = 20f,
            adsSpeed = 10f,
            swayWeight = 1.45f,
            sprintCant = 10.0f,
            eyeReliefZ = 0.46f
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
            zoomFov = 46f,
            pellets = 8,
            pelletSpread = 0.048f,
            adsSpeed = 13.5f,
            swayWeight = 1.22f,
            sprintCant = 8.0f,
            eyeReliefZ = 0.42f
        };

        public static WeaponConfig CreateAug() => new WeaponConfig
        {
            id = "aug_bullpup",
            displayName = "STEYR AUG A3",
            kind = WeaponKind.Rifle,
            slotIndex = 0,
            cost = 2200,
            damage = 32,
            headshotMultiplier = 3.0f,
            fireInterval = 0.095f,
            magSize = 30,
            reserveMax = 120,
            reloadDuration = 1.50f,
            baseSpread = 0.0038f,
            moveSpread = 0.015f,
            recoilPitch = 0.72f,
            recoilYaw = 0.25f,
            range = 135f,
            automatic = true,
            moveSpeedMult = 0.97f,
            audioPitch = 1.08f,
            audioVolume = 1.0f,
            zoomFov = 32f,
            adsSpeed = 17f,
            swayWeight = 0.85f,
            sprintCant = 7.0f,
            eyeReliefZ = 0.44f
        };

        public static WeaponConfig CreateNF8Tactical() => new WeaponConfig
        {
            id = "nf8_tactical",
            displayName = "NF-8 TACTICAL RIFLE",
            kind = WeaponKind.Rifle,
            slotIndex = 0,
            cost = 2800,
            damage = 34,
            headshotMultiplier = 3.0f,
            fireInterval = 0.090f,
            magSize = 32,
            reserveMax = 128,
            reloadDuration = 1.60f,
            baseSpread = 0.0036f,
            moveSpread = 0.015f,
            recoilPitch = 0.78f,
            recoilYaw = 0.24f,
            range = 138f,
            automatic = true,
            moveSpeedMult = 0.96f,
            audioPitch = 1.04f,
            audioVolume = 1.02f,
            zoomFov = 32f,
            adsSpeed = 16.5f,
            swayWeight = 0.90f,
            sprintCant = 7.0f,
            eyeReliefZ = 0.44f,
            sustainRecoilMult = 1.12f
        };

        public static WeaponConfig CreateM249Lmg() => new WeaponConfig
        {
            id = "m249_lmg",
            displayName = "M249 SAW LMG",
            kind = WeaponKind.Rifle,
            slotIndex = 0,
            cost = 3600,
            damage = 29,
            headshotMultiplier = 2.6f,
            fireInterval = 0.088f,
            magSize = 100,
            reserveMax = 200,
            reloadDuration = 2.45f,
            baseSpread = 0.0072f,
            moveSpread = 0.026f,
            recoilPitch = 1.02f,
            recoilYaw = 0.48f,
            range = 120f,
            automatic = true,
            moveSpeedMult = 0.87f,
            audioPitch = 0.88f,
            audioVolume = 1.14f,
            zoomFov = 38f,
            adsSpeed = 11.5f,
            swayWeight = 1.32f,
            sprintCant = 9.5f,
            eyeReliefZ = 0.46f,
            sustainRecoilMult = 1.16f
        };

        public static WeaponConfig CreateGlock18Auto() => new WeaponConfig
        {
            id = "glock18_auto",
            displayName = "G18C AUTO PISTOL",
            kind = WeaponKind.Pistol,
            slotIndex = 1,
            cost = 950,
            damage = 20,
            headshotMultiplier = 2.4f,
            fireInterval = 0.072f,
            magSize = 24,
            reserveMax = 120,
            reloadDuration = 1.25f,
            baseSpread = 0.0085f,
            moveSpread = 0.016f,
            recoilPitch = 0.68f,
            recoilYaw = 0.28f,
            range = 75f,
            automatic = true,
            moveSpeedMult = 1.04f,
            audioPitch = 1.12f,
            audioVolume = 0.88f,
            zoomFov = 46f,
            adsSpeed = 19.5f,
            swayWeight = 0.58f,
            sprintCant = 5.0f,
            eyeReliefZ = 0.36f,
            sustainRecoilMult = 1.14f
        };

        public static WeaponConfig CreateOmniHybrid() => new WeaponConfig
        {
            id = "hybrid_sniper_ar",
            displayName = "OMNI-X HYBRID (SNIPER+AR)",
            kind = WeaponKind.Rifle,
            slotIndex = 0,
            cost = 5200,
            damage = 34,
            headshotMultiplier = 2.8f,
            fireInterval = 0.092f,
            magSize = 35,
            reserveMax = 140,
            reloadDuration = 1.95f,
            baseSpread = 0.0040f,
            moveSpread = 0.015f,
            recoilPitch = 0.85f,
            recoilYaw = 0.24f,
            range = 175f,
            automatic = true,
            moveSpeedMult = 0.91f,
            audioPitch = 1.0f,
            audioVolume = 1.08f,
            zoomFov = 18f,
            adsSpeed = 12f,
            swayWeight = 1.15f,
            sprintCant = 8.5f,
            eyeReliefZ = 0.45f,
            sustainRecoilMult = 1.12f
        };

        public static WeaponConfig CreateVulcanMinigun500() => new WeaponConfig
        {
            id = "minigun_500",
            displayName = "VULCAN M134 MINIGUN",
            kind = WeaponKind.Rifle,
            slotIndex = 0,
            cost = 8500,
            damage = 24,
            headshotMultiplier = 2.2f,
            fireInterval = 0.045f,
            magSize = 500,
            reserveMax = 1000,
            reloadDuration = 4.60f,
            baseSpread = 0.011f,
            moveSpread = 0.028f,
            recoilPitch = 0.56f,
            recoilYaw = 0.52f,
            range = 115f,
            automatic = true,
            moveSpeedMult = 0.72f,
            audioPitch = 0.78f,
            audioVolume = 1.12f,
            zoomFov = 46f,
            adsSpeed = 7.5f,
            swayWeight = 1.65f,
            sprintCant = 11.0f,
            eyeReliefZ = 0.46f,
            sustainRecoilMult = 1.10f
        };

        public static WeaponConfig CreatePulsarLaser() => new WeaponConfig
        {
            id = "plasma_laser_x",
            displayName = "PULSAR LASER-X",
            kind = WeaponKind.Rifle,
            slotIndex = 0,
            cost = 3800,
            damage = 34,
            headshotMultiplier = 2.6f,
            fireInterval = 0.088f,
            magSize = 40,
            reserveMax = 160,
            reloadDuration = 1.45f,
            baseSpread = 0.0020f,
            moveSpread = 0.008f,
            recoilPitch = 0.42f,
            recoilYaw = 0.14f,
            range = 165f,
            automatic = true,
            moveSpeedMult = 0.96f,
            audioPitch = 1.12f,
            audioVolume = 0.95f,
            zoomFov = 32f,
            adsSpeed = 16f,
            swayWeight = 0.85f,
            sprintCant = 6.5f,
            eyeReliefZ = 0.36f,
            sustainRecoilMult = 1.02f
        };

        public static WeaponConfig CreateBarrettM82() => new WeaponConfig
        {
            id = "barrett_m82_50",
            displayName = "TITAN .50 CAL",
            kind = WeaponKind.Rifle,
            slotIndex = 0,
            cost = 4200,
            damage = 150,
            headshotMultiplier = 2.5f,
            fireInterval = 0.92f,
            magSize = 5,
            reserveMax = 25,
            reloadDuration = 2.35f,
            baseSpread = 0.0014f,
            moveSpread = 0.032f,
            recoilPitch = 3.20f,
            recoilYaw = 0.45f,
            range = 220f,
            automatic = false,
            moveSpeedMult = 0.82f,
            audioPitch = 0.84f,
            audioVolume = 1.18f,
            zoomFov = 15f,
            adsSpeed = 10f,
            swayWeight = 1.35f,
            sprintCant = 9.5f,
            eyeReliefZ = 0.48f,
            sustainRecoilMult = 1.0f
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
            zoomFov = 46f,
            adsSpeed = 17f,
            swayWeight = 0.75f,
            sprintCant = 5.5f,
            eyeReliefZ = 0.37f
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
            zoomFov = 46f,
            adsSpeed = 19f,
            swayWeight = 0.62f,
            sprintCant = 5.0f,
            eyeReliefZ = 0.36f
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
