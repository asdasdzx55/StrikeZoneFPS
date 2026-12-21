using UnityEngine;

namespace StrikeZone
{
    public struct WeaponSkinDef
    {
        public string id;
        public string displayName;
        public int cost;
        public string texturePath;
        public string previewPath;
        public Color tint;
        public float metallic;
        public float smoothness;
        public Color emissionColor;
        public string arabicDesc;
    }

    public static class WeaponSkinCatalog
    {
        public static readonly WeaponSkinDef[] Skins =
        {
            new WeaponSkinDef {
                id = "standard", displayName = "STANDARD OPS", cost = 0,
                texturePath = "", previewPath = "LobbyUI/Skin_Standard",
                tint = Color.white, metallic = 0.65f, smoothness = 0.45f, emissionColor = Color.black,
                arabicDesc = "الطلاء العسكري القياسي المجاني باللون الداكن الاحترافي"
            },
            new WeaponSkinDef {
                id = "desert", displayName = "DESERT SANDSTORM", cost = 750,
                texturePath = "Skins/Skin_Desert", previewPath = "LobbyUI/Skin_Desert",
                tint = new Color(0.95f, 0.88f, 0.72f), metallic = 0.28f, smoothness = 0.34f, emissionColor = Color.black,
                arabicDesc = "تمويه صحراوي رملي مثالي لمعارك المدن والصحراء"
            },
            new WeaponSkinDef {
                id = "arctic", displayName = "ARCTIC GHOST", cost = 950,
                texturePath = "Skins/Skin_Arctic", previewPath = "LobbyUI/Skin_Arctic",
                tint = new Color(0.94f, 0.97f, 1.0f), metallic = 0.42f, smoothness = 0.62f, emissionColor = new Color(0.08f, 0.14f, 0.20f),
                arabicDesc = "سكن الشبح الجليدي الأبيض بخطوط زرقاء باردة ولمعان حاد"
            },
            new WeaponSkinDef {
                id = "crimson", displayName = "CRIMSON VIPER", cost = 1200,
                texturePath = "Skins/Skin_Crimson", previewPath = "LobbyUI/Skin_Crimson",
                tint = Color.white, metallic = 0.68f, smoothness = 0.72f, emissionColor = new Color(0.28f, 0.03f, 0.03f),
                arabicDesc = "سكن الأفعى القرمزية — أسود مع خطوط حمراء متوهجة ولمعان رياضي"
            },
            new WeaponSkinDef {
                id = "cyber", displayName = "CYBER NEON", cost = 1800,
                texturePath = "Skins/Skin_Cyber", previewPath = "LobbyUI/Skin_Cyber",
                tint = Color.white, metallic = 0.74f, smoothness = 0.78f, emissionColor = new Color(0.03f, 0.32f, 0.38f),
                arabicDesc = "سكن مستقبلي من الكربون الداكن مع إضاءة نيون سماوية خاطفة"
            },
            new WeaponSkinDef {
                id = "gold", displayName = "ROYAL GOLD 24K", cost = 2500,
                texturePath = "Skins/Skin_Gold", previewPath = "LobbyUI/Skin_Gold",
                tint = new Color(1.0f, 0.88f, 0.48f), metallic = 0.94f, smoothness = 0.86f, emissionColor = new Color(0.14f, 0.10f, 0.01f),
                arabicDesc = "سكن الذهب الملكي عيار 24 — بريق معدني فاخر لإثبات سيطرتك"
            }
        };

        public static WeaponSkinDef GetSkin(string id)
        {
            for (int i = 0; i < Skins.Length; i++)
                if (Skins[i].id == id) return Skins[i];
            return Skins[0];
        }
    }
}
