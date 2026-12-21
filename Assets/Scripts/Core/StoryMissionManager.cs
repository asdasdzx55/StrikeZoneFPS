using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace StrikeZone
{
    [Serializable]
    public class StoryEpisodeDef
    {
        public int index;
        public string code;
        public string title;
        public string titleAr;
        public string sceneName;
        public bool isCorridorSectors;
        public int soldiers;
        public int zombies;
        public int bosses;
        public bool useHorrorTitanBoss;
        public bool requiresExtraction;
        public bool isAntidoteFinale;
        public bool staggerReinforcements;
        public bool hasSectorRoute;
        public string sectorTag;
        public Vector3 playerStartPos;
        public float playerStartYaw;
        public Vector3 enemyZoneCenter;
        public float enemyZoneRadius = 26f;
        public bool hasCheckpoint;
        public Vector3 checkpointPos;
        public Vector3 extractionPos;
        public bool hasSectorDivider;
        public Vector3 dividerPos;
        public Vector3 dividerScale;
        public Color sunTint = Color.white;
        public float sunIntensity = -1f;
        public Color fogTint = Color.clear;
        public float enemyHpScale;
        public float enemySpeedScale;
        public int completionBonusCash;
        public string shortDesc;
        public string shortDescAr;
        public string storyNarrative;
        public string storyNarrativeAr;
    }

    /// <summary>
    /// Controls all 15 sequential unlockable Story Campaign Episodes across corridor, split-map sector &amp; arena maps,
    /// with connected Arabic narrative briefings, physical route barricades, mid-map checkpoints, mixed Soldiers,
    /// dynamic ground-emerging Zombies, the Omega Hammer Titan Boss, and the Episode 15 Antidote Serum finale.
    /// </summary>
    public class StoryMissionManager : MonoBehaviour
    {
        public static StoryMissionManager Instance { get; private set; }

        public static readonly StoryEpisodeDef[] Episodes =
        {
            new StoryEpisodeDef {
                index = 0, code = "EP 01", title = "THE SECRET DEPOT", titleAr = "المستودع السري (تدريب)", sceneName = "StoryCampaign", isCorridorSectors = true,
                soldiers = 3, zombies = 2, bosses = 1, useHorrorTitanBoss = false, requiresExtraction = true,
                enemyHpScale = 0.72f, enemySpeedScale = 0.86f, completionBonusCash = 350,
                shortDesc = "BEGINNER TUTORIAL • 1 GUARD -> 2 GUARDS -> 2 ZOMBIES -> BOSS",
                shortDescAr = "مرحلة تعليمية • حارس واحد أمامك بالبداية ثم تدرج سهل حتى الزعيم",
                storyNarrative = "Training breach into an underground bunker. Sector 1 has one lone light guard ahead so you can master movement, aim, and shooting calmly.",
                storyNarrativeAr = "المرحلة الأولى تعليمية وهادئة: في القطاع الأول يوجد حارس واحد فقط أمامك بطلقات خفيفة لتتعلم الحركة والتصويب بسهولة، ثم تتدرج الصعوبة خطوة بخطوة حتى نقطة الإخلاء."
            },
            new StoryEpisodeDef {
                index = 1, code = "EP 02", title = "DEPOT LOCKDOWN", titleAr = "إغلاق المخزن الرئيسي", sceneName = "ArenaDepot", isCorridorSectors = false,
                soldiers = 6, zombies = 0, bosses = 0, useHorrorTitanBoss = false, requiresExtraction = false, staggerReinforcements = true,
                enemyHpScale = 0.95f, enemySpeedScale = 0.98f, completionBonusCash = 400,
                shortDesc = "CQB ARENA • 6 COMMANDOS (2 WAVES)",
                shortDescAr = "ساحة المخزن • 6 مرتزقة (موجتان)",
                storyNarrative = "Inside the seized Warehouse Depot, cargo manifests expose a mercenary Syndicate locking down stolen military tech.",
                storyNarrativeAr = "سجلات الشحن داخل المخزن الرئيسي تكشف عصابة مرتزقة تحاصر عتادا عسكريا مسروقا. صفّ الموجتين من المسلحين قبل أن يهربوا بالأدلة نحو الصحراء."
            },
            new StoryEpisodeDef {
                index = 2, code = "EP 03", title = "DESERT CONVOY", titleAr = "قافلة الصحراء", sceneName = "DesertOutpost", isCorridorSectors = false,
                soldiers = 5, zombies = 4, bosses = 0, useHorrorTitanBoss = false, requiresExtraction = true,
                hasSectorRoute = true, sectorTag = "SOUTH CANYON", playerStartPos = new Vector3(0f, 0.1f, -26f), playerStartYaw = 0f,
                enemyZoneCenter = new Vector3(0f, 0f, 8f), enemyZoneRadius = 24f, extractionPos = new Vector3(0f, 0.1f, 24f),
                sunTint = new Color(1.0f, 0.88f, 0.72f), sunIntensity = 1.55f,
                enemyHpScale = 1.00f, enemySpeedScale = 1.00f, completionBonusCash = 450,
                shortDesc = "DESERT SOUTH ROUTE • 5 GUARDS + 4 ZOMBIES",
                shortDescAr = "المسار الصحراوي الجنوبي • 5 حراس + 4 زومبي",
                storyNarrative = "Tracking the convoy into the scorched canyons reveals shattered bio-pods in the sand.",
                storyNarrativeAr = "ملاحقة القافلة في الجزء الجنوبي من الوادي تكشف كبسولات حيوية محطمة وسط الرمال. واجه الكمين واخترق الطريق نحو نقطة الإخلاء."
            },
            new StoryEpisodeDef {
                index = 3, code = "EP 04", title = "STRONGHOLD ROUTE", titleAr = "طريق المعقل والأنفاق", sceneName = "TacticalStronghold", isCorridorSectors = false,
                soldiers = 6, zombies = 3, bosses = 0, useHorrorTitanBoss = false, requiresExtraction = true, staggerReinforcements = true,
                hasSectorRoute = true, sectorTag = "TUNNEL APPROACH", playerStartPos = new Vector3(0f, 0.1f, -34f), playerStartYaw = 0f,
                enemyZoneCenter = new Vector3(0f, 0f, 4f), enemyZoneRadius = 26f, hasCheckpoint = true, checkpointPos = new Vector3(0f, 0.1f, 0f),
                extractionPos = new Vector3(0f, 0.1f, 34f), sunTint = new Color(0.95f, 0.90f, 0.82f), sunIntensity = 1.45f,
                enemyHpScale = 1.03f, enemySpeedScale = 1.01f, completionBonusCash = 480,
                shortDesc = "STRONGHOLD • CRAWL TUNNELS -> CHECKPOINT -> EXTRACT",
                shortDescAr = "المعقل التكتيكي • استخدم الأنفاق والسيارات ثم اعبر للنقطة",
                storyNarrative = "Syndicate snipers hold the fortified Stronghold. Stay low behind armored vehicles and crawl tunnels to breach the center plaza and push north.",
                storyNarrativeAr = "المرتزقة يتحصنون داخل المعقل بأبراج القنص. احتمِ خلف السيارات واعبر أنفاق الزحف للوصول للساحة الوسطى ثم واصل شمالاً لنقطة الإخلاء."
            },
            new StoryEpisodeDef {
                index = 4, code = "EP 05", title = "SECRET LAB TUNNEL", titleAr = "نفق المعمل السري", sceneName = "StoryCampaign", isCorridorSectors = true,
                soldiers = 4, zombies = 9, bosses = 1, useHorrorTitanBoss = false, requiresExtraction = true,
                enemyHpScale = 1.05f, enemySpeedScale = 1.04f, completionBonusCash = 500,
                shortDesc = "QUARANTINE ROUTE • 9 ZOMBIES + LAB BOSS",
                shortDescAr = "ممر الحجر الصحي • 9 زومبي + زعيم المعمل",
                storyNarrative = "Beneath the outpost lies Quarantine Corridor B. Leaked logs confirm PROJECT OMEGA: secret lab experiments turning captives into mutants.",
                storyNarrativeAr = "أسفل القاعدة اكتشفنا ممر الحجر الصحي السري. ملفات السيرفر تؤكد وجود مشروع أوميجا: تجارب معملية محرمة تحول الأسرى لوحوش متعطشة للدماء. اعبر النفق حيا."
            },
            new StoryEpisodeDef {
                index = 5, code = "EP 06", title = "KEYCARD: RED VIPER", titleAr = "بطاقة المفتاح: الأفعى الحمراء", sceneName = "DesertOutpost", isCorridorSectors = false,
                soldiers = 6, zombies = 0, bosses = 1, useHorrorTitanBoss = false, requiresExtraction = false, staggerReinforcements = true,
                hasSectorRoute = true, sectorTag = "NORTH RIDGE", playerStartPos = new Vector3(0f, 0.1f, 26f), playerStartYaw = 180f,
                enemyZoneCenter = new Vector3(0f, 0f, -6f), enemyZoneRadius = 24f,
                sunTint = new Color(1.0f, 0.72f, 0.50f), sunIntensity = 1.35f, fogTint = new Color(0.55f, 0.36f, 0.24f),
                enemyHpScale = 1.10f, enemySpeedScale = 1.04f, completionBonusCash = 550,
                shortDesc = "DESERT NORTH WING • VIPER BOSS + 6 BODYGUARDS",
                shortDescAr = "الجناح الشمالي للصحراء • الأفعى الحمراء + 6 حراس",
                storyNarrative = "At sunset you flank from the North Ridge where Warlord Red Viper hides the encrypted Master Keycard.",
                storyNarrativeAr = "عند الغروب تتسلل من الجناح الشمالي المعاكس للوادي لمباغتة قائد المرتزقة 'الأفعى الحمراء' وانتزاع بطاقة الدخول المشفرة."
            },
            new StoryEpisodeDef {
                index = 6, code = "EP 07", title = "VALLEY VILLAGE", titleAr = "اقتحام قرية الوادي (10 بيوت)", sceneName = "PubgVillage", isCorridorSectors = false,
                soldiers = 8, zombies = 2, bosses = 0, useHorrorTitanBoss = false, requiresExtraction = true, staggerReinforcements = true,
                hasSectorRoute = true, sectorTag = "VALLEY • MAIN STREET", playerStartPos = new Vector3(0f, 0.12f, -44f), playerStartYaw = 0f,
                enemyZoneCenter = new Vector3(0f, 0f, 0f), enemyZoneRadius = 32f, hasCheckpoint = true, checkpointPos = new Vector3(0f, 0.12f, -4f),
                extractionPos = new Vector3(0f, 0.12f, 44f),
                sunTint = new Color(1.0f, 0.90f, 0.72f), sunIntensity = 1.55f,
                enemyHpScale = 1.10f, enemySpeedScale = 1.03f, completionBonusCash = 580,
                shortDesc = "TACTICAL VILLAGE • 10 ENTERABLE HOUSES & STREETS",
                shortDescAr = "قرية الوادي • قتال واقعي بين 10 منازل متعددة الطوابق وشوارع مفتوحة",
                storyNarrative = "Syndicate squads fortified a hillside village of enterable stone-and-plaster houses, alleyways, and rooftop balconies. Clear the streets house-to-house and extract north.",
                storyNarrativeAr = "تتحصّن فرق المرتزقة داخل قرية الوادي التي تضم 10 بيوت حجرية قابلة للدخول، أزقة ضيقة، وساحة رئيسية متقاطعة. طهّر الشارع والبيوت ثم أخلِ شمالاً."
            },
            new StoryEpisodeDef {
                index = 7, code = "EP 08", title = "FACTORY GATEWAY (A)", titleAr = "بوابة المصنع (الجزء 1)", sceneName = "FactoryYard", isCorridorSectors = false,
                soldiers = 6, zombies = 2, bosses = 0, useHorrorTitanBoss = false, requiresExtraction = true,
                hasSectorRoute = true, sectorTag = "FACTORY • SECTOR A", playerStartPos = new Vector3(0f, 0.15f, -24f), playerStartYaw = 0f,
                enemyZoneCenter = new Vector3(-4f, 0f, -4f), enemyZoneRadius = 22f, hasCheckpoint = true, checkpointPos = new Vector3(0f, 0.15f, 0f),
                extractionPos = new Vector3(14f, 0.15f, 6f),
                hasSectorDivider = true, dividerPos = new Vector3(0f, 2.2f, 18f), dividerScale = new Vector3(72f, 4.4f, 0.8f),
                sunTint = new Color(1.0f, 0.94f, 0.84f), sunIntensity = 1.50f,
                enemyHpScale = 1.12f, enemySpeedScale = 1.04f, completionBonusCash = 620,
                shortDesc = "ASSET STORE MAP • SOUTH-WEST YARD (STAGE 1/2)",
                shortDescAr = "خريطة المصنع (الجزء الأول) • القطاع الجنوبي مغلق بالحاجز عن الثاني",
                storyNarrative = "First wing of the seized Asset Store Factory Yard. The northern complex is sealed by quarantine barriers—secure the southern route first!",
                storyNarrativeAr = "المرحلة الأولى داخل الجزء الجنوبي من خريطة المصنع الجديدة؛ النصف الشمالي مغلق بحواجز حجر صحي حتى تطهّر البوابة الأولى."
            },
            new StoryEpisodeDef {
                index = 8, code = "EP 09", title = "FACTORY INNER YARD (B)", titleAr = "قلب المصنع (الجزء 2)", sceneName = "FactoryYard", isCorridorSectors = false,
                soldiers = 4, zombies = 6, bosses = 1, useHorrorTitanBoss = false, requiresExtraction = true, staggerReinforcements = true,
                hasSectorRoute = true, sectorTag = "FACTORY • SECTOR B", playerStartPos = new Vector3(0f, 0.15f, 24f), playerStartYaw = 180f,
                enemyZoneCenter = new Vector3(4f, 0f, 4f), enemyZoneRadius = 22f, extractionPos = new Vector3(-16f, 0.15f, -4f),
                hasSectorDivider = true, dividerPos = new Vector3(0f, 2.2f, -18f), dividerScale = new Vector3(72f, 4.4f, 0.8f),
                sunTint = new Color(1.0f, 0.78f, 0.56f), sunIntensity = 1.38f, fogTint = new Color(0.56f, 0.42f, 0.32f),
                enemyHpScale = 1.14f, enemySpeedScale = 1.06f, completionBonusCash = 650,
                shortDesc = "ASSET STORE MAP • NORTH WING & BOSS (STAGE 2/2)",
                shortDescAr = "خريطة المصنع (الجزء الثاني) • الجناح الشمالي المعاكس + زومبي وزعيم",
                storyNarrative = "Continuing deeper into the SAME Factory Yard—now fighting across the opposite northern sector as infected surge through the dusk.",
                storyNarrativeAr = "استكمال المهمة في النصف الشمالي المعاكس من نفس خريطة المصنع مع إضاءة الغروب وهجوم الزومبي والزعيم!"
            },
            new StoryEpisodeDef {
                index = 9, code = "EP 10", title = "INDUSTRIAL AVENUE (A)", titleAr = "جادة المجمع (الجزء 1)", sceneName = "IndustrialDistrict", isCorridorSectors = false,
                soldiers = 7, zombies = 2, bosses = 0, useHorrorTitanBoss = false, requiresExtraction = true,
                hasSectorRoute = true, sectorTag = "INDUSTRIAL • WEST ROUTE", playerStartPos = new Vector3(-32f, 0.13f, -28f), playerStartYaw = 35f,
                enemyZoneCenter = new Vector3(-10f, 0f, -8f), enemyZoneRadius = 24f, hasCheckpoint = true, checkpointPos = new Vector3(0f, 0.13f, -4f),
                extractionPos = new Vector3(12f, 0.13f, 0f),
                hasSectorDivider = true, dividerPos = new Vector3(0f, 2.2f, 22f), dividerScale = new Vector3(92f, 4.4f, 0.8f),
                enemyHpScale = 1.15f, enemySpeedScale = 1.05f, completionBonusCash = 680,
                shortDesc = "INDUSTRIAL COMPLEX • SW HANGARS -> BRIDGE (STAGE 1/2)",
                shortDescAr = "المجمع الصناعي (الجزء الأول) • الجادة الغربية نحو الجسر الأوسط",
                storyNarrative = "Fight along the South-West hangar avenue of the coastal Industrial Complex to seize the central bridge checkpoint.",
                storyNarrativeAr = "المرحلة الأولى داخل الجناح الجنوبي الغربي من المجمع الصناعي: اقتحم الهناجر وسيطر على الجسر الأوسط بينما النصف الشمالي مغلق."
            },
            new StoryEpisodeDef {
                index = 10, code = "EP 11", title = "FUEL COMPLEX (B)", titleAr = "خزانات الوقود (الجزء 2)", sceneName = "IndustrialDistrict", isCorridorSectors = false,
                soldiers = 4, zombies = 6, bosses = 1, useHorrorTitanBoss = false, requiresExtraction = true, staggerReinforcements = true,
                hasSectorRoute = true, sectorTag = "INDUSTRIAL • NORTH ROUTE", playerStartPos = new Vector3(6f, 0.13f, 12f), playerStartYaw = 25f,
                enemyZoneCenter = new Vector3(18f, 0f, 22f), enemyZoneRadius = 22f, extractionPos = new Vector3(30f, 0.13f, 28f),
                hasSectorDivider = true, dividerPos = new Vector3(0f, 2.2f, -14f), dividerScale = new Vector3(92f, 4.4f, 0.8f),
                sunTint = new Color(1.0f, 0.72f, 0.48f), sunIntensity = 1.32f, fogTint = new Color(0.52f, 0.36f, 0.28f),
                enemyHpScale = 1.18f, enemySpeedScale = 1.07f, completionBonusCash = 720,
                shortDesc = "INDUSTRIAL COMPLEX • NORTH FUEL TANKS + BOSS (STAGE 2/2)",
                shortDescAr = "المجمع الصناعي (الجزء الثاني) • خزانات الوقود الشمالية + زعيم",
                storyNarrative = "Across the bridge in the northern wing of the same Industrial Complex, mercenaries unleash mutants around the fuel tanks.",
                storyNarrativeAr = "الجزء الثاني من نفس الماب بعد عبور الجسر: قتال وسط خزانات الوقود الشمالية ضد الزومبي والزعيم المتحول!"
            },
            new StoryEpisodeDef {
                index = 11, code = "EP 12", title = "AIRFIELD GATE (A)", titleAr = "بوابة المطار (الجزء 1)", sceneName = "MegaOutpost", isCorridorSectors = false,
                soldiers = 8, zombies = 0, bosses = 0, useHorrorTitanBoss = false, requiresExtraction = true,
                hasSectorRoute = true, sectorTag = "AIRFIELD • SOUTH WING", playerStartPos = new Vector3(0f, 0.1f, -68f), playerStartYaw = 0f,
                enemyZoneCenter = new Vector3(0f, 0f, -24f), enemyZoneRadius = 36f, hasCheckpoint = true, checkpointPos = new Vector3(0f, 0.1f, -18f),
                extractionPos = new Vector3(0f, 0.1f, 0f),
                hasSectorDivider = true, dividerPos = new Vector3(0f, 2.4f, 26f), dividerScale = new Vector3(170f, 4.8f, 1.0f),
                enemyHpScale = 1.18f, enemySpeedScale = 1.06f, completionBonusCash = 740,
                shortDesc = "220x220 AIRFIELD • SOUTH GATE -> HELIPAD (STAGE 1/2)",
                shortDescAr = "المطار الضخم (الجزء الأول) • البوابة الجنوبية نحو مهبط المروحيات",
                storyNarrative = "Breach the southern perimeter of the giant 220x220 Black-Site Airfield and fight to the central helipad.",
                storyNarrativeAr = "استخدمنا النصف الجنوبي من قاعدة المطار الضخمة كمسار أول: اخترق الأبراج والمخابئ للوصول إلى مهبط المروحيات الأوسط."
            },
            new StoryEpisodeDef {
                index = 12, code = "EP 13", title = "RUNWAY HANGARS (B)", titleAr = "هناجر المدرج (الجزء 2)", sceneName = "MegaOutpost", isCorridorSectors = false,
                soldiers = 6, zombies = 5, bosses = 1, useHorrorTitanBoss = false, requiresExtraction = true, staggerReinforcements = true,
                hasSectorRoute = true, sectorTag = "AIRFIELD • NORTH WING", playerStartPos = new Vector3(44f, 0.1f, 22f), playerStartYaw = -55f,
                enemyZoneCenter = new Vector3(-8f, 0f, 52f), enemyZoneRadius = 34f, extractionPos = new Vector3(0f, 0.1f, 74f),
                hasSectorDivider = true, dividerPos = new Vector3(0f, 2.4f, -12f), dividerScale = new Vector3(170f, 4.8f, 1.0f),
                sunTint = new Color(0.88f, 0.80f, 0.96f), sunIntensity = 1.25f, fogTint = new Color(0.32f, 0.34f, 0.44f),
                enemyHpScale = 1.22f, enemySpeedScale = 1.09f, completionBonusCash = 780,
                shortDesc = "220x220 AIRFIELD • NORTH HANGARS -> LAB LIFT (STAGE 2/2)",
                shortDescAr = "المطار الضخم (الجزء الثاني) • الهناجر الشمالية نحو مصعد المعمل",
                storyNarrative = "Advance across the northern half of the same Airfield—fight past hangars and infected swarms to reach the Secret Lab elevator!",
                storyNarrativeAr = "النصف الشمالي من نفس خريطة المطار: معركة شرسة بين الهناجر والزومبي للوصول لمصعد المعمل السري!"
            },
            new StoryEpisodeDef {
                index = 13, code = "EP 14", title = "BIO-LAB BREACH", titleAr = "خرق المعمل البيولوجي", sceneName = "SecretLabCore", isCorridorSectors = false,
                soldiers = 0, zombies = 11, bosses = 1, useHorrorTitanBoss = false, requiresExtraction = true, staggerReinforcements = true,
                enemyHpScale = 1.24f, enemySpeedScale = 1.10f, completionBonusCash = 820,
                shortDesc = "SECRET LAB • 11 ZOMBIES + 1 MUTANT BOSS",
                shortDescAr = "مختبر أوميجا • 11 زومبي من الأرض + زعيم متحول",
                storyNarrative = "Bio-alarms blare inside the Secret Lab! Containment vents rupture as failed Omega test subjects rise.",
                storyNarrativeAr = "صفارات الإنذار تدوي داخل المعمل السري! أنابيب الاحتواء تنفجر والمتحولون الفاشلون ينهضون من الأرض لمحاصرتك. انجُ من الهجوم وافتح بوابة القلب."
            },
            new StoryEpisodeDef {
                index = 14, code = "EP 15", title = "LAB CORE: THE ANTIDOTE", titleAr = "قلب المعمل: الترياق", sceneName = "SecretLabCore", isCorridorSectors = false,
                soldiers = 4, zombies = 6, bosses = 1, useHorrorTitanBoss = true, requiresExtraction = true, isAntidoteFinale = true, staggerReinforcements = true,
                enemyHpScale = 1.32f, enemySpeedScale = 1.12f, completionBonusCash = 1200,
                shortDesc = "FINALE • DEFEAT HAMMER TITAN & CLAIM ANTIDOTE",
                shortDescAr = "النهاية • اهزم عملاق المطرقة وأنقذ الترياق",
                storyNarrative = "THE SECRET LAB CORE: Humanity's cure rests on the central altar. Slay the OMEGA HAMMER TITAN and claim the ANTIDOTE!",
                storyNarrativeAr = "قلب المعمل السري! جرعة الترياق الوحيدة لإنقاذ البشرية موضوعة على المنصة المركزية. اسحق وحش أوميجا العملاق ذو المطرقة وجيشه ثم التقط الترياق لتنهي الكابوس للأبد!"
            }
        };

        public static StoryEpisodeDef GetEpisode(int index) => Episodes[Mathf.Clamp(index, 0, Episodes.Length - 1)];

        public StoryEpisodeDef ActiveEpisode { get; private set; }
        public int CurrentSector { get; private set; }
        public int TotalSectors { get; private set; } = 4;
        public bool ExtractionUnlocked { get; private set; }
        public bool MissionCompleted { get; private set; }
        public string ObjectiveText { get; private set; } = "ELIMINATE HOSTILES";
        public float ObjectiveDistanceMeters { get; private set; }
        public int RemainingEnemies { get; private set; }
        public Vector3 ActiveObjectivePos => _extractionPos;
        public Vector3 ActiveTargetPos => (ActiveEpisode != null && ActiveEpisode.isCorridorSectors && !ExtractionUnlocked && CurrentSector < 3)
            ? _gateTargetPositions[CurrentSector]
            : ((ActiveEpisode != null && ActiveEpisode.hasCheckpoint && !_checkpointReached) ? _activeCheckpointPos : _extractionPos);

        private bool _checkpointReached;
        private Vector3 _activeCheckpointPos;
        private GameObject _sectorDividerObj;
        private GameObject _checkpointPadObj;
        private Renderer _checkpointRingRenderer;

        private readonly List<SoldierBot>[] _sectorEnemies = {
            new List<SoldierBot>(), new List<SoldierBot>(), new List<SoldierBot>(), new List<SoldierBot>()
        };
        private readonly List<SoldierBot> _arenaEnemies = new List<SoldierBot>();
        private readonly List<SoldierBot> _reinforcementWave = new List<SoldierBot>();
        private bool _reinforcementsReleased;
        private bool _antidoteSpawned;

        private readonly GameObject[] _gates = new GameObject[3];
        private readonly Renderer[] _gateBeacons = new Renderer[3];
        private readonly Vector3[] _gateTargetPositions = {
            new Vector3(0f, 0.1f, -56f),
            new Vector3(0f, 0.1f, 14f),
            new Vector3(0f, 0.1f, 78f)
        };
        private readonly Vector3[] _checkpoints = {
            new Vector3(0f, 0.1f, -118f),
            new Vector3(0f, 0.1f, -46f),
            new Vector3(0f, 0.1f, 22f),
            new Vector3(0f, 0.1f, 84f)
        };
        private Vector3 _extractionPos = new Vector3(0f, 0.1f, 122f);

        private Renderer _extractionRing;
        private Transform _beaconPillar;
        private Renderer _beaconRenderer;

        // Live NavMesh-guided floor chevron arrows pointing toward the active Gate / Checkpoint / Extraction
        private readonly List<Transform> _pathArrows = new List<Transform>();
        private readonly List<Renderer> _pathArrowRenderers = new List<Renderer>();
        private NavMeshPath _guidePath;
        private float _nextGuideUpdateTime;
        private Material _guideArrowMat;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public static StoryMissionManager EnsureExists()
        {
            if (Instance != null) return Instance;
            GameObject host = GameLoop.Instance != null ? GameLoop.Instance.gameObject : new GameObject("StoryMissionManager");
            return host.AddComponent<StoryMissionManager>();
        }

        public void BeginMission(int episodeIndex = 0)
        {
            ActiveEpisode = GetEpisode(episodeIndex);
            CurrentSector = 0;
            TotalSectors = ActiveEpisode.isCorridorSectors ? 4 : 1;
            ExtractionUnlocked = false;
            MissionCompleted = false;
            _reinforcementsReleased = false;
            _antidoteSpawned = false;
            _checkpointReached = false;
            if (_sectorDividerObj != null) Destroy(_sectorDividerObj);
            if (_checkpointPadObj != null) Destroy(_checkpointPadObj);

            for (int i = 0; i < 4; i++) _sectorEnemies[i].Clear();
            _arenaEnemies.Clear();
            _reinforcementWave.Clear();

            if (ActiveEpisode.isCorridorSectors)
                SetupCorridorMission();
            else
                SetupArenaMission();

            SceneVisualEnhancer.ApplyVisualUpgrade(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            UpdateObjectiveState();
        }

        private void SetupCorridorMission()
        {
            _extractionPos = new Vector3(0f, 0.1f, 122f);
            for (int i = 0; i < 3; i++)
            {
                _gates[i] = GameObject.Find($"StoryGate_{i + 1}");
                if (_gates[i] != null)
                {
                    Transform b = _gates[i].transform.Find("GateBeacon");
                    _gateBeacons[i] = b != null ? b.GetComponent<Renderer>() : null;
                }
            }
            GameObject extObj = GameObject.Find("StoryExtractionPad");
            if (extObj != null)
            {
                Transform r = extObj.transform.Find("ExtractionRim");
                _extractionRing = r != null ? r.GetComponent<Renderer>() : null;
            }
            EnsureBeaconVisual(false);

            PlayerFPSController player = GameLoop.Instance?.Player;
            if (player != null)
            {
                player.SetRespawnPoint(_checkpoints[0], Quaternion.identity);
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = _checkpoints[0];
                player.transform.rotation = Quaternion.identity;
                if (cc != null) cc.enabled = true;
            }

            // Pick evenly across the 4 sectors (keeping bosses at end)
            var bots = new List<SoldierBot>(SoldierBot.ActiveBots);
            bots.Sort((a, b) => a.SpawnPos.z.CompareTo(b.SpawnPos.z));

            bool isTutorialEp = ActiveEpisode.index == 0;
            if (isTutorialEp)
            {
                // EP 01 Step-by-Step Beginner Pacing:
                // SEC 1: 1 lone light guard right ahead (fires very slowly & softly!)
                // SEC 2: 2 light guards
                // SEC 3: 2 slow zombies (with 3s grace period when Gate 2 opens!)
                // SEC 4: 1 softened mini-boss (~300 HP)
                var s0 = new List<SoldierBot>();
                var s1 = new List<SoldierBot>();
                var s2 = new List<SoldierBot>();
                var s3 = new List<SoldierBot>();
                for (int i = 0; i < bots.Count; i++)
                {
                    SoldierBot b = bots[i];
                    if (b == null) continue;
                    float z = b.SpawnPos.z;
                    if (z < -56f) s0.Add(b);
                    else if (z < 14f) s1.Add(b);
                    else if (z < 78f) s2.Add(b);
                    else s3.Add(b);
                }
                for (int i = 0; i < bots.Count; i++)
                    if (bots[i] != null) bots[i].gameObject.SetActive(false);

                // Sector 0: exactly 1 beginner guard straight ahead in plain sight
                if (s0.Count > 0)
                {
                    SoldierBot g0 = s0[0];
                    Vector3 ahead = new Vector3(0f, _checkpoints[0].y, _checkpoints[0].z + 18f);
                    if (NavMesh.SamplePosition(ahead, out NavMeshHit hit, 8f, NavMesh.AllAreas))
                        ahead = new Vector3(hit.position.x, hit.position.y + 0.06f, hit.position.z);
                    g0.gameObject.SetActive(true);
                    g0.SetSpawnPoint(ahead, Quaternion.Euler(0f, 180f, 0f));
                    g0.DisableRespawn = true;
                    g0.ApplyMatchRole(TeamSide.Hostile, false, 1, false, false);
                    g0.IsTutorialGuard = true;
                    g0.ScaleBotStatsForTutorial(70, 4, 2.2f);
                    g0.SetStandby(false);
                    _sectorEnemies[0].Add(g0);
                }
                // Sector 1: 2 light guards
                for (int i = 0; i < Mathf.Min(2, s1.Count); i++)
                {
                    SoldierBot g = s1[i];
                    g.gameObject.SetActive(true);
                    g.DisableRespawn = true;
                    g.ApplyMatchRole(TeamSide.Hostile, false, 1, false, false);
                    g.IsTutorialGuard = false;
                    g.ScaleBotStatsForTutorial(85, 8, 3.0f);
                    g.SetStandby(true);
                    _sectorEnemies[1].Add(g);
                }
                // Sector 2: 2 slow zombies positioned safely downrange from Checkpoint 2
                for (int i = 0; i < Mathf.Min(2, s2.Count); i++)
                {
                    SoldierBot z = s2[i];
                    Vector3 zPos = new Vector3(i == 0 ? -3.5f : 3.5f, _checkpoints[2].y, _checkpoints[2].z + 24f + i * 5f);
                    if (NavMesh.SamplePosition(zPos, out NavMeshHit zHit, 8f, NavMesh.AllAreas))
                        zPos = new Vector3(zHit.position.x, zHit.position.y + 0.06f, zHit.position.z);
                    z.gameObject.SetActive(true);
                    z.SetSpawnPoint(zPos, Quaternion.Euler(0f, 180f, 0f));
                    z.DisableRespawn = true;
                    z.ApplyMatchRole(TeamSide.Zombie, true, 1, false, false);
                    z.ScaleBotStatsForTutorial(85, 10, 3.4f);
                    z.SetStandby(true);
                    _sectorEnemies[2].Add(z);
                }
                // Sector 3: 1 softened mini-boss
                if (s3.Count > 0)
                {
                    SoldierBot boss = s3[s3.Count - 1];
                    Vector3 bPos = new Vector3(0f, _checkpoints[3].y, _checkpoints[3].z + 24f);
                    if (NavMesh.SamplePosition(bPos, out NavMeshHit bHit, 8f, NavMesh.AllAreas))
                        bPos = new Vector3(bHit.position.x, bHit.position.y + 0.06f, bHit.position.z);
                    boss.gameObject.SetActive(true);
                    boss.SetSpawnPoint(bPos, Quaternion.Euler(0f, 180f, 0f));
                    boss.DisableRespawn = true;
                    boss.ApplyMatchRole(TeamSide.Zombie, true, 1, true, false);
                    boss.ScaleBotStatsForTutorial(300, 14, 3.6f);
                    boss.SetStandby(true);
                    _sectorEnemies[3].Add(boss);
                }
                return;
            }

            int soldiersLeft = ActiveEpisode.soldiers;
            int zombiesLeft = ActiveEpisode.zombies;
            int bossesLeft = ActiveEpisode.bosses;
            int needed = Mathf.Clamp(soldiersLeft + zombiesLeft + bossesLeft, 4, bots.Count);

            for (int i = 0; i < bots.Count; i++)
            {
                SoldierBot bot = bots[i];
                if (bot == null) continue;
                if (i >= needed)
                {
                    bot.gameObject.SetActive(false);
                    continue;
                }

                float z = bot.SpawnPos.z;
                int sec = z < -56f ? 0 : (z < 14f ? 1 : (z < 78f ? 2 : 3));

                bool makeBoss = bossesLeft > 0 && i >= needed - bossesLeft;
                bool makeZombie = makeBoss || (zombiesLeft > 0 && (sec >= 2 || soldiersLeft <= 0));
                if (makeBoss) bossesLeft--;
                else if (makeZombie) zombiesLeft--;
                else soldiersLeft--;

                bot.DisableRespawn = true;
                bot.ApplyMatchRole(
                    makeZombie ? TeamSide.Zombie : TeamSide.Hostile,
                    makeZombie,
                    ActiveEpisode.index >= 7 ? 2 : 1,
                    makeBoss,
                    makeBoss && ActiveEpisode.useHorrorTitanBoss);
                bot.SetStandby(sec > 0);
                _sectorEnemies[sec].Add(bot);
            }
        }

        private void SetupArenaMission()
        {
            // Apply custom Story Sector lighting mood (sunset / dusk / quarantine) so split-map stages feel totally distinct!
            ApplyEpisodeLightingMood(ActiveEpisode);

            PlayerFPSController player = GameLoop.Instance?.Player;
            Vector3 playerStart = player != null ? player.transform.position : Vector3.zero;
            if (ActiveEpisode.hasSectorRoute)
            {
                Vector3 wantStart = ActiveEpisode.playerStartPos;
                if (NavMesh.SamplePosition(wantStart, out NavMeshHit psHit, 8f, NavMesh.AllAreas))
                    playerStart = new Vector3(psHit.position.x, psHit.position.y + 0.12f, psHit.position.z);
                else
                    playerStart = wantStart;

                if (player != null)
                {
                    Quaternion sRot = Quaternion.Euler(0f, ActiveEpisode.playerStartYaw, 0f);
                    player.SetRespawnPoint(playerStart, sRot);
                    player.TeleportTo(playerStart, sRot);
                }

                // Spawn glowing sector divider wall sealing off the OTHER stage's half of the map!
                if (ActiveEpisode.hasSectorDivider)
                    SpawnSectorDivider(ActiveEpisode.dividerPos, ActiveEpisode.dividerScale);
            }

            // Resolve route Extraction & optional mid-map Checkpoint snapped to EASY flat, PathComplete ground!
            if (ActiveEpisode.hasCheckpoint)
            {
                _activeCheckpointPos = ResolveEasyWalkableTarget(ActiveEpisode.checkpointPos, playerStart, 1.6f);
                EnsureCheckpointPad(_activeCheckpointPos);
                EnsureBeaconVisual(true);
                SetBeaconColor(Palette.Accent);
                UpdateBeaconVisual(_activeCheckpointPos);
            }
            else
            {
                EnsureBeaconVisual(false);
            }

            Vector3 extWant = ActiveEpisode.hasSectorRoute ? ActiveEpisode.extractionPos : Vector3.zero;
            Vector3 extRef = ActiveEpisode.hasCheckpoint ? _activeCheckpointPos : playerStart;
            _extractionPos = ResolveEasyWalkableTarget(extWant, extRef, 1.6f);

            if (ActiveEpisode.requiresExtraction)
                EnsureArenaExtractionPad();

            // Give players a clean 3-second safe grace period whenever zombies or bosses spawn!
            if (ActiveEpisode.zombies > 0 || ActiveEpisode.bosses > 0)
                GameLoop.Instance?.TriggerZombieGracePeriod(3.0f);

            var existing = new List<SoldierBot>(SoldierBot.ActiveBots);
            SoldierBot template = null;
            foreach (var b in existing)
            {
                if (b == null) continue;
                if (b.OriginalTeam == TeamSide.Hostile && template == null)
                    template = b;
                else if (b.OriginalTeam == TeamSide.Swat)
                    b.gameObject.SetActive(false);
            }

            int total = Mathf.Max(1, ActiveEpisode.soldiers + ActiveEpisode.zombies + ActiveEpisode.bosses);
            var spawned = new List<SoldierBot>();
            foreach (var b in existing)
            {
                if (b != null && b.gameObject.activeSelf && b.OriginalTeam == TeamSide.Hostile)
                    spawned.Add(b);
            }
            while (spawned.Count < total && template != null)
            {
                SoldierBot clone = Instantiate(template);
                clone.name = $"StoryEpBot_{spawned.Count + 1}";
                spawned.Add(clone);
            }
            for (int i = total; i < spawned.Count; i++)
                spawned[i].gameObject.SetActive(false);

            var spawnPoints = new List<Vector3>();
            GameObject wpRoot = GameObject.Find("Waypoints");
            if (wpRoot != null)
            {
                for (int i = 0; i < wpRoot.transform.childCount; i++)
                    spawnPoints.Add(wpRoot.transform.GetChild(i).position);
            }
            if (spawnPoints.Count == 0)
                spawnPoints.Add(new Vector3(0f, 0f, 22f));

            // Shuffle waypoints each replay so enemies & zombies NEVER spawn identically every time!
            for (int i = spawnPoints.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                Vector3 tmp = spawnPoints[i];
                spawnPoints[i] = spawnPoints[j];
                spawnPoints[j] = tmp;
            }

            Vector3 playerPos = player != null ? player.transform.position : playerStart;
            var usedStorySpawns = new List<Vector3>();
            int sLeft = ActiveEpisode.soldiers;
            int zLeft = ActiveEpisode.zombies;
            int bLeft = ActiveEpisode.bosses;
            int wave1Limit = ActiveEpisode.staggerReinforcements ? Mathf.CeilToInt(total * 0.52f) : total;
            float phaseAngle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            for (int i = 0; i < total && i < spawned.Count; i++)
            {
                SoldierBot bot = spawned[i];
                bool makeBoss = bLeft > 0 && i >= total - bLeft;
                bool makeZombie = makeBoss || (sLeft <= 0 && zLeft > 0) || (zLeft > 0 && i % 2 == 1 && sLeft > 0);
                if (makeBoss) bLeft--;
                else if (makeZombie) zLeft--;
                else sLeft--;

                Vector3 candidate;
                if (ActiveEpisode.hasSectorRoute)
                {
                    float a = phaseAngle + (i / (float)Mathf.Max(1, total)) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.4f, 0.4f);
                    float r = makeBoss ? ActiveEpisode.enemyZoneRadius * 0.65f : UnityEngine.Random.Range(4.5f, ActiveEpisode.enemyZoneRadius);
                    candidate = ActiveEpisode.enemyZoneCenter + new Vector3(Mathf.Cos(a) * r, playerPos.y, Mathf.Sin(a) * r);
                }
                else
                {
                    Vector3 anchor = spawnPoints[i % spawnPoints.Count];
                    Vector2 jitter = UnityEngine.Random.insideUnitCircle * 5.2f;
                    candidate = makeBoss ? (playerPos + new Vector3(Mathf.Cos(phaseAngle) * 24f, 0f, Mathf.Sin(phaseAngle) * 24f)) : (anchor + new Vector3(jitter.x, 0f, jitter.y));
                }

                float minSpawnDist = makeZombie ? 20.0f : 16.0f;
                float safePushDist = makeZombie ? 23.0f : 19.0f;
                if (!makeBoss && Vector3.Distance(candidate, playerPos) < minSpawnDist)
                {
                    Vector3 push = (candidate - playerPos);
                    push.y = 0f;
                    if (push.sqrMagnitude < 0.01f) push = Vector3.forward;
                    candidate = playerPos + push.normalized * safePushDist;
                }

                Vector3 chosen = candidate;
                Vector3 fallbackAnchor = ActiveEpisode.hasSectorRoute ? ActiveEpisode.enemyZoneCenter : spawnPoints[i % spawnPoints.Count];
                float reqDist = makeBoss ? 18f : (makeZombie ? 16f : 10f);
                if (GameLoop.Instance != null && GameLoop.Instance.TryFindReachableGroundSpawn(candidate, playerPos, playerPos.y, 2.5f, reqDist, makeBoss ? 12f : 10f, usedStorySpawns, out Vector3 okPos))
                    chosen = okPos;
                else if (GameLoop.Instance != null && GameLoop.Instance.TryFindReachableGroundSpawn(fallbackAnchor, playerPos, playerPos.y, 2.8f, makeZombie ? 14f : 10f, 8f, usedStorySpawns, out Vector3 fbPos))
                    chosen = fbPos;
                else if (NavMesh.SamplePosition(fallbackAnchor, out NavMeshHit nh, 10f, NavMesh.AllAreas))
                    chosen = new Vector3(nh.position.x, nh.position.y + 0.06f, nh.position.z);

                usedStorySpawns.Add(chosen);
                Vector3 lookDir = playerPos - chosen;
                lookDir.y = 0f;
                Quaternion lookRot = lookDir.sqrMagnitude > 0.05f ? Quaternion.LookRotation(lookDir.normalized) : Quaternion.identity;
                bot.SetSpawnPoint(chosen, lookRot);

                bool isWave2 = i >= wave1Limit;
                bot.DisableRespawn = true;
                bot.ApplyMatchRole(
                    makeZombie ? TeamSide.Zombie : TeamSide.Hostile,
                    makeZombie,
                    ActiveEpisode.index >= 7 ? 2 : 1,
                    makeBoss,
                    makeBoss && ActiveEpisode.useHorrorTitanBoss);
                bot.SetStandby(isWave2);
                if (isWave2)
                {
                    bot.gameObject.SetActive(false);
                    _reinforcementWave.Add(bot);
                }
                _arenaEnemies.Add(bot);
            }
        }

        private void EnsureArenaExtractionPad()
        {
            GameObject pad = GameObject.Find("StoryExtractionPad");
            if (pad == null)
            {
                pad = new GameObject("StoryExtractionPad");
                pad.transform.position = _extractionPos;
                GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rim.name = "ExtractionRim";
                Destroy(rim.GetComponent<Collider>());
                rim.transform.SetParent(pad.transform, false);
                rim.transform.localPosition = new Vector3(0f, 0.05f, 0f);
                rim.transform.localScale = new Vector3(11f, 0.08f, 11f);
                _extractionRing = rim.GetComponent<Renderer>();
                Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _extractionRing.sharedMaterial = new Material(lit);
                SetRendererGlow(_extractionRing, Palette.DangerRed);
            }
            else
            {
                Transform r = pad.transform.Find("ExtractionRim");
                _extractionRing = r != null ? r.GetComponent<Renderer>() : null;
            }
        }

        public void CollectAntidote()
        {
            if (MissionCompleted) return;
            AudioManager.Instance?.PlayMilestone(true);
            CompleteEpisodeSuccess();
        }

        private void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != GameState.Playing)
            {
                SetPathArrowsVisible(false);
                return;
            }
            if (GameLoop.Instance.SelectedMode != GameModeType.StoryCampaign || MissionCompleted || ActiveEpisode == null)
            {
                SetPathArrowsVisible(false);
                return;
            }

            if (ActiveEpisode.isCorridorSectors)
                TickCorridorMission();
            else
                TickArenaMission();

            UpdatePathArrowGuide();
        }

        private void TickCorridorMission()
        {
            int aliveInSector = CountAliveInList(_sectorEnemies[CurrentSector]);
            RemainingEnemies = CountAllAliveCorridor();

            if (!ExtractionUnlocked && aliveInSector == 0)
            {
                if (CurrentSector < 3)
                {
                    UnlockNextSector();
                }
                else
                {
                    ExtractionUnlocked = true;
                    SetRendererGlow(_extractionRing, Palette.HealthGreen);
                    EnsureBeaconVisual(true);
                    UpdateBeaconVisual(_extractionPos);
                    GameLoop.Instance.AddBonusPoints(300, "BOSS DEFEATED +300 PTS — REACH EXTRACTION!");
                    AudioManager.Instance?.PlayMilestone(true);
                }
            }

            PlayerFPSController player = GameLoop.Instance.Player;
            if (player != null && !player.IsDead)
            {
                if (ExtractionUnlocked)
                {
                    ObjectiveDistanceMeters = FlatDist(player.transform.position, _extractionPos);
                    UpdateBeaconVisual(_extractionPos);
                    if (ObjectiveDistanceMeters <= 6.2f)
                    {
                        CompleteEpisodeSuccess();
                        return;
                    }
                }
                else
                {
                    Vector3 gatePos = CurrentSector < 3 ? _gateTargetPositions[CurrentSector] : _extractionPos;
                    ObjectiveDistanceMeters = FlatDist(player.transform.position, gatePos);
                }
            }

            UpdateObjectiveState();
        }

        private void TickArenaMission()
        {
            // Release staggered Wave 2 reinforcements once Wave 1 is cleared (prevents tiny-room crowding!)
            if (!_reinforcementsReleased && _reinforcementWave.Count > 0)
            {
                int activeAlive = 0;
                for (int i = 0; i < _arenaEnemies.Count; i++)
                {
                    SoldierBot b = _arenaEnemies[i];
                    if (b != null && b.gameObject.activeInHierarchy && !b.IsDead) activeAlive++;
                }
                if (activeAlive == 0)
                {
                    _reinforcementsReleased = true;
                    PlayerFPSController pNow = GameLoop.Instance != null ? GameLoop.Instance.Player : null;
                    Vector3 pPos = pNow != null ? pNow.transform.position : Vector3.zero;
                    bool anyZom = false;
                    for (int i = 0; i < _reinforcementWave.Count; i++)
                    {
                        SoldierBot rb = _reinforcementWave[i];
                        if (rb == null) continue;
                        if (rb.IsZombie)
                        {
                            anyZom = true;
                            if (pNow != null && FlatDist(rb.transform.position, pPos) < 18f)
                            {
                                Vector3 away = rb.transform.position - pPos;
                                away.y = 0f;
                                if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
                                Vector3 safeWant = pPos + away.normalized * 22f;
                                if (NavMesh.SamplePosition(safeWant, out NavMeshHit sh, 10f, NavMesh.AllAreas))
                                    rb.SetSpawnPoint(new Vector3(sh.position.x, sh.position.y + 0.06f, sh.position.z), rb.transform.rotation);
                            }
                        }
                        rb.gameObject.SetActive(true);
                        rb.SetStandby(false);
                        if (rb.IsZombie) rb.TriggerEmergeFromGround();
                    }
                    if (anyZom)
                        GameLoop.Instance?.TriggerZombieGracePeriod(2.8f);
                    string warn = ActiveEpisode.useHorrorTitanBoss
                        ? "WARNING: OMEGA HAMMER TITAN HAS ENTERED THE LAB!"
                        : "ENEMY REINFORCEMENTS INCOMING!";
                    GameLoop.Instance?.NotifyPickup(warn, Palette.BossCrimson);
                }
            }

            RemainingEnemies = CountAliveInList(_arenaEnemies);
            if (!ExtractionUnlocked && RemainingEnemies == 0)
            {
                if (!ActiveEpisode.requiresExtraction)
                {
                    CompleteEpisodeSuccess();
                    return;
                }
                ExtractionUnlocked = true;
                SetRendererGlow(_extractionRing, ActiveEpisode.isAntidoteFinale ? new Color(0.06f, 0.38f, 0.34f) : Palette.HealthGreen, 0.45f);
                EnsureBeaconVisual(true);
                UpdateBeaconVisual(_extractionPos);

                if (ActiveEpisode.isAntidoteFinale && !_antidoteSpawned)
                {
                    _antidoteSpawned = true;
                    PickupItem.SpawnRuntimeDrop(PickupType.Antidote, _extractionPos + new Vector3(0f, 0.92f, 0f));
                    GameLoop.Instance.AddBonusPoints(500, "TITAN DEFEATED! PICK UP THE ANTIDOTE AT THE LAB CORE!");
                }
                else
                {
                    GameLoop.Instance.AddBonusPoints(250, $"{ActiveEpisode.code} CLEAR — REACH EXTRACTION BEACON!");
                }
                AudioManager.Instance?.PlayMilestone(true);
            }

            PlayerFPSController player = GameLoop.Instance.Player;

            // Optional mid-map Route Checkpoint: grants +200 PTS, +25 HP & saves progress along the split-map route!
            if (ActiveEpisode.hasCheckpoint && !_checkpointReached && player != null && !player.IsDead)
            {
                float cpDist = FlatDist(player.transform.position, _activeCheckpointPos);
                UpdateBeaconVisual(_activeCheckpointPos);
                if (cpDist <= 6.2f)
                {
                    _checkpointReached = true;
                    SetRendererGlow(_checkpointRingRenderer, Palette.HealthGreen, 1.4f);
                    player.SetRespawnPoint(_activeCheckpointPos, player.transform.rotation);
                    player.HealBonus(25);
                    player.Arsenal?.AddReserveAmmo(30, 18);
                    GameLoop.Instance.AddBonusPoints(200, "CHECKPOINT REACHED +200 PTS • +25 HP & AMMO!");
                    AudioManager.Instance?.PlayBuyConfirm();
                    if (_checkpointPadObj != null) _checkpointPadObj.SetActive(false);
                    EnsureBeaconVisual(ExtractionUnlocked);
                    if (ExtractionUnlocked)
                    {
                        SetBeaconColor(Palette.HealthGreen);
                        UpdateBeaconVisual(_extractionPos);
                    }
                }
            }

            if (player != null && !player.IsDead)
            {
                if (ExtractionUnlocked)
                {
                    ObjectiveDistanceMeters = FlatDist(player.transform.position, _extractionPos);
                    SetBeaconColor(ActiveEpisode.isAntidoteFinale ? new Color(0.15f, 0.95f, 0.85f) : Palette.HealthGreen);
                    UpdateBeaconVisual(_extractionPos);
                    if (!ActiveEpisode.isAntidoteFinale && ObjectiveDistanceMeters <= 6.2f)
                    {
                        CompleteEpisodeSuccess();
                        return;
                    }
                }
                else if (ActiveEpisode.hasCheckpoint && !_checkpointReached)
                {
                    ObjectiveDistanceMeters = FlatDist(player.transform.position, _activeCheckpointPos);
                }
                else
                {
                    ObjectiveDistanceMeters = FlatDist(player.transform.position, _extractionPos);
                }
            }

            UpdateObjectiveState();
        }

        private void CompleteEpisodeSuccess()
        {
            MissionCompleted = true;
            ObjectiveText = $"{ActiveEpisode.code} COMPLETE!";
            int bonus = ActiveEpisode.completionBonusCash;
            GameLoop.Instance.AddBonusPoints(bonus, $"{ActiveEpisode.code} COMPLETE +{bonus} PTS!");
            GameLoop.Instance.EndMatch(true);
        }

        private void UnlockNextSector()
        {
            int gateIdx = CurrentSector;
            if (gateIdx >= 0 && gateIdx < _gates.Length && _gates[gateIdx] != null)
            {
                SetRendererGlow(_gateBeacons[gateIdx], Palette.HealthGreen);
                StartCoroutine(SlideGateOpenRoutine(_gates[gateIdx].transform));
            }

            CurrentSector++;
            int bonus = CurrentSector == 1 ? 180 : (CurrentSector == 2 ? 220 : 250);
            string label = CurrentSector switch
            {
                1 => $"GATE 1 OPEN +{bonus} PTS — ADVANCE TO SECTOR 2!",
                2 => $"GATE 2 OPEN +{bonus} PTS — ZOMBIES RISING FROM THE GROUND!",
                _ => $"FINAL GATE OPEN +{bonus} PTS — DEFEAT LAB BOSS & EXTRACT!"
            };
            GameLoop.Instance?.AddBonusPoints(bonus, label);
            AudioManager.Instance?.PlayBuyConfirm();

            if (GameLoop.Instance?.Player != null && CurrentSector < _checkpoints.Length)
                GameLoop.Instance.Player.SetRespawnPoint(_checkpoints[CurrentSector], Quaternion.identity);

            bool anyZomInSector = false;
            foreach (SoldierBot bot in _sectorEnemies[CurrentSector])
            {
                if (bot == null) continue;
                bot.SetStandby(false);
                if (bot.IsZombie)
                {
                    anyZomInSector = true;
                    bot.TriggerEmergeFromGround();
                }
            }
            if (anyZomInSector)
                GameLoop.Instance?.TriggerZombieGracePeriod(3.0f);
        }

        private int CountAllAliveCorridor()
        {
            int c = 0;
            for (int s = CurrentSector; s < 4; s++) c += CountAliveInList(_sectorEnemies[s]);
            return c;
        }

        private static int CountAliveInList(List<SoldierBot> list)
        {
            int count = 0;
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && !list[i].IsDead) count++;
            return count;
        }

        private static float FlatDist(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        private void UpdateObjectiveState()
        {
            if (ActiveEpisode == null) return;
            if (ExtractionUnlocked)
            {
                ObjectiveText = ActiveEpisode.isAntidoteFinale
                    ? $"{ActiveEpisode.code}: CLAIM ANTIDOTE SERUM ({ObjectiveDistanceMeters:F0}m)"
                    : $"{ActiveEpisode.code}: REACH EXTRACTION PAD ({ObjectiveDistanceMeters:F0}m)";
                return;
            }
            if (ActiveEpisode.isCorridorSectors)
            {
                int alive = CountAliveInList(_sectorEnemies[CurrentSector]);
                ObjectiveText = $"{ActiveEpisode.code} • SEC {CurrentSector + 1}/4: CLEAR ENEMIES ({alive} LEFT)";
            }
            else if (ActiveEpisode.hasCheckpoint && !_checkpointReached)
            {
                string tag = string.IsNullOrEmpty(ActiveEpisode.sectorTag) ? ActiveEpisode.title : ActiveEpisode.sectorTag;
                ObjectiveText = $"{ActiveEpisode.code} [{tag}] • CHECKPOINT ({ObjectiveDistanceMeters:F0}m) | {RemainingEnemies} LEFT";
            }
            else
            {
                string tag = !string.IsNullOrEmpty(ActiveEpisode.sectorTag) ? $" [{ActiveEpisode.sectorTag}]" : "";
                ObjectiveText = $"{ActiveEpisode.code}{tag} • {ActiveEpisode.title}: {RemainingEnemies} LEFT";
            }
        }

        private void EnsureBeaconVisual(bool visible)
        {
            if (_beaconPillar == null)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "StoryExtractionBeacon";
                Destroy(go.GetComponent<Collider>());
                go.transform.localScale = new Vector3(0.35f, 8f, 0.35f);
                _beaconRenderer = go.GetComponent<Renderer>();
                Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material mat = new Material(lit);
                Color col = ActiveEpisode != null && ActiveEpisode.isAntidoteFinale ? new Color(0.15f, 0.95f, 0.85f) : Palette.HealthGreen;
                mat.color = col;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", col * 1.6f);
                _beaconRenderer.sharedMaterial = mat;
                _beaconPillar = go.transform;
            }
            _beaconPillar.gameObject.SetActive(visible);
        }

        private void SetBeaconColor(Color col)
        {
            if (_beaconRenderer == null) return;
            Material mat = _beaconRenderer.sharedMaterial;
            if (mat == null) return;
            mat.color = col;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", col * 1.6f);
        }

        private void EnsureCheckpointPad(Vector3 pos)
        {
            if (_checkpointPadObj != null) Destroy(_checkpointPadObj);
            _checkpointPadObj = new GameObject("StoryCheckpointPad");
            _checkpointPadObj.transform.position = pos;
            GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rim.name = "CheckpointRim";
            Destroy(rim.GetComponent<Collider>());
            rim.transform.SetParent(_checkpointPadObj.transform, false);
            rim.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            rim.transform.localScale = new Vector3(9.0f, 0.09f, 9.0f);
            _checkpointRingRenderer = rim.GetComponent<Renderer>();
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _checkpointRingRenderer.sharedMaterial = new Material(lit);
            SetRendererGlow(_checkpointRingRenderer, Palette.Accent, 1.3f);
        }

        private void SpawnSectorDivider(Vector3 pos, Vector3 scale)
        {
            if (_sectorDividerObj != null) Destroy(_sectorDividerObj);
            _sectorDividerObj = new GameObject("StorySectorBarrier");
            _sectorDividerObj.transform.position = pos;

            // Solid invisible boundary wall sealing off the OTHER stage's half of the map!
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "BarrierSolid";
            wall.transform.SetParent(_sectorDividerObj.transform, false);
            wall.transform.localScale = scale;
            var obs = wall.AddComponent<NavMeshObstacle>();
            obs.carving = true;
            obs.size = Vector3.one;

            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(urp);
            Color tint = new Color(0.95f, 0.45f, 0.12f, 0.34f);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            mat.color = tint;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", new Color(1.0f, 0.42f, 0.08f) * 0.65f);
            wall.GetComponent<Renderer>().sharedMaterial = mat;

            // Low hazard concrete curb line so players clearly read the sector border
            GameObject curb = GameObject.CreatePrimitive(PrimitiveType.Cube);
            curb.name = "BarrierCurb";
            Destroy(curb.GetComponent<Collider>());
            curb.transform.SetParent(_sectorDividerObj.transform, false);
            curb.transform.localPosition = new Vector3(0f, -scale.y * 0.46f, 0f);
            curb.transform.localScale = new Vector3(scale.x, 0.45f, Mathf.Max(0.9f, scale.z * 1.1f));
            Material cMat = new Material(urp);
            cMat.color = new Color(0.18f, 0.18f, 0.20f);
            if (cMat.HasProperty("_BaseColor")) cMat.SetColor("_BaseColor", cMat.color);
            curb.GetComponent<Renderer>().sharedMaterial = cMat;
        }

        private static void ApplyEpisodeLightingMood(StoryEpisodeDef ep)
        {
            if (ep == null || !ep.hasSectorRoute) return;
            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional)
                {
                    l.color = ep.sunTint;
                    if (ep.sunIntensity > 0f) l.intensity = ep.sunIntensity;
                    break;
                }
            }
            if (ep.fogTint.a > 0.01f)
            {
                RenderSettings.fog = true;
                RenderSettings.fogColor = ep.fogTint;
                RenderSettings.fogDensity = Mathf.Max(RenderSettings.fogDensity, 0.0042f);
            }
        }

        private void UpdateBeaconVisual(Vector3 target)
        {
            if (_beaconPillar == null || !_beaconPillar.gameObject.activeSelf) return;
            _beaconPillar.position = new Vector3(target.x, 8f + Mathf.Sin(Time.time * 3f) * 0.5f, target.z);
        }

        private static IEnumerator SlideGateOpenRoutine(Transform gate)
        {
            if (gate == null) yield break;
            var obs = gate.GetComponent<NavMeshObstacle>();
            if (obs != null) obs.enabled = false;
            Vector3 start = gate.position;
            Vector3 end = start + new Vector3(0f, 7.6f, 0f);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 1.4f;
                gate.position = Vector3.Lerp(start, end, Ease.OutCubic(Mathf.Clamp01(t)));
                yield return null;
            }
            gate.gameObject.SetActive(false);
        }

        private Vector3 ResolveEasyWalkableTarget(Vector3 want, Vector3 referenceStart, float maxHeightDiff)
        {
            NavMeshPath testPath = new NavMeshPath();
            float[] radii = { 0f, 3.5f, 7f, 11f, 15f };
            for (int ri = 0; ri < radii.Length; ri++)
            {
                int dirs = ri == 0 ? 1 : 8;
                for (int d = 0; d < dirs; d++)
                {
                    float ang = (d / (float)dirs) * Mathf.PI * 2f;
                    Vector3 probe = want + new Vector3(Mathf.Cos(ang) * radii[ri], 0f, Mathf.Sin(ang) * radii[ri]);
                    if (!NavMesh.SamplePosition(probe, out NavMeshHit hit, 6f, NavMesh.AllAreas)) continue;
                    if (Mathf.Abs(hit.position.y - referenceStart.y) > maxHeightDiff) continue;
                    if (!NavMesh.CalculatePath(referenceStart, hit.position, NavMesh.AllAreas, testPath) || testPath.status != NavMeshPathStatus.PathComplete) continue;
                    if (IsBlockedBySectorBarrier(hit.position)) continue;
                    return new Vector3(hit.position.x, hit.position.y + 0.06f, hit.position.z);
                }
            }
            // Pull back toward referenceStart along a straight easy path if target sits behind walls/elevation
            for (float t = 0.78f; t >= 0.30f; t -= 0.16f)
            {
                Vector3 lerp = Vector3.Lerp(referenceStart, want, t);
                if (!NavMesh.SamplePosition(lerp, out NavMeshHit hit, 8f, NavMesh.AllAreas)) continue;
                if (Mathf.Abs(hit.position.y - referenceStart.y) > maxHeightDiff + 0.4f) continue;
                if (!NavMesh.CalculatePath(referenceStart, hit.position, NavMesh.AllAreas, testPath) || testPath.status != NavMeshPathStatus.PathComplete) continue;
                if (IsBlockedBySectorBarrier(hit.position)) continue;
                return new Vector3(hit.position.x, hit.position.y + 0.06f, hit.position.z);
            }
            if (NavMesh.SamplePosition(want, out NavMeshHit fallbackHit, 10f, NavMesh.AllAreas))
                return new Vector3(fallbackHit.position.x, fallbackHit.position.y + 0.06f, fallbackHit.position.z);
            return new Vector3(want.x, want.y + 0.1f, want.z);
        }

        private bool IsBlockedBySectorBarrier(Vector3 pos)
        {
            if (_sectorDividerObj == null || ActiveEpisode == null || !ActiveEpisode.hasSectorDivider) return false;
            float divZ = _sectorDividerObj.transform.position.z;
            float playerZ = ActiveEpisode.playerStartPos.z;
            // Ensure target stays on same side of divider as player with >= 3.5m clearance
            if (playerZ < divZ) return pos.z > divZ - 3.5f;
            return pos.z < divZ + 3.5f;
        }

        private void EnsurePathArrowPool()
        {
            if (_pathArrows.Count >= 6) return;
            Shader arrowShader = Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                ?? Shader.Find("Sprites/Default");
            Color baseCol = new Color(0.18f, 0.92f, 1.0f, 1.0f);
            if (arrowShader != null)
            {
                _guideArrowMat = new Material(arrowShader);
                _guideArrowMat.color = baseCol;
                if (_guideArrowMat.HasProperty("_BaseColor")) _guideArrowMat.SetColor("_BaseColor", baseCol);
                if (_guideArrowMat.HasProperty("_Color")) _guideArrowMat.SetColor("_Color", baseCol);
                _guideArrowMat.EnableKeyword("_EMISSION");
                if (_guideArrowMat.HasProperty("_EmissionColor")) _guideArrowMat.SetColor("_EmissionColor", baseCol * 2.2f);
            }
            else if (_beaconRenderer != null && _beaconRenderer.sharedMaterial != null)
            {
                _guideArrowMat = new Material(_beaconRenderer.sharedMaterial);
            }

            for (int i = 0; i < 6; i++)
            {
                GameObject arrowRoot = new GameObject($"StoryGuideArrow_{i}");
                GameObject left = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(left.GetComponent<Collider>());
                left.transform.SetParent(arrowRoot.transform, false);
                left.transform.localPosition = new Vector3(-0.34f, 0f, -0.22f);
                left.transform.localRotation = Quaternion.Euler(0f, 40f, 0f);
                left.transform.localScale = new Vector3(0.18f, 0.06f, 0.92f);
                Renderer lr = left.GetComponent<Renderer>();
                if (_guideArrowMat == null) _guideArrowMat = new Material(lr.sharedMaterial);
                lr.sharedMaterial = _guideArrowMat;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                GameObject right = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(right.GetComponent<Collider>());
                right.transform.SetParent(arrowRoot.transform, false);
                right.transform.localPosition = new Vector3(0.34f, 0f, -0.22f);
                right.transform.localRotation = Quaternion.Euler(0f, -40f, 0f);
                right.transform.localScale = new Vector3(0.18f, 0.06f, 0.92f);
                Renderer rr = right.GetComponent<Renderer>();
                rr.sharedMaterial = _guideArrowMat;
                rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                arrowRoot.SetActive(false);
                _pathArrows.Add(arrowRoot.transform);
                _pathArrowRenderers.Add(lr);
            }
        }

        private void SetPathArrowsVisible(bool visible)
        {
            for (int i = 0; i < _pathArrows.Count; i++)
                if (_pathArrows[i] != null && _pathArrows[i].gameObject.activeSelf != visible)
                    _pathArrows[i].gameObject.SetActive(visible);
        }

        private void UpdatePathArrowGuide()
        {
            PlayerFPSController player = GameLoop.Instance != null ? GameLoop.Instance.Player : null;
            if (player == null || player.IsDead)
            {
                SetPathArrowsVisible(false);
                return;
            }
            EnsurePathArrowPool();
            Vector3 target = ActiveTargetPos;
            Vector3 pPos = player.transform.position;
            if (FlatDist(pPos, target) < 4.0f)
            {
                SetPathArrowsVisible(false);
                return;
            }

            // Color shifts cleanly: Green for Extraction, Amber for Checkpoint, Cyan for Gate / Advance
            Color arrowCol = ExtractionUnlocked
                ? Palette.HealthGreen
                : ((ActiveEpisode != null && ActiveEpisode.hasCheckpoint && !_checkpointReached) ? Palette.Accent : new Color(0.18f, 0.92f, 1.0f, 1f));
            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.time * 5.0f);
            Color litCol = arrowCol * pulse;
            litCol.a = 1f;
            if (_guideArrowMat != null)
            {
                _guideArrowMat.color = litCol;
                if (_guideArrowMat.HasProperty("_BaseColor")) _guideArrowMat.SetColor("_BaseColor", litCol);
                if (_guideArrowMat.HasProperty("_EmissionColor")) _guideArrowMat.SetColor("_EmissionColor", litCol * 2.2f);
            }

            if (_guidePath == null) _guidePath = new NavMeshPath();
            if (Time.time >= _nextGuideUpdateTime)
            {
                _nextGuideUpdateTime = Time.time + 0.25f;
                Vector3 pNav = pPos;
                Vector3 tNav = target;
                if (NavMesh.SamplePosition(pPos, out NavMeshHit pHit, 4f, NavMesh.AllAreas)) pNav = pHit.position;
                if (NavMesh.SamplePosition(target, out NavMeshHit tHit, 5f, NavMesh.AllAreas)) tNav = tHit.position;
                NavMesh.CalculatePath(pNav, tNav, NavMesh.AllAreas, _guidePath);
            }

            Vector3[] pts = (_guidePath != null && _guidePath.corners != null && _guidePath.corners.Length >= 2)
                ? _guidePath.corners
                : new[] { pPos, target };

            // Flowing phase offset so chevrons visibly stream forward along the path
            float flow = (Time.time * 3.4f) % 3.4f;
            float spacing = 3.4f;
            for (int i = 0; i < _pathArrows.Count; i++)
            {
                float wantDist = 2.6f + i * spacing + flow;
                if (SamplePolyline(pts, wantDist, out Vector3 samplePos, out Vector3 sampleDir))
                {
                    if (FlatDist(samplePos, target) < 2.2f)
                    {
                        _pathArrows[i].gameObject.SetActive(false);
                        continue;
                    }
                    sampleDir.y = 0f;
                    if (sampleDir.sqrMagnitude < 0.001f) sampleDir = Vector3.forward;
                    _pathArrows[i].position = new Vector3(samplePos.x, samplePos.y + 0.22f, samplePos.z);
                    _pathArrows[i].rotation = Quaternion.LookRotation(sampleDir.normalized);
                    _pathArrows[i].gameObject.SetActive(true);
                }
                else
                {
                    _pathArrows[i].gameObject.SetActive(false);
                }
            }
        }

        private static bool SamplePolyline(Vector3[] corners, float dist, out Vector3 pos, out Vector3 dir)
        {
            pos = Vector3.zero;
            dir = Vector3.forward;
            float accum = 0f;
            for (int i = 0; i < corners.Length - 1; i++)
            {
                Vector3 a = corners[i];
                Vector3 b = corners[i + 1];
                float segLen = Vector3.Distance(a, b);
                if (segLen < 0.05f) continue;
                if (accum + segLen >= dist)
                {
                    float f = (dist - accum) / segLen;
                    pos = Vector3.Lerp(a, b, f);
                    dir = (b - a) / segLen;
                    return true;
                }
                accum += segLen;
            }
            return false;
        }

        private static void SetRendererGlow(Renderer rend, Color col, float emissionMult = 1.6f)
        {
            if (rend == null || rend.sharedMaterial == null) return;
            Material m = new Material(rend.sharedMaterial);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", col * emissionMult);
            rend.sharedMaterial = m;
        }
    }
}
