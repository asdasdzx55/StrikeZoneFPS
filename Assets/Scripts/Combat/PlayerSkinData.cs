using UnityEngine;

namespace StrikeZone
{
    public struct PlayerSkinDef
    {
        public string id;
        public string displayName;
        public int cost;
        public string previewPath;
        public Color suitColor;
        public Color accentColor;
        public float metallic;
        public float smoothness;
        public Color emissionColor;
        public string arabicDesc;
    }

    /// <summary>
    /// Purchasable 3D Operator / Character Skins applied to both FPS Arms/Gloves
    /// and 3D Multiplayer NetworkPlayerAvatar outfits (visible to friends online!).
    /// </summary>
    public static class PlayerSkinCatalog
    {
        public static readonly PlayerSkinDef[] Skins =
        {
            new PlayerSkinDef {
                id = "swat_default", displayName = "SWAT OPERATOR", cost = 0,
                previewPath = "LobbyUI/Char_Swat",
                suitColor = new Color(0.20f, 0.25f, 0.34f), accentColor = new Color(0.14f, 0.16f, 0.20f),
                metallic = 0.25f, smoothness = 0.35f, emissionColor = Color.black,
                arabicDesc = "زي القوات الخاصة القياسي المجاني مع درع كحلي وقفازات تكتيكية"
            },
            new PlayerSkinDef {
                id = "desert_recon", displayName = "DESERT RECON", cost = 800,
                previewPath = "LobbyUI/Char_Desert",
                suitColor = new Color(0.76f, 0.64f, 0.44f), accentColor = new Color(0.52f, 0.42f, 0.28f),
                metallic = 0.16f, smoothness = 0.26f, emissionColor = Color.black,
                arabicDesc = "مقاتل استطلاع صحراوي بتمويه رملي دافئ ومعدات كويوتي"
            },
            new PlayerSkinDef {
                id = "jungle_ranger", displayName = "JUNGLE RANGER", cost = 950,
                previewPath = "LobbyUI/Char_Jungle",
                suitColor = new Color(0.28f, 0.38f, 0.22f), accentColor = new Color(0.20f, 0.26f, 0.16f),
                metallic = 0.18f, smoothness = 0.28f, emissionColor = Color.black,
                arabicDesc = "بدلة حارس الغابات باللون الأخضر الزيتي المموّه للاشتباك المفتوح"
            },
            new PlayerSkinDef {
                id = "arctic_ghost", displayName = "ARCTIC GHOST", cost = 1100,
                previewPath = "LobbyUI/Char_Arctic",
                suitColor = new Color(0.86f, 0.91f, 0.96f), accentColor = new Color(0.45f, 0.56f, 0.68f),
                metallic = 0.32f, smoothness = 0.55f, emissionColor = new Color(0.05f, 0.10f, 0.16f),
                arabicDesc = "شبح القطب المتجمد ببدلة بيضاء جليدية ولمسات رمادية باردة"
            },
            new PlayerSkinDef {
                id = "shadow_ops", displayName = "SHADOW OPS", cost = 1200,
                previewPath = "LobbyUI/Char_Shadow",
                suitColor = new Color(0.11f, 0.12f, 0.14f), accentColor = new Color(0.68f, 0.10f, 0.10f),
                metallic = 0.55f, smoothness = 0.62f, emissionColor = new Color(0.22f, 0.02f, 0.02f),
                arabicDesc = "عميل الظلال الأسود بدرع داكن غير لامع وشريط أحمر متوهج"
            },
            new PlayerSkinDef {
                id = "gold_commander", displayName = "GOLD COMMANDER", cost = 2800,
                previewPath = "LobbyUI/Char_Gold",
                suitColor = new Color(0.95f, 0.78f, 0.28f), accentColor = new Color(0.14f, 0.14f, 0.16f),
                metallic = 0.90f, smoothness = 0.80f, emissionColor = new Color(0.14f, 0.10f, 0.01f),
                arabicDesc = "قائد الذهب الملكي — درع أسود مطعّم بالذهب اللامع عيار 24!"
            }
        };

        public static PlayerSkinDef GetSkin(string id)
        {
            for (int i = 0; i < Skins.Length; i++)
                if (Skins[i].id == id) return Skins[i];
            return Skins[0];
        }
    }
}
