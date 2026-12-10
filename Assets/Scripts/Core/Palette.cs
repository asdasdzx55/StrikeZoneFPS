using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Single source of truth for the Dust &amp; Steel Depot art bible palette.
    /// Every material, light, particle, and UI color reads from here.
    /// </summary>
    public static class Palette
    {
        public static readonly Color Floor = Hex("#3D4249");
        public static readonly Color FloorLane = Hex("#4B525B");
        public static readonly Color Walls = Hex("#5A626D");
        public static readonly Color Trim = Hex("#252A30");

        public static readonly Color CharacterPrimary = Hex("#2B4C7E");    // SWAT / CT Tactical Navy
        public static readonly Color CharacterSecondary = Hex("#8F3B2E");  // Hostile / T Rust Crimson
        public static readonly Color Props = Hex("#C88A36");               // Caution Amber / Crates
        public static readonly Color Shadow = Hex("#171C24");
        public static readonly Color Accent = Hex("#F2A922");              // Tactical Gold / Score

        public static readonly Color HealthGreen = Hex("#3ECF8E");
        public static readonly Color ArmorBlue = Hex("#4BA3E3");
        public static readonly Color DangerRed = Hex("#E5484D");
        public static readonly Color TextLight = Hex("#EEF2F6");
        public static readonly Color TextMuted = Hex("#9BA6B4");

        public static readonly Color PanelDark = Hex("#12161CE6");
        public static readonly Color PanelMid = Hex("#1C222BE6");
        public static readonly Color PanelBorder = Hex("#394452");

        public static readonly Color KeyLightWarm = Hex("#FFE4BD");
        public static readonly Color AmbientSky = Hex("#6A85A6");
        public static readonly Color AmbientEquator = Hex("#4D5560");
        public static readonly Color AmbientGround = Hex("#2E2823");

        public static readonly Color SkyTop = Hex("#2E4A68");
        public static readonly Color SkyHorizon = Hex("#8EA6BC");
        public static readonly Color SkyGround = Hex("#3B342D");
        public static readonly Color FogTint = Hex("#363D46");

        public static readonly Color MuzzleFlash = Hex("#FFCC5C");
        public static readonly Color SmokeTint = Hex("#A8B0BA80");

        public static readonly Color WoodStock = Hex("#7A4422");
        public static readonly Color WeaponDarkSteel = Hex("#2B3038");
        public static readonly Color WeaponOlive = Hex("#4B5B44");
        public static readonly Color WeaponGold = Hex("#D8A63C");
        public static readonly Color WeaponSuppressor = Hex("#1F2328");
        public static readonly Color ZombieSkin = Hex("#5E7A4C");
        public static readonly Color ZombieBrightSkin = Hex("#72E04A");
        public static readonly Color ZombieEmission = new Color(0.14f, 0.44f, 0.10f, 1f);
        public static readonly Color ZombieEyeGlow = Hex("#FF3B30");
        public static readonly Color BossCrimson = Hex("#D92B3A");
        public static readonly Color BossEmission = new Color(0.55f, 0.08f, 0.06f, 1f);
        public static readonly Color DesertSand = Hex("#C9A978");
        public static readonly Color DesertConcrete = Hex("#8E8372");
        public static readonly Color DesertWall = Hex("#A99272");
        public static readonly Color DesertSkyTop = Hex("#3A7BD5");
        public static readonly Color DesertSkyHorizon = Hex("#D7C7A8");

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }
    }
}
