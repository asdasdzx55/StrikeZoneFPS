using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace StrikeZone
{
    /// <summary>
    /// Complete tactical shell &amp; HUD (v20):
    /// Modern 3-Tab Carousel Main Menu (Play / Weapons Carousel / Story &amp; Maps Carousel),
    /// Arabic Story briefings &amp; episode lore, Persistent Wallet &amp; Weapon Unlocks,
    /// 3-Revive limit HUD, Giant Boss Health Bar, Live Head-Up Enemy Mini-Map Radar,
    /// Points-to-Cash End Screen, Sniper Scope, Mobile Touch Controls, Ad &amp; VIP Modals.
    /// </summary>
    public class TacticalHUD : MonoBehaviour
    {
        private static TacticalHUD _instance;
        public static bool IsModalOverlayOpen { get; private set; }
        public static bool IsAnyInputFieldFocused => _instance != null && _instance._onlineJoinInput != null && _instance._onlineJoinInput.isFocused;
        public static bool IsOnOnlineTab => _instance != null && _instance._activeLobbyTab == 3;

        private struct MenuWeaponEntry
        {
            public string id;
            public string title;
            public string category;
            public string spritePath;
            public string arabicDesc;
            public System.Func<WeaponConfig> factory;
        }

        private static readonly MenuWeaponEntry[] MenuWeapons =
        {
            new MenuWeaponEntry
            {
                id = "m1911", title = "M1911 SIDEARM", category = "STARTER PISTOL", spritePath = "LobbyUI/Wep_M1911",
                arabicDesc = "مسدس البداية المجاني — سريع وخفيف للاشتباك القريب",
                factory = WeaponConfig.CreateM1911
            },
            new MenuWeaponEntry
            {
                id = "glock18_auto", title = "G18C AUTO PISTOL", category = "SECONDARY • AUTO", spritePath = "LobbyUI/Wep_G18C",
                arabicDesc = "مسدس أوتوماتيك سريع بمخزن 24 طلقة ممتاز للاشتباك المفاجئ والزومبي",
                factory = WeaponConfig.CreateGlock18Auto
            },
            new MenuWeaponEntry
            {
                id = "smg_mp", title = "SPECTRE SUPPRESSED SMG", category = "PRIMARY • SMG", spritePath = "LobbyUI/Wep_SMG",
                arabicDesc = "رشاش كاتم للصوت بمعدل إطلاق عالٍ وحركة سريعة جداً",
                factory = WeaponConfig.CreateCompactSmg
            },
            new MenuWeaponEntry
            {
                id = "deagle_gold", title = "GOLDEN DESERT EAGLE", category = "HEAVY SIDEARM", spritePath = "LobbyUI/Wep_Deagle",
                arabicDesc = "مسدس ذهبي بعيار ثقيل يدمر الدروع من طلقتين",
                factory = WeaponConfig.CreateDesertEagle
            },
            new MenuWeaponEntry
            {
                id = "shotgun_m870", title = "M870 TACTICAL SHOTGUN", category = "PRIMARY • SHOTGUN", spritePath = "LobbyUI/Wep_Shotgun",
                arabicDesc = "بندقية خرطوش بـ 8 شظايا فتاكة تمزق الزومبي والعملاق",
                factory = WeaponConfig.CreateShotgunM870
            },
            new MenuWeaponEntry
            {
                id = "hk416", title = "HK416 TACTICAL", category = "PRIMARY • ASSAULT", spritePath = "LobbyUI/Wep_HK416",
                arabicDesc = "بندقية تكتيكية دقيقة ومتوازنة لجميع المسافات",
                factory = WeaponConfig.CreateHK416
            },
            new MenuWeaponEntry
            {
                id = "aug_bullpup", title = "STEYR AUG A3", category = "PRIMARY • BULLPUP", spritePath = "LobbyUI/Wep_AUG",
                arabicDesc = "بندقية بول-أب مموهة بدقة عالية وثبات ممتاز",
                factory = WeaponConfig.CreateAug
            },
            new MenuWeaponEntry
            {
                id = "nf8_tactical", title = "NF-8 TACTICAL RIFLE", category = "PRIMARY • TACTICAL 3D", spritePath = "LobbyUI/Wep_NF8",
                arabicDesc = "بندقية تكتيكية حديثة بمجسم ثلاثي الأبعاد كامل ودقة ومعدل إطلاق ممتاز",
                factory = WeaponConfig.CreateNF8Tactical
            },
            new MenuWeaponEntry
            {
                id = "ak_heavy", title = "VANGUARD AK-47", category = "PRIMARY • HEAVY RIFLE", spritePath = "LobbyUI/Wep_AK47",
                arabicDesc = "قوة نارية هائلة لإسقاط الجنود المدرعين والزعماء بسرعة",
                factory = WeaponConfig.CreateHeavyRifle
            },
            new MenuWeaponEntry
            {
                id = "m249_lmg", title = "M249 SAW LMG", category = "PRIMARY • HEAVY LMG", spritePath = "LobbyUI/Wep_M249",
                arabicDesc = "رشاش ثقيل بمخزن 100 طلقة يمطر الزومبي ويحمي موقع القنبلة",
                factory = WeaponConfig.CreateM249Lmg
            },
            new MenuWeaponEntry
            {
                id = "awp_sniper", title = "PHANTOM AWP SNIPER", category = "PRIMARY • SNIPER", spritePath = "LobbyUI/Wep_AWP",
                arabicDesc = "قناصة بعيدة المدى بزوم 3.4x تقتل بطلقة رأس واحدة",
                factory = WeaponConfig.CreateSniperAwp
            },
            new MenuWeaponEntry
            {
                id = "hybrid_sniper_ar", title = "OMNI-X HYBRID (SNIPER+AR)", category = "PRIMARY • SCOPED AUTO", spritePath = "LobbyUI/Wep_OmniHybrid",
                arabicDesc = "قناصة ورشاش أوتوماتيك معًا! حتى مع فتح السكوب يطلق رشاش سريع بدقة قناص وضرر عالٍ (52)",
                factory = WeaponConfig.CreateOmniHybrid
            },
            new MenuWeaponEntry
            {
                id = "minigun_500", title = "VULCAN M134 MINIGUN", category = "PRIMARY • 500-RD HEAVY", spritePath = "LobbyUI/Wep_Minigun500",
                arabicDesc = "رشاش ثقيل جداً بـ 500 طلقة! سعر غالٍ وبطء حركة وإعادة تعبئة أطول (4.6 ثانية)",
                factory = WeaponConfig.CreateVulcanMinigun500
            },
            new MenuWeaponEntry
            {
                id = "plasma_laser_x", title = "PULSAR LASER-X", category = "PRIMARY • ENERGY LASER", spritePath = "LobbyUI/Wep_LaserX",
                arabicDesc = "سلاح ليزر متطور يطلق أشعة طاقة زرقاء فورية بدقة عالية وارتداد شبه معدوم (40 طلقة)",
                factory = WeaponConfig.CreatePulsarLaser
            },
            new MenuWeaponEntry
            {
                id = "barrett_m82_50", title = "TITAN .50 CAL", category = "PRIMARY • ANTI-MATERIEL", spritePath = "LobbyUI/Wep_Barrett50",
                arabicDesc = "قناصة ثقيلة عيار .50 تخترق الدروع بقوة نارية هائلة (150 ضرر!) وصوت انفجاري قوي",
                factory = WeaponConfig.CreateBarrettM82
            }
        };

        private static readonly string[] ArenaTitlesAr =
        {
            "ساحة المستودع المغلق",
            "بؤرة الصحراء المفتوحة",
            "القاعدة العسكرية الكبرى (220×220)",
            "قلب المعمل السري (أوميجا)",
            "المعقل التكتيكي (أبراج وسيارات وزحف)",
            "قرية الوادي (10 بيوت قابلة للدخول)",
            "المجمع الصناعي (هناجر وجسور)",
            "ساحة المصنع (Asset Store — Map 1)",
            "البيت القديم (خريطة وسط)"
        };

        private static readonly string[] ArenaDescsAr =
        {
            "قتال تكتيكي قريب وسط الحاويات وممرات الشحن الفولاذية.",
            "وادي صحراوي شاسع مثالي للقنص والتفاف الفرق.",
            "مطار عسكري ضخم بأبراج مراقبة وهناجر وممرات متعددة.",
            "مختبر أوميجا السري تحت الأرض بأنابيب الاحتواء ومنصة الترياق.",
            "ساحة تكتيكية متكاملة فيها أبراج قنص عالية، سيارات للاحتماء، دروع ثقيلة، وأنفاق زحف ومنخفضات تحميك — مثالية لوضع زرع وفك القنبلة!",
            "قرية جبلية واقعية تضم 10 بيوت حجرية متعددة الطوابق والغرف قابلة للدخول، أرصفة وشوارع متقاطعة، مصابيح، سيارات جيب وأشجار!",
            "مجمع صناعي ثلاثي الأبعاد ضخم بمبانٍ وهناجر وجسور علوية وطرق متشابكة وخزانات وقود وحاويات وسواتر حقيقية!",
            "ساحة مصنع جديدة من متجر يونتي (Map_v1) بمخازن وممرات وسواتر مفتوحة وإضاءة نهارية واضحة!",
            "خريطة وسط متوازنة تضم بيتين قديمين بتفاصيل واقعية عالية حول ساحة قنبلة مركزية محاطة بسواتر وجدران حجرية — مثالية لـ 4v4 والزومبي!"
        };

        private Sprite _whiteSprite;
        private Sprite _scopeMaskSprite;
        private Font _arabicFont;
        private Canvas _canvas;
        private CanvasGroup _fadeOverlay;

        // Lobby Shell + 4 Tabs
        private GameObject _titlePanel;
        private int _activeLobbyTab; // 0 = Play, 1 = Weapons Carousel, 2 = Maps & Story Carousel, 3 = Online Rooms
        private int _weaponCarouselIndex;
        private int _mapCarouselIndex;
        private GameObject _lobbyPagePlay;
        private GameObject _lobbyPageWeapons;
        private GameObject _lobbyPageMaps;
        private GameObject _lobbyPageOnline;
        private GameObject _lobbyPageProfile;
        private const int CurrentAppVersionNum = 45;
        private const string CurrentAppVersionTag = "v45";
        private UnityEngine.UI.Button _updateCheckBtn;
        private TMP_Text _updateCheckLabel;
        private string _latestReleaseUrl = "https://github.com/asdasdzx55/StrikeZoneFPS/releases/latest";
        private bool _hasNewerUpdate;
        private bool _checkingUpdate;

        private UnityEngine.UI.Button _tabPlayBtn;
        private UnityEngine.UI.Button _tabWeaponsBtn;
        private UnityEngine.UI.Button _tabMapsBtn;
        private UnityEngine.UI.Button _tabOnlineBtn;
        private UnityEngine.UI.Button _tabProfileBtn;

        // Tab 4 (Profile / Progress & Level) Controls
        private TMP_Text _profLevelNumText;
        private TMP_Text _profRankEnText;
        private UnityEngine.UI.Text _profRankArText;
        private UnityEngine.UI.Image _profXpFill;
        private TMP_Text _profXpText;
        private TMP_Text _profStatValsText;
        private TMP_Text _profLadderText;
        private GameObject _omniModeBtnObj;
        private UnityEngine.UI.Image _omniModeBtnImg;
        private TMP_Text _omniModeBtnLabel;

        // Tab 3 (Online Rooms) Controls
        private GameModeType _onlineMode = GameModeType.TeamDeathmatch;
        private int _onlineMapIdx;
        private TeamSide _onlineSide = TeamSide.Swat;
        private int _onlineMaxPlayers = 2;
        private int _onlineBotCount = 0;
        private int _onlineZombieAllies = 0;
        private UnityEngine.UI.Button _onlineModeTdmBtn;
        private UnityEngine.UI.Button _onlineModeBombBtn;
        private UnityEngine.UI.Button _onlineModeZomBtn;
        private readonly UnityEngine.UI.Button[] _onlineMapBtns = new UnityEngine.UI.Button[GameLoop.MapSceneNames.Length];
        private readonly UnityEngine.UI.Button[] _onlineMaxBtns = new UnityEngine.UI.Button[3];
        private UnityEngine.UI.Button _onlineBotZeroBtn;
        private UnityEngine.UI.Button _onlineBotTenBtn;
        private TMP_Text _onlineBotCountText;
        private GameObject _onlineZombieAllyRow;
        private readonly UnityEngine.UI.Button[] _onlineZombieAllyBtns = new UnityEngine.UI.Button[4];
        private UnityEngine.UI.Button _onlineSideSwatBtn;
        private UnityEngine.UI.Button _onlineSideHostileBtn;
        private GameObject _onlineSideRow;
        private TMP_Text _onlineJoinCodeDisplayText;
        private TMP_InputField _onlineJoinInput;
        private TMP_Text _onlineStatusText;
        private TMP_Text _onlineRosterText;
        private UnityEngine.UI.Button _onlineCreateBtn;
        private UnityEngine.UI.Button _onlineJoinBtn;
        private UnityEngine.UI.Button _onlineStartMatchBtn;
        private UnityEngine.UI.Button _onlineLeaveBtn;
        private UnityEngine.UI.Button _onlineShowQrBtn;
        private UnityEngine.UI.Button _onlineScanQrBtn;
        private GameObject _qrShowModal;
        private UnityEngine.UI.RawImage _qrShowImage;
        private TMP_Text _qrShowCodeText;
        private Texture2D _qrShowTex;
        private GameObject _qrScanModal;
        private UnityEngine.UI.RawImage _qrScanRawImg;
        private TMP_Text _qrScanStatusText;
        private WebCamTexture _qrCamTex;
        private float _qrNextDecodeTime;
        private bool _qrScanWaitingAuth;
        private bool _qrScanActive;

        private TMP_Text _lobbyWalletText;
        private TMP_Text _titlePromptText;
        private UnityEngine.UI.Button _bottomPlayBtn;
        private UnityEngine.UI.Button _lobbyVipBtn;
        private TMP_Text _lobbyVipBtnLabel;

        // Tab 0 (Play) Controls
        private UnityEngine.UI.Button _modeStoryBtn;
        private UnityEngine.UI.Button _modeTdmBtn;
        private UnityEngine.UI.Button _modeBombBtn;
        private UnityEngine.UI.Button _modeZombieBtn;
        private TMP_Text _modeTdmLbl;
        private TMP_Text _modeBombLbl;
        private TMP_Text _modeZombieLbl;
        private GameObject _squadCountRowObj;
        private GameObject _teamSizeRowObj;
        private readonly UnityEngine.UI.Image[] _teamSizeBtnImgs = new UnityEngine.UI.Image[5];
        private GameObject _zombieCountRowObj;
        private readonly UnityEngine.UI.Image[] _zombieAllyBtnImgs = new UnityEngine.UI.Image[4];
        private TMP_Text _zombieEnemyValText;
        private UnityEngine.UI.Image _sideSwatBtnImg;
        private UnityEngine.UI.Image _sideHostileBtnImg;
        private GameObject _sideRowObj;
        private readonly UnityEngine.UI.Image[] _timerBtnImgs = new UnityEngine.UI.Image[4];
        private readonly UnityEngine.UI.Image[] _diffBtnImgs = new UnityEngine.UI.Image[3];
        private readonly float[] _timerOptions = { 120f, 180f, 300f, 480f };
        private UnityEngine.UI.Image _playPreviewImg;
        private TMP_Text _playPreviewTagText;
        private UnityEngine.UI.Text _playStageTitleAr;
        private UnityEngine.UI.Text _playStageDescAr;
        private TMP_Text _playLoadoutText;
        private UnityEngine.UI.Text _playLockHintAr;

        // Tab 1 (Weapons Carousel) Controls
        private UnityEngine.UI.Image _wepCarImg;
        private TMP_Text _wepCarCatText;
        private TMP_Text _wepCarTitleText;
        private TMP_Text _wepCarPriceBadgeText;
        private UnityEngine.UI.Image _wepCarPriceBadgeBg;
        private UnityEngine.UI.Text _wepCarDescArText;
        private UnityEngine.UI.Image[] _wepStatBars = new UnityEngine.UI.Image[4];
        private TMP_Text[] _wepStatValTexts = new TMP_Text[4];
        private UnityEngine.UI.Button _wepActionBtn;
        private TMP_Text _wepActionBtnText;
        private TMP_Text _wepStatusFeedbackText;
        private readonly UnityEngine.UI.Button[] _wepStripBtns = new UnityEngine.UI.Button[MenuWeapons.Length];
        private readonly UnityEngine.UI.Button[] _grenadeStripBtns = new UnityEngine.UI.Button[MenuGrenades.Length];
        private readonly UnityEngine.UI.Button[] _skinStripBtns = new UnityEngine.UI.Button[WeaponSkinCatalog.Skins.Length];
        private readonly UnityEngine.UI.Button[] _playerSkinStripBtns = new UnityEngine.UI.Button[PlayerSkinCatalog.Skins.Length];
        private readonly TMP_Text[] _wepStatLabels = new TMP_Text[4];
        private UnityEngine.UI.Button _armoryCatWeaponsBtn;
        private UnityEngine.UI.Button _armoryCatGrenadesBtn;
        private UnityEngine.UI.Button _armoryCatSkinsBtn;
        private UnityEngine.UI.Button _armoryCatPlayerSkinsBtn;
        private GameObject _wepStripRowObj;
        private GameObject _grenadeStripRowObj;
        private GameObject _skinStripRowObj;
        private GameObject _playerSkinStripRowObj;
        private int _armoryCategory; // 0 = Weapons, 1 = Grenades & Armor, 2 = Weapon Skins, 3 = Player Skins
        private int _grenadeCarouselIndex;
        private int _skinCarouselIndex;
        private int _playerSkinCarouselIndex;

        private struct GrenadeStoreEntry
        {
            public bool isBeltUpgrade;
            public bool isArmorUpgrade;
            public GrenadeType type;
            public string category;
            public string title;
            public string spritePath;
            public string arabicDesc;
        }

        private static readonly GrenadeStoreEntry[] MenuGrenades =
        {
            new GrenadeStoreEntry { isBeltUpgrade = false, isArmorUpgrade = false, type = GrenadeType.Frag, category = "STANDARD EXPLOSIVE • FREE", title = "M67 FRAG GRENADE", spritePath = "LobbyUI/Wep_GrenadeFrag", arabicDesc = "قنبلة شظايا قياسية مجانية — متوازنة ومثالية لضرب المجموعات" },
            new GrenadeStoreEntry { isBeltUpgrade = false, isArmorUpgrade = false, type = GrenadeType.HeavyHE, category = "HEAVY BLAST • HIGH DAMAGE", title = "HEAVY C4-FRAG", spritePath = "LobbyUI/Wep_GrenadeHeavy", arabicDesc = "قنبلة شديدة الانفجار — مدى ضخم 11 م وموجة صدمة تدمر الزعماء" },
            new GrenadeStoreEntry { isBeltUpgrade = false, isArmorUpgrade = false, type = GrenadeType.Incendiary, category = "AREA DENIAL • NAPALM FIRE", title = "NAPALM FIRE BOMB", spritePath = "LobbyUI/Wep_GrenadeFire", arabicDesc = "قنبلة نار حارقة — تشعل الأرض 6.5 ثانية وتحرق الزومبي والأعداء داخلها" },
            new GrenadeStoreEntry { isBeltUpgrade = true, isArmorUpgrade = false, type = GrenadeType.Frag, category = "TACTICAL GEAR • STACKABLE (MAX +2)", title = "EXTRA GRENADE BELT (+1)", spritePath = "LobbyUI/Wep_GrenadeBelt", arabicDesc = "حزام قنابل إضافي — يزيد عدد القنابل التي تبدأ بها كل جولة (+1 حتى 5 قنابل)" },
            new GrenadeStoreEntry { isBeltUpgrade = false, isArmorUpgrade = true, type = GrenadeType.Frag, category = "PROTECTION GEAR • LV1 → LV4", title = "BALLISTIC ARMOR VEST", spritePath = "LobbyUI/Wep_ArmorVest", arabicDesc = "درع حماية تكتيكي — يرفع درع البداية حتى 100 AP وامتصاص الضرر حتى 55%!" }
        };

        // EP 01 Interactive Tutorial + Directional Zombie Proximity Warning
        private GameObject _tutorialPanel;
        private TMP_Text _tutorialStepBadge;
        private UnityEngine.UI.Text _tutorialTextAr;
        private int _tutorialStep;
        private bool _tutorialDismissed;
        private float _tutorialDoneTimer;
        private float _tutorialMoveAccum;
        private Vector3 _tutorialLastPlayerPos;
        private bool _tutorialPosInit;
        private readonly UnityEngine.UI.Image[] _zombieProxArcs = new UnityEngine.UI.Image[4]; // 0=Front, 1=Right, 2=Back, 3=Left

        // Tab 2 (Maps / Story Carousel) Controls
        private UnityEngine.UI.Image _mapCarImg;
        private TMP_Text _mapCarBadgeText;
        private UnityEngine.UI.Text _mapCarTitleAr;
        private UnityEngine.UI.Text _mapCarShortAr;
        private UnityEngine.UI.Text _mapCarNarrativeAr;
        private TMP_Text _mapCarMetaText;
        private UnityEngine.UI.Button _mapSelectBtn;
        private TMP_Text _mapSelectBtnText;
        private readonly List<UnityEngine.UI.Button> _mapStripBtns = new List<UnityEngine.UI.Button>();
        private RectTransform _mapStripRoot;

        // Combat HUD Controls
        private GameObject _hudPanel;
        private TMP_Text _swatScoreText;
        private TMP_Text _hostileScoreText;
        private TMP_Text _goalLabelText;
        private TMP_Text _timerText;
        private TMP_Text _healthText;
        private TMP_Text _armorText;
        private UnityEngine.UI.Image _healthFill;
        private UnityEngine.UI.Image _armorFill;
        private GameObject _revivesBadgeBg;
        private TMP_Text _revivesBadgeText;
        private GameObject _spawnShieldObj;
        private TMP_Text _spawnShieldText;
        private TMP_Text _ammoText;
        private TMP_Text _weaponNameText;
        private TMP_Text _killsBadgeText;
        private TMP_Text _killFeedText;
        private TMP_Text _floatingPopupText;
        private RectTransform _floatingPopupRect;
        private UnityEngine.UI.Image _damageVignette;
        private RectTransform _dirDamageRoot;
        private UnityEngine.UI.Image _dirDamageImg;
        private float _dirDamageTimer;
        private Vector3 _dirDamageWorldPos;
        private GameObject _sniperScopeOverlay;
        private GameObject _adsCenterDot;

        // Giant Screen-Top Boss Bar
        private GameObject _bossBarRoot;
        private TMP_Text _bossNameText;
        private TMP_Text _bossHpText;
        private UnityEngine.UI.Image _bossHpFill;

        // Live Head-Up Enemy Mini-Map Radar
        private RectTransform _miniMapRoot;
        private RectTransform _miniMapObjDot;
        private RectTransform _miniMapRallyDot;
        private readonly List<UnityEngine.UI.Image> _radarBlipPool = new List<UnityEngine.UI.Image>();
        private const float RadarSizePx = 172f;
        private const float RadarRangeMeters = 72f;

        private GameObject _bombHudRoot;
        private TMP_Text _bombStatusText;
        private GameObject _bombProgressTrack;
        private UnityEngine.UI.Image _bombProgressFill;
        private GameObject _desktopRallyBtnObj;
        private GameObject _touchRallyBtnObj;
        private GameObject _touchBombBtnObj;
        private TMP_Text _touchBombLabel;
        private TMP_Text _stanceIndicatorText;

        private GameObject _reloadBarRoot;
        private UnityEngine.UI.Image _reloadBarFill;
        private GameObject _deathOverlayRoot;
        private TMP_Text _deathTimerText;
        private UnityEngine.UI.Button _deathAdReviveBtn;

        private readonly RectTransform[] _crosshairProngs = new RectTransform[4];
        private readonly UnityEngine.UI.Image[] _crosshairImgs = new UnityEngine.UI.Image[4];
        private GameObject _hitmarkerRoot;
        private readonly UnityEngine.UI.Image[] _hitmarkerBars = new UnityEngine.UI.Image[2];

        private GameObject _mobileTouchRoot;
        private GameObject _touchScopeBtnObj;
        private TMP_Text _crouchBtnLabel;
        private TMP_Text _grenadeBadgeText;
        private TMP_Text _hudGrenadeText;
        private TMP_Text _touchModeLabel;

        private GameObject _pausePanel;
        private UnityEngine.UI.Slider _musicSlider;
        private UnityEngine.UI.Slider _sfxSlider;

        private GameObject _endPanel;
        private RectTransform _endBannerRect;
        private TMP_Text _endTitleText;
        private UnityEngine.UI.Text _endTitleArText;
        private TMP_Text _endStatsText;
        private TMP_Text _endCashConvertText;
        private TMP_Text _endLiveText;
        private UnityEngine.UI.Image _milestoneFlash;
        private TMP_Text _endPlayAgainLabel;
        private TMP_Text _endRewardAdLabel;

        private GameObject _storyObjectiveObj;
        private TMP_Text _storyObjectiveText;
        private TMP_Text _storyDirArrowText;

        private GameObject _adOverlayPanel;
        private TMP_Text _adKindText;
        private TMP_Text _adDescText;
        private TMP_Text _adCountdownText;
        private UnityEngine.UI.Image _adProgressFill;
        private UnityEngine.UI.Button _adCloseBtn;
        private TMP_Text _adCloseBtnLabel;
        private System.Action<bool> _activeAdCallback;
        private bool _adRewardReady;

        private GameObject _vipModalPanel;
        private TMP_Text _vipModalTitle;
        private TMP_Text _vipModalDesc;
        private System.Action<bool> _vipModalCallback;

        private GameObject _storyBriefingPanel;
        private UnityEngine.UI.Text _briefTitleArText;
        private UnityEngine.UI.Text _briefBodyArText;
        private UnityEngine.UI.Text _briefIntelArText;

        private GameModeType _draftMode = GameModeType.StoryCampaign;
        private TeamSide _draftSide = TeamSide.Swat;
        private float _draftDuration = 180f;
        private int _draftMap;
        private int _draftPrimary;
        private int _draftSecondary;
        private int _draftDifficulty = 1;

        private Coroutine _hpTween;
        private Coroutine _armorTween;
        private Coroutine _popupRoutine;
        private Coroutine _hitmarkerRoutine;
        private Coroutine _damageFlashRoutine;
        private PlayerFPSController _boundPlayer;
        private readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();

        private void Awake()
        {
            _instance = this;
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Color32[] pixels = {
                new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255),
                new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255)
            };
            tex.SetPixels32(pixels);
            tex.Apply();
            _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
            _scopeMaskSprite = BuildCircularScopeMaskSprite(256);

            _arabicFont = Resources.Load<Font>("Fonts/Tahoma");
            if (_arabicFont == null)
                _arabicFont = Font.CreateDynamicFontFromOSFont("Tahoma", 22);

            EnsureEventSystem();
            BuildCanvasHierarchy();
        }

        private void Start()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged += OnStateChanged;
                GameLoop.Instance.ScoresChanged += RefreshScoresAndCash;
                GameLoop.Instance.KillLogged += OnKillLogged;
                GameLoop.Instance.FloatingBannerRequested += ShowFloatingPopup;
                GameLoop.Instance.PlayerRegistered += BindPlayer;
                GameLoop.Instance.LobbyOptionsChanged += RefreshTitleLobbyVisuals;

                _draftMode = GameLoop.Instance.SelectedMode;
                _draftSide = GameLoop.Instance.PlayerTeam;
                _draftDuration = GameLoop.Instance.SelectedDurationSeconds;
                _draftMap = GameLoop.Instance.SelectedMapIndex;
                _draftPrimary = GameLoop.Instance.SelectedPrimaryIndex;
                _draftSecondary = GameLoop.Instance.SelectedSecondaryIndex;
                _draftDifficulty = (int)GameLoop.Instance.SelectedDifficulty;
                _mapCarouselIndex = _draftMode == GameModeType.StoryCampaign
                    ? GameLoop.Instance.SelectedStoryEpisode
                    : GameLoop.Instance.SelectedMapIndex;
                SyncWeaponCarouselToActive();

                if (GameLoop.Instance.Player != null)
                    BindPlayer(GameLoop.Instance.Player);
                ApplyStateImmediate(GameLoop.Instance.State);
                if (GameLoop.Instance.State == GameState.Title)
                    SwitchLobbyTab(NetworkSessionService.Instance != null && NetworkSessionService.Instance.IsInRoom ? 3 : 0);
                RefreshTitleLobbyVisuals();
            }

            if (LiveServiceBridge.Instance != null)
                LiveServiceBridge.Instance.LiveInfoUpdated += RefreshLiveEndText;

            AdManager.EnsureExists().AdRequested += OnAdRequested;
            StoreManager.EnsureExists().PurchaseModalRequested += OnPurchaseModalRequested;
            StoreManager.Instance.VipStatusChanged += RefreshTitleLobbyVisuals;
            if (NetworkSessionService.Instance != null)
                NetworkSessionService.Instance.RoomStateChanged += RefreshOnlineRoomVisuals;

            RefreshScoresAndCash();
            RefreshVitals();
            RefreshWeaponHud();
            RefreshDeathOverlay();
            RefreshTouchControlsVisibility();
        }

        private void SyncWeaponCarouselToActive()
        {
            if (GameLoop.Instance == null) { _weaponCarouselIndex = 0; return; }
            if (GameLoop.Instance.HasUnlockedAnyPrimary)
            {
                WeaponConfig prim = GameLoop.Instance.CreateSelectedPrimary();
                for (int i = 0; i < MenuWeapons.Length; i++)
                {
                    if (MenuWeapons[i].id == prim.id && GameLoop.Instance.IsWeaponUnlocked(prim.id))
                    {
                        _weaponCarouselIndex = i;
                        return;
                    }
                }
            }
            int sec = GameLoop.Instance.SelectedSecondaryIndex;
            _weaponCarouselIndex = (sec == 1 && GameLoop.Instance.IsWeaponUnlocked("deagle_gold")) ? 3 : ((sec == 2 && GameLoop.Instance.IsWeaponUnlocked("glock18_auto")) ? 1 : 0);
        }

        private void BindPlayer(PlayerFPSController player)
        {
            if (player == null || _boundPlayer == player) return;
            UnbindPlayer();
            _boundPlayer = player;
            _boundPlayer.VitalsChanged += RefreshVitals;
            _boundPlayer.DamageTaken += TriggerDamageFlash;
            _boundPlayer.DirectionalHitReceived += TriggerDirectionalDamage;
            _boundPlayer.DeathStateChanged += RefreshDeathOverlay;
            if (_boundPlayer.Arsenal != null)
            {
                _boundPlayer.Arsenal.ArsenalChanged += RefreshWeaponHud;
                _boundPlayer.Arsenal.HitConfirmed += TriggerHitmarker;
                _boundPlayer.Arsenal.OutOfAmmoAttempted += OnOutOfAmmoAttempted;
                _boundPlayer.Arsenal.ShotFiredByPlayer += OnTutShotFired;
                _boundPlayer.Arsenal.ReloadStartedByPlayer += OnTutReload;
                _boundPlayer.Arsenal.GrenadeThrownByPlayer += OnTutGrenade;
                _boundPlayer.Arsenal.SlotSwitchedByPlayer += OnTutSwitchWeapon;
            }
            _tutorialStep = 0;
            _tutorialDismissed = false;
            _tutorialDoneTimer = 0f;
            _tutorialMoveAccum = 0f;
            _tutorialPosInit = false;
            RefreshVitals();
            RefreshWeaponHud();
            RefreshDeathOverlay();
        }

        private void UnbindPlayer()
        {
            if (_boundPlayer == null) return;
            _boundPlayer.VitalsChanged -= RefreshVitals;
            _boundPlayer.DamageTaken -= TriggerDamageFlash;
            _boundPlayer.DirectionalHitReceived -= TriggerDirectionalDamage;
            _boundPlayer.DeathStateChanged -= RefreshDeathOverlay;
            if (_boundPlayer.Arsenal != null)
            {
                _boundPlayer.Arsenal.ArsenalChanged -= RefreshWeaponHud;
                _boundPlayer.Arsenal.HitConfirmed -= TriggerHitmarker;
                _boundPlayer.Arsenal.OutOfAmmoAttempted -= OnOutOfAmmoAttempted;
                _boundPlayer.Arsenal.ShotFiredByPlayer -= OnTutShotFired;
                _boundPlayer.Arsenal.ReloadStartedByPlayer -= OnTutReload;
                _boundPlayer.Arsenal.GrenadeThrownByPlayer -= OnTutGrenade;
                _boundPlayer.Arsenal.SlotSwitchedByPlayer -= OnTutSwitchWeapon;
            }
            _boundPlayer = null;
        }

        private void OnDestroy()
        {
            StopQrScanner();
            if (_qrShowTex != null) { Destroy(_qrShowTex); _qrShowTex = null; }
            if (_instance == this) _instance = null;
            IsModalOverlayOpen = false;
            if (AdManager.Instance != null)
                AdManager.Instance.AdRequested -= OnAdRequested;
            if (StoreManager.Instance != null)
            {
                StoreManager.Instance.PurchaseModalRequested -= OnPurchaseModalRequested;
                StoreManager.Instance.VipStatusChanged -= RefreshTitleLobbyVisuals;
            }
            if (LiveServiceBridge.Instance != null)
                LiveServiceBridge.Instance.LiveInfoUpdated -= RefreshLiveEndText;
            if (NetworkSessionService.Instance != null)
                NetworkSessionService.Instance.RoomStateChanged -= RefreshOnlineRoomVisuals;
            UnbindPlayer();
            if (GameLoop.Instance == null) return;
            GameLoop.Instance.StateChanged -= OnStateChanged;
            GameLoop.Instance.ScoresChanged -= RefreshScoresAndCash;
            GameLoop.Instance.KillLogged -= OnKillLogged;
            GameLoop.Instance.FloatingBannerRequested -= ShowFloatingPopup;
            GameLoop.Instance.PlayerRegistered -= BindPlayer;
            GameLoop.Instance.LobbyOptionsChanged -= RefreshTitleLobbyVisuals;
        }

        private void Update()
        {
            if (GameLoop.Instance == null) return;

            if (GameLoop.Instance.State == GameState.Title && _titlePromptText != null)
            {
                float s = 1f + 0.03f * Mathf.Sin(Time.unscaledTime * Mathf.PI / 0.85f);
                _titlePromptText.rectTransform.localScale = Vector3.one * s;
            }

            if (_qrScanActive)
                TickQrScanner();

            if (GameLoop.Instance.State != GameState.Playing) return;

            UpdateTutorialGuide();
            UpdateZombieProximityIndicators();

            if (_storyObjectiveObj != null)
            {
                bool isStory = GameLoop.Instance.SelectedMode == GameModeType.StoryCampaign;
                if (_storyObjectiveObj.activeSelf != isStory) _storyObjectiveObj.SetActive(isStory);
                if (isStory && StoryMissionManager.Instance != null)
                {
                    if (_storyObjectiveText != null)
                        _storyObjectiveText.text = $"OBJECTIVE:  {StoryMissionManager.Instance.ObjectiveText}";
                    if (_storyDirArrowText != null && GameLoop.Instance.Player != null)
                    {
                        Transform camT = Camera.main != null ? Camera.main.transform : GameLoop.Instance.Player.transform;
                        Vector3 fwd = camT.forward; fwd.y = 0f;
                        if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
                        Vector3 toTarget = StoryMissionManager.Instance.ActiveTargetPos - GameLoop.Instance.Player.transform.position;
                        toTarget.y = 0f;
                        float dist = toTarget.magnitude;
                        float ang = Vector3.SignedAngle(fwd.normalized, toTarget.sqrMagnitude > 0.01f ? toTarget.normalized : fwd.normalized, Vector3.up);
                        string arrow = Mathf.Abs(ang) <= 32f ? "▲" : (Mathf.Abs(ang) >= 145f ? "▼" : (ang < 0f ? "◄" : "►"));
                        _storyDirArrowText.text = dist < 4.5f ? "★ HERE" : $"{arrow} {dist:F0}m";
                        _storyDirArrowText.color = StoryMissionManager.Instance.ExtractionUnlocked
                            ? Palette.HealthGreen
                            : new Color(0.22f, 0.94f, 1.0f, 1f);
                    }
                }
            }

            if (_bombHudRoot != null)
            {
                bool isBomb = GameLoop.Instance.SelectedMode == GameModeType.BombDefusal && BombObjectiveController.Instance != null;
                if (_bombHudRoot.activeSelf != isBomb) _bombHudRoot.SetActive(isBomb);
                if (isBomb)
                {
                    BombObjectiveController b = BombObjectiveController.Instance;
                    bool channeling = b.IsPlanting || b.IsDefusing;
                    if (_bombProgressTrack != null && _bombProgressTrack.activeSelf != channeling)
                        _bombProgressTrack.SetActive(channeling);
                    if (channeling && _bombProgressFill != null)
                    {
                        _bombProgressFill.fillAmount = b.ActionProgress;
                        _bombProgressFill.color = b.IsDefusing ? Palette.HealthGreen : Palette.DangerRed;
                    }
                    if (_bombStatusText != null)
                    {
                        if (channeling)
                            _bombStatusText.text = $"{b.ActiveOperatorLabel}  {Mathf.RoundToInt(b.ActionProgress * 100f)}%";
                        else
                            _bombStatusText.text = b.LocalPromptLabel;
                        _bombStatusText.color = b.State == BombSiteState.Planted ? Palette.DangerRed : (b.CanLocalPlayerInteract ? Palette.HealthGreen : Palette.Accent);
                    }
                }
            }

            if (_touchBombBtnObj != null)
            {
                bool showTouchBomb = GameLoop.Instance.SelectedMode == GameModeType.BombDefusal
                    && BombObjectiveController.Instance != null
                    && BombObjectiveController.Instance.CanLocalPlayerInteract
                    && MobileTouchInput.Instance != null && MobileTouchInput.Instance.IsTouchActive;
                if (_touchBombBtnObj.activeSelf != showTouchBomb)
                {
                    _touchBombBtnObj.SetActive(showTouchBomb);
                    if (!showTouchBomb && MobileTouchInput.Instance != null)
                        MobileTouchInput.Instance.BombActionHeld = false;
                }
                if (showTouchBomb && _touchBombLabel != null && BombObjectiveController.Instance != null)
                    _touchBombLabel.text = BombObjectiveController.Instance.State == BombSiteState.Planted ? "DEFUSE\nC4" : "PLANT\nC4";
            }

            if (_timerText != null)
            {
                BombObjectiveController bomb = GameLoop.Instance.SelectedMode == GameModeType.BombDefusal ? BombObjectiveController.Instance : null;
                if (bomb != null && bomb.State == BombSiteState.Planted)
                {
                    int bSec = Mathf.Max(0, Mathf.CeilToInt(bomb.FuseRemaining));
                    _timerText.text = $"C4  {bSec:00}s";
                    _timerText.color = Mathf.PingPong(Time.unscaledTime * 4f, 1f) > 0.45f ? Palette.DangerRed : Palette.Accent;
                }
                else if (bomb != null && bomb.State == BombSiteState.Detonated)
                {
                    _timerText.text = "BOOM!";
                    _timerText.color = Palette.DangerRed;
                }
                else
                {
                    int secs = Mathf.CeilToInt(GameLoop.Instance.MatchTimeRemaining);
                    _timerText.text = $"{secs / 60:00}:{secs % 60:00}";
                    _timerText.color = Palette.TextLight;
                }
            }

            UpdateBossHealthBar();
            UpdateMiniMapRadar();

            PlayerFPSController player = GameLoop.Instance.Player;
            if (player != null)
            {
                if (player.IsDead && _deathTimerText != null)
                {
                    if (NetworkSessionService.IsOnlineActive)
                    {
                        _deathTimerText.text = $"ELIMINATED — RESPAWNING AT TEAM BASE ({player.RespawnTimeRemaining:F1}s)";
                    }
                    else if (!GameLoop.Instance.UsesLimitedRevives)
                    {
                        string sub = GameLoop.Instance.SelectedMode == GameModeType.BombDefusal
                            ? "YOUR TEAM IS STILL PLAYING THE BOMB!"
                            : "UNLIMITED RESPAWNS — GET BACK IN THE FIGHT!";
                        _deathTimerText.text = $"ELIMINATED — RESPAWNING IN {player.RespawnTimeRemaining:F1}s\n{sub}";
                    }
                    else
                    {
                        int revives = GameLoop.Instance.RevivesRemaining;
                        _deathTimerText.text = revives > 0
                            ? $"ELIMINATED — RESPAWNING IN {player.RespawnTimeRemaining:F1}s\nREVIVES LEFT: {revives} / {GameLoop.MaxRevivesPerMatch}"
                            : $"NO REVIVES LEFT — FAILS IN {player.RespawnTimeRemaining:F1}s\nWATCH AD TO CONTINUE!";
                    }
                }

                if (_spawnShieldObj != null)
                {
                    bool shielded = !player.IsDead && player.HasSpawnProtection;
                    if (_spawnShieldObj.activeSelf != shielded) _spawnShieldObj.SetActive(shielded);
                    if (shielded && _spawnShieldText != null)
                        _spawnShieldText.text = player.SpawnProtectionRemaining > 0.05f
                            ? $"SPAWN SHIELD  {player.SpawnProtectionRemaining:F1}s"
                            : "SPAWN SHIELD ACTIVE";
                }

                UpdateDirectionalDamageArc(player);
                if (_stanceIndicatorText != null)
                    _stanceIndicatorText.text = player.IsCrawling ? "CRAWL" : (player.IsCrouching ? "CROUCH" : "STAND");
                if (_crouchBtnLabel != null)
                    _crouchBtnLabel.color = player.IsCrawling ? Palette.DangerRed : (player.IsCrouching ? Palette.Accent : Palette.TextLight);

                if (player.Arsenal != null)
                {
                    float spread = player.Arsenal.DynamicSpread;
                    float offset = (9f + spread * 460f) * Mathf.Lerp(1f, 0.45f, player.ScopeBlend);
                    _crosshairProngs[0].anchoredPosition = new Vector2(0f, offset);
                    _crosshairProngs[1].anchoredPosition = new Vector2(0f, -offset);
                    _crosshairProngs[2].anchoredPosition = new Vector2(-offset, 0f);
                    _crosshairProngs[3].anchoredPosition = new Vector2(offset, 0f);

                    bool targetLocked = false;
                    Camera mainCam = Camera.main;
                    if (mainCam != null && player.Arsenal.ActiveWeapon != null && player.Arsenal.ActiveWeapon.kind != WeaponKind.Knife)
                    {
                        if (WeaponArsenal.CastBulletRay(mainCam.transform.position, mainCam.transform.forward, 120f, player.Team, player.transform, true, 0.12f, out _, out Hitbox ahb) && ahb != null)
                            targetLocked = true;
                    }
                    float prongAlpha = Mathf.Lerp(1f, 0.65f, player.ScopeBlend);
                    Color xCol = targetLocked ? Palette.DangerRed : Palette.HealthGreen;
                    xCol.a = prongAlpha;
                    for (int c = 0; c < _crosshairImgs.Length; c++)
                        if (_crosshairImgs[c] != null) _crosshairImgs[c].color = xCol;

                    bool sniperScoped = player.IsSniperScope && player.ScopeBlend > 0.68f;
                    if (_sniperScopeOverlay != null && _sniperScopeOverlay.activeSelf != sniperScoped)
                        _sniperScopeOverlay.SetActive(sniperScoped);
                    if (_adsCenterDot != null)
                    {
                        bool showDot = !sniperScoped && player.ScopeBlend > 0.35f && player.Arsenal.ActiveSlot < 2;
                        if (_adsCenterDot.activeSelf != showDot) _adsCenterDot.SetActive(showDot);
                    }

                    if (_reloadBarRoot != null)
                    {
                        bool rel = player.Arsenal.IsReloading;
                        if (_reloadBarRoot.activeSelf != rel) _reloadBarRoot.SetActive(rel);
                        if (rel && _reloadBarFill != null)
                            _reloadBarFill.fillAmount = player.Arsenal.ReloadProgress01;
                    }
                }
            }
        }

        private void UpdateBossHealthBar()
        {
            if (_bossBarRoot == null) return;
            SoldierBot boss = SoldierBot.GetActiveBoss();
            bool show = boss != null;
            if (_bossBarRoot.activeSelf != show) _bossBarRoot.SetActive(show);
            if (!show) return;

            float ratio = Mathf.Clamp01((float)boss.Health / Mathf.Max(1, boss.MaxHealth));
            if (_bossHpFill != null)
            {
                _bossHpFill.fillAmount = ratio;
                _bossHpFill.color = boss.IsTitanEnraged
                    ? Color.Lerp(Palette.DangerRed, Palette.Accent, 0.25f + 0.25f * Mathf.Sin(Time.time * 9f))
                    : Palette.BossCrimson;
            }
            if (_bossNameText != null)
                _bossNameText.text = boss.IsTitanEnraged ? $"{boss.BotName}  [ENRAGED!]" : boss.BotName;
            if (_bossHpText != null)
                _bossHpText.text = $"{boss.Health:N0} / {boss.MaxHealth:N0} HP";
        }

        private void UpdateMiniMapRadar()
        {
            if (_miniMapRoot == null || GameLoop.Instance == null || GameLoop.Instance.Player == null) return;
            Transform pTr = GameLoop.Instance.Player.transform;
            Vector3 pPos = pTr.position;
            float yawRad = pTr.eulerAngles.y * Mathf.Deg2Rad;
            float cosY = Mathf.Cos(yawRad);
            float sinY = Mathf.Sin(yawRad);
            float maxR = (RadarSizePx * 0.5f) - 10f;

            // Plot enemies & allies relative to player look direction (Head-Up Radar)
            var bots = SoldierBot.ActiveBots;
            int used = 0;
            for (int i = 0; i < bots.Count && used < _radarBlipPool.Count; i++)
            {
                SoldierBot b = bots[i];
                if (b == null || b.IsDead || !b.gameObject.activeInHierarchy || b.HoldInStandby) continue;

                Vector3 delta = b.transform.position - pPos;
                // Rotate world offset by -playerYaw so Forward = +Y (Up) on Radar
                float rx = delta.x * cosY - delta.z * sinY;
                float ry = delta.x * sinY + delta.z * cosY;

                Vector2 radarPt = new Vector2(rx, ry) * (maxR / RadarRangeMeters);
                if (radarPt.magnitude > maxR)
                    radarPt = radarPt.normalized * maxR;

                UnityEngine.UI.Image dot = _radarBlipPool[used++];
                if (!dot.gameObject.activeSelf) dot.gameObject.SetActive(true);
                dot.rectTransform.anchoredPosition = radarPt;

                bool allied = SoldierBot.AreAllied(b.Team, GameLoop.Instance.Player.Team);
                if (b.IsBossZombie || b.IsHorrorTitan)
                {
                    dot.color = new Color(1f, 0.22f, 0.22f, 1f);
                    dot.rectTransform.sizeDelta = new Vector2(12f, 12f);
                }
                else if (allied)
                {
                    dot.color = Palette.ArmorBlue;
                    dot.rectTransform.sizeDelta = new Vector2(6f, 6f);
                }
                else if (b.IsZombie)
                {
                    dot.color = Palette.ZombieBrightSkin;
                    dot.rectTransform.sizeDelta = new Vector2(7f, 7f);
                }
                else
                {
                    dot.color = Palette.DangerRed;
                    dot.rectTransform.sizeDelta = new Vector2(7f, 7f);
                }
            }

            if (NetworkSessionService.IsOnlineActive)
            {
                var avatars = NetworkPlayerAvatar.ActiveAvatars;
                for (int i = 0; i < avatars.Count && used < _radarBlipPool.Count; i++)
                {
                    NetworkPlayerAvatar av = avatars[i];
                    if (av == null || av.IsOwner || av.NetIsDead.Value) continue;
                    Vector3 delta = av.transform.position - pPos;
                    float rx = delta.x * cosY - delta.z * sinY;
                    float ry = delta.x * sinY + delta.z * cosY;
                    Vector2 radarPt = new Vector2(rx, ry) * (maxR / RadarRangeMeters);
                    if (radarPt.magnitude > maxR) radarPt = radarPt.normalized * maxR;

                    UnityEngine.UI.Image dot = _radarBlipPool[used++];
                    if (!dot.gameObject.activeSelf) dot.gameObject.SetActive(true);
                    dot.rectTransform.anchoredPosition = radarPt;
                    bool allied = SoldierBot.AreAllied((TeamSide)av.NetTeam.Value, GameLoop.Instance.Player.Team);
                    dot.color = allied ? Palette.ArmorBlue : Palette.DangerRed;
                    dot.rectTransform.sizeDelta = new Vector2(9f, 9f);
                }
            }

            for (int i = used; i < _radarBlipPool.Count; i++)
            {
                if (_radarBlipPool[i].gameObject.activeSelf)
                    _radarBlipPool[i].gameObject.SetActive(false);
            }

            // Story Extraction / Bomb Site / Team Rally Markers on Radar
            if (_miniMapObjDot != null)
            {
                bool isStoryObj = GameLoop.Instance.SelectedMode == GameModeType.StoryCampaign && StoryMissionManager.Instance != null;
                bool isBombObj = GameLoop.Instance.SelectedMode == GameModeType.BombDefusal && BombObjectiveController.Instance != null;
                bool showObj = isStoryObj || isBombObj;
                if (_miniMapObjDot.gameObject.activeSelf != showObj) _miniMapObjDot.gameObject.SetActive(showObj);
                if (showObj)
                {
                    Vector3 targetWorld = isBombObj ? BombObjectiveController.Instance.SitePosition : StoryMissionManager.Instance.ActiveTargetPos;
                    Vector3 delta = targetWorld - pPos;
                    float rx = delta.x * cosY - delta.z * sinY;
                    float ry = delta.x * sinY + delta.z * cosY;
                    Vector2 radarPt = new Vector2(rx, ry) * (maxR / RadarRangeMeters);
                    if (radarPt.magnitude > maxR) radarPt = radarPt.normalized * maxR;
                    _miniMapObjDot.anchoredPosition = radarPt;

                    var dotImg = _miniMapObjDot.GetComponent<UnityEngine.UI.Image>();
                    if (dotImg != null)
                    {
                        if (isBombObj)
                            dotImg.color = BombObjectiveController.Instance.State == BombSiteState.Planted
                                ? (Mathf.Sin(Time.time * 10f) > 0f ? Palette.DangerRed : Palette.Accent)
                                : Palette.Accent;
                        else
                            dotImg.color = new Color(0.18f, 0.95f, 0.90f, 1f);
                    }
                }
            }

            if (_miniMapRallyDot != null)
            {
                bool showRally = GameLoop.Instance.HasActiveRally;
                if (_miniMapRallyDot.gameObject.activeSelf != showRally) _miniMapRallyDot.gameObject.SetActive(showRally);
                if (showRally)
                {
                    Vector3 delta = GameLoop.Instance.ActiveRallyPos - pPos;
                    float rx = delta.x * cosY - delta.z * sinY;
                    float ry = delta.x * sinY + delta.z * cosY;
                    Vector2 radarPt = new Vector2(rx, ry) * (maxR / RadarRangeMeters);
                    if (radarPt.magnitude > maxR) radarPt = radarPt.normalized * maxR;
                    _miniMapRallyDot.anchoredPosition = radarPt;
                }
            }
        }

        private void OnStateChanged(GameState state)
        {
            StartCoroutine(TransitionToState(state));
        }

        private IEnumerator TransitionToState(GameState state)
        {
            if (_fadeOverlay != null)
                yield return Ease.Tween(0.15f, a => _fadeOverlay.alpha = a, Ease.OutCubic, true);

            ApplyStateImmediate(state);

            if (_fadeOverlay != null)
                yield return Ease.Tween(0.15f, a => _fadeOverlay.alpha = 1f - a, Ease.OutCubic, true);
        }

        private void ApplyStateImmediate(GameState state)
        {
            _titlePanel.SetActive(state == GameState.Title);
            _hudPanel.SetActive(state == GameState.Playing);
            _pausePanel.SetActive(state == GameState.Paused);
            _endPanel.SetActive(state == GameState.Ended);

            if (state != GameState.Playing && _storyBriefingPanel != null && _storyBriefingPanel.activeSelf)
                CloseStoryBriefing();

            RefreshTouchControlsVisibility();
            if (state == GameState.Title)
                RefreshTitleLobbyVisuals();

            if (state == GameState.Playing)
            {
                RefreshScoresAndCash();
                if (GameLoop.Instance != null && GameLoop.Instance.SelectedMode == GameModeType.StoryCampaign)
                    ShowStoryBriefing(StoryMissionManager.Instance?.ActiveEpisode ?? StoryMissionManager.GetEpisode(GameLoop.Instance.SelectedStoryEpisode));
            }

            if (state == GameState.Paused && AudioManager.Instance != null)
            {
                if (_musicSlider != null) _musicSlider.SetValueWithoutNotify(AudioManager.Instance.musicVol);
                if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(AudioManager.Instance.sfxVol);
                RefreshTouchModeLabel();
            }

            if (state == GameState.Ended)
                StartCoroutine(PlayEndMilestoneMoment());
        }

        private IEnumerator PlayEndMilestoneMoment()
        {
            GameLoop gl = GameLoop.Instance;
            bool won = gl != null && gl.LastMatchWon;
            bool zombie = gl != null && gl.SelectedMode == GameModeType.ZombieSurvival;
            bool story = gl != null && gl.SelectedMode == GameModeType.StoryCampaign;
            _endTitleText.text = won
                ? (story ? "MISSION COMPLETE!" : (zombie ? "SURVIVED!" : "VICTORY!"))
                : (story ? "MISSION FAILED" : "DEFEAT");
            _endTitleText.color = won ? Palette.Accent : Palette.DangerRed;
            if (_endTitleArText != null)
            {
                _endTitleArText.color = won ? Palette.HealthGreen : Palette.DangerRed;
                _endTitleArText.text = ArabicShaper.Shape(won ? "انتصار ساحق! لقد فزت بالمعركة" : "هزيمة — لا تستسلم، حاول مرة أخرى");
            }

            if (gl != null)
            {
                string epBadge = StoryMissionManager.Instance != null && StoryMissionManager.Instance.ActiveEpisode != null
                    ? StoryMissionManager.Instance.ActiveEpisode.code : "EP 01";
                string topLine = story
                    ? (gl.JustUnlockedNextEpisode
                        ? $"{epBadge} COMPLETE  •  NEXT EPISODE UNLOCKED!"
                        : (won ? $"{epBadge} CLEARED" : $"{epBadge} DEFEAT (REVIVES EXHAUSTED)"))
                    : (zombie
                        ? $"ZOMBIES KILLED: {gl.ZombieKills}    FINAL WAVE: {gl.ZombieWave}"
                        : $"TEAM SCORE   SWAT {gl.SwatScore}  :  {gl.HostileScore} HOSTILE");

                string tailMetric = gl.UsesLimitedRevives
                    ? $"REVIVES USED: {GameLoop.MaxRevivesPerMatch - gl.RevivesRemaining}/{GameLoop.MaxRevivesPerMatch}"
                    : $"DEATHS: {gl.PlayerDeaths}";
                _endStatsText.text =
                    $"{topLine}\n" +
                    $"KILLS: {gl.PlayerKills}    HEADSHOTS: {gl.PlayerHeadshots}    BONUS: {gl.BonusPoints} PTS\n" +
                    $"ACCURACY: {gl.AccuracyPercent:F0}%    {tailMetric}";

                if (_endCashConvertText != null)
                {
                    string lvlTag = gl.LastMatchLeveledUp ? $"   ★ LEVEL UP → LVL {gl.PlayerLevel} (+$250)!" : "";
                    _endCashConvertText.text =
                        $"MATCH POINTS: {gl.LastMatchPoints:N0} PTS  →  CASH EARNED: +${gl.LastCashConverted:N0}  |  +{gl.LastMatchXpEarned} XP{lvlTag}\n" +
                        $"WALLET: ${gl.WalletCash:N0}  •  LEVEL {gl.PlayerLevel} ({gl.CurrentLevelXp}/{gl.NextLevelXp} XP)";
                }
            }
            if (_endPlayAgainLabel != null)
            {
                if (NetworkSessionService.IsOnlineActive)
                    _endPlayAgainLabel.text = NetworkSessionService.IsHostOrServer ? "REMATCH ONLINE" : "WAITING FOR HOST";
                else
                    _endPlayAgainLabel.text = story ? (won ? "NEXT EPISODE" : "RETRY EPISODE") : "DEPLOY AGAIN";
            }
            if (_endRewardAdLabel != null)
                _endRewardAdLabel.text = (StoreManager.Instance != null && StoreManager.Instance.HasVipPass) ? "VIP +$300" : "WATCH AD +$300";

            RefreshLiveEndText();

            if (_milestoneFlash != null)
            {
                Color fc = won ? Palette.Accent : Palette.DangerRed;
                _milestoneFlash.color = new Color(fc.r, fc.g, fc.b, 0.55f);
                StartCoroutine(Ease.Tween(0.18f, t =>
                {
                    if (_milestoneFlash != null)
                        _milestoneFlash.color = new Color(fc.r, fc.g, fc.b, Mathf.Lerp(0.55f, 0f, t));
                }, Ease.OutCubic, true));
            }

            if (_endBannerRect != null)
            {
                _endBannerRect.localScale = Vector3.zero;
                yield return Ease.Tween(0.35f, t =>
                {
                    if (_endBannerRect != null) _endBannerRect.localScale = Vector3.one * t;
                }, Ease.OutBack, true);
            }

            yield return new WaitForSecondsRealtime(0.95f);
            if (GameLoop.Instance != null && GameLoop.Instance.State == GameState.Ended && AdManager.Instance != null && AdManager.Instance.CanShowInterstitial())
                AdManager.Instance.ShowInterstitial();
        }

        private void RefreshLiveEndText()
        {
            if (_endLiveText == null) return;
            if (LiveServiceBridge.Instance != null)
                _endLiveText.text = $"{LiveServiceBridge.Instance.LastSaveStatus}  |  {LiveServiceBridge.Instance.LastRankDisplay}";
            else
                _endLiveText.text = "Offline Session";
        }

        private void RefreshTouchControlsVisibility()
        {
            if (_mobileTouchRoot == null) return;
            bool playing = GameLoop.Instance != null && GameLoop.Instance.State == GameState.Playing;
            bool touchOn = MobileTouchInput.Instance != null && MobileTouchInput.Instance.IsTouchActive;
            bool nonStory = GameLoop.Instance != null && GameLoop.Instance.SelectedMode != GameModeType.StoryCampaign;
            _mobileTouchRoot.SetActive(playing && touchOn);
            if (_touchRallyBtnObj != null) _touchRallyBtnObj.SetActive(playing && touchOn && nonStory);
            if (_desktopRallyBtnObj != null) _desktopRallyBtnObj.SetActive(playing && !touchOn && nonStory);
            PositionOmniModeButton(touchOn);
        }

        private void PositionOmniModeButton(bool touchOn)
        {
            if (_omniModeBtnObj == null) return;
            RectTransform rt = _omniModeBtnObj.GetComponent<RectTransform>();
            if (rt == null) return;
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            if (touchOn)
            {
                // Mobile: cleanly ABOVE TouchScopeBtn (y=496, top=540) & TouchCrouchBtn (y=444), zero overlap with Fire/Reload/Scope!
                rt.anchoredPosition = new Vector2(-216f, 594f);
                rt.sizeDelta = new Vector2(278f, 44f);
                if (_omniModeBtnLabel != null) _omniModeBtnLabel.fontSize = 14;
            }
            else
            {
                // Desktop: cleanly above [Q] CALL ALLIES / [G] FRAG row (y=214)
                rt.anchoredPosition = new Vector2(-206f, 266f);
                rt.sizeDelta = new Vector2(276f, 38f);
                if (_omniModeBtnLabel != null) _omniModeBtnLabel.fontSize = 13;
            }
        }

        private void RefreshTouchModeLabel()
        {
            if (_touchModeLabel == null || MobileTouchInput.Instance == null) return;
            string modeStr = MobileTouchInput.Instance.Mode switch
            {
                TouchControlMode.On => "ON (MOBILE)",
                TouchControlMode.Off => "OFF (DESKTOP)",
                _ => MobileTouchInput.Instance.IsTouchActive ? "AUTO (ON)" : "AUTO (PC)"
            };
            _touchModeLabel.text = $"TOUCH CONTROLS: {modeStr}";
        }

        private void RefreshScoresAndCash()
        {
            if (GameLoop.Instance == null) return;
            GameLoop gl = GameLoop.Instance;

            if (_revivesBadgeBg != null)
                _revivesBadgeBg.SetActive(true);

            if (_revivesBadgeText != null)
            {
                if (NetworkSessionService.IsOnlineActive)
                {
                    _revivesBadgeText.text = "ONLINE: ∞ RESPAWN";
                    _revivesBadgeText.color = Palette.ArmorBlue;
                }
                else if (gl.UsesLimitedRevives)
                {
                    _revivesBadgeText.text = $"REVIVES: {gl.RevivesRemaining} / {GameLoop.MaxRevivesPerMatch}";
                    _revivesBadgeText.color = gl.RevivesRemaining >= 2 ? Palette.HealthGreen : (gl.RevivesRemaining == 1 ? Palette.Accent : Palette.DangerRed);
                }
                else if (gl.SelectedMode == GameModeType.BombDefusal)
                {
                    _revivesBadgeText.text = gl.PlayerTeam == TeamSide.Swat ? "DEFEND C4  (∞)" : "PLANT C4  (∞)";
                    _revivesBadgeText.color = gl.PlayerTeam == TeamSide.Swat ? Palette.ArmorBlue : Palette.DangerRed;
                }
                else
                {
                    _revivesBadgeText.text = $"GOAL: {gl.TargetKills}  (∞)";
                    _revivesBadgeText.color = Palette.Accent;
                }
            }

            if (gl.SelectedMode == GameModeType.StoryCampaign)
            {
                StoryEpisodeDef ep = StoryMissionManager.Instance != null && StoryMissionManager.Instance.ActiveEpisode != null
                    ? StoryMissionManager.Instance.ActiveEpisode
                    : StoryMissionManager.GetEpisode(gl.SelectedStoryEpisode);
                if (_swatScoreText != null)
                {
                    _swatScoreText.text = $"PTS  {gl.MatchScore:N0}";
                    _swatScoreText.color = Palette.HealthGreen;
                }
                if (_hostileScoreText != null)
                {
                    _hostileScoreText.text = ep.isCorridorSectors
                        ? $"{ep.code} • SEC {(StoryMissionManager.Instance != null ? StoryMissionManager.Instance.CurrentSector + 1 : 1)}/4"
                        : $"{ep.code} • {(StoryMissionManager.Instance != null ? StoryMissionManager.Instance.RemainingEnemies : ep.soldiers + ep.zombies)} LEFT";
                    _hostileScoreText.color = Palette.Accent;
                }
                if (_goalLabelText != null)
                    _goalLabelText.text = $"{ep.title}  |  [RMB] SCOPE  [R] RELOAD  [G] FRAG  •  POINTS CONVERT TO $";
            }
            else if (gl.SelectedMode == GameModeType.ZombieSurvival)
            {
                if (_swatScoreText != null)
                {
                    _swatScoreText.text = $"KILLS  {gl.ZombieKills}";
                    _swatScoreText.color = Palette.HealthGreen;
                }
                if (_hostileScoreText != null)
                {
                    _hostileScoreText.text = $"WAVE  {gl.ZombieWave}";
                    _hostileScoreText.color = Palette.ZombieSkin;
                }
                if (_goalLabelText != null)
                    _goalLabelText.text = $"ZOMBIE SURVIVAL  |  [Q] CALL ALLIES  [Z] CRAWL  •  SURVIVE TIMER";
            }
            else if (gl.SelectedMode == GameModeType.BombDefusal)
            {
                if (_swatScoreText != null)
                {
                    _swatScoreText.text = gl.PlayerTeam == TeamSide.Swat ? "SWAT (YOU • DEF)" : "SWAT • DEFUSE";
                    _swatScoreText.color = Palette.ArmorBlue;
                }
                if (_hostileScoreText != null)
                {
                    _hostileScoreText.text = gl.PlayerTeam == TeamSide.Hostile ? "HOSTILE (YOU)" : "HOSTILE • PLANT";
                    _hostileScoreText.color = Palette.DangerRed;
                }
                if (_goalLabelText != null)
                    _goalLabelText.text = $"CENTER BOMB SITE  |  [E] PLANT/DEFUSE  [Q] CALL ALLIES  [Z] CRAWL  •  PTS: {gl.MatchScore:N0}";
            }
            else
            {
                if (_swatScoreText != null)
                {
                    _swatScoreText.text = gl.PlayerTeam == TeamSide.Swat ? $"SWAT (YOU) {gl.SwatScore}" : $"SWAT  {gl.SwatScore}";
                    _swatScoreText.color = Palette.ArmorBlue;
                }
                if (_hostileScoreText != null)
                {
                    _hostileScoreText.text = gl.PlayerTeam == TeamSide.Hostile ? $"{gl.HostileScore}  (YOU) HOSTILE" : $"{gl.HostileScore}  HOSTILE";
                    _hostileScoreText.color = Palette.DangerRed;
                }
                if (_goalLabelText != null)
                    _goalLabelText.text = $"FIRST TO {gl.TargetKills} KILLS  |  [Q] CALL ALLIES  [Z] CRAWL  [RMB] SCOPE";
            }

            if (_killsBadgeText != null) _killsBadgeText.text = $"KILLS: {gl.PlayerKills}";
        }

        private void RefreshVitals()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.Player == null) return;
            PlayerFPSController p = GameLoop.Instance.Player;
            if (_healthText != null)
            {
                _healthText.text = p.Health.ToString();
                _healthText.color = p.Health <= 30 ? Palette.DangerRed : Palette.TextLight;
            }
            if (_armorText != null) _armorText.text = p.Armor.ToString();

            float targetHp = (float)p.Health / Mathf.Max(1, p.MaxHealth);
            float targetArm = (float)p.Armor / Mathf.Max(1, p.MaxArmor);

            if (_healthFill != null)
            {
                _healthFill.color = p.Health <= 30 ? Palette.DangerRed : Palette.HealthGreen;
                if (_hpTween != null) StopCoroutine(_hpTween);
                float startHp = _healthFill.fillAmount;
                _hpTween = StartCoroutine(Ease.Tween(0.25f, t => _healthFill.fillAmount = Mathf.Lerp(startHp, targetHp, t), Ease.OutCubic, false));
            }
            if (_armorFill != null)
            {
                if (_armorTween != null) StopCoroutine(_armorTween);
                float startArm = _armorFill.fillAmount;
                _armorTween = StartCoroutine(Ease.Tween(0.25f, t => _armorFill.fillAmount = Mathf.Lerp(startArm, targetArm, t), Ease.OutCubic, false));
            }
        }

        private void RefreshDeathOverlay()
        {
            if (_deathOverlayRoot == null || GameLoop.Instance == null || GameLoop.Instance.Player == null) return;
            bool dead = GameLoop.Instance.Player.IsDead;
            _deathOverlayRoot.SetActive(dead);
            if (dead && _deathAdReviveBtn != null)
            {
                bool showAdRevive = GameLoop.Instance.UsesLimitedRevives;
                _deathAdReviveBtn.gameObject.SetActive(showAdRevive);
                if (showAdRevive)
                {
                    var adTxt = _deathAdReviveBtn.GetComponentInChildren<TMP_Text>();
                    if (adTxt != null)
                        adTxt.text = GameLoop.Instance.RevivesRemaining > 0
                            ? "WATCH AD  —  INSTANT REVIVE"
                            : "WATCH AD  —  LAST CHANCE (+1 REVIVE)";
                }
            }
        }

        private void RefreshWeaponHud()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.Player == null || GameLoop.Instance.Player.Arsenal == null) return;
            WeaponArsenal ars = GameLoop.Instance.Player.Arsenal;
            WeaponConfig w = ars.ActiveWeapon;
            if (w == null) return;

            if (_weaponNameText != null)
                _weaponNameText.text = ars.IsReloading ? $"{w.displayName}  [RELOADING]" : $"[{ars.ActiveSlot + 1}]  {w.displayName}";

            if (_ammoText != null)
            {
                if (w.magSize <= 0)
                {
                    _ammoText.text = "MELEE";
                    _ammoText.color = Palette.Accent;
                }
                else
                {
                    _ammoText.text = $"{ars.CurrentMag} / {ars.CurrentReserve}";
                    _ammoText.color = (ars.CurrentMag == 0) ? Palette.DangerRed : Palette.Accent;
                }
            }

            if (_touchScopeBtnObj != null)
                _touchScopeBtnObj.SetActive(w.zoomFov > 0f);

            if (_grenadeBadgeText != null)
                _grenadeBadgeText.text = ars.GrenadeCount.ToString();
            if (_hudGrenadeText != null)
            {
                GrenadeType gt = GameLoop.Instance != null ? GameLoop.Instance.SelectedGrenadeType : GrenadeType.Frag;
                string gLbl = FragGrenade.GetSpec(gt).shortLabel;
                _hudGrenadeText.text = $"[G] {gLbl} x{ars.GrenadeCount}";
            }
            if (_omniModeBtnObj != null)
            {
                bool isOmni = w.id == "hybrid_sniper_ar";
                if (_omniModeBtnObj.activeSelf != isOmni) _omniModeBtnObj.SetActive(isOmni);
                if (isOmni)
                {
                    bool touchOn = _mobileTouchRoot != null
                        ? _mobileTouchRoot.activeSelf
                        : (MobileTouchInput.Instance != null && MobileTouchInput.Instance.IsTouchActive);
                    PositionOmniModeButton(touchOn);
                    if (_omniModeBtnLabel != null)
                    {
                        _omniModeBtnLabel.text = ars.IsHybridLockedSniper ? "[V] MODE: HEAVY BOLT" : "[V] MODE: AUTO-SNIPER";
                        _omniModeBtnLabel.color = ars.IsHybridLockedSniper ? Palette.Accent : Palette.HealthGreen;
                    }
                    if (_omniModeBtnImg != null)
                    {
                        _omniModeBtnImg.color = ars.IsHybridLockedSniper
                            ? new Color(0.28f, 0.20f, 0.05f, 0.90f)
                            : new Color(0.06f, 0.20f, 0.14f, 0.90f);
                    }
                }
            }
        }

        private void OnOutOfAmmoAttempted()
        {
            ShowFloatingPopup("OUT OF AMMO! SWITCH [2]/[3] OR FIND AMMO", Palette.DangerRed);
        }

        private void OnKillLogged(KillFeedEntry entry)
        {
            if (_killFeedText == null || GameLoop.Instance == null) return;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            List<KillFeedEntry> list = GameLoop.Instance.KillFeed;
            for (int i = 0; i < list.Count; i++)
            {
                KillFeedEntry k = list[i];
                string hs = k.headshot ? " [HS]" : "";
                sb.AppendLine($"{k.killer}  [{k.weapon}{hs}]  {k.victim}");
            }
            _killFeedText.text = sb.ToString();
        }

        private void TriggerHitmarker(bool headshot)
        {
            if (_hitmarkerRoot == null) return;
            if (_hitmarkerRoutine != null) StopCoroutine(_hitmarkerRoutine);
            _hitmarkerRoutine = StartCoroutine(HitmarkerRoutine(headshot));
        }

        private IEnumerator HitmarkerRoutine(bool headshot)
        {
            Color col = headshot ? Palette.Accent : Palette.TextLight;
            for (int i = 0; i < _hitmarkerBars.Length; i++)
                _hitmarkerBars[i].color = col;
            _hitmarkerRoot.SetActive(true);
            yield return new WaitForSeconds(0.14f);
            _hitmarkerRoot.SetActive(false);
        }

        private void TriggerDamageFlash()
        {
            if (_damageVignette == null) return;
            if (_damageFlashRoutine != null) StopCoroutine(_damageFlashRoutine);
            _damageFlashRoutine = StartCoroutine(Ease.Tween(0.30f, t =>
            {
                Color c = Palette.DangerRed;
                c.a = Mathf.Lerp(0.26f, 0f, t);
                _damageVignette.color = c;
            }, Ease.OutCubic, false));
        }

        private void TriggerDirectionalDamage(Vector3 sourceWorldPos)
        {
            if (sourceWorldPos == default) return;
            _dirDamageWorldPos = sourceWorldPos;
            _dirDamageTimer = 1.05f;
        }

        private void UpdateDirectionalDamageArc(PlayerFPSController player)
        {
            if (_dirDamageRoot == null || _dirDamageImg == null) return;
            if (_dirDamageTimer <= 0f || player == null || player.IsDead)
            {
                if (_dirDamageRoot.gameObject.activeSelf) _dirDamageRoot.gameObject.SetActive(false);
                return;
            }
            _dirDamageTimer = Mathf.Max(0f, _dirDamageTimer - Time.deltaTime);
            if (!_dirDamageRoot.gameObject.activeSelf) _dirDamageRoot.gameObject.SetActive(true);

            Vector3 flatToSrc = _dirDamageWorldPos - player.transform.position;
            flatToSrc.y = 0f;
            float angleDeg = flatToSrc.sqrMagnitude > 0.01f
                ? Vector3.SignedAngle(player.transform.forward, flatToSrc.normalized, Vector3.up)
                : 0f;
            _dirDamageRoot.localRotation = Quaternion.Euler(0f, 0f, -angleDeg);
            Color c = Palette.DangerRed;
            c.a = Mathf.Clamp01(_dirDamageTimer) * 0.85f;
            _dirDamageImg.color = c;
        }

        private void ShowFloatingPopup(string msg, Color col)
        {
            if (_floatingPopupText == null || _floatingPopupRect == null) return;
            if (_popupRoutine != null) StopCoroutine(_popupRoutine);
            _popupRoutine = StartCoroutine(PopupRoutine(msg, col));
        }

        private IEnumerator PopupRoutine(string msg, Color col)
        {
            _floatingPopupText.gameObject.SetActive(true);
            _floatingPopupText.text = msg;
            _floatingPopupRect.anchoredPosition = new Vector2(0f, 110f);
            yield return Ease.Tween(0.95f, t =>
            {
                _floatingPopupRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(110f, 165f, t));
                _floatingPopupText.color = new Color(col.r, col.g, col.b, Mathf.Lerp(1f, 0f, t));
            }, Ease.OutCubic, true);
            _floatingPopupText.gameObject.SetActive(false);
        }

        private void EnsureEventSystem()
        {
            EventSystem es = FindFirstObjectByType<EventSystem>();
            InputSystemUIInputModule uiMod = null;
            if (es == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                es = esObj.AddComponent<EventSystem>();
                uiMod = esObj.AddComponent<InputSystemUIInputModule>();
            }
            else
            {
                uiMod = es.GetComponent<InputSystemUIInputModule>();
                if (uiMod == null)
                {
                    var old = es.GetComponent<StandaloneInputModule>();
                    if (old != null) Destroy(old);
                    uiMod = es.gameObject.AddComponent<InputSystemUIInputModule>();
                }
            }
            if (uiMod != null)
            {
                if (uiMod.actionsAsset == null)
                    uiMod.AssignDefaultActions();
                uiMod.pointerBehavior = UIPointerBehavior.AllPointersAsIs;
            }
        }

        private void BuildCanvasHierarchy()
        {
            GameObject cObj = new GameObject("TacticalCanvas");
            _canvas = cObj.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;

            var scaler = cObj.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            cObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            RectTransform root = cObj.GetComponent<RectTransform>();

            _damageVignette = CreatePanel(root, "DamageVignette", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(Palette.DangerRed.r, Palette.DangerRed.g, Palette.DangerRed.b, 0f));
            _damageVignette.raycastTarget = false;

            BuildTitleScreen(root);
            BuildCombatHud(root);
            BuildPauseMenu(root);
            BuildEndScreen(root);
            BuildAdOverlay(root);
            BuildVipModalOverlay(root);
            BuildStoryBriefingOverlay(root);

            var fadeImg = CreatePanel(root, "TransitionFade", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Palette.Shadow);
            fadeImg.raycastTarget = false;
            _fadeOverlay = fadeImg.gameObject.AddComponent<CanvasGroup>();
            _fadeOverlay.alpha = 0f;
            _fadeOverlay.blocksRaycasts = false;
        }

        // =========================================================================================
        //  MODERN 3-TAB CAROUSEL LOBBY (PLAY / WEAPONS CAROUSEL / MAPS & STORY CAROUSEL)
        // =========================================================================================

        private void BuildTitleScreen(RectTransform root)
        {
            _titlePanel = new GameObject("TitleScreen");
            RectTransform rt = _titlePanel.AddComponent<RectTransform>();
            rt.SetParent(root, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            // Main frosted glass tactical hub shell (1680 x 940)
            var shell = CreatePanel(rt, "TitleLobbyCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1680f, 940f), new Color(0.05f, 0.07f, 0.10f, 0.93f));
            CreatePanel(shell.rectTransform, "TopAccentLine", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 4f), Palette.Accent).raycastTarget = false;
            CreatePanel(shell.rectTransform, "BotAccentLine", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 2f), new Vector2(0f, 4f), Palette.Accent).raycastTarget = false;

            // TOP HEADER BAR
            var hdr = CreatePanel(shell.rectTransform, "HeaderBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(1620f, 88f), new Color(0.08f, 0.11f, 0.16f, 0.96f));
            TMP_Text logo = CreateText(hdr.rectTransform, "GameTitle", "STRIKE ZONE", 38, Palette.Accent, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(logo.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(170f, 10f), new Vector2(300f, 44f));
            TMP_Text subLogo = CreateText(hdr.rectTransform, "Subtitle", "PROJECT OMEGA • TACTICAL OPS", 12, Palette.TextMuted, TextAlignmentOptions.Left, FontStyles.Bold);
            subLogo.characterSpacing = 2.0f;
            SetRect(subLogo.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(170f, -22f), new Vector2(300f, 20f));

            // 5 Navigation Tabs cleanly fitted between Title and Update/Wallet cluster
            _tabPlayBtn = CreateButton(hdr.rectTransform, "TabPlayBtn", "PLAY", new Vector2(-432f, 0f), new Vector2(114f, 52f), () => { AudioManager.Instance?.PlayUiClick(); SwitchLobbyTab(0); });
            _tabWeaponsBtn = CreateButton(hdr.rectTransform, "TabWeaponsBtn", "ARMORY", new Vector2(-312f, 0f), new Vector2(114f, 52f), () => { AudioManager.Instance?.PlayUiClick(); SwitchLobbyTab(1); });
            _tabMapsBtn = CreateButton(hdr.rectTransform, "TabMapsBtn", "MAPS", new Vector2(-192f, 0f), new Vector2(114f, 52f), () => { AudioManager.Instance?.PlayUiClick(); SwitchLobbyTab(2); });
            _tabOnlineBtn = CreateButton(hdr.rectTransform, "TabOnlineBtn", "ONLINE", new Vector2(-72f, 0f), new Vector2(114f, 52f), () => { AudioManager.Instance?.PlayUiClick(); SwitchLobbyTab(3); });
            _tabProfileBtn = CreateButton(hdr.rectTransform, "TabProfileBtn", "STATS", new Vector2(48f, 0f), new Vector2(114f, 52f), () => { AudioManager.Instance?.PlayUiClick(); SwitchLobbyTab(4); });
            SetTabFontSize(_tabPlayBtn, 13);
            SetTabFontSize(_tabWeaponsBtn, 13);
            SetTabFontSize(_tabMapsBtn, 13);
            SetTabFontSize(_tabOnlineBtn, 13);
            SetTabFontSize(_tabProfileBtn, 13);

            // Live GitHub Update Checker Button right on the main lobby header!
            _updateCheckBtn = CreateAnchoredButton(hdr.rectTransform, "UpdateCheckBtn", $"UPDATES ({CurrentAppVersionTag})", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-584f, 0f), new Vector2(174f, 48f), OnUpdateCheckClicked);
            SetButtonAccentColor(_updateCheckBtn, new Color(0.14f, 0.22f, 0.30f, 0.96f), Palette.TextLight);
            _updateCheckLabel = _updateCheckBtn.GetComponentInChildren<TMP_Text>();
            if (_updateCheckLabel != null) _updateCheckLabel.fontSize = 12;
            StartCoroutine(CheckForAppUpdateCoroutine(silent: true));

            // Wallet Pill + Free Ad Cash + VIP Button on Right Header
            var walletBg = CreatePanel(hdr.rectTransform, "WalletPill", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-375f, 0f), new Vector2(210f, 48f), new Color(0.11f, 0.22f, 0.17f, 0.96f));
            _lobbyWalletText = CreateText(walletBg.rectTransform, "WalletTxt", "WALLET: $0", 18, Palette.HealthGreen, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_lobbyWalletText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var lobbyAdBtn = CreateAnchoredButton(hdr.rectTransform, "LobbyAdBtn", "+$300 AD", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-214f, 0f), new Vector2(96f, 48f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                AdManager.EnsureExists().ShowRewarded("+$300 WALLET CASH", () =>
                {
                    GameLoop.Instance?.AddWalletCash(300, "+$300 WALLET CASH!");
                    RefreshTitleLobbyVisuals();
                });
            });
            SetButtonAccentColor(lobbyAdBtn, new Color(0.18f, 0.30f, 0.48f, 1f), Palette.TextLight);

            _lobbyVipBtn = CreateAnchoredButton(hdr.rectTransform, "LobbyVipBtn", "VIP $1.99", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-84f, 0f), new Vector2(142f, 48f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                StoreManager.EnsureExists().RequestPurchaseVip();
            });
            SetButtonAccentColor(_lobbyVipBtn, Palette.Accent, Palette.Shadow);
            _lobbyVipBtnLabel = _lobbyVipBtn.GetComponentInChildren<TMP_Text>();
            if (_lobbyVipBtnLabel != null) _lobbyVipBtnLabel.fontSize = 15;

            BuildLobbyPlayPage(shell.rectTransform);
            BuildLobbyWeaponsCarouselPage(shell.rectTransform);
            BuildLobbyMapsCarouselPage(shell.rectTransform);
            BuildLobbyOnlinePage(shell.rectTransform);
            BuildLobbyProfilePage(shell.rectTransform);

            // BOTTOM BAR: MAIN DEPLOY BUTTON & ARABIC CREDIT
            var botBar = CreatePanel(shell.rectTransform, "BottomBar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(1620f, 82f), new Color(0.07f, 0.10f, 0.14f, 0.95f));
            _bottomPlayBtn = CreateButton(botBar.rectTransform, "StartMatchBtn", "DEPLOY  —  START MISSION", new Vector2(0f, 6f), new Vector2(560f, 60f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                if (NetworkSessionService.Instance != null && NetworkSessionService.Instance.IsInRoom)
                {
                    if (NetworkSessionService.IsHostOrServer)
                    {
                        NetworkSessionService.Instance.OnlineMode = _onlineMode;
                        NetworkSessionService.Instance.OnlineMapIndex = _onlineMapIdx;
                        NetworkSessionService.Instance.OnlinePreferredSide = _onlineSide;
                        NetworkSessionService.Instance.OnlineBotCount = _onlineBotCount;
                        NetworkSessionService.Instance.OnlineZombieAllies = _onlineZombieAllies;
                        NetworkSessionService.Instance.OnlineDurationSeconds = _draftDuration;
                        NetworkSessionService.Instance.LaunchOnlineMatch();
                    }
                    return;
                }
                GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty);
                GameLoop.Instance?.BeginMatchFromLobby();
            });
            SetButtonAccentColor(_bottomPlayBtn, Palette.HealthGreen, Palette.Shadow);
            _titlePromptText = _bottomPlayBtn.GetComponentInChildren<TMP_Text>();
            if (_titlePromptText != null) _titlePromptText.fontSize = 23;

            CreateArabicCredit(botBar.rectTransform, new Vector2(580f, 4f), 20);
        }

        private void BuildLobbyPlayPage(RectTransform shellRt)
        {
            _lobbyPagePlay = new GameObject("LobbyPagePlay");
            RectTransform rt = _lobbyPagePlay.AddComponent<RectTransform>();
            rt.SetParent(shellRt, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -6f);
            rt.sizeDelta = new Vector2(1600f, 700f);

            // LEFT PANEL: Mode, Side, Difficulty, Timer
            var leftCard = CreatePanel(rt, "PlayLeftPanel", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(375f, 0f), new Vector2(720f, 660f), new Color(0.08f, 0.11f, 0.15f, 0.95f));
            CreatePanel(leftCard.rectTransform, "LeftBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 3f), Palette.Accent).raycastTarget = false;

            TMP_Text mHdr = CreateText(leftCard.rectTransform, "MHdr", "SELECT OPERATION MODE", 18, Palette.Accent, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(mHdr.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(650f, 26f));

            _modeStoryBtn = CreateButton(leftCard.rectTransform, "ModeStoryBtn", "STORY CAMPAIGN (15 EP)", new Vector2(0f, 246f), new Vector2(650f, 48f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                _draftMode = GameModeType.StoryCampaign;
                _mapCarouselIndex = GameLoop.Instance != null ? GameLoop.Instance.SelectedStoryEpisode : 0;
                GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty);
            });
            _modeTdmBtn = CreateButton(leftCard.rectTransform, "ModeTdmBtn", "TEAM MATCH", new Vector2(-220f, 184f), new Vector2(206f, 48f), () =>
            {
                if (GameLoop.Instance != null && !GameLoop.Instance.AreSkirmishModesUnlocked)
                {
                    AudioManager.Instance?.PlayDryFire();
                    FlashPlayLockHint("أنهِ الحلقة الأولى من القصة أولاً لفتح هذا الطور!");
                    return;
                }
                AudioManager.Instance?.PlayUiClick();
                _draftMode = GameModeType.TeamDeathmatch;
                _mapCarouselIndex = _draftMap;
                GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty);
            });
            _modeTdmLbl = _modeTdmBtn.GetComponentInChildren<TMP_Text>();
            SetTabFontSize(_modeTdmBtn, 14);

            _modeBombBtn = CreateButton(leftCard.rectTransform, "ModeBombBtn", "BOMB PLANT", new Vector2(0f, 184f), new Vector2(216f, 48f), () =>
            {
                if (GameLoop.Instance != null && !GameLoop.Instance.AreSkirmishModesUnlocked)
                {
                    AudioManager.Instance?.PlayDryFire();
                    FlashPlayLockHint("أنهِ الحلقة الأولى من القصة أولاً لفتح هذا الطور!");
                    return;
                }
                AudioManager.Instance?.PlayUiClick();
                _draftMode = GameModeType.BombDefusal;
                _mapCarouselIndex = _draftMap;
                GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty);
            });
            _modeBombLbl = _modeBombBtn.GetComponentInChildren<TMP_Text>();
            SetTabFontSize(_modeBombBtn, 14);

            _modeZombieBtn = CreateButton(leftCard.rectTransform, "ModeZombieBtn", "ZOMBIE SURVIVAL", new Vector2(220f, 184f), new Vector2(206f, 48f), () =>
            {
                if (GameLoop.Instance != null && !GameLoop.Instance.AreSkirmishModesUnlocked)
                {
                    AudioManager.Instance?.PlayDryFire();
                    FlashPlayLockHint("أنهِ الحلقة الأولى من القصة أولاً لفتح هذا الطور!");
                    return;
                }
                AudioManager.Instance?.PlayUiClick();
                _draftMode = GameModeType.ZombieSurvival;
                _mapCarouselIndex = _draftMap;
                GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty);
            });
            _modeZombieLbl = _modeZombieBtn.GetComponentInChildren<TMP_Text>();
            SetTabFontSize(_modeZombieBtn, 14);

            _playLockHintAr = CreateArabicText(leftCard.rectTransform, "PlayLockHintAr", 17, Palette.Accent, TextAnchor.MiddleCenter);
            SetRect(_playLockHintAr.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 136f), new Vector2(650f, 28f));

            // Difficulty
            TMP_Text dHdr = CreateText(leftCard.rectTransform, "DHdr", "DIFFICULTY", 15, Palette.TextLight, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(dHdr.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 98f), new Vector2(650f, 22f));
            string[] diffNames = { "EASY", "MEDIUM", "HARD" };
            for (int i = 0; i < 3; i++)
            {
                int dIdx = i;
                var db = CreateButton(leftCard.rectTransform, $"DiffBtn_{i}", diffNames[i], new Vector2(-220f + i * 220f, 64f), new Vector2(204f, 40f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _draftDifficulty = dIdx;
                    GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty);
                });
                _diffBtnImgs[i] = db.GetComponent<UnityEngine.UI.Image>();
                SetTabFontSize(db, 15);
            }

            // Timer
            TMP_Text tHdr = CreateText(leftCard.rectTransform, "THdr", "MATCH TIMER", 15, Palette.TextLight, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(tHdr.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(650f, 22f));
            string[] timeNames = { "2 MIN", "3 MIN", "5 MIN", "8 MIN" };
            for (int i = 0; i < 4; i++)
            {
                float dur = _timerOptions[i];
                var tb = CreateButton(leftCard.rectTransform, $"TimerBtn_{i}", timeNames[i], new Vector2(-246f + i * 164f, -12f), new Vector2(150f, 38f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _draftDuration = dur;
                    GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty);
                });
                _timerBtnImgs[i] = tb.GetComponent<UnityEngine.UI.Image>();
                SetTabFontSize(tb, 15);
            }

            // Squad Size / Zombie Allies & Horde Count Row (shown for all Skirmish modes!)
            _squadCountRowObj = new GameObject("SquadCountRow");
            RectTransform sqRt = _squadCountRowObj.AddComponent<RectTransform>();
            sqRt.SetParent(leftCard.rectTransform, false);
            sqRt.anchoredPosition = new Vector2(0f, -82f);
            sqRt.sizeDelta = new Vector2(660f, 76f);

            _teamSizeRowObj = new GameObject("TeamSizeSubRow");
            RectTransform tsRt = _teamSizeRowObj.AddComponent<RectTransform>();
            tsRt.SetParent(sqRt, false);
            tsRt.anchorMin = Vector2.zero; tsRt.anchorMax = Vector2.one;
            tsRt.offsetMin = Vector2.zero; tsRt.offsetMax = Vector2.zero;
            TMP_Text sqHdr = CreateText(tsRt, "SqHdr", "PLAYERS PER TEAM (YOU + ALLY BOTS vs ENEMIES)", 14, Palette.Accent, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(sqHdr.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(650f, 22f));
            for (int i = 0; i < 5; i++)
            {
                int perTeam = i + 1;
                var sb = CreateButton(tsRt, $"TeamSize_{perTeam}", $"{perTeam}v{perTeam}", new Vector2(-260f + i * 130f, -14f), new Vector2(120f, 38f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    if (GameLoop.Instance != null)
                        GameLoop.Instance.SetSkirmishCounts(perTeam, GameLoop.Instance.SelectedZombieAllies, GameLoop.Instance.SelectedZombieEnemies);
                });
                _teamSizeBtnImgs[i] = sb.GetComponent<UnityEngine.UI.Image>();
                SetTabFontSize(sb, 15);
            }

            _zombieCountRowObj = new GameObject("ZombieCountSubRow");
            RectTransform zcRt = _zombieCountRowObj.AddComponent<RectTransform>();
            zcRt.SetParent(sqRt, false);
            zcRt.anchorMin = Vector2.zero; zcRt.anchorMax = Vector2.one;
            zcRt.offsetMin = Vector2.zero; zcRt.offsetMax = Vector2.zero;
            TMP_Text zAllyHdr = CreateText(zcRt, "ZAllyHdr", "ALLIED BOTS HELPING YOU (0..3)        ZOMBIE HORDE COUNT", 14, Palette.HealthGreen, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(zAllyHdr.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(650f, 22f));
            for (int a = 0; a < 4; a++)
            {
                int allies = a;
                var ab = CreateButton(zcRt, $"ZAllyBtn_{a}", $"{a}", new Vector2(-290f + a * 68f, -14f), new Vector2(60f, 38f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    if (GameLoop.Instance != null)
                        GameLoop.Instance.SetSkirmishCounts(GameLoop.Instance.SelectedPlayersPerTeam, allies, GameLoop.Instance.SelectedZombieEnemies);
                });
                _zombieAllyBtnImgs[a] = ab.GetComponent<UnityEngine.UI.Image>();
                SetTabFontSize(ab, 15);
            }
            var zMinus = CreateButton(zcRt, "ZEnMinus", "-", new Vector2(56f, -14f), new Vector2(58f, 38f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                if (GameLoop.Instance != null)
                    GameLoop.Instance.SetSkirmishCounts(GameLoop.Instance.SelectedPlayersPerTeam, GameLoop.Instance.SelectedZombieAllies, GameLoop.Instance.SelectedZombieEnemies - 1);
            });
            _zombieEnemyValText = CreateText(zcRt, "ZEnVal", "7 ZOMBIES", 15, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_zombieEnemyValText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(166f, -14f), new Vector2(142f, 36f));
            var zPlus = CreateButton(zcRt, "ZEnPlus", "+", new Vector2(276f, -14f), new Vector2(58f, 38f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                if (GameLoop.Instance != null)
                    GameLoop.Instance.SetSkirmishCounts(GameLoop.Instance.SelectedPlayersPerTeam, GameLoop.Instance.SelectedZombieAllies, GameLoop.Instance.SelectedZombieEnemies + 1);
            });
            SetButtonAccentColor(zMinus, Palette.PanelMid, Palette.TextLight);
            SetButtonAccentColor(zPlus, Palette.PanelMid, Palette.TextLight);

            // Side Selector (shown for TDM & Bomb Defusal)
            _sideRowObj = new GameObject("SideRow");
            RectTransform sideRt = _sideRowObj.AddComponent<RectTransform>();
            sideRt.SetParent(leftCard.rectTransform, false);
            sideRt.anchoredPosition = new Vector2(0f, -172f);
            sideRt.sizeDelta = new Vector2(660f, 76f);
            TMP_Text sHdr = CreateText(sideRt, "SHdr", "FACTION SIDE (POLICE DEFUSE / HOSTILE PLANT)", 14, Palette.TextLight, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(sHdr.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(650f, 22f));
            var swatBtn = CreateButton(sideRt, "SideSwatBtn", "SWAT POLICE (BLUE)", new Vector2(-166f, -14f), new Vector2(318f, 40f), () => { AudioManager.Instance?.PlayUiClick(); _draftSide = TeamSide.Swat; GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty); });
            var hostBtn = CreateButton(sideRt, "SideHostileBtn", "HOSTILE (RED)", new Vector2(166f, -14f), new Vector2(318f, 40f), () => { AudioManager.Instance?.PlayUiClick(); _draftSide = TeamSide.Hostile; GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty); });
            _sideSwatBtnImg = swatBtn.GetComponent<UnityEngine.UI.Image>();
            _sideHostileBtnImg = hostBtn.GetComponent<UnityEngine.UI.Image>();
            SetTabFontSize(swatBtn, 15);
            SetTabFontSize(hostBtn, 15);

            // Active Loadout Quick Bar inside Left Panel bottom
            _playLoadoutText = CreateText(leftCard.rectTransform, "PlayLoadoutTxt", "", 15, Palette.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_playLoadoutText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(660f, 38f));

            // RIGHT PANEL: Active Episode / Arena Visual Briefing + Shortcuts to Carousels
            var rightCard = CreatePanel(rt, "PlayRightPanel", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-425f, 0f), new Vector2(820f, 660f), new Color(0.08f, 0.11f, 0.15f, 0.95f));
            CreatePanel(rightCard.rectTransform, "RightBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 3f), Palette.HealthGreen).raycastTarget = false;

            _playPreviewImg = CreateSpriteImg(rightCard.rectTransform, "PlayPreviewImg", _whiteSprite, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(760f, 300f), Color.white);
            _playPreviewImg.preserveAspect = false;
            var tagPill = CreatePanel(rightCard.rectTransform, "TagPill", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(218f, -44f), new Vector2(376f, 34f), new Color(0.04f, 0.06f, 0.09f, 0.88f));
            _playPreviewTagText = CreateText(tagPill.rectTransform, "PlayPreviewTag", "EP 01  •  STORY", 15, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_playPreviewTagText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            _playStageTitleAr = CreateArabicText(rightCard.rectTransform, "PlayStageTitleAr", 30, Palette.Accent, TextAnchor.MiddleCenter);
            SetRect(_playStageTitleAr.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -26f), new Vector2(760f, 44f));

            _playStageDescAr = CreateArabicText(rightCard.rectTransform, "PlayStageDescAr", 20, Palette.TextLight, TextAnchor.UpperCenter, FontStyle.Normal);
            SetRect(_playStageDescAr.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -124f), new Vector2(740f, 140f));

            var goWepBtn = CreateButton(rightCard.rectTransform, "GoWeaponsCarBtn", "ARMORY CAROUSEL  ›", new Vector2(-190f, -265f), new Vector2(350f, 54f), () => { AudioManager.Instance?.PlayUiClick(); SwitchLobbyTab(1); });
            SetButtonAccentColor(goWepBtn, Palette.CharacterPrimary, Palette.TextLight);

            var goMapBtn = CreateButton(rightCard.rectTransform, "GoMapsCarBtn", "STAGES & STORY CAROUSEL  ›", new Vector2(190f, -265f), new Vector2(350f, 54f), () => { AudioManager.Instance?.PlayUiClick(); SwitchLobbyTab(2); });
            SetButtonAccentColor(goMapBtn, Palette.CharacterPrimary, Palette.TextLight);
        }

        private void BuildLobbyWeaponsCarouselPage(RectTransform shellRt)
        {
            _lobbyPageWeapons = new GameObject("LobbyPageWeapons");
            RectTransform rt = _lobbyPageWeapons.AddComponent<RectTransform>();
            rt.SetParent(shellRt, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -6f);
            rt.sizeDelta = new Vector2(1600f, 700f);

            var card = CreatePanel(rt, "WeaponShowcaseCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 38f), new Vector2(1380f, 488f), new Color(0.08f, 0.11f, 0.16f, 0.96f));
            CreatePanel(card.rectTransform, "WepTopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 4f), Palette.Accent).raycastTarget = false;

            // Top Armory 4-Sub-Tab Toggle: WEAPONS / GRENADES & ARMOR / WEAPON SKINS / PLAYER SKINS
            _armoryCatWeaponsBtn = CreateButton(rt, "ArmoryCatWeapons", $"WEAPONS ({MenuWeapons.Length})", new Vector2(-498f, 314f), new Vector2(318f, 42f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                _armoryCategory = 0;
                RefreshWeaponCarouselVisuals();
            });
            _armoryCatGrenadesBtn = CreateButton(rt, "ArmoryCatGrenades", "GRENADES & ARMOR (5)", new Vector2(-166f, 314f), new Vector2(318f, 42f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                _armoryCategory = 1;
                RefreshWeaponCarouselVisuals();
            });
            _armoryCatSkinsBtn = CreateButton(rt, "ArmoryCatSkins", "WEAPON SKINS (6)", new Vector2(166f, 314f), new Vector2(318f, 42f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                _armoryCategory = 2;
                RefreshWeaponCarouselVisuals();
            });
            _armoryCatPlayerSkinsBtn = CreateButton(rt, "ArmoryCatPlayerSkins", "PLAYER SKINS (6)", new Vector2(498f, 314f), new Vector2(318f, 42f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                _armoryCategory = 3;
                RefreshWeaponCarouselVisuals();
            });
            SetTabFontSize(_armoryCatWeaponsBtn, 14);
            SetTabFontSize(_armoryCatGrenadesBtn, 14);
            SetTabFontSize(_armoryCatSkinsBtn, 14);
            SetTabFontSize(_armoryCatPlayerSkinsBtn, 14);

            // Left / Right Carousel Arrows
            var prevBtn = CreateButton(rt, "WepPrevBtn", "<", new Vector2(-745f, 38f), new Vector2(80f, 150f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                if (_armoryCategory == 1)
                    _grenadeCarouselIndex = (_grenadeCarouselIndex - 1 + MenuGrenades.Length) % MenuGrenades.Length;
                else if (_armoryCategory == 2)
                    _skinCarouselIndex = (_skinCarouselIndex - 1 + WeaponSkinCatalog.Skins.Length) % WeaponSkinCatalog.Skins.Length;
                else if (_armoryCategory == 3)
                    _playerSkinCarouselIndex = (_playerSkinCarouselIndex - 1 + PlayerSkinCatalog.Skins.Length) % PlayerSkinCatalog.Skins.Length;
                else
                    _weaponCarouselIndex = (_weaponCarouselIndex - 1 + MenuWeapons.Length) % MenuWeapons.Length;
                RefreshWeaponCarouselVisuals();
            });
            prevBtn.GetComponentInChildren<TMP_Text>().fontSize = 42;
            SetButtonAccentColor(prevBtn, new Color(0.14f, 0.19f, 0.27f, 0.95f), Palette.Accent);

            var nextBtn = CreateButton(rt, "WepNextBtn", ">", new Vector2(745f, 38f), new Vector2(80f, 150f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                if (_armoryCategory == 1)
                    _grenadeCarouselIndex = (_grenadeCarouselIndex + 1) % MenuGrenades.Length;
                else if (_armoryCategory == 2)
                    _skinCarouselIndex = (_skinCarouselIndex + 1) % WeaponSkinCatalog.Skins.Length;
                else if (_armoryCategory == 3)
                    _playerSkinCarouselIndex = (_playerSkinCarouselIndex + 1) % PlayerSkinCatalog.Skins.Length;
                else
                    _weaponCarouselIndex = (_weaponCarouselIndex + 1) % MenuWeapons.Length;
                RefreshWeaponCarouselVisuals();
            });
            nextBtn.GetComponentInChildren<TMP_Text>().fontSize = 42;
            SetButtonAccentColor(nextBtn, new Color(0.14f, 0.19f, 0.27f, 0.95f), Palette.Accent);

            // Showcase Left: 3D Studio Weapon / Grenade Render + Price Pill
            var pedestal = CreatePanel(card.rectTransform, "WepPedestal", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(340f, 8f), new Vector2(610f, 392f), new Color(0.05f, 0.07f, 0.10f, 0.95f));
            _wepCarImg = CreateSpriteImg(pedestal.rectTransform, "WepCarImg", _whiteSprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(540f, 300f), Color.white);
            _wepCarImg.preserveAspect = true;
            _wepCarImg.raycastTarget = false;

            _wepCarPriceBadgeBg = CreatePanel(pedestal.rectTransform, "PriceBadge", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(340f, 40f), Palette.Accent);
            _wepCarPriceBadgeText = CreateText(_wepCarPriceBadgeBg.rectTransform, "PriceBadgeTxt", "$0  —  UNLOCKED", 18, Palette.Shadow, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_wepCarPriceBadgeText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Showcase Right: Title, Category, Arabic Desc, 4 Visual Stat Bars & BUY/EQUIP Button
            _wepCarCatText = CreateText(card.rectTransform, "WepCarCat", "PRIMARY RIFLE", 14, Palette.Accent, TextAlignmentOptions.Left, FontStyles.Bold);
            _wepCarCatText.characterSpacing = 2.4f;
            SetRect(_wepCarCatText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-370f, -42f), new Vector2(640f, 24f));

            _wepCarTitleText = CreateText(card.rectTransform, "WepCarTitle", "M1911 SIDEARM", 34, Palette.TextLight, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(_wepCarTitleText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-370f, -82f), new Vector2(640f, 44f));

            _wepCarDescArText = CreateArabicText(card.rectTransform, "WepCarDescAr", 20, new Color(0.84f, 0.89f, 0.96f, 1f), TextAnchor.MiddleRight);
            SetRect(_wepCarDescArText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-375f, -134f), new Vector2(640f, 48f));

            string[] statLabels = { "DAMAGE", "FIRE RATE", "RANGE", "MOBILITY" };
            for (int i = 0; i < 4; i++)
            {
                float y = 26f - i * 42f;
                TMP_Text sl = CreateText(card.rectTransform, $"StatLbl_{i}", statLabels[i], 14, Palette.TextMuted, TextAlignmentOptions.Left, FontStyles.Bold);
                SetRect(sl.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-625f, y), new Vector2(138f, 24f));
                _wepStatLabels[i] = sl;

                var bg = CreatePanel(card.rectTransform, $"StatBg_{i}", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-355f, y), new Vector2(380f, 16f), Palette.PanelMid);
                _wepStatBars[i] = CreateFilledBar(bg.rectTransform, $"StatFill_{i}", Palette.Accent);

                _wepStatValTexts[i] = CreateText(card.rectTransform, $"StatVal_{i}", "100", 15, Palette.TextLight, TextAlignmentOptions.Right, FontStyles.Bold);
                SetRect(_wepStatValTexts[i].rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-105f, y), new Vector2(96f, 24f));
            }

            _wepActionBtn = CreateButton(card.rectTransform, "WepActionBtn", "EQUIP WEAPON", new Vector2(315f, -158f), new Vector2(630f, 60f), OnWeaponCarouselActionClicked);
            _wepActionBtnText = _wepActionBtn.GetComponentInChildren<TMP_Text>();
            if (_wepActionBtnText != null) _wepActionBtnText.fontSize = 22;

            _wepStatusFeedbackText = CreateText(card.rectTransform, "WepFeedback", "", 15, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_wepStatusFeedbackText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-375f, 24f), new Vector2(630f, 24f));

            // Bottom Strip: Weapons (dynamic fit inside 1480px so ALL 15+ weapons stay centered on screen!)
            _wepStripRowObj = new GameObject("WepStripRow");
            RectTransform wsRt = _wepStripRowObj.AddComponent<RectTransform>();
            wsRt.SetParent(rt, false);
            wsRt.anchoredPosition = new Vector2(0f, -274f);
            wsRt.sizeDelta = new Vector2(1500f, 92f);
            float wStep = 1480f / Mathf.Max(1, MenuWeapons.Length);
            float wStartX = -0.5f * wStep * (MenuWeapons.Length - 1);
            float wBtnW = Mathf.Clamp(wStep - 5f, 76f, 108f);
            for (int i = 0; i < MenuWeapons.Length; i++)
            {
                int idx = i;
                var b = CreateButton(wsRt, $"WepStrip_{i}", MenuWeapons[i].title.Split(' ')[0], new Vector2(wStartX + i * wStep, 0f), new Vector2(wBtnW, 86f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _weaponCarouselIndex = idx;
                    RefreshWeaponCarouselVisuals();
                });
                var lbl = b.GetComponentInChildren<TMP_Text>();
                if (lbl != null)
                {
                    lbl.fontSize = 10;
                    SetRect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 17f), new Vector2(0f, 32f));
                }
                var thumb = CreateSpriteImg(b.GetComponent<RectTransform>(), "Thumb", LoadLobbySprite(MenuWeapons[i].spritePath), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -25f), new Vector2(Mathf.Min(82f, wBtnW - 12f), 36f), Color.white);
                thumb.preserveAspect = true;
                thumb.raycastTarget = false;
                _wepStripBtns[i] = b;
            }

            // Bottom Strip: Grenades & Armor (5)
            _grenadeStripRowObj = new GameObject("GrenadeStripRow");
            RectTransform gsRt = _grenadeStripRowObj.AddComponent<RectTransform>();
            gsRt.SetParent(rt, false);
            gsRt.anchoredPosition = new Vector2(0f, -274f);
            gsRt.sizeDelta = new Vector2(1420f, 92f);
            for (int g = 0; g < MenuGrenades.Length; g++)
            {
                int idx = g;
                var b = CreateButton(gsRt, $"GrenStrip_{g}", MenuGrenades[g].title, new Vector2(-540f + g * 270f, 0f), new Vector2(256f, 86f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _grenadeCarouselIndex = idx;
                    RefreshWeaponCarouselVisuals();
                });
                var lbl = b.GetComponentInChildren<TMP_Text>();
                if (lbl != null)
                {
                    lbl.fontSize = 12;
                    SetRect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 18f), new Vector2(-10f, 34f));
                }
                var thumb = CreateSpriteImg(b.GetComponent<RectTransform>(), "Thumb", LoadLobbySprite(MenuGrenades[g].spritePath), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(106f, 44f), Color.white);
                thumb.preserveAspect = true;
                thumb.raycastTarget = false;
                _grenadeStripBtns[g] = b;
            }
            _grenadeStripRowObj.SetActive(false);

            // Bottom Strip: Weapon Skins (6)
            _skinStripRowObj = new GameObject("SkinStripRow");
            RectTransform skRt = _skinStripRowObj.AddComponent<RectTransform>();
            skRt.SetParent(rt, false);
            skRt.anchoredPosition = new Vector2(0f, -274f);
            skRt.sizeDelta = new Vector2(1420f, 92f);
            for (int s = 0; s < WeaponSkinCatalog.Skins.Length; s++)
            {
                int idx = s;
                WeaponSkinDef sk = WeaponSkinCatalog.Skins[s];
                var b = CreateButton(skRt, $"SkinStrip_{s}", sk.displayName, new Vector2(-575f + s * 230f, 0f), new Vector2(216f, 86f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _skinCarouselIndex = idx;
                    RefreshWeaponCarouselVisuals();
                });
                var lbl = b.GetComponentInChildren<TMP_Text>();
                if (lbl != null)
                {
                    lbl.fontSize = 11;
                    SetRect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 18f), new Vector2(-8f, 34f));
                }
                var thumb = CreateSpriteImg(b.GetComponent<RectTransform>(), "Thumb", LoadLobbySprite(sk.previewPath), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(140f, 44f), Color.white);
                thumb.preserveAspect = true;
                thumb.raycastTarget = false;
                _skinStripBtns[s] = b;
            }
            _skinStripRowObj.SetActive(false);

            // Bottom Strip: Player / Operator Skins (6)
            _playerSkinStripRowObj = new GameObject("PlayerSkinStripRow");
            RectTransform psRt = _playerSkinStripRowObj.AddComponent<RectTransform>();
            psRt.SetParent(rt, false);
            psRt.anchoredPosition = new Vector2(0f, -274f);
            psRt.sizeDelta = new Vector2(1420f, 92f);
            for (int p = 0; p < PlayerSkinCatalog.Skins.Length; p++)
            {
                int idx = p;
                PlayerSkinDef ps = PlayerSkinCatalog.Skins[p];
                var b = CreateButton(psRt, $"CharStrip_{p}", ps.displayName, new Vector2(-575f + p * 230f, 0f), new Vector2(216f, 86f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _playerSkinCarouselIndex = idx;
                    RefreshWeaponCarouselVisuals();
                });
                var lbl = b.GetComponentInChildren<TMP_Text>();
                if (lbl != null)
                {
                    lbl.fontSize = 11;
                    SetRect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 18f), new Vector2(-8f, 34f));
                }
                var thumb = CreateSpriteImg(b.GetComponent<RectTransform>(), "Thumb", LoadLobbySprite(ps.previewPath), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(110f, 48f), Color.white);
                thumb.preserveAspect = true;
                thumb.raycastTarget = false;
                _playerSkinStripBtns[p] = b;
            }
            _playerSkinStripRowObj.SetActive(false);
        }

        private void BuildLobbyMapsCarouselPage(RectTransform shellRt)
        {
            _lobbyPageMaps = new GameObject("LobbyPageMaps");
            RectTransform rt = _lobbyPageMaps.AddComponent<RectTransform>();
            rt.SetParent(shellRt, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -6f);
            rt.sizeDelta = new Vector2(1600f, 700f);

            var card = CreatePanel(rt, "MapShowcaseCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 56f), new Vector2(1380f, 520f), new Color(0.08f, 0.11f, 0.16f, 0.96f));
            CreatePanel(card.rectTransform, "MapTopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 4f), Palette.HealthGreen).raycastTarget = false;

            var prevBtn = CreateButton(rt, "MapPrevBtn", "<", new Vector2(-745f, 56f), new Vector2(80f, 150f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                int count = _draftMode == GameModeType.StoryCampaign ? StoryMissionManager.Episodes.Length : GameLoop.MapSceneNames.Length;
                _mapCarouselIndex = (_mapCarouselIndex - 1 + count) % count;
                RefreshMapCarouselVisuals();
            });
            prevBtn.GetComponentInChildren<TMP_Text>().fontSize = 42;
            SetButtonAccentColor(prevBtn, new Color(0.14f, 0.19f, 0.27f, 0.95f), Palette.Accent);

            var nextBtn = CreateButton(rt, "MapNextBtn", ">", new Vector2(745f, 56f), new Vector2(80f, 150f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                int count = _draftMode == GameModeType.StoryCampaign ? StoryMissionManager.Episodes.Length : GameLoop.MapSceneNames.Length;
                _mapCarouselIndex = (_mapCarouselIndex + 1) % count;
                RefreshMapCarouselVisuals();
            });
            nextBtn.GetComponentInChildren<TMP_Text>().fontSize = 42;
            SetButtonAccentColor(nextBtn, new Color(0.14f, 0.19f, 0.27f, 0.95f), Palette.Accent);

            // Showcase Left: Arena Thumbnail + Code Badge
            _mapCarImg = CreateSpriteImg(card.rectTransform, "MapCarImg", _whiteSprite, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(335f, 20f), new Vector2(610f, 360f), Color.white);
            _mapCarImg.preserveAspect = false;
            _mapCarImg.raycastTarget = false;

            var badgeBg = CreatePanel(card.rectTransform, "MapBadgeBg", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(335f, 54f), new Vector2(560f, 40f), new Color(0.05f, 0.08f, 0.12f, 0.96f));
            _mapCarBadgeText = CreateText(badgeBg.rectTransform, "MapBadgeTxt", "EP 01", 17, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_mapCarBadgeText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Showcase Right: Arabic Title, Intel, Multi-line Arabic Story & Select CTA
            _mapCarTitleAr = CreateArabicText(card.rectTransform, "MapCarTitleAr", 34, Palette.Accent, TextAnchor.MiddleRight);
            SetRect(_mapCarTitleAr.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-370f, -64f), new Vector2(640f, 52f));

            _mapCarShortAr = CreateArabicText(card.rectTransform, "MapCarShortAr", 20, Palette.HealthGreen, TextAnchor.MiddleRight);
            SetRect(_mapCarShortAr.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-370f, -118f), new Vector2(640f, 40f));

            _mapCarNarrativeAr = CreateArabicText(card.rectTransform, "MapCarNarrativeAr", 21, Palette.TextLight, TextAnchor.UpperRight, FontStyle.Normal);
            SetRect(_mapCarNarrativeAr.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-370f, -4f), new Vector2(640f, 180f));

            _mapCarMetaText = CreateText(card.rectTransform, "MapCarMeta", "", 15, Palette.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_mapCarMetaText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-370f, 114f), new Vector2(640f, 28f));

            _mapSelectBtn = CreateButton(card.rectTransform, "MapSelectBtn", "SELECT THIS STAGE", new Vector2(315f, -196f), new Vector2(630f, 60f), OnMapCarouselSelectClicked);
            _mapSelectBtnText = _mapSelectBtn.GetComponentInChildren<TMP_Text>();
            if (_mapSelectBtnText != null) _mapSelectBtnText.fontSize = 21;

            _mapStripRoot = new GameObject("MapStripRoot").AddComponent<RectTransform>();
            _mapStripRoot.SetParent(rt, false);
            _mapStripRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _mapStripRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _mapStripRoot.anchoredPosition = new Vector2(0f, -278f);
            _mapStripRoot.sizeDelta = new Vector2(1460f, 92f);
        }

        private static void SetTabFontSize(UnityEngine.UI.Button btn, int sz)
        {
            if (btn == null) return;
            var t = btn.GetComponentInChildren<TMP_Text>();
            if (t != null) t.fontSize = sz;
        }

        private void BuildLobbyOnlinePage(RectTransform shellRt)
        {
            _lobbyPageOnline = new GameObject("LobbyPageOnline");
            RectTransform rt = _lobbyPageOnline.AddComponent<RectTransform>();
            rt.SetParent(shellRt, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -6f);
            rt.sizeDelta = new Vector2(1600f, 700f);

            // LEFT CARD: HOST ONLINE ROOM (MODE / MAP / PLAYERS / CREATE + CODE + START)
            var leftCard = CreatePanel(rt, "OnlineHostPanel", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(405f, 0f), new Vector2(780f, 660f), new Color(0.08f, 0.11f, 0.15f, 0.96f));
            CreatePanel(leftCard.rectTransform, "OnlineTopBarL", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 4f), Palette.HealthGreen).raycastTarget = false;

            TMP_Text hTitle = CreateText(leftCard.rectTransform, "OnlineHostHdr", "HOST ONLINE ROOM  (1v1 OR UP TO 6 FRIENDS)", 20, Palette.HealthGreen, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(hTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(710f, 30f));

            _onlineModeTdmBtn = CreateButton(leftCard.rectTransform, "OnModeTdmBtn", "TEAM MATCH", new Vector2(-232f, 240f), new Vector2(222f, 46f), () => { AudioManager.Instance?.PlayUiClick(); _onlineMode = GameModeType.TeamDeathmatch; RefreshOnlineRoomVisuals(); });
            _onlineModeBombBtn = CreateButton(leftCard.rectTransform, "OnModeBombBtn", "BOMB PLANT", new Vector2(0f, 240f), new Vector2(222f, 46f), () => { AudioManager.Instance?.PlayUiClick(); _onlineMode = GameModeType.BombDefusal; RefreshOnlineRoomVisuals(); });
            _onlineModeZomBtn = CreateButton(leftCard.rectTransform, "OnModeZomBtn", "CO-OP ZOMBIE", new Vector2(232f, 240f), new Vector2(222f, 46f), () => { AudioManager.Instance?.PlayUiClick(); _onlineMode = GameModeType.ZombieSurvival; _onlineSide = TeamSide.Swat; if (_onlineBotCount == 0) _onlineBotCount = 6; RefreshOnlineRoomVisuals(); });
            SetTabFontSize(_onlineModeTdmBtn, 14);
            SetTabFontSize(_onlineModeBombBtn, 14);
            SetTabFontSize(_onlineModeZomBtn, 14);

            string[] mapShort = { "HANGAR", "DESERT", "MEGA", "LAB", "FORT", "VILLAGE", "INDUST", "FACTORY", "HOUSE" };
            int mapCount = GameLoop.MapSceneNames.Length;
            float mbGap = 4f;
            float mbW = Mathf.Floor((700f - (mapCount - 1) * mbGap) / mapCount);
            float mbStartX = -(mapCount * mbW + (mapCount - 1) * mbGap) * 0.5f + mbW * 0.5f;
            for (int i = 0; i < mapCount; i++)
            {
                int idx = i;
                string label = i < mapShort.Length ? mapShort[i] : GameLoop.MapSceneNames[i].ToUpperInvariant();
                _onlineMapBtns[i] = CreateButton(leftCard.rectTransform, $"OnMapBtn_{i}", label, new Vector2(mbStartX + i * (mbW + mbGap), 180f), new Vector2(mbW, 42f), () => { AudioManager.Instance?.PlayUiClick(); _onlineMapIdx = idx; RefreshOnlineRoomVisuals(); });
                SetTabFontSize(_onlineMapBtns[i], 9);
            }

            int[] maxOpts = { 2, 4, 6 };
            string[] maxLabels = { "2 PLAYERS (1v1)", "4 PLAYERS", "6 PLAYERS" };
            for (int i = 0; i < 3; i++)
            {
                int mp = maxOpts[i];
                _onlineMaxBtns[i] = CreateButton(leftCard.rectTransform, $"OnMaxBtn_{i}", maxLabels[i], new Vector2(-232f + i * 232f, 124f), new Vector2(218f, 40f), () => { AudioManager.Instance?.PlayUiClick(); _onlineMaxPlayers = mp; RefreshOnlineRoomVisuals(); });
                SetTabFontSize(_onlineMaxBtns[i], 14);
            }

            // Bot Count Stepper Row (0 to 12 bots/zombies)
            var botBg = CreatePanel(leftCard.rectTransform, "OnlineBotBar", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 68f), new Vector2(700f, 42f), new Color(0.05f, 0.08f, 0.12f, 0.96f));
            _onlineBotZeroBtn = CreateButton(botBg.rectTransform, "OnBotZeroBtn", "0", new Vector2(-296f, 0f), new Vector2(88f, 36f), () => { AudioManager.Instance?.PlayUiClick(); _onlineBotCount = 0; RefreshOnlineRoomVisuals(); });
            var botMinusBtn = CreateButton(botBg.rectTransform, "OnBotMinusBtn", "-", new Vector2(-206f, 0f), new Vector2(72f, 36f), () => { AudioManager.Instance?.PlayUiClick(); _onlineBotCount = Mathf.Clamp(_onlineBotCount - 1, 0, 12); RefreshOnlineRoomVisuals(); });
            _onlineBotCountText = CreateText(botBg.rectTransform, "OnBotCountTxt", "BOTS: 0 (PLAYERS ONLY)", 15, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_onlineBotCountText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(316f, 34f));
            var botPlusBtn = CreateButton(botBg.rectTransform, "OnBotPlusBtn", "+", new Vector2(206f, 0f), new Vector2(72f, 36f), () => { AudioManager.Instance?.PlayUiClick(); _onlineBotCount = Mathf.Clamp(_onlineBotCount + 1, 0, 12); RefreshOnlineRoomVisuals(); });
            _onlineBotTenBtn = CreateButton(botBg.rectTransform, "OnBotTenBtn", "10", new Vector2(296f, 0f), new Vector2(88f, 36f), () => { AudioManager.Instance?.PlayUiClick(); _onlineBotCount = 10; RefreshOnlineRoomVisuals(); });
            SetTabFontSize(_onlineBotZeroBtn, 15);
            SetTabFontSize(botMinusBtn, 20);
            SetTabFontSize(botPlusBtn, 20);
            SetTabFontSize(_onlineBotTenBtn, 15);
            SetButtonAccentColor(botMinusBtn, Palette.PanelMid, Palette.TextLight);
            SetButtonAccentColor(botPlusBtn, Palette.PanelMid, Palette.TextLight);

            _onlineSideRow = new GameObject("OnlineSideRow");
            RectTransform osRt = _onlineSideRow.AddComponent<RectTransform>();
            osRt.SetParent(leftCard.rectTransform, false);
            osRt.anchoredPosition = new Vector2(0f, 12f);
            osRt.sizeDelta = new Vector2(710f, 44f);
            _onlineSideSwatBtn = CreateButton(osRt, "OnSideSwatBtn", "SIDE: SWAT (BLUE)", new Vector2(-178f, 0f), new Vector2(344f, 40f), () => { AudioManager.Instance?.PlayUiClick(); _onlineSide = TeamSide.Swat; RefreshOnlineRoomVisuals(); });
            _onlineSideHostileBtn = CreateButton(osRt, "OnSideHostileBtn", "SIDE: HOSTILE (RED)", new Vector2(178f, 0f), new Vector2(344f, 40f), () => { AudioManager.Instance?.PlayUiClick(); _onlineSide = TeamSide.Hostile; RefreshOnlineRoomVisuals(); });

            _onlineZombieAllyRow = new GameObject("OnlineZombieAllyRow");
            RectTransform ozaRt = _onlineZombieAllyRow.AddComponent<RectTransform>();
            ozaRt.SetParent(leftCard.rectTransform, false);
            ozaRt.anchoredPosition = new Vector2(0f, 12f);
            ozaRt.sizeDelta = new Vector2(710f, 44f);
            TMP_Text ozLbl = CreateText(ozaRt, "OnZAllyLbl", "AI SWAT ALLIES:", 15, Palette.HealthGreen, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(ozLbl.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(96f, 0f), new Vector2(180f, 34f));
            for (int a = 0; a < 4; a++)
            {
                int al = a;
                _onlineZombieAllyBtns[a] = CreateButton(ozaRt, $"OnZAlly_{a}", $"{a} ALLIES", new Vector2(-80f + a * 124f, 0f), new Vector2(114f, 38f), () => { AudioManager.Instance?.PlayUiClick(); _onlineZombieAllies = al; RefreshOnlineRoomVisuals(); });
                SetTabFontSize(_onlineZombieAllyBtns[a], 13);
            }
            _onlineZombieAllyRow.SetActive(false);

            _onlineCreateBtn = CreateButton(leftCard.rectTransform, "OnlineCreateBtn", "CREATE ROOM & GET CODE", new Vector2(0f, -54f), new Vector2(700f, 52f), async () =>
            {
                AudioManager.Instance?.PlayUiClick();
                if (NetworkSessionService.Instance != null)
                    await NetworkSessionService.Instance.HostRoomAsync(_onlineMode, _onlineMapIdx, _onlineSide, _onlineMaxPlayers, _draftDuration, _onlineBotCount, _onlineZombieAllies);
            });
            SetButtonAccentColor(_onlineCreateBtn, Palette.Accent, Palette.Shadow);

            var codeBox = CreatePanel(leftCard.rectTransform, "RoomCodeBox", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-176f, -134f), new Vector2(348f, 58f), new Color(0.04f, 0.06f, 0.09f, 0.96f));
            _onlineJoinCodeDisplayText = CreateText(codeBox.rectTransform, "RoomCodeTxt", "CODE: ------", 25, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_onlineJoinCodeDisplayText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var copyBtn = CreateButton(leftCard.rectTransform, "OnlineCopyCodeBtn", "COPY CODE", new Vector2(89f, -134f), new Vector2(164f, 58f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                if (NetworkSessionService.Instance != null && !string.IsNullOrEmpty(NetworkSessionService.Instance.JoinCode))
                {
                    GUIUtility.systemCopyBuffer = NetworkSessionService.Instance.JoinCode;
                    ShowFloatingPopup($"COPIED CODE: {NetworkSessionService.Instance.JoinCode}", Palette.HealthGreen);
                }
            });
            SetTabFontSize(copyBtn, 14);
            SetButtonAccentColor(copyBtn, Palette.CharacterPrimary, Palette.TextLight);

            _onlineShowQrBtn = CreateButton(leftCard.rectTransform, "OnlineShowQrBtn", "SHOW QR", new Vector2(267f, -134f), new Vector2(164f, 58f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                OpenShowQrModal();
            });
            SetTabFontSize(_onlineShowQrBtn, 15);
            SetButtonAccentColor(_onlineShowQrBtn, Palette.ArmorBlue, Palette.Shadow);

            _onlineStartMatchBtn = CreateButton(leftCard.rectTransform, "OnlineStartMatchBtn", "START ONLINE MATCH FOR ALL PLAYERS", new Vector2(0f, -220f), new Vector2(700f, 58f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                if (NetworkSessionService.Instance != null)
                {
                    NetworkSessionService.Instance.OnlineMode = _onlineMode;
                    NetworkSessionService.Instance.OnlineMapIndex = _onlineMapIdx;
                    NetworkSessionService.Instance.OnlinePreferredSide = _onlineSide;
                    NetworkSessionService.Instance.OnlineBotCount = _onlineBotCount;
                    NetworkSessionService.Instance.OnlineZombieAllies = _onlineZombieAllies;
                    NetworkSessionService.Instance.OnlineDurationSeconds = _draftDuration;
                    NetworkSessionService.Instance.LaunchOnlineMatch();
                }
            });
            SetButtonAccentColor(_onlineStartMatchBtn, Palette.HealthGreen, Palette.Shadow);

            // RIGHT CARD: JOIN BY CODE + LIVE PLAYER ROSTER
            var rightCard = CreatePanel(rt, "OnlineJoinPanel", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-395f, 0f), new Vector2(770f, 660f), new Color(0.08f, 0.11f, 0.15f, 0.96f));
            CreatePanel(rightCard.rectTransform, "OnlineTopBarR", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 4f), Palette.ArmorBlue).raycastTarget = false;

            TMP_Text jTitle = CreateText(rightCard.rectTransform, "OnlineJoinHdr", "JOIN FRIEND'S ROOM BY CODE", 20, Palette.ArmorBlue, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(jTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(700f, 30f));

            UnityEngine.UI.Text arNote = CreateArabicText(rightCard.rectTransform, "OnlineArNote", 19, Palette.TextLight, TextAnchor.MiddleRight);
            SetRect(arNote.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(700f, 40f));
            arNote.text = ArabicShaper.Shape("اختر بحرية: أنشئ غرفة وشارك الرقم أو رمز QR، أو امسح QR للانضمام فوراً");

            _onlineJoinInput = CreateInputField(rightCard.rectTransform, "OnlineJoinInput", "ROOM CODE", new Vector2(-212f, 152f), new Vector2(276f, 58f));
            _onlineJoinInput.onSubmit.AddListener(async _ =>
            {
                string code = _onlineJoinInput != null ? _onlineJoinInput.text : "";
                if (!string.IsNullOrWhiteSpace(code) && NetworkSessionService.Instance != null && !NetworkSessionService.Instance.IsInRoom)
                    await NetworkSessionService.Instance.JoinRoomByCodeAsync(code, _onlineSide);
            });
            var pasteBtn = CreateButton(rightCard.rectTransform, "OnlinePasteBtn", "PASTE", new Vector2(-20f, 152f), new Vector2(92f, 58f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                if (_onlineJoinInput != null && !string.IsNullOrEmpty(GUIUtility.systemCopyBuffer))
                {
                    _onlineJoinInput.text = GUIUtility.systemCopyBuffer.Trim().ToUpperInvariant();
                    _onlineJoinInput.caretPosition = _onlineJoinInput.text.Length;
                }
            });
            SetTabFontSize(pasteBtn, 14);
            SetButtonAccentColor(pasteBtn, Palette.PanelMid, Palette.TextLight);

            _onlineScanQrBtn = CreateButton(rightCard.rectTransform, "OnlineScanQrBtn", "SCAN QR", new Vector2(102f, 152f), new Vector2(138f, 58f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                OpenScanQrModal();
            });
            SetTabFontSize(_onlineScanQrBtn, 14);
            SetButtonAccentColor(_onlineScanQrBtn, Palette.HealthGreen, Palette.Shadow);

            _onlineJoinBtn = CreateButton(rightCard.rectTransform, "OnlineJoinBtn", "JOIN ROOM", new Vector2(264f, 152f), new Vector2(172f, 58f), async () =>
            {
                AudioManager.Instance?.PlayUiClick();
                string code = _onlineJoinInput != null ? _onlineJoinInput.text : "";
                if (NetworkSessionService.Instance != null)
                    await NetworkSessionService.Instance.JoinRoomByCodeAsync(code, _onlineSide);
            });
            SetTabFontSize(_onlineJoinBtn, 15);
            SetButtonAccentColor(_onlineJoinBtn, Palette.ArmorBlue, Palette.Shadow);

            var statusBg = CreatePanel(rightCard.rectTransform, "OnlineStatusBg", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 64f), new Vector2(700f, 58f), new Color(0.05f, 0.08f, 0.12f, 0.96f));
            _onlineStatusText = CreateText(statusBg.rectTransform, "OnlineStatusTxt", "READY FOR ONLINE ROOMS", 16, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_onlineStatusText.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 0f), new Vector2(-16f, 0f));

            var rosterBg = CreatePanel(rightCard.rectTransform, "OnlineRosterBg", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -88f), new Vector2(700f, 200f), new Color(0.04f, 0.06f, 0.09f, 0.96f));
            _onlineRosterText = CreateText(rosterBg.rectTransform, "OnlineRosterTxt", "NO PLAYERS IN ROOM YET", 17, Palette.TextLight, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            SetRect(_onlineRosterText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-28f, -24f));

            _onlineLeaveBtn = CreateButton(rightCard.rectTransform, "OnlineLeaveBtn", "LEAVE ROOM", new Vector2(0f, -238f), new Vector2(700f, 54f), async () =>
            {
                AudioManager.Instance?.PlayUiClick();
                if (NetworkSessionService.Instance != null)
                    await NetworkSessionService.Instance.LeaveRoomAsync();
            });
            SetButtonAccentColor(_onlineLeaveBtn, new Color(0.32f, 0.14f, 0.16f, 0.96f), Palette.TextLight);

            BuildQrModals(shellRt);
            _lobbyPageOnline.SetActive(false);
        }

        private void BuildQrModals(RectTransform shellRt)
        {
            // SHOW QR MODAL (HOST)
            var showDim = CreatePanel(shellRt, "QrShowModal", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f), new Color(0.02f, 0.04f, 0.07f, 0.86f));
            _qrShowModal = showDim.gameObject;
            var sCard = CreatePanel(showDim.rectTransform, "QrShowCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 640f), new Color(0.09f, 0.12f, 0.17f, 0.98f));
            CreatePanel(sCard.rectTransform, "QrTopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 4f), Palette.ArmorBlue).raycastTarget = false;

            TMP_Text sTitle = CreateText(sCard.rectTransform, "QrShowTitle", "ROOM QR CODE", 24, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(sTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(460f, 36f));

            var whiteFrame = CreatePanel(sCard.rectTransform, "QrWhiteFrame", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 44f), new Vector2(360f, 360f), Color.white);
            GameObject qrGo = new GameObject("QrRawImage");
            qrGo.transform.SetParent(whiteFrame.rectTransform, false);
            _qrShowImage = qrGo.AddComponent<UnityEngine.UI.RawImage>();
            SetRect(_qrShowImage.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24f, -24f));

            _qrShowCodeText = CreateText(sCard.rectTransform, "QrShowCodeTxt", "CODE: ------", 30, Palette.HealthGreen, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_qrShowCodeText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 152f), new Vector2(460f, 44f));

            var sHint = CreateArabicText(sCard.rectTransform, "QrShowHintAr", 17, Palette.TextLight, TextAnchor.MiddleCenter);
            SetRect(sHint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 108f), new Vector2(480f, 34f));
            sHint.text = ArabicShaper.Shape("امسح الرمز من هاتف صديقك أو انقل الرقم أعلاه");

            var sCopy = CreateButton(sCard.rectTransform, "QrModalCopyBtn", "COPY CODE", new Vector2(-115f, -264f), new Vector2(210f, 48f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                if (NetworkSessionService.Instance != null && !string.IsNullOrEmpty(NetworkSessionService.Instance.JoinCode))
                {
                    GUIUtility.systemCopyBuffer = NetworkSessionService.Instance.JoinCode;
                    ShowFloatingPopup($"COPIED: {NetworkSessionService.Instance.JoinCode}", Palette.HealthGreen);
                }
            });
            SetButtonAccentColor(sCopy, Palette.CharacterPrimary, Palette.TextLight);

            var sClose = CreateButton(sCard.rectTransform, "QrModalCloseBtn", "CLOSE", new Vector2(115f, -264f), new Vector2(210f, 48f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                _qrShowModal.SetActive(false);
            });
            SetButtonAccentColor(sClose, Palette.DangerRed, Palette.TextLight);
            _qrShowModal.SetActive(false);

            // SCAN QR MODAL (JOIN VIA CAMERA)
            var scanDim = CreatePanel(shellRt, "QrScanModal", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f), new Color(0.02f, 0.04f, 0.07f, 0.88f));
            _qrScanModal = scanDim.gameObject;
            var jCard = CreatePanel(scanDim.rectTransform, "QrScanCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 650f), new Color(0.09f, 0.12f, 0.17f, 0.98f));
            CreatePanel(jCard.rectTransform, "QrScanTopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 4f), Palette.HealthGreen).raycastTarget = false;

            TMP_Text jTitle = CreateText(jCard.rectTransform, "QrScanTitle", "SCAN FRIEND'S QR CODE", 24, Palette.HealthGreen, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(jTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(540f, 36f));

            var camBg = CreatePanel(jCard.rectTransform, "QrCamFrame", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 34f), new Vector2(460f, 360f), new Color(0.03f, 0.05f, 0.08f, 1f));
            GameObject rawGo = new GameObject("QrCamFeed");
            rawGo.transform.SetParent(camBg.rectTransform, false);
            _qrScanRawImg = rawGo.AddComponent<UnityEngine.UI.RawImage>();
            SetRect(_qrScanRawImg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-12f, -12f));

            _qrScanStatusText = CreateText(jCard.rectTransform, "QrScanStatus", "POINT CAMERA AT QR CODE...", 16, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_qrScanStatusText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 128f), new Vector2(560f, 44f));

            var cancelBtn = CreateButton(jCard.rectTransform, "QrScanCancelBtn", "CANCEL / USE CODE", new Vector2(0f, -258f), new Vector2(360f, 52f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                StopQrScanner();
            });
            SetButtonAccentColor(cancelBtn, Palette.DangerRed, Palette.TextLight);
            _qrScanModal.SetActive(false);
        }

        private void OpenShowQrModal()
        {
            string code = NetworkSessionService.Instance != null ? NetworkSessionService.Instance.JoinCode : "";
            if (string.IsNullOrWhiteSpace(code))
            {
                ShowFloatingPopup("CREATE A ROOM FIRST TO GENERATE QR!", Palette.Accent);
                return;
            }
            if (_qrShowTex != null) Destroy(_qrShowTex);
            _qrShowTex = RoomQrService.GenerateQrTexture(code, 320);
            if (_qrShowImage != null) _qrShowImage.texture = _qrShowTex;
            if (_qrShowCodeText != null) _qrShowCodeText.text = $"CODE: {code}";
            if (_qrShowModal != null) _qrShowModal.SetActive(true);
        }

        private void OpenScanQrModal()
        {
            if (_qrScanModal == null) return;
            _qrScanModal.SetActive(true);
            _qrScanActive = true;
            _qrNextDecodeTime = Time.unscaledTime + 0.35f;
            if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
            {
                _qrScanWaitingAuth = true;
                if (_qrScanStatusText != null) _qrScanStatusText.text = "REQUESTING CAMERA PERMISSION...";
                StartCoroutine(RequestCamAndStartQr());
            }
            else
            {
                StartQrWebCam();
            }
        }

        private IEnumerator RequestCamAndStartQr()
        {
            yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
            _qrScanWaitingAuth = false;
            if (!_qrScanActive) yield break;
            if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
            {
                if (_qrScanStatusText != null) _qrScanStatusText.text = "CAMERA DENIED — USE 6-CHAR ROOM CODE INSTEAD";
                yield break;
            }
            StartQrWebCam();
        }

        private void StartQrWebCam()
        {
            WebCamDevice[] devices = WebCamTexture.devices;
            if (devices == null || devices.Length == 0)
            {
                if (_qrScanStatusText != null) _qrScanStatusText.text = "NO CAMERA FOUND — ENTER 6-CHAR ROOM CODE";
                return;
            }
            string picked = devices[0].name;
            for (int i = 0; i < devices.Length; i++)
            {
                if (!devices[i].isFrontFacing)
                {
                    picked = devices[i].name;
                    break;
                }
            }
            if (_qrCamTex != null) { _qrCamTex.Stop(); Destroy(_qrCamTex); }
            _qrCamTex = new WebCamTexture(picked, 640, 480, 15);
            if (_qrScanRawImg != null) _qrScanRawImg.texture = _qrCamTex;
            _qrCamTex.Play();
            if (_qrScanStatusText != null) _qrScanStatusText.text = "POINT CAMERA AT FRIEND'S ROOM QR...";
        }

        private async void TickQrScanner()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != GameState.Title)
            {
                StopQrScanner();
                return;
            }
            if (_qrScanWaitingAuth || _qrCamTex == null || !_qrCamTex.isPlaying) return;
            if (_qrScanRawImg != null)
            {
                int rot = _qrCamTex.videoRotationAngle;
                _qrScanRawImg.rectTransform.localEulerAngles = new Vector3(0f, 0f, -rot);
            }
            if (Time.unscaledTime < _qrNextDecodeTime) return;
            _qrNextDecodeTime = Time.unscaledTime + 0.25f;
            if (_qrCamTex.width < 100 || _qrCamTex.height < 100) return;

            if (RoomQrService.TryDecodeQrFromPixels(_qrCamTex.GetPixels32(), _qrCamTex.width, _qrCamTex.height, out string decoded))
            {
                StopQrScanner();
                AudioManager.Instance?.PlayBuyConfirm();
                if (_onlineJoinInput != null) _onlineJoinInput.text = decoded;
                ShowFloatingPopup($"QR SCANNED: {decoded} — JOINING!", Palette.HealthGreen);
                if (NetworkSessionService.Instance != null && !NetworkSessionService.Instance.IsInRoom)
                    await NetworkSessionService.Instance.JoinRoomByCodeAsync(decoded, _onlineSide);
            }
        }

        private void StopQrScanner()
        {
            _qrScanActive = false;
            _qrScanWaitingAuth = false;
            if (_qrCamTex != null)
            {
                _qrCamTex.Stop();
                Destroy(_qrCamTex);
                _qrCamTex = null;
            }
            if (_qrScanModal != null) _qrScanModal.SetActive(false);
        }

        private TMP_InputField CreateInputField(RectTransform parent, string name, string placeholder, Vector2 pos, Vector2 size)
        {
            var bg = CreatePanel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, new Color(0.04f, 0.06f, 0.09f, 1f));

            var area = new GameObject("Text Area").AddComponent<RectTransform>();
            area.SetParent(bg.rectTransform, false);
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(14f, 6f);
            area.offsetMax = new Vector2(-14f, -6f);
            area.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();

            TMP_Text ph = CreateText(area, "Placeholder", placeholder, 20, Palette.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(ph.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            ph.raycastTarget = false;

            TMP_Text txt = CreateText(area, "Text", "", 24, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(txt.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            txt.raycastTarget = false;

            // Deactivate momentarily so TMP_InputField.Awake/OnEnable runs AFTER all text refs and Caret target are wired.
            bg.gameObject.SetActive(false);

            TMP_InputField input = bg.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = bg;
            input.textViewport = area;
            input.textComponent = txt;
            input.placeholder = ph;
            input.fontAsset = txt.font;
            input.pointSize = 24;
            input.characterLimit = 8;
            input.contentType = TMP_InputField.ContentType.Alphanumeric;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.restoreOriginalTextOnEscape = false;
            input.customCaretColor = true;
            input.caretColor = Palette.Accent;
            input.caretWidth = 3;
            input.selectionColor = new Color(1f, 0.72f, 0.2f, 0.35f);
            input.onValueChanged.AddListener(v =>
            {
                string upper = string.IsNullOrEmpty(v) ? "" : v.ToUpperInvariant();
                if (upper != v) input.SetTextWithoutNotify(upper);
            });

            var trig = bg.gameObject.AddComponent<EventTrigger>();
            var clickEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            clickEntry.callback.AddListener(_ =>
            {
                EventSystem.current?.SetSelectedGameObject(input.gameObject);
                input.ActivateInputField();
            });
            trig.triggers.Add(clickEntry);

            bg.gameObject.SetActive(true);
            return input;
        }

        private void RefreshOnlineRoomVisuals()
        {
            if (_onlineCreateBtn == null) return;
            SetButtonAccentColor(_onlineModeTdmBtn, _onlineMode == GameModeType.TeamDeathmatch ? Palette.Accent : Palette.PanelMid, _onlineMode == GameModeType.TeamDeathmatch ? Palette.Shadow : Palette.TextLight);
            SetButtonAccentColor(_onlineModeBombBtn, _onlineMode == GameModeType.BombDefusal ? Palette.DangerRed : Palette.PanelMid, _onlineMode == GameModeType.BombDefusal ? Palette.TextLight : Palette.TextLight);
            SetButtonAccentColor(_onlineModeZomBtn, _onlineMode == GameModeType.ZombieSurvival ? Palette.ZombieSkin : Palette.PanelMid, _onlineMode == GameModeType.ZombieSurvival ? Palette.Shadow : Palette.TextLight);

            for (int i = 0; i < _onlineMapBtns.Length; i++)
                SetButtonAccentColor(_onlineMapBtns[i], _onlineMapIdx == i ? Palette.Accent : Palette.PanelMid, _onlineMapIdx == i ? Palette.Shadow : Palette.TextLight);

            int[] maxOpts = { 2, 4, 6 };
            for (int i = 0; i < _onlineMaxBtns.Length; i++)
                SetButtonAccentColor(_onlineMaxBtns[i], _onlineMaxPlayers == maxOpts[i] ? Palette.Accent : Palette.PanelMid, _onlineMaxPlayers == maxOpts[i] ? Palette.Shadow : Palette.TextLight);

            SetButtonAccentColor(_onlineBotZeroBtn, _onlineBotCount == 0 ? Palette.HealthGreen : Palette.PanelMid, _onlineBotCount == 0 ? Palette.Shadow : Palette.TextLight);
            SetButtonAccentColor(_onlineBotTenBtn, _onlineBotCount == 10 ? Palette.Accent : Palette.PanelMid, _onlineBotCount == 10 ? Palette.Shadow : Palette.TextLight);
            if (_onlineBotCountText != null)
            {
                _onlineBotCountText.text = _onlineMode == GameModeType.ZombieSurvival
                    ? $"ZOMBIES: {_onlineBotCount} / 12"
                    : (_onlineBotCount == 0 ? "BOTS: 0  (PLAYERS ONLY)" : $"AI BOTS: {_onlineBotCount} / 12");
            }

            if (_onlineSideRow != null) _onlineSideRow.SetActive(_onlineMode != GameModeType.ZombieSurvival);
            if (_onlineZombieAllyRow != null) _onlineZombieAllyRow.SetActive(_onlineMode == GameModeType.ZombieSurvival);
            for (int a = 0; a < _onlineZombieAllyBtns.Length; a++)
                SetButtonAccentColor(_onlineZombieAllyBtns[a], _onlineZombieAllies == a ? Palette.HealthGreen : Palette.PanelMid, _onlineZombieAllies == a ? Palette.Shadow : Palette.TextLight);
            SetButtonAccentColor(_onlineSideSwatBtn, _onlineSide == TeamSide.Swat ? Palette.ArmorBlue : Palette.PanelMid, _onlineSide == TeamSide.Swat ? Palette.Shadow : Palette.TextLight);
            SetButtonAccentColor(_onlineSideHostileBtn, _onlineSide == TeamSide.Hostile ? Palette.DangerRed : Palette.PanelMid, _onlineSide == TeamSide.Hostile ? Palette.Shadow : Palette.TextLight);

            NetworkSessionService svc = NetworkSessionService.Instance;
            bool busy = svc != null && svc.IsBusy;
            bool inRoom = svc != null && svc.IsInRoom;
            bool isHost = NetworkSessionService.IsHostOrServer;
            string code = svc != null ? svc.JoinCode : "";

            if (_onlineJoinCodeDisplayText != null)
                _onlineJoinCodeDisplayText.text = string.IsNullOrEmpty(code) ? "CODE: ------" : $"CODE: {code}";
            if (_onlineStatusText != null && svc != null)
            {
                GameModeType activeMode = svc.IsInRoom && NetworkMatchSync.Instance != null && NetworkMatchSync.Instance.IsSpawned
                    ? (GameModeType)NetworkMatchSync.Instance.NetMode.Value
                    : _onlineMode;
                string ruleHint = activeMode == GameModeType.ZombieSurvival
                    ? "CO-OP: ALL PLAYERS + ALLIES vs ZOMBIES"
                    : (activeMode == GameModeType.BombDefusal
                        ? "OBJECTIVE: PLANT/DEFUSE CENTER C4"
                        : "PvP: PLAYERS AUTO-SPLIT (SWAT vs HOSTILE)");
                _onlineStatusText.text = svc.IsInRoom ? $"{svc.StatusMessage}  |  {ruleHint}" : ruleHint;
            }

            if (_onlineCreateBtn != null) _onlineCreateBtn.interactable = !busy && !inRoom;
            if (_onlineJoinBtn != null) _onlineJoinBtn.interactable = !busy && !inRoom;
            if (_onlineScanQrBtn != null) _onlineScanQrBtn.interactable = !busy && !inRoom;
            if (_onlineShowQrBtn != null) _onlineShowQrBtn.interactable = !string.IsNullOrEmpty(code);
            if (_onlineLeaveBtn != null) _onlineLeaveBtn.interactable = !busy && inRoom;
            if (_onlineStartMatchBtn != null)
            {
                _onlineStartMatchBtn.gameObject.SetActive(isHost);
                _onlineStartMatchBtn.interactable = !busy && isHost;
            }

            if (_onlineRosterText != null && svc != null)
            {
                var names = svc.GetRoomPlayerLabels();
                if (names.Count == 0)
                    _onlineRosterText.text = "NO PLAYERS IN ROOM YET\nCreate a room on the left or enter a friend's 6-char Join Code above.";
                else
                    _onlineRosterText.text = $"CONNECTED PLAYERS ({names.Count}/{_onlineMaxPlayers}):\n• " + string.Join("\n• ", names);
            }

            if (_bottomPlayBtn != null)
            {
                bool showBottom = _activeLobbyTab != 3 || inRoom;
                _bottomPlayBtn.gameObject.SetActive(showBottom);
                if (inRoom)
                {
                    _bottomPlayBtn.interactable = !busy && isHost;
                    SetButtonAccentColor(_bottomPlayBtn, isHost ? Palette.HealthGreen : Palette.PanelMid, isHost ? Palette.Shadow : Palette.Accent);
                    if (_titlePromptText != null)
                        _titlePromptText.text = isHost ? "DEPLOY ONLINE MATCH (ALL PLAYERS)" : "JOINED ROOM — WAITING FOR HOST TO START";
                }
                else
                {
                    _bottomPlayBtn.interactable = true;
                    SetButtonAccentColor(_bottomPlayBtn, Palette.HealthGreen, Palette.Shadow);
                    if (_titlePromptText != null)
                        _titlePromptText.text = "DEPLOY  —  START MISSION";
                }
            }
        }

        private void OnUpdateCheckClicked()
        {
            AudioManager.Instance?.PlayUiClick();
            if (_hasNewerUpdate && !string.IsNullOrEmpty(_latestReleaseUrl))
            {
                Application.OpenURL(_latestReleaseUrl);
                return;
            }
            if (!_checkingUpdate)
                StartCoroutine(CheckForAppUpdateCoroutine(silent: false));
        }

        private System.Collections.IEnumerator CheckForAppUpdateCoroutine(bool silent)
        {
            _checkingUpdate = true;
            if (!silent && _updateCheckLabel != null)
                _updateCheckLabel.text = "CHECKING...";

            if (Application.internetReachability == NetworkReachability.NotReachable)
            {
                if (_updateCheckLabel != null) _updateCheckLabel.text = $"OFFLINE ({CurrentAppVersionTag})";
                if (_updateCheckBtn != null) SetButtonAccentColor(_updateCheckBtn, new Color(0.18f, 0.19f, 0.22f, 0.96f), Palette.TextMuted);
                _checkingUpdate = false;
                yield break;
            }

            using (var req = UnityEngine.Networking.UnityWebRequest.Get("https://api.github.com/repos/asdasdzx55/StrikeZoneFPS/releases/latest"))
            {
                req.timeout = 8;
                req.SetRequestHeader("User-Agent", "StrikeZoneFPS-App");
                yield return req.SendWebRequest();

                if (req.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
                {
                    string json = req.downloadHandler.text ?? "";
                    string remoteTag = ExtractJsonStringField(json, "tag_name");
                    string htmlUrl = ExtractJsonStringField(json, "html_url");
                    if (!string.IsNullOrEmpty(htmlUrl)) _latestReleaseUrl = htmlUrl;

                    int remoteNum = ParseVersionNumber(remoteTag);
                    if (remoteNum > CurrentAppVersionNum)
                    {
                        _hasNewerUpdate = true;
                        if (_updateCheckLabel != null) _updateCheckLabel.text = $"UPDATE {remoteTag}!";
                        if (_updateCheckBtn != null) SetButtonAccentColor(_updateCheckBtn, Palette.HealthGreen, Palette.Shadow);
                        ShowFloatingPopup($"NEW UPDATE {remoteTag} AVAILABLE!", Palette.HealthGreen);
                    }
                    else
                    {
                        _hasNewerUpdate = false;
                        if (_updateCheckLabel != null) _updateCheckLabel.text = $"UP TO DATE ({CurrentAppVersionTag})";
                        if (_updateCheckBtn != null) SetButtonAccentColor(_updateCheckBtn, new Color(0.10f, 0.22f, 0.18f, 0.96f), Palette.HealthGreen);
                    }
                }
                else if (!silent)
                {
                    if (_updateCheckLabel != null) _updateCheckLabel.text = $"CHECK FAILED ({CurrentAppVersionTag})";
                    if (_updateCheckBtn != null) SetButtonAccentColor(_updateCheckBtn, new Color(0.28f, 0.18f, 0.14f, 0.96f), Palette.Accent);
                }
            }
            _checkingUpdate = false;
        }

        private static string ExtractJsonStringField(string json, string field)
        {
            string key = $"\"{field}\"";
            int idx = json.IndexOf(key, System.StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return "";
            int colon = json.IndexOf(':', idx + key.Length);
            if (colon < 0) return "";
            int q1 = json.IndexOf('"', colon + 1);
            if (q1 < 0) return "";
            int q2 = json.IndexOf('"', q1 + 1);
            if (q2 <= q1) return "";
            return json.Substring(q1 + 1, q2 - q1 - 1);
        }

        private static int ParseVersionNumber(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return 0;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < tag.Length; i++)
                if (char.IsDigit(tag[i])) sb.Append(tag[i]);
            return int.TryParse(sb.ToString(), out int v) ? v : 0;
        }

        private void SwitchLobbyTab(int tab)
        {
            if (tab != 3)
            {
                StopQrScanner();
                if (_qrShowModal != null) _qrShowModal.SetActive(false);
            }
            _activeLobbyTab = Mathf.Clamp(tab, 0, 4);
            if (_lobbyPagePlay != null) _lobbyPagePlay.SetActive(_activeLobbyTab == 0);
            if (_lobbyPageWeapons != null) _lobbyPageWeapons.SetActive(_activeLobbyTab == 1);
            if (_lobbyPageMaps != null) _lobbyPageMaps.SetActive(_activeLobbyTab == 2);
            if (_lobbyPageOnline != null) _lobbyPageOnline.SetActive(_activeLobbyTab == 3);
            if (_lobbyPageProfile != null) _lobbyPageProfile.SetActive(_activeLobbyTab == 4);

            SetButtonAccentColor(_tabPlayBtn, _activeLobbyTab == 0 ? Palette.Accent : Palette.PanelMid, _activeLobbyTab == 0 ? Palette.Shadow : Palette.TextLight);
            SetButtonAccentColor(_tabWeaponsBtn, _activeLobbyTab == 1 ? Palette.Accent : Palette.PanelMid, _activeLobbyTab == 1 ? Palette.Shadow : Palette.TextLight);
            SetButtonAccentColor(_tabMapsBtn, _activeLobbyTab == 2 ? Palette.Accent : Palette.PanelMid, _activeLobbyTab == 2 ? Palette.Shadow : Palette.TextLight);
            SetButtonAccentColor(_tabOnlineBtn, _activeLobbyTab == 3 ? Palette.HealthGreen : Palette.PanelMid, _activeLobbyTab == 3 ? Palette.Shadow : Palette.TextLight);
            SetButtonAccentColor(_tabProfileBtn, _activeLobbyTab == 4 ? Palette.ArmorBlue : Palette.PanelMid, _activeLobbyTab == 4 ? Palette.Shadow : Palette.TextLight);

            RefreshTitleLobbyVisuals();
            RefreshOnlineRoomVisuals();
            RefreshProfilePageVisuals();
        }

        private void FlashPlayLockHint(string arMsg)
        {
            if (_playLockHintAr == null) return;
            _playLockHintAr.color = Palette.DangerRed;
            _playLockHintAr.text = ArabicShaper.Shape(arMsg);
        }

        private void OnWeaponCarouselActionClicked()
        {
            if (GameLoop.Instance == null) return;
            if (_armoryCategory == 3)
            {
                PlayerSkinDef ps = PlayerSkinCatalog.Skins[Mathf.Clamp(_playerSkinCarouselIndex, 0, PlayerSkinCatalog.Skins.Length - 1)];
                bool ok = GameLoop.Instance.BuyOrEquipPlayerSkin(ps.id);
                if (ok) AudioManager.Instance?.PlayBuyConfirm();
                else AudioManager.Instance?.PlayDryFire();
                if (_wepStatusFeedbackText != null)
                {
                    _wepStatusFeedbackText.text = ok
                        ? $"OPERATOR EQUIPPED: {ps.displayName} — APPLIED TO YOUR CHARACTER & HANDS!"
                        : $"NEED ${ps.cost - GameLoop.Instance.WalletCash:N0} MORE FOR {ps.displayName}!";
                    _wepStatusFeedbackText.color = ok ? Palette.HealthGreen : Palette.DangerRed;
                }
                RefreshTitleLobbyVisuals();
                return;
            }
            if (_armoryCategory == 2)
            {
                WeaponSkinDef sk = WeaponSkinCatalog.Skins[Mathf.Clamp(_skinCarouselIndex, 0, WeaponSkinCatalog.Skins.Length - 1)];
                bool ok = GameLoop.Instance.BuyOrEquipSkin(sk.id);
                if (ok) AudioManager.Instance?.PlayBuyConfirm();
                else AudioManager.Instance?.PlayDryFire();
                if (_wepStatusFeedbackText != null)
                {
                    _wepStatusFeedbackText.text = ok
                        ? $"SKIN EQUIPPED: {sk.displayName} — APPLIED TO YOUR WEAPON!"
                        : $"NEED ${sk.cost - GameLoop.Instance.WalletCash:N0} MORE FOR {sk.displayName}!";
                    _wepStatusFeedbackText.color = ok ? Palette.HealthGreen : Palette.DangerRed;
                }
                RefreshTitleLobbyVisuals();
                return;
            }
            if (_armoryCategory == 1)
            {
                GrenadeStoreEntry ge = MenuGrenades[Mathf.Clamp(_grenadeCarouselIndex, 0, MenuGrenades.Length - 1)];
                if (ge.isArmorUpgrade)
                {
                    if (GameLoop.Instance.BuyArmorUpgrade())
                    {
                        AudioManager.Instance?.PlayBuyConfirm();
                        if (_wepStatusFeedbackText != null)
                        {
                            _wepStatusFeedbackText.text = $"ARMOR UPGRADED! {GameLoop.ArmorTierLabels[GameLoop.Instance.ArmorTier]} ({GameLoop.Instance.StartingArmor} AP • {Mathf.RoundToInt(GameLoop.Instance.ArmorAbsorbRatio * 100)}% ABSORB)";
                            _wepStatusFeedbackText.color = Palette.HealthGreen;
                        }
                    }
                    else
                    {
                        AudioManager.Instance?.PlayDryFire();
                        int next = GameLoop.Instance.ArmorTier + 1;
                        if (_wepStatusFeedbackText != null)
                        {
                            _wepStatusFeedbackText.text = next >= GameLoop.ArmorTierValues.Length
                                ? "ARMOR VEST ALREADY MAXED (LV4 — 100 AP)!"
                                : $"NEED ${GameLoop.ArmorTierCosts[next] - GameLoop.Instance.WalletCash:N0} MORE!";
                            _wepStatusFeedbackText.color = Palette.DangerRed;
                        }
                    }
                }
                else if (ge.isBeltUpgrade)
                {
                    if (GameLoop.Instance.BuyGrenadeBeltUpgrade())
                    {
                        AudioManager.Instance?.PlayBuyConfirm();
                        if (_wepStatusFeedbackText != null)
                        {
                            _wepStatusFeedbackText.text = $"BELT UPGRADED! NOW CARRY +{GameLoop.Instance.BonusGrenades} EXTRA GRENADES ({3 + GameLoop.Instance.BonusGrenades} START)";
                            _wepStatusFeedbackText.color = Palette.HealthGreen;
                        }
                    }
                    else
                    {
                        AudioManager.Instance?.PlayDryFire();
                        if (_wepStatusFeedbackText != null)
                        {
                            _wepStatusFeedbackText.text = GameLoop.Instance.BonusGrenades >= 2
                                ? "GRENADE BELT ALREADY MAXED (+2 EXTRA)!"
                                : $"NEED ${GameLoop.GrenadeBeltUpgradeCost - GameLoop.Instance.WalletCash:N0} MORE!";
                            _wepStatusFeedbackText.color = Palette.DangerRed;
                        }
                    }
                }
                else
                {
                    GrenadeSpec sp = FragGrenade.GetSpec(ge.type);
                    bool ok = GameLoop.Instance.BuyOrEquipGrenade(ge.type);
                    if (ok) AudioManager.Instance?.PlayBuyConfirm();
                    else AudioManager.Instance?.PlayDryFire();
                    if (_wepStatusFeedbackText != null)
                    {
                        _wepStatusFeedbackText.text = ok
                            ? $"GRENADE EQUIPPED: {sp.displayName}"
                            : $"NEED ${sp.cost - GameLoop.Instance.WalletCash:N0} MORE FOR {sp.shortLabel}!";
                        _wepStatusFeedbackText.color = ok ? Palette.HealthGreen : Palette.DangerRed;
                    }
                }
                RefreshTitleLobbyVisuals();
                return;
            }
            MenuWeaponEntry entry = MenuWeapons[Mathf.Clamp(_weaponCarouselIndex, 0, MenuWeapons.Length - 1)];
            WeaponConfig cfg = entry.factory();

            if (GameLoop.Instance.IsWeaponUnlocked(cfg.id))
            {
                AudioManager.Instance?.PlayUiClick();
                GameLoop.Instance.SelectWeaponIfUnlocked(cfg);
                if (_wepStatusFeedbackText != null)
                {
                    _wepStatusFeedbackText.text = $"EQUIPPED {cfg.displayName}";
                    _wepStatusFeedbackText.color = Palette.HealthGreen;
                }
            }
            else if (GameLoop.Instance.TryPurchaseWeaponInLobby(cfg, out string msg))
            {
                if (_wepStatusFeedbackText != null)
                {
                    _wepStatusFeedbackText.text = msg;
                    _wepStatusFeedbackText.color = Palette.HealthGreen;
                }
            }
            else
            {
                AudioManager.Instance?.PlayDryFire();
                if (_wepStatusFeedbackText != null)
                {
                    _wepStatusFeedbackText.text = $"{msg} — EARN POINTS IN STORY OR WATCH AD!";
                    _wepStatusFeedbackText.color = Palette.DangerRed;
                }
            }
            RefreshTitleLobbyVisuals();
        }

        private void OnMapCarouselSelectClicked()
        {
            if (GameLoop.Instance == null) return;
            if (_draftMode == GameModeType.StoryCampaign)
            {
                int ep = Mathf.Clamp(_mapCarouselIndex, 0, StoryMissionManager.Episodes.Length - 1);
                if (GameLoop.Instance.IsEpisodeUnlocked(ep))
                {
                    AudioManager.Instance?.PlayUiClick();
                    GameLoop.Instance.SetStoryEpisode(ep);
                    SwitchLobbyTab(0);
                }
                else
                {
                    AudioManager.Instance?.PlayDryFire();
                }
            }
            else
            {
                AudioManager.Instance?.PlayUiClick();
                _draftMap = Mathf.Clamp(_mapCarouselIndex, 0, GameLoop.MapSceneNames.Length - 1);
                GameLoop.Instance.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty);
                SwitchLobbyTab(0);
            }
        }

        private void RefreshTitleLobbyVisuals()
        {
            if (GameLoop.Instance != null)
            {
                _draftMode = GameLoop.Instance.SelectedMode;
                _draftSide = GameLoop.Instance.PlayerTeam;
                _draftDuration = GameLoop.Instance.SelectedDurationSeconds;
                _draftMap = GameLoop.Instance.SelectedMapIndex;
                _draftPrimary = GameLoop.Instance.SelectedPrimaryIndex;
                _draftSecondary = GameLoop.Instance.SelectedSecondaryIndex;
                _draftDifficulty = (int)GameLoop.Instance.SelectedDifficulty;
            }

            bool skirmishOk = GameLoop.Instance == null || GameLoop.Instance.AreSkirmishModesUnlocked;
            bool vip = StoreManager.Instance != null && StoreManager.Instance.HasVipPass;
            bool isStory = _draftMode == GameModeType.StoryCampaign;

            if (_lobbyWalletText != null && GameLoop.Instance != null)
                _lobbyWalletText.text = vip ? $"VIP  |  ${GameLoop.Instance.WalletCash:N0}" : $"WALLET: ${GameLoop.Instance.WalletCash:N0}";

            if (_lobbyVipBtn != null && _lobbyVipBtnLabel != null)
            {
                SetButtonAccentColor(_lobbyVipBtn, vip ? Palette.HealthGreen : Palette.Accent, Palette.Shadow);
                _lobbyVipBtnLabel.text = vip ? "VIP ACTIVE" : $"VIP {StoreManager.VipPriceText}";
            }

            // Tab 0 (Play) updates
            SetButtonAccentColor(_modeStoryBtn, isStory ? Palette.HealthGreen : Palette.PanelMid, isStory ? Palette.Shadow : Palette.TextLight);
            if (!skirmishOk)
            {
                SetButtonAccentColor(_modeTdmBtn, new Color(0.11f, 0.13f, 0.16f, 0.9f), Palette.TextMuted);
                SetButtonAccentColor(_modeBombBtn, new Color(0.11f, 0.13f, 0.16f, 0.9f), Palette.TextMuted);
                SetButtonAccentColor(_modeZombieBtn, new Color(0.11f, 0.13f, 0.16f, 0.9f), Palette.TextMuted);
                if (_modeTdmLbl != null) _modeTdmLbl.text = "TEAM  [EP 01 LOCK]";
                if (_modeBombLbl != null) _modeBombLbl.text = "BOMB  [EP 01 LOCK]";
                if (_modeZombieLbl != null) _modeZombieLbl.text = "ZOMBIE  [EP 01 LOCK]";
                if (_playLockHintAr != null && string.IsNullOrEmpty(_playLockHintAr.text))
                {
                    _playLockHintAr.color = Palette.Accent;
                    _playLockHintAr.text = ArabicShaper.Shape("ابدأ طور القصة (الحلقة 1) واجمع النقاط لشراء الأسلحة");
                }
            }
            else
            {
                SetButtonAccentColor(_modeTdmBtn, _draftMode == GameModeType.TeamDeathmatch ? Palette.Accent : Palette.PanelMid, _draftMode == GameModeType.TeamDeathmatch ? Palette.Shadow : Palette.TextLight);
                SetButtonAccentColor(_modeBombBtn, _draftMode == GameModeType.BombDefusal ? Palette.DangerRed : Palette.PanelMid, _draftMode == GameModeType.BombDefusal ? Palette.TextLight : Palette.TextLight);
                SetButtonAccentColor(_modeZombieBtn, _draftMode == GameModeType.ZombieSurvival ? new Color(0.18f, 0.56f, 0.30f, 1f) : Palette.PanelMid, Palette.TextLight);
                if (_modeTdmLbl != null) _modeTdmLbl.text = "TEAM MATCH";
                if (_modeBombLbl != null) _modeBombLbl.text = "BOMB PLANT";
                if (_modeZombieLbl != null) _modeZombieLbl.text = "ZOMBIE SURVIVAL";
                if (_playLockHintAr != null)
                {
                    _playLockHintAr.color = Palette.HealthGreen;
                    _playLockHintAr.text = ArabicShaper.Shape("جميع الأطوار مفتوحة! اختر المهمة وعدد اللاعبين والسلاح");
                }
            }

            if (_squadCountRowObj != null) _squadCountRowObj.SetActive(!isStory);
            bool isZom = _draftMode == GameModeType.ZombieSurvival;
            if (_teamSizeRowObj != null) _teamSizeRowObj.SetActive(!isStory && !isZom);
            if (_zombieCountRowObj != null) _zombieCountRowObj.SetActive(!isStory && isZom);

            if (GameLoop.Instance != null)
            {
                for (int i = 0; i < _teamSizeBtnImgs.Length; i++)
                    if (_teamSizeBtnImgs[i] != null)
                        _teamSizeBtnImgs[i].color = (GameLoop.Instance.SelectedPlayersPerTeam == (i + 1)) ? Palette.Accent : Palette.PanelMid;

                for (int a = 0; a < _zombieAllyBtnImgs.Length; a++)
                    if (_zombieAllyBtnImgs[a] != null)
                        _zombieAllyBtnImgs[a].color = (GameLoop.Instance.SelectedZombieAllies == a) ? Palette.HealthGreen : Palette.PanelMid;

                if (_zombieEnemyValText != null)
                    _zombieEnemyValText.text = $"{GameLoop.Instance.SelectedZombieEnemies} ZOMBIES";
            }

            if (_sideRowObj != null) _sideRowObj.SetActive(!isStory && !isZom);
            if (_sideSwatBtnImg != null) _sideSwatBtnImg.color = _draftSide == TeamSide.Swat ? Palette.ArmorBlue : Palette.PanelMid;
            if (_sideHostileBtnImg != null) _sideHostileBtnImg.color = _draftSide == TeamSide.Hostile ? Palette.DangerRed : Palette.PanelMid;

            for (int i = 0; i < _diffBtnImgs.Length; i++)
            {
                if (_diffBtnImgs[i] == null) continue;
                Color sel = i == 0 ? Palette.HealthGreen : (i == 2 ? Palette.DangerRed : Palette.Accent);
                _diffBtnImgs[i].color = _draftDifficulty == i ? sel : Palette.PanelMid;
            }
            for (int i = 0; i < _timerBtnImgs.Length; i++)
            {
                if (_timerBtnImgs[i] != null)
                    _timerBtnImgs[i].color = Mathf.Abs(_draftDuration - _timerOptions[i]) < 5f ? Palette.Accent : Palette.PanelMid;
            }

            // Tab 0 Right Showcase
            if (isStory)
            {
                int selEp = GameLoop.Instance != null ? GameLoop.Instance.SelectedStoryEpisode : 0;
                StoryEpisodeDef epd = StoryMissionManager.GetEpisode(selEp);
                if (_playPreviewImg != null) _playPreviewImg.sprite = LoadLobbySprite(GetSceneThumbPath(epd.sceneName));
                if (_playPreviewTagText != null) _playPreviewTagText.text = $"{epd.code}  •  {epd.sceneName.ToUpperInvariant()}";
                if (_playStageTitleAr != null) _playStageTitleAr.text = ArabicShaper.Shape(epd.titleAr);
                if (_playStageDescAr != null) _playStageDescAr.text = ArabicShaper.ShapeParagraph(epd.storyNarrativeAr, 50);
            }
            else
            {
                int mi = Mathf.Clamp(_draftMap, 0, ArenaTitlesAr.Length - 1);
                if (_playPreviewImg != null) _playPreviewImg.sprite = LoadLobbySprite($"LobbyUI/Map_{mi}");
                string modeLabel = _draftMode == GameModeType.ZombieSurvival ? "ZOMBIE" : (_draftMode == GameModeType.BombDefusal ? "BOMB DEFUSAL" : "TEAM MATCH");
                if (_playPreviewTagText != null) _playPreviewTagText.text = $"{modeLabel}  •  {GameLoop.MapSceneNames[mi].Replace("PubgVillage", "ValleyVillage").Replace("District", "").Replace("Yard", "").ToUpperInvariant()}";
                if (_playStageTitleAr != null) _playStageTitleAr.text = ArabicShaper.Shape(ArenaTitlesAr[mi]);
                string modeRuleAr = _draftMode switch
                {
                    GameModeType.BombDefusal => "القانون: الفوز بزرع/انفجار القنبلة أو فكّها — إعادة النزول مفتوحة بدون حد موت!",
                    GameModeType.ZombieSurvival => "القانون: اصمد أمام الموجات حتى نهاية الوقت — لديك 3 محاولات إحياء.",
                    _ => "القانون: أول فريق يصل لـ 15 قتلة يفوز — إعادة النزول مفتوحة بدون حد موت!"
                };
                if (_playStageDescAr != null) _playStageDescAr.text = ArabicShaper.ShapeParagraph(ArenaDescsAr[mi] + "\n" + modeRuleAr, 50);
            }

            if (_playLoadoutText != null && GameLoop.Instance != null)
            {
                string pName = GameLoop.Instance.HasUnlockedAnyPrimary
                    ? GameLoop.Instance.CreateSelectedPrimary().displayName
                    : "PISTOL ONLY (UNLOCK RIFLES IN ARMORY)";
                string sName = (GameLoop.Instance.IsWeaponUnlocked("deagle_gold") && _draftSecondary == 1)
                    ? "DESERT EAGLE"
                    : ((GameLoop.Instance.IsWeaponUnlocked("glock18_auto") && _draftSecondary == 2) ? "G18C AUTO" : "M1911");
                _playLoadoutText.text = $"EQUIPPED:  {pName}   +   {sName}";
            }

            RefreshWeaponCarouselVisuals();
            RefreshMapCarouselVisuals();
        }

        private void RefreshWeaponCarouselVisuals()
        {
            if (_wepCarImg == null || GameLoop.Instance == null) return;
            if (_wepStripRowObj != null) _wepStripRowObj.SetActive(_armoryCategory == 0);
            if (_grenadeStripRowObj != null) _grenadeStripRowObj.SetActive(_armoryCategory == 1);
            if (_skinStripRowObj != null) _skinStripRowObj.SetActive(_armoryCategory == 2);
            if (_playerSkinStripRowObj != null) _playerSkinStripRowObj.SetActive(_armoryCategory == 3);
            if (_armoryCatWeaponsBtn != null)
                SetButtonAccentColor(_armoryCatWeaponsBtn, _armoryCategory == 0 ? Palette.Accent : Palette.PanelMid, _armoryCategory == 0 ? Palette.Shadow : Palette.TextLight);
            if (_armoryCatGrenadesBtn != null)
                SetButtonAccentColor(_armoryCatGrenadesBtn, _armoryCategory == 1 ? Palette.HealthGreen : Palette.PanelMid, _armoryCategory == 1 ? Palette.Shadow : Palette.TextLight);
            if (_armoryCatSkinsBtn != null)
                SetButtonAccentColor(_armoryCatSkinsBtn, _armoryCategory == 2 ? Palette.ArmorBlue : Palette.PanelMid, _armoryCategory == 2 ? Palette.Shadow : Palette.TextLight);
            if (_armoryCatPlayerSkinsBtn != null)
                SetButtonAccentColor(_armoryCatPlayerSkinsBtn, _armoryCategory == 3 ? new Color(0.76f, 0.42f, 1.0f, 1f) : Palette.PanelMid, _armoryCategory == 3 ? Palette.Shadow : Palette.TextLight);

            if (_armoryCategory == 1)
            {
                RefreshGrenadeStoreVisuals();
                return;
            }
            if (_armoryCategory == 2)
            {
                RefreshSkinStoreVisuals();
                return;
            }
            if (_armoryCategory == 3)
            {
                RefreshPlayerSkinStoreVisuals();
                return;
            }

            string[] wLabels = { "DAMAGE", "FIRE RATE", "RANGE", "MOBILITY" };
            for (int i = 0; i < 4; i++)
                if (_wepStatLabels[i] != null) _wepStatLabels[i].text = wLabels[i];

            _weaponCarouselIndex = Mathf.Clamp(_weaponCarouselIndex, 0, MenuWeapons.Length - 1);
            MenuWeaponEntry entry = MenuWeapons[_weaponCarouselIndex];
            WeaponConfig cfg = entry.factory();

            bool unlocked = GameLoop.Instance.IsWeaponUnlocked(cfg.id);
            bool equipped = unlocked && IsMenuWeaponEquipped(cfg);
            int wallet = GameLoop.Instance.WalletCash;
            bool canAfford = wallet >= cfg.cost;

            _wepCarImg.sprite = LoadLobbySprite(entry.spritePath);
            _wepCarCatText.text = entry.category;
            _wepCarTitleText.text = cfg.displayName;
            _wepCarDescArText.text = ArabicShaper.ShapeParagraph(entry.arabicDesc, 52);

            if (equipped)
            {
                _wepCarPriceBadgeBg.color = Palette.HealthGreen;
                _wepCarPriceBadgeText.color = Palette.Shadow;
                _wepCarPriceBadgeText.text = "EQUIPPED [ACTIVE]";
            }
            else if (unlocked)
            {
                _wepCarPriceBadgeBg.color = Palette.ArmorBlue;
                _wepCarPriceBadgeText.color = Palette.Shadow;
                _wepCarPriceBadgeText.text = "OWNED — READY TO EQUIP";
            }
            else
            {
                _wepCarPriceBadgeBg.color = canAfford ? Palette.Accent : Palette.DangerRed;
                _wepCarPriceBadgeText.color = canAfford ? Palette.Shadow : Palette.TextLight;
                _wepCarPriceBadgeText.text = $"LOCKED  •  PRICE: ${cfg.cost:N0}";
            }

            // Visual 4 Stat Bars
            float totalDmg = cfg.damage * Mathf.Max(1, cfg.pellets);
            float rpm = cfg.fireInterval > 0f ? 60f / cfg.fireInterval : 0f;
            float dmg01 = Mathf.Clamp01(totalDmg / 152f);
            float rof01 = Mathf.Clamp01(rpm / 840f);
            float rng01 = Mathf.Clamp01(cfg.range / 175f);
            float mob01 = Mathf.Clamp01((cfg.moveSpeedMult - 0.80f) / 0.30f);
            float[] fills = { dmg01, rof01, rng01, mob01 };
            string[] vals = {
                cfg.pellets > 1 ? $"{cfg.damage}x{cfg.pellets}" : $"{cfg.damage}",
                $"{Mathf.RoundToInt(rpm)} RPM",
                $"{Mathf.RoundToInt(cfg.range)}m",
                $"{Mathf.RoundToInt(cfg.moveSpeedMult * 100)}%"
            };
            for (int i = 0; i < 4; i++)
            {
                _wepStatBars[i].fillAmount = fills[i];
                _wepStatValTexts[i].text = vals[i];
            }

            if (equipped)
                SetButtonAccentColor(_wepActionBtn, Palette.HealthGreen, Palette.Shadow);
            else if (unlocked)
                SetButtonAccentColor(_wepActionBtn, Palette.ArmorBlue, Palette.Shadow);
            else if (canAfford)
                SetButtonAccentColor(_wepActionBtn, Palette.Accent, Palette.Shadow);
            else
                SetButtonAccentColor(_wepActionBtn, new Color(0.28f, 0.14f, 0.16f, 0.96f), Palette.TextLight);

            _wepActionBtnText.text = equipped
                ? "CURRENTLY EQUIPPED"
                : (unlocked ? "EQUIP WEAPON" : (canAfford ? $"BUY & UNLOCK  (${cfg.cost:N0})" : $"LOCKED  —  NEED ${cfg.cost - wallet:N0} MORE"));

            for (int i = 0; i < _wepStripBtns.Length; i++)
            {
                if (_wepStripBtns[i] == null) continue;
                WeaponConfig c = MenuWeapons[i].factory();
                bool u = GameLoop.Instance.IsWeaponUnlocked(c.id);
                bool eq = u && IsMenuWeaponEquipped(c);
                bool focused = i == _weaponCarouselIndex;
                Color bg = focused ? Palette.Accent : (eq ? Palette.HealthGreen : (u ? Palette.CharacterPrimary : new Color(0.11f, 0.13f, 0.17f, 0.92f)));
                Color tc = (focused || eq) ? Palette.Shadow : (u ? Palette.TextLight : Palette.TextMuted);
                SetButtonAccentColor(_wepStripBtns[i], bg, tc);
                var lbl = _wepStripBtns[i].GetComponentInChildren<TMP_Text>();
                if (lbl != null)
                    lbl.text = u ? $"{MenuWeapons[i].title.Split(' ')[0]}{(eq ? "\n[ON]" : "")}" : $"{MenuWeapons[i].title.Split(' ')[0]}\n${c.cost:N0}";
            }
        }

        private void RefreshGrenadeStoreVisuals()
        {
            _grenadeCarouselIndex = Mathf.Clamp(_grenadeCarouselIndex, 0, MenuGrenades.Length - 1);
            GrenadeStoreEntry ge = MenuGrenades[_grenadeCarouselIndex];
            int wallet = GameLoop.Instance.WalletCash;
            int bonus = GameLoop.Instance.BonusGrenades;

            _wepCarImg.sprite = LoadLobbySprite(ge.spritePath);
            _wepCarCatText.text = ge.category;
            _wepCarTitleText.text = ge.title;
            _wepCarDescArText.text = ArabicShaper.ShapeParagraph(ge.arabicDesc, 52);

            string[] gLabels = { "BLAST DMG", "RADIUS", "FIRE / DUR", "START CARRY" };
            for (int i = 0; i < 4; i++)
                if (_wepStatLabels[i] != null) _wepStatLabels[i].text = gLabels[i];

            if (ge.isArmorUpgrade)
            {
                int tier = GameLoop.Instance.ArmorTier;
                bool maxed = tier >= GameLoop.ArmorTierValues.Length - 1;
                int nextCost = maxed ? 0 : GameLoop.ArmorTierCosts[tier + 1];
                bool canAfford = !maxed && wallet >= nextCost;
                _wepCarPriceBadgeBg.color = maxed ? Palette.HealthGreen : (canAfford ? Palette.Accent : Palette.DangerRed);
                _wepCarPriceBadgeText.color = (maxed || canAfford) ? Palette.Shadow : Palette.TextLight;
                _wepCarPriceBadgeText.text = maxed ? "MAXED • LV4 (100 AP)" : $"LV{tier + 1} → LV{tier + 2}  •  ${nextCost:N0}";

                float ap = GameLoop.Instance.StartingArmor;
                float abs = GameLoop.Instance.ArmorAbsorbRatio;
                float[] fills = { ap / 100f, abs / 0.55f, (tier + 1) / 4f, 1f };
                string[] vals = { $"{ap:F0} AP", $"{Mathf.RoundToInt(abs * 100)}%", $"LV {tier + 1}/4", "ALL MODES" };
                string[] aLabels = { "START ARMOR", "DMG ABSORB", "ARMOR TIER", "COVERAGE" };
                for (int i = 0; i < 4; i++)
                {
                    if (_wepStatLabels[i] != null) _wepStatLabels[i].text = aLabels[i];
                    _wepStatBars[i].fillAmount = fills[i];
                    _wepStatValTexts[i].text = vals[i];
                }
                SetButtonAccentColor(_wepActionBtn, maxed ? Palette.HealthGreen : (canAfford ? Palette.Accent : new Color(0.28f, 0.14f, 0.16f, 0.96f)), (maxed || canAfford) ? Palette.Shadow : Palette.TextLight);
                _wepActionBtnText.text = maxed ? "BALLISTIC ARMOR MAXED (LV4)" : (canAfford ? $"UPGRADE TO LV{tier + 2}  (${nextCost:N0})" : $"NEED ${nextCost - wallet:N0} MORE");
            }
            else if (ge.isBeltUpgrade)
            {
                bool maxed = bonus >= 2;
                bool canAfford = wallet >= GameLoop.GrenadeBeltUpgradeCost;
                _wepCarPriceBadgeBg.color = maxed ? Palette.HealthGreen : (canAfford ? Palette.Accent : Palette.DangerRed);
                _wepCarPriceBadgeText.color = (maxed || canAfford) ? Palette.Shadow : Palette.TextLight;
                _wepCarPriceBadgeText.text = maxed ? $"MAXED (+{bonus} EXTRA)" : $"UPGRADE  •  ${GameLoop.GrenadeBeltUpgradeCost:N0}";

                float[] fills = { 0f, 0f, bonus / 2f, (3 + bonus) / 5f };
                string[] vals = { "GEAR", "PASSIVE", $"+{bonus}/2", $"{3 + bonus} GREN" };
                for (int i = 0; i < 4; i++) { _wepStatBars[i].fillAmount = fills[i]; _wepStatValTexts[i].text = vals[i]; }

                SetButtonAccentColor(_wepActionBtn, maxed ? Palette.HealthGreen : (canAfford ? Palette.Accent : new Color(0.28f, 0.14f, 0.16f, 0.96f)), (maxed || canAfford) ? Palette.Shadow : Palette.TextLight);
                _wepActionBtnText.text = maxed ? "GRENADE BELT MAXED (5 START)" : (canAfford ? $"BUY +1 CARRY  (${GameLoop.GrenadeBeltUpgradeCost:N0})" : $"NEED ${GameLoop.GrenadeBeltUpgradeCost - wallet:N0} MORE");
            }
            else
            {
                GrenadeSpec sp = FragGrenade.GetSpec(ge.type);
                bool gUnlocked = GameLoop.Instance.IsGrenadeUnlocked(ge.type);
                bool eq = GameLoop.Instance.SelectedGrenadeType == ge.type;
                bool canAfford = wallet >= sp.cost;

                _wepCarPriceBadgeBg.color = eq ? Palette.HealthGreen : (gUnlocked ? Palette.ArmorBlue : (canAfford ? Palette.Accent : Palette.DangerRed));
                _wepCarPriceBadgeText.color = (eq || gUnlocked || canAfford) ? Palette.Shadow : Palette.TextLight;
                _wepCarPriceBadgeText.text = eq ? "EQUIPPED [KEY G]" : (gUnlocked ? "OWNED — EQUIP" : $"LOCKED  •  ${sp.cost:N0}");

                float dmgF = ge.type == GrenadeType.HeavyHE ? 1f : (ge.type == GrenadeType.Incendiary ? 0.55f : 0.62f);
                float radF = ge.type == GrenadeType.HeavyHE ? 1f : (ge.type == GrenadeType.Incendiary ? 0.75f : 0.60f);
                float durF = ge.type == GrenadeType.Incendiary ? 1f : 0.15f;
                float carryF = (3 + bonus) / 5f;
                string dmgT = ge.type == GrenadeType.HeavyHE ? "250+" : (ge.type == GrenadeType.Incendiary ? "32 DPS" : "148 DMG");
                string radT = ge.type == GrenadeType.HeavyHE ? "11.0m" : (ge.type == GrenadeType.Incendiary ? "7.2m" : "6.8m");
                string durT = ge.type == GrenadeType.Incendiary ? "6.5s BURN" : "INSTANT";
                float[] fills = { dmgF, radF, durF, carryF };
                string[] vals = { dmgT, radT, durT, $"{3 + bonus} GREN" };
                for (int i = 0; i < 4; i++) { _wepStatBars[i].fillAmount = fills[i]; _wepStatValTexts[i].text = vals[i]; }

                SetButtonAccentColor(_wepActionBtn, eq ? Palette.HealthGreen : (gUnlocked ? Palette.ArmorBlue : (canAfford ? Palette.Accent : new Color(0.28f, 0.14f, 0.16f, 0.96f))), (eq || gUnlocked || canAfford) ? Palette.Shadow : Palette.TextLight);
                _wepActionBtnText.text = eq ? "CURRENTLY EQUIPPED" : (gUnlocked ? $"EQUIP {sp.shortLabel}" : (canAfford ? $"BUY & EQUIP  (${sp.cost:N0})" : $"LOCKED — NEED ${sp.cost - wallet:N0}"));
            }

            for (int g = 0; g < _grenadeStripBtns.Length; g++)
            {
                if (_grenadeStripBtns[g] == null) continue;
                GrenadeStoreEntry item = MenuGrenades[g];
                bool focused = g == _grenadeCarouselIndex;
                bool activeEq = !item.isBeltUpgrade && GameLoop.Instance.SelectedGrenadeType == item.type;
                bool own = item.isBeltUpgrade ? bonus >= 2 : GameLoop.Instance.IsGrenadeUnlocked(item.type);
                Color bg = focused ? Palette.Accent : (activeEq ? Palette.HealthGreen : (own ? Palette.CharacterPrimary : new Color(0.11f, 0.13f, 0.17f, 0.92f)));
                Color tc = (focused || activeEq) ? Palette.Shadow : Palette.TextLight;
                SetButtonAccentColor(_grenadeStripBtns[g], bg, tc);
                var gl = _grenadeStripBtns[g].GetComponentInChildren<TMP_Text>();
                if (gl != null)
                {
                    if (item.isArmorUpgrade)
                    {
                        int t = GameLoop.Instance.ArmorTier;
                        gl.text = t >= GameLoop.ArmorTierValues.Length - 1 ? "ARMOR LV4 [MAX]" : $"ARMOR LV{t + 2} ${GameLoop.ArmorTierCosts[t + 1]:N0}";
                    }
                    else if (item.isBeltUpgrade)
                        gl.text = bonus >= 2 ? "BELT +2 [MAX]" : $"BELT +{bonus + 1}  ${GameLoop.GrenadeBeltUpgradeCost:N0}";
                    else
                    {
                        GrenadeSpec sp = FragGrenade.GetSpec(item.type);
                        gl.text = activeEq ? $"{sp.shortLabel} [ON]" : (own ? $"{sp.shortLabel} [OWNED]" : $"{sp.shortLabel}  ${sp.cost:N0}");
                    }
                }
            }
        }

        private void RefreshSkinStoreVisuals()
        {
            _skinCarouselIndex = Mathf.Clamp(_skinCarouselIndex, 0, WeaponSkinCatalog.Skins.Length - 1);
            WeaponSkinDef sk = WeaponSkinCatalog.Skins[_skinCarouselIndex];
            int wallet = GameLoop.Instance.WalletCash;
            bool unlocked = GameLoop.Instance.IsSkinUnlocked(sk.id);
            bool eq = GameLoop.Instance.ActiveSkinId == sk.id;
            bool canAfford = wallet >= sk.cost;

            _wepCarImg.sprite = LoadLobbySprite(sk.previewPath);
            _wepCarCatText.text = unlocked ? "WEAPON CAMO SKIN • UNLOCKED" : "WEAPON CAMO SKIN • PREMIUM";
            _wepCarTitleText.text = sk.displayName;
            _wepCarDescArText.text = ArabicShaper.ShapeParagraph(sk.arabicDesc, 52);

            string[] sLabels = { "METALLIC", "GLOSS SHINE", "GLOW FX", "RARITY" };
            float[] fills = { sk.metallic, sk.smoothness, Mathf.Clamp01(sk.emissionColor.maxColorComponent * 2.5f), Mathf.Clamp01((sk.cost + 400f) / 2900f) };
            string[] vals = { $"{Mathf.RoundToInt(sk.metallic * 100)}%", $"{Mathf.RoundToInt(sk.smoothness * 100)}%", sk.emissionColor.maxColorComponent > 0.05f ? "GLOWING" : "CLEAN", sk.cost >= 1800 ? "LEGEND" : (sk.cost >= 900 ? "RARE" : "COMMON") };
            for (int i = 0; i < 4; i++)
            {
                if (_wepStatLabels[i] != null) _wepStatLabels[i].text = sLabels[i];
                _wepStatBars[i].fillAmount = fills[i];
                _wepStatValTexts[i].text = vals[i];
            }

            _wepCarPriceBadgeBg.color = eq ? Palette.HealthGreen : (unlocked ? Palette.ArmorBlue : (canAfford ? Palette.Accent : Palette.DangerRed));
            _wepCarPriceBadgeText.color = (eq || unlocked || canAfford) ? Palette.Shadow : Palette.TextLight;
            _wepCarPriceBadgeText.text = eq ? "EQUIPPED ON GUN" : (unlocked ? "OWNED — EQUIP" : $"LOCKED  •  ${sk.cost:N0}");

            SetButtonAccentColor(_wepActionBtn, eq ? Palette.HealthGreen : (unlocked ? Palette.ArmorBlue : (canAfford ? Palette.Accent : new Color(0.28f, 0.14f, 0.16f, 0.96f))), (eq || unlocked || canAfford) ? Palette.Shadow : Palette.TextLight);
            _wepActionBtnText.text = eq ? "CURRENTLY APPLIED" : (unlocked ? $"APPLY {sk.displayName}" : (canAfford ? $"BUY & APPLY  (${sk.cost:N0})" : $"NEED ${sk.cost - wallet:N0} MORE"));

            for (int s = 0; s < _skinStripBtns.Length; s++)
            {
                if (_skinStripBtns[s] == null) continue;
                WeaponSkinDef item = WeaponSkinCatalog.Skins[s];
                bool focused = s == _skinCarouselIndex;
                bool activeEq = GameLoop.Instance.ActiveSkinId == item.id;
                bool own = GameLoop.Instance.IsSkinUnlocked(item.id);
                Color bg = focused ? Palette.Accent : (activeEq ? Palette.HealthGreen : (own ? Palette.CharacterPrimary : new Color(0.11f, 0.13f, 0.17f, 0.92f)));
                Color tc = (focused || activeEq) ? Palette.Shadow : Palette.TextLight;
                SetButtonAccentColor(_skinStripBtns[s], bg, tc);
                var sl = _skinStripBtns[s].GetComponentInChildren<TMP_Text>();
                if (sl != null)
                    sl.text = activeEq ? $"{item.displayName.Split(' ')[0]} [ON]" : (own ? $"{item.displayName.Split(' ')[0]} [OWN]" : $"{item.displayName.Split(' ')[0]} ${item.cost:N0}");
            }
        }

        private void RefreshPlayerSkinStoreVisuals()
        {
            _playerSkinCarouselIndex = Mathf.Clamp(_playerSkinCarouselIndex, 0, PlayerSkinCatalog.Skins.Length - 1);
            PlayerSkinDef ps = PlayerSkinCatalog.Skins[_playerSkinCarouselIndex];
            int wallet = GameLoop.Instance.WalletCash;
            bool unlocked = GameLoop.Instance.IsPlayerSkinUnlocked(ps.id);
            bool eq = GameLoop.Instance.ActivePlayerSkinId == ps.id;
            bool canAfford = wallet >= ps.cost;

            _wepCarImg.sprite = LoadLobbySprite(ps.previewPath);
            _wepCarCatText.text = unlocked ? "OPERATOR OUTFIT • UNLOCKED" : "OPERATOR OUTFIT • SHOP";
            _wepCarTitleText.text = ps.displayName;
            _wepCarDescArText.text = ArabicShaper.ShapeParagraph(ps.arabicDesc, 52);

            string[] sLabels = { "ARMOR LOOK", "GLOSS SHINE", "GLOW FX", "RARITY" };
            float[] fills = { ps.metallic, ps.smoothness, Mathf.Clamp01(ps.emissionColor.maxColorComponent * 2.5f), Mathf.Clamp01((ps.cost + 400f) / 3200f) };
            string[] vals = { ps.cost >= 2000 ? "ELITE" : "TACTICAL", $"{Mathf.RoundToInt(ps.smoothness * 100)}%", ps.emissionColor.maxColorComponent > 0.05f ? "GLOWING" : "MATTE", ps.cost >= 2000 ? "LEGEND" : (ps.cost >= 1000 ? "RARE" : "COMMON") };
            for (int i = 0; i < 4; i++)
            {
                if (_wepStatLabels[i] != null) _wepStatLabels[i].text = sLabels[i];
                _wepStatBars[i].fillAmount = fills[i];
                _wepStatValTexts[i].text = vals[i];
            }

            _wepCarPriceBadgeBg.color = eq ? Palette.HealthGreen : (unlocked ? Palette.ArmorBlue : (canAfford ? Palette.Accent : Palette.DangerRed));
            _wepCarPriceBadgeText.color = (eq || unlocked || canAfford) ? Palette.Shadow : Palette.TextLight;
            _wepCarPriceBadgeText.text = eq ? "EQUIPPED OPERATOR" : (unlocked ? "OWNED — EQUIP" : $"LOCKED  •  ${ps.cost:N0}");

            SetButtonAccentColor(_wepActionBtn, eq ? Palette.HealthGreen : (unlocked ? Palette.ArmorBlue : (canAfford ? Palette.Accent : new Color(0.28f, 0.14f, 0.16f, 0.96f))), (eq || unlocked || canAfford) ? Palette.Shadow : Palette.TextLight);
            _wepActionBtnText.text = eq ? "CURRENTLY EQUIPPED" : (unlocked ? $"EQUIP {ps.displayName}" : (canAfford ? $"BUY & EQUIP  (${ps.cost:N0})" : $"NEED ${ps.cost - wallet:N0} MORE"));

            for (int p = 0; p < _playerSkinStripBtns.Length; p++)
            {
                if (_playerSkinStripBtns[p] == null) continue;
                PlayerSkinDef item = PlayerSkinCatalog.Skins[p];
                bool focused = p == _playerSkinCarouselIndex;
                bool activeEq = GameLoop.Instance.ActivePlayerSkinId == item.id;
                bool own = GameLoop.Instance.IsPlayerSkinUnlocked(item.id);
                Color bg = focused ? Palette.Accent : (activeEq ? Palette.HealthGreen : (own ? Palette.CharacterPrimary : new Color(0.11f, 0.13f, 0.17f, 0.92f)));
                Color tc = (focused || activeEq) ? Palette.Shadow : Palette.TextLight;
                SetButtonAccentColor(_playerSkinStripBtns[p], bg, tc);
                var pl = _playerSkinStripBtns[p].GetComponentInChildren<TMP_Text>();
                if (pl != null)
                    pl.text = activeEq ? $"{item.displayName.Split(' ')[0]} [ON]" : (own ? $"{item.displayName.Split(' ')[0]} [OWN]" : $"{item.displayName.Split(' ')[0]} ${item.cost:N0}");
            }
        }

        private void BuildLobbyProfilePage(RectTransform shellRt)
        {
            _lobbyPageProfile = new GameObject("LobbyPageProfile");
            RectTransform rt = _lobbyPageProfile.AddComponent<RectTransform>();
            rt.SetParent(shellRt, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -6f);
            rt.sizeDelta = new Vector2(1600f, 700f);

            // LEFT CARD: Level Badge + Rank + XP Bar
            var left = CreatePanel(rt, "ProfileLevelCard", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(360f, 0f), new Vector2(680f, 650f), new Color(0.08f, 0.11f, 0.16f, 0.96f));
            CreatePanel(left.rectTransform, "ProfTopL", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 4f), Palette.ArmorBlue).raycastTarget = false;

            var emblem = CreatePanel(left.rectTransform, "LevelEmblem", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -135f), new Vector2(210f, 170f), new Color(0.10f, 0.20f, 0.34f, 0.98f));
            CreatePanel(emblem.rectTransform, "EmbRim", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -3f), new Vector2(0f, 6f), Palette.Accent).raycastTarget = false;
            TMP_Text lHdr = CreateText(emblem.rectTransform, "LvlHdr", "LEVEL", 18, Palette.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(lHdr.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(180f, 26f));
            _profLevelNumText = CreateText(emblem.rectTransform, "LvlNum", "1", 78, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_profLevelNumText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(190f, 92f));

            _profRankEnText = CreateText(left.rectTransform, "RankEn", "RECRUIT", 34, Palette.HealthGreen, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_profRankEnText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 62f), new Vector2(600f, 44f));

            _profRankArText = CreateArabicText(left.rectTransform, "RankAr", 28, Palette.TextLight, TextAnchor.MiddleCenter);
            SetRect(_profRankArText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(600f, 40f));

            var xpBg = CreatePanel(left.rectTransform, "XpTrack", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -64f), new Vector2(560f, 34f), Palette.PanelMid);
            _profXpFill = CreateFilledBar(xpBg.rectTransform, "XpFill", Palette.HealthGreen);
            _profXpText = CreateText(xpBg.rectTransform, "XpTxt", "0 / 250 XP", 17, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_profXpText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var rHint = CreateArabicText(left.rectTransform, "XpHintAr", 18, Palette.Accent, TextAnchor.MiddleCenter);
            SetRect(rHint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -118f), new Vector2(600f, 34f));
            rHint.text = ArabicShaper.Shape("كل ترقية ليفل تمنحك +$250 مكافأة تلقائية للمحفظة!");

            _profLadderText = CreateText(left.rectTransform, "RankLadder", "", 15, Palette.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_profLadderText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 108f), new Vector2(600f, 150f));

            // RIGHT CARD: Career Stats Dashboard
            var right = CreatePanel(rt, "ProfileStatsCard", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-430f, 0f), new Vector2(840f, 650f), new Color(0.08f, 0.11f, 0.16f, 0.96f));
            CreatePanel(right.rectTransform, "ProfTopR", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 4f), Palette.HealthGreen).raycastTarget = false;

            TMP_Text stHdr = CreateText(right.rectTransform, "StatsHdr", "CAREER PROGRESS & STATS", 26, Palette.Accent, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(stHdr.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(740f, 38f));

            var stAr = CreateArabicText(right.rectTransform, "StatsHdrAr", 22, Palette.HealthGreen, TextAnchor.MiddleRight);
            SetRect(stAr.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(740f, 34f));
            stAr.text = ArabicShaper.Shape("ملخص تقدمك وإنجازاتك في القصة والأونلاين والأسلحة");

            var gridBg = CreatePanel(right.rectTransform, "StatsBodyBg", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -38f), new Vector2(760f, 470f), new Color(0.04f, 0.06f, 0.09f, 0.95f));
            _profStatValsText = CreateText(gridBg.rectTransform, "ProfileStatsText", "", 22, Palette.TextLight, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            SetRect(_profStatValsText.rectTransform, Vector2.zero, Vector2.one, new Vector2(28f, -22f), new Vector2(-56f, -44f));

            _lobbyPageProfile.SetActive(false);
        }

        private void RefreshProfilePageVisuals()
        {
            if (_lobbyPageProfile == null || GameLoop.Instance == null) return;
            GameLoop gl = GameLoop.Instance;
            int lvl = gl.PlayerLevel;
            var (en, ar) = GameLoop.GetRankForLevel(lvl);
            if (_profLevelNumText != null) _profLevelNumText.text = lvl.ToString();
            if (_profRankEnText != null) _profRankEnText.text = en;
            if (_profRankArText != null) _profRankArText.text = ArabicShaper.Shape(ar);
            if (_profXpFill != null) _profXpFill.fillAmount = gl.NextLevelXp > 0 ? Mathf.Clamp01((float)gl.CurrentLevelXp / gl.NextLevelXp) : 1f;
            if (_profXpText != null) _profXpText.text = $"{gl.CurrentLevelXp:N0} / {gl.NextLevelXp:N0} XP  (TOTAL: {gl.TotalXp:N0})";
            if (_profLadderText != null)
            {
                _profLadderText.text =
                    "RANK PROGRESSION LADDER\n" +
                    "LV 1 RECRUIT  •  LV 2 PRIVATE  •  LV 4 SERGEANT  •  LV 6 LIEUTENANT\n" +
                    "LV 9 CAPTAIN  •  LV 12 MAJOR  •  LV 16 COLONEL  •  LV 20 GENERAL  •  LV 25 LEGEND\n\n" +
                    "XP REWARDS:  KILL +25  |  HEADSHOT +15  |  BOSS +70  |  WIN +200  |  STORY EP +180";
            }
            if (_profStatValsText != null)
            {
                int storyDone = Mathf.Clamp(gl.UnlockedStoryEpisode, 0, StoryMissionManager.Episodes.Length);
                _profStatValsText.text =
                    $"MATCHES PLAYED:      {gl.CareerMatches:N0}\n" +
                    $"VICTORIES:           {gl.CareerWins:N0}   ({gl.CareerWinRate:F0}% WIN RATE)\n\n" +
                    $"TOTAL KILLS:         {gl.CareerKills:N0}\n" +
                    $"TOTAL HEADSHOTS:     {gl.CareerHeadshots:N0}\n" +
                    $"BEST ZOMBIE WAVE:    WAVE {Mathf.Max(1, gl.CareerBestZombieWave)}\n\n" +
                    $"STORY CAMPAIGN:      {storyDone} / {StoryMissionManager.Episodes.Length} EPISODES UNLOCKED\n" +
                    $"WEAPONS OWNED:       {gl.OwnedWeaponCount} / {MenuWeapons.Length}\n" +
                    $"WEAPON SKINS:        {gl.UnlockedSkinCount} / {WeaponSkinCatalog.Skins.Length}  ({WeaponSkinCatalog.GetSkin(gl.ActiveSkinId).displayName})\n" +
                    $"PLAYER SKINS:        {gl.UnlockedPlayerSkinCount} / {PlayerSkinCatalog.Skins.Length}  ({PlayerSkinCatalog.GetSkin(gl.ActivePlayerSkinId).displayName})\n" +
                    $"ARMOR VEST:          {GameLoop.ArmorTierLabels[gl.ArmorTier]}  ({gl.StartingArmor} AP • {Mathf.RoundToInt(gl.ArmorAbsorbRatio * 100)}% ABSORB)\n" +
                    $"GRENADE CARRY:       {3 + gl.BonusGrenades} PER MATCH  ({FragGrenade.GetSpec(gl.SelectedGrenadeType).shortLabel})";
            }
        }

        private bool IsMenuWeaponEquipped(WeaponConfig cfg)
        {
            if (cfg == null) return false;
            if (cfg.slotIndex == 1)
            {
                int expSec = cfg.id switch { "deagle_gold" => 1, "glock18_auto" => 2, _ => 0 };
                return _draftSecondary == expSec;
            }
            int expectedIdx = cfg.id switch
            {
                "ak_heavy" => 1,
                "smg_mp" => 2,
                "awp_sniper" => 3,
                "shotgun_m870" => 4,
                "aug_bullpup" => 5,
                "nf8_tactical" => 6,
                "m249_lmg" => 7,
                "hybrid_sniper_ar" => 8,
                "minigun_500" => 9,
                "plasma_laser_x" => 10,
                "barrett_m82_50" => 11,
                _ => 0
            };
            return _draftPrimary == expectedIdx;
        }

        private void RefreshMapCarouselVisuals()
        {
            if (_mapCarImg == null || _mapStripRoot == null || GameLoop.Instance == null) return;
            bool storyMode = _draftMode == GameModeType.StoryCampaign;
            int count = storyMode ? StoryMissionManager.Episodes.Length : GameLoop.MapSceneNames.Length;
            _mapCarouselIndex = Mathf.Clamp(_mapCarouselIndex, 0, count - 1);

            if (storyMode)
            {
                StoryEpisodeDef epd = StoryMissionManager.GetEpisode(_mapCarouselIndex);
                bool unlocked = GameLoop.Instance.IsEpisodeUnlocked(epd.index);
                bool selected = epd.index == GameLoop.Instance.SelectedStoryEpisode;

                _mapCarImg.sprite = LoadLobbySprite(GetSceneThumbPath(epd.sceneName));
                _mapCarBadgeText.text = $"{epd.code}  •  MAP: {epd.sceneName.ToUpperInvariant()}  •  REWARD +{epd.completionBonusCash} PTS";
                _mapCarTitleAr.text = ArabicShaper.Shape(epd.titleAr);
                _mapCarShortAr.text = ArabicShaper.Shape(epd.shortDescAr);
                _mapCarNarrativeAr.text = ArabicShaper.ShapeParagraph(epd.storyNarrativeAr, 50);

                string bossTag = epd.useHorrorTitanBoss ? "OMEGA HAMMER TITAN BOSS" : (epd.bosses > 0 ? "LAB BOSS" : "NO BOSS");
                _mapCarMetaText.text = $"ENEMIES: {epd.soldiers} SOLDIERS  •  {epd.zombies} ZOMBIES  •  {bossTag}";

                if (!unlocked)
                {
                    SetButtonAccentColor(_mapSelectBtn, new Color(0.22f, 0.14f, 0.16f, 0.94f), Palette.TextMuted);
                    _mapSelectBtnText.text = $"LOCKED — CLEAR EP {epd.index:00} FIRST";
                }
                else
                {
                    SetButtonAccentColor(_mapSelectBtn, selected ? Palette.HealthGreen : Palette.Accent, Palette.Shadow);
                    _mapSelectBtnText.text = selected ? $"SELECTED ({epd.code})  —  BACK TO PLAY" : $"SELECT {epd.code}";
                }
            }
            else
            {
                int mi = _mapCarouselIndex;
                bool selected = mi == _draftMap;
                _mapCarImg.sprite = LoadLobbySprite($"LobbyUI/Map_{mi}");
                _mapCarBadgeText.text = $"ARENA {mi + 1}/{GameLoop.MapSceneNames.Length}  •  {GameLoop.MapSceneNames[mi].Replace("PubgVillage", "ValleyVillage").ToUpperInvariant()}";
                _mapCarTitleAr.text = ArabicShaper.Shape(ArenaTitlesAr[mi]);
                _mapCarShortAr.text = ArabicShaper.Shape(_draftMode == GameModeType.ZombieSurvival ? "وضع الزومبي والزعماء" : (_draftMode == GameModeType.BombDefusal ? "وضع زرع وفك القنبلة" : "قتال الفرق التكتيكي"));
                _mapCarNarrativeAr.text = ArabicShaper.ShapeParagraph(ArenaDescsAr[mi], 50);
                _mapCarMetaText.text = "SUPPORTS TDM • BOMB DEFUSAL • ZOMBIE SURVIVAL";
                SetButtonAccentColor(_mapSelectBtn, selected ? Palette.HealthGreen : Palette.Accent, Palette.Shadow);
                _mapSelectBtnText.text = selected ? "SELECTED ARENA  —  BACK TO PLAY" : "SELECT THIS ARENA";
            }

            RebuildMapStrip(count, storyMode);
        }

        private void RebuildMapStrip(int count, bool storyMode)
        {
            if (_mapStripBtns.Count != count)
            {
                for (int i = _mapStripRoot.childCount - 1; i >= 0; i--)
                    Destroy(_mapStripRoot.GetChild(i).gameObject);
                _mapStripBtns.Clear();

                if (storyMode)
                {
                    // Clean 2-row wrapped grid inside 1360px (8 top row + 7 bottom row) — zero off-screen clipping!
                    int colsTop = 8;
                    float w = 158f;
                    float h = 38f;
                    float gapX = 10f;
                    float gapY = 8f;
                    for (int i = 0; i < count; i++)
                    {
                        int idx = i;
                        int row = i < colsTop ? 0 : 1;
                        int col = row == 0 ? i : (i - colsTop);
                        int rowCount = row == 0 ? Mathf.Min(colsTop, count) : (count - colsTop);
                        float rowTotalW = rowCount * w + (rowCount - 1) * gapX;
                        float x = -rowTotalW * 0.5f + w * 0.5f + col * (w + gapX);
                        float y = row == 0 ? (h * 0.5f + gapY * 0.5f) : -(h * 0.5f + gapY * 0.5f);
                        var b = CreateButton(_mapStripRoot, $"MapStrip_{i}", $"EP {i + 1:00}", new Vector2(x, y), new Vector2(w, h), () =>
                        {
                            AudioManager.Instance?.PlayUiClick();
                            _mapCarouselIndex = idx;
                            RefreshMapCarouselVisuals();
                        });
                        b.GetComponentInChildren<TMP_Text>().fontSize = 13;
                        _mapStripBtns.Add(b);
                    }
                }
                else
                {
                    float gap = 10f;
                    float w = Mathf.Min(166f, Mathf.Floor((1360f - (count - 1) * gap) / Mathf.Max(1, count)));
                    float totalW = count * w + (count - 1) * gap;
                    float startX = -totalW * 0.5f + w * 0.5f;
                    for (int i = 0; i < count; i++)
                    {
                        int idx = i;
                        var b = CreateButton(_mapStripRoot, $"MapStrip_{i}", $"MAP {i + 1}", new Vector2(startX + i * (w + gap), 0f), new Vector2(w, 56f), () =>
                        {
                            AudioManager.Instance?.PlayUiClick();
                            _mapCarouselIndex = idx;
                            RefreshMapCarouselVisuals();
                        });
                        b.GetComponentInChildren<TMP_Text>().fontSize = 13;
                        _mapStripBtns.Add(b);
                    }
                }
            }

            for (int i = 0; i < _mapStripBtns.Count; i++)
            {
                bool focused = i == _mapCarouselIndex;
                bool unlocked = !storyMode || (GameLoop.Instance != null && GameLoop.Instance.IsEpisodeUnlocked(i));
                bool activeSel = storyMode
                    ? (GameLoop.Instance != null && i == GameLoop.Instance.SelectedStoryEpisode)
                    : (i == _draftMap);

                Color bg = focused ? Palette.Accent : (activeSel ? Palette.HealthGreen : (unlocked ? Palette.CharacterPrimary : new Color(0.11f, 0.13f, 0.17f, 0.90f)));
                Color tc = (focused || activeSel) ? Palette.Shadow : (unlocked ? Palette.TextLight : Palette.TextMuted);
                SetButtonAccentColor(_mapStripBtns[i], bg, tc);

                var lbl = _mapStripBtns[i].GetComponentInChildren<TMP_Text>();
                if (lbl != null)
                    lbl.text = storyMode ? (unlocked ? $"EP {i + 1:00}" : $"EP {i + 1:00} [LOCK]") : GameLoop.MapSceneNames[i].Replace("PubgVillage", "ValleyVillage").Replace("Outpost", "").Replace("District", "");
            }
        }

        private Sprite LoadLobbySprite(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return _whiteSprite;
            if (_spriteCache.TryGetValue(resourcePath, out Sprite cached) && cached != null) return cached;
            Sprite sp = Resources.Load<Sprite>(resourcePath);
            if (sp == null)
            {
                Texture2D t = Resources.Load<Texture2D>(resourcePath);
                if (t != null) sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f));
            }
            if (sp == null) return _whiteSprite;
            _spriteCache[resourcePath] = sp;
            return sp;
        }

        private static string GetSceneThumbPath(string sceneName)
        {
            return sceneName switch
            {
                "ArenaDepot" => "LobbyUI/Map_0",
                "DesertOutpost" => "LobbyUI/Map_1",
                "MegaOutpost" => "LobbyUI/Map_2",
                "SecretLabCore" => "LobbyUI/Map_3",
                "TacticalStronghold" => "LobbyUI/Map_4",
                "PubgVillage" => "LobbyUI/Map_5",
                "IndustrialDistrict" => "LobbyUI/Map_6",
                "FactoryYard" => "LobbyUI/Map_7",
                "CountryHouse" => "LobbyUI/Map_8",
                _ => "LobbyUI/Map_Story"
            };
        }

        // =========================================================================================
        //  COMBAT HUD (+ MINI-MAP RADAR + GIANT BOSS BAR + 3-REVIVE PILL)
        // =========================================================================================

        private void BuildCombatHud(RectTransform root)
        {
            _hudPanel = new GameObject("CombatHud");
            RectTransform rt = _hudPanel.AddComponent<RectTransform>();
            rt.SetParent(root, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            BuildMobileTouchOverlay(rt);

            // Top-Left Pause button (0ms touch down response)
            CreateInstantAnchoredButton(rt, "TopPauseBtn", "II PAUSE", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(92f, -44f), new Vector2(128f, 44f), () => { AudioManager.Instance?.PlayUiClick(); GameLoop.Instance?.Pause(); });

            // Top-Left Live Enemy Mini-Map Radar below Pause button
            BuildMiniMapRadar(rt);

            // Subtle Directional Zombie Proximity Edge Chevrons (Front/Right/Back/Left — NO text spam!)
            Vector2[] zPos = { new Vector2(0f, 240f), new Vector2(360f, 0f), new Vector2(0f, -240f), new Vector2(-360f, 0f) };
            Vector2[] zSize = { new Vector2(160f, 14f), new Vector2(14f, 160f), new Vector2(160f, 14f), new Vector2(14f, 160f) };
            for (int z = 0; z < 4; z++)
            {
                var zArc = CreatePanel(rt, $"ZombieProxArc_{z}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), zPos[z], zSize[z], new Color(0.95f, 0.22f, 0.14f, 0f));
                zArc.raycastTarget = false;
                _zombieProxArcs[z] = zArc;
            }

            // EP 01 Interactive Tutorial Card (compact bottom-center, non-blocking, with Skip button)
            var tutBg = CreatePanel(rt, "TutorialGuidePanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(680f, 64f), new Color(0.06f, 0.10f, 0.16f, 0.90f));
            _tutorialPanel = tutBg.gameObject;
            CreatePanel(tutBg.rectTransform, "TutTopLine", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -1.5f), new Vector2(0f, 3f), Palette.HealthGreen).raycastTarget = false;
            _tutorialStepBadge = CreateText(tutBg.rectTransform, "TutBadge", "TUTORIAL 1/8", 13, Palette.HealthGreen, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(_tutorialStepBadge.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(72f, 16f), new Vector2(124f, 22f));
            _tutorialTextAr = CreateArabicText(tutBg.rectTransform, "TutTextAr", 18, Palette.TextLight, TextAnchor.MiddleCenter);
            SetRect(_tutorialTextAr.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(12f, -4f), new Vector2(465f, 46f));
            var skipBtn = CreateButton(tutBg.rectTransform, "TutSkipBtn", "SKIP", new Vector2(292f, 0f), new Vector2(70f, 34f), () =>
            {
                _tutorialDismissed = true;
                if (_tutorialPanel != null) _tutorialPanel.SetActive(false);
            });
            SetTabFontSize(skipBtn, 11);
            SetButtonAccentColor(skipBtn, new Color(0.20f, 0.24f, 0.30f, 0.92f), Palette.TextMuted);
            _tutorialPanel.SetActive(false);

            // Top Center Scoreboard + Story Objective Strip + Giant Boss Health Bar
            var topBar = CreatePanel(rt, "TopScoreboard", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(680f, 76f), Palette.PanelDark);
            topBar.rectTransform.pivot = new Vector2(0.5f, 1f);
            _swatScoreText = CreateText(topBar.rectTransform, "SwatScore", "PTS  0", 20, Palette.HealthGreen, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(_swatScoreText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(154f, 12f), new Vector2(280f, 40f));

            _timerText = CreateText(topBar.rectTransform, "MatchTimer", "03:00", 30, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_timerText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(130f, 42f));

            _hostileScoreText = CreateText(topBar.rectTransform, "HostileScore", "EP 01", 20, Palette.Accent, TextAlignmentOptions.Right, FontStyles.Bold);
            SetRect(_hostileScoreText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-154f, 12f), new Vector2(280f, 40f));

            _goalLabelText = CreateText(topBar.rectTransform, "GoalLabel", "", 13, Palette.TextMuted, TextAlignmentOptions.Center, FontStyles.Normal);
            SetRect(_goalLabelText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(650f, 22f));

            var objBg = CreatePanel(rt, "StoryObjectiveBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -102f), new Vector2(760f, 36f), new Color(0.08f, 0.11f, 0.15f, 0.92f));
            objBg.rectTransform.pivot = new Vector2(0.5f, 1f);
            _storyObjectiveObj = objBg.gameObject;
            var dirPill = CreatePanel(objBg.rectTransform, "StoryDirPill", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(96f, 26f), new Color(0.05f, 0.16f, 0.22f, 0.96f));
            _storyDirArrowText = CreateText(dirPill.rectTransform, "StoryDirArrow", "▲ 20m", 14, new Color(0.22f, 0.94f, 1.0f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_storyDirArrowText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _storyObjectiveText = CreateText(objBg.rectTransform, "StoryObjectiveTxt", "OBJECTIVE: SECTOR 1", 15, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_storyObjectiveText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(46f, 0f), new Vector2(-108f, 0f));
            _storyObjectiveObj.SetActive(false);

            // BOMB DEFUSAL STATUS & PLANT/DEFUSE PROGRESS BAR
            var bombBg = CreatePanel(rt, "BombObjectiveBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -102f), new Vector2(680f, 44f), new Color(0.10f, 0.07f, 0.08f, 0.92f));
            bombBg.rectTransform.pivot = new Vector2(0.5f, 1f);
            _bombHudRoot = bombBg.gameObject;
            _bombStatusText = CreateText(bombBg.rectTransform, "BombStatusTxt", "CENTER BOMB ZONE OPEN", 15, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_bombStatusText.rectTransform, new Vector2(0f, 0.35f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(-16f, 0f));
            var bTrack = CreatePanel(bombBg.rectTransform, "BombProgTrack", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 7f), new Vector2(630f, 8f), Palette.PanelMid);
            _bombProgressTrack = bTrack.gameObject;
            _bombProgressFill = CreateFilledBar(bTrack.rectTransform, "BombProgFill", Palette.Accent);
            _bombProgressTrack.SetActive(false);
            _bombHudRoot.SetActive(false);

            // GIANT SCREEN-TOP BOSS HEALTH BAR (780px wide)
            var bossBg = CreatePanel(rt, "BossHealthBarRoot", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -144f), new Vector2(780f, 46f), new Color(0.08f, 0.03f, 0.04f, 0.92f));
            bossBg.rectTransform.pivot = new Vector2(0.5f, 1f);
            _bossBarRoot = bossBg.gameObject;
            CreatePanel(bossBg.rectTransform, "BossBorderTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -1f), new Vector2(0f, 2f), Palette.BossCrimson).raycastTarget = false;
            var bossFillBg = CreatePanel(bossBg.rectTransform, "BossBarTrack", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 11f), new Vector2(756f, 16f), new Color(0.16f, 0.08f, 0.09f, 1f));
            _bossHpFill = CreateFilledBar(bossFillBg.rectTransform, "BossHpFill", Palette.BossCrimson);

            _bossNameText = CreateText(bossBg.rectTransform, "BossNameTxt", "OMEGA HAMMER TITAN", 16, Palette.Accent, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(_bossNameText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(215f, -12f), new Vector2(400f, 22f));
            _bossHpText = CreateText(bossBg.rectTransform, "BossHpTxt", "2,600 / 2,600 HP", 15, Palette.TextLight, TextAlignmentOptions.Right, FontStyles.Bold);
            SetRect(_bossHpText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-175f, -12f), new Vector2(320f, 22f));
            _bossBarRoot.SetActive(false);

            // Bottom-Left Vitals (HP & Armor + Revives Limit Counter)
            var revBg = CreatePanel(rt, "RevivesCounterPanel", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(32f, 146f), new Vector2(210f, 34f), Palette.PanelDark);
            revBg.rectTransform.pivot = new Vector2(0f, 0f);
            _revivesBadgeBg = revBg.gameObject;
            _revivesBadgeText = CreateText(revBg.rectTransform, "RevivesTxt", "REVIVES: 3 / 3", 16, Palette.HealthGreen, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_revivesBadgeText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var vitals = CreatePanel(rt, "VitalsPanel", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(32f, 28f), new Vector2(360f, 110f), Palette.PanelDark);
            vitals.rectTransform.pivot = new Vector2(0f, 0f);

            TMP_Text hpLbl = CreateText(vitals.rectTransform, "HpLbl", "HP", 18, Palette.HealthGreen, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(hpLbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -26f), new Vector2(46f, 28f));
            _healthText = CreateText(vitals.rectTransform, "HpVal", "100", 30, Palette.TextLight, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(_healthText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(95f, -28f), new Vector2(80f, 36f));
            var hpBg = CreatePanel(vitals.rectTransform, "HpBarBg", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(240f, -28f), new Vector2(180f, 16f), Palette.PanelMid);
            _healthFill = CreateFilledBar(hpBg.rectTransform, "HpFill", Palette.HealthGreen);

            TMP_Text armLbl = CreateText(vitals.rectTransform, "ArmLbl", "AP", 18, Palette.ArmorBlue, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(armLbl.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 32f), new Vector2(46f, 28f));
            _armorText = CreateText(vitals.rectTransform, "ArmVal", "25", 26, Palette.TextLight, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(_armorText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(95f, 32f), new Vector2(80f, 32f));
            var armBg = CreatePanel(vitals.rectTransform, "ArmBarBg", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(240f, 32f), new Vector2(180f, 14f), Palette.PanelMid);
            _armorFill = CreateFilledBar(armBg.rectTransform, "ArmFill", Palette.ArmorBlue);

            // Spawn Protection Shield Banner next to Revives counter
            var shieldBg = CreatePanel(rt, "SpawnShieldPanel", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(252f, 146f), new Vector2(230f, 34f), new Color(Palette.ArmorBlue.r * 0.45f, Palette.ArmorBlue.g * 0.55f, Palette.ArmorBlue.b * 0.85f, 0.86f));
            shieldBg.rectTransform.pivot = new Vector2(0f, 0f);
            _spawnShieldObj = shieldBg.gameObject;
            _spawnShieldText = CreateText(shieldBg.rectTransform, "SpawnShieldTxt", "SHIELD  3.0s", 15, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_spawnShieldText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _spawnShieldObj.SetActive(false);

            // Bottom-Right Weapon, Ammo & Quick Swap Buttons
            var ammoBox = CreatePanel(rt, "AmmoPanel", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32f, 28f), new Vector2(360f, 110f), Palette.PanelDark);
            ammoBox.rectTransform.pivot = new Vector2(1f, 0f);
            _killsBadgeText = CreateText(ammoBox.rectTransform, "KillsBadgeText", "KILLS: 0", 22, Palette.HealthGreen, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(_killsBadgeText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(90f, -28f), new Vector2(150f, 34f));
            _ammoText = CreateText(ammoBox.rectTransform, "AmmoText", "12 / 60", 34, Palette.Accent, TextAlignmentOptions.Right, FontStyles.Bold);
            _ammoText.enableAutoSizing = true;
            _ammoText.fontSizeMin = 20;
            _ammoText.fontSizeMax = 34;
            _ammoText.textWrappingMode = TextWrappingModes.NoWrap;
            SetRect(_ammoText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-105f, -30f), new Vector2(170f, 40f));
            _weaponNameText = CreateText(ammoBox.rectTransform, "WeaponName", "[2] M1911", 18, Palette.TextLight, TextAlignmentOptions.Right, FontStyles.Bold);
            SetRect(_weaponNameText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-180f, 26f), new Vector2(320f, 28f));

            CreateInstantAnchoredButton(rt, "Slot1Btn", "1 RIFLE", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-342f, 166f), new Vector2(108f, 44f), () => GameLoop.Instance?.Player?.Arsenal?.SelectSlot(0));
            CreateInstantAnchoredButton(rt, "Slot2Btn", "2 PISTOL", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-224f, 166f), new Vector2(114f, 44f), () => GameLoop.Instance?.Player?.Arsenal?.SelectSlot(1));
            CreateInstantAnchoredButton(rt, "Slot3Btn", "3 KNIFE", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-104f, 166f), new Vector2(110f, 44f), () => GameLoop.Instance?.Player?.Arsenal?.SelectSlot(2));
            var dRallyImg = CreateInstantAnchoredButton(rt, "DesktopRallyBtn", "[Q] CALL ALLIES", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-304f, 214f), new Vector2(182f, 36f), () => GameLoop.Instance?.TriggerTeamRally());
            _desktopRallyBtnObj = dRallyImg.gameObject;
            _hudGrenadeText = CreateText(rt, "HudGrenadeLbl", "[G] FRAG x2", 15, Palette.Accent, TextAlignmentOptions.Right, FontStyles.Bold);
            SetRect(_hudGrenadeText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-104f, 212f), new Vector2(120f, 24f));

            // Clickable/Touchable OMNI-X Dual Mode Pill (positioned cleanly above touch cluster on mobile, above rally row on desktop!)
            var omniBtn = CreateInstantAnchoredButton(rt, "OmniModeToggleBtn", "[V] MODE: AUTO-SNIPER", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-206f, 266f), new Vector2(276f, 38f), () => GameLoop.Instance?.Player?.Arsenal?.ToggleHybridMode());
            _omniModeBtnObj = omniBtn.gameObject;
            _omniModeBtnImg = omniBtn;
            _omniModeBtnImg.color = new Color(0.06f, 0.20f, 0.14f, 0.90f);
            _omniModeBtnLabel = omniBtn.GetComponentInChildren<TMP_Text>();
            if (_omniModeBtnLabel != null) { _omniModeBtnLabel.fontSize = 13; _omniModeBtnLabel.color = Palette.HealthGreen; }
            _omniModeBtnObj.SetActive(false);

            // Top-Right Kill Feed
            var kfBg = CreatePanel(rt, "KillFeedPanel", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -24f), new Vector2(420f, 128f), Palette.PanelDark);
            kfBg.rectTransform.pivot = new Vector2(1f, 1f);
            _killFeedText = CreateText(kfBg.rectTransform, "KillFeedText", "MATCH LIVE — ENGAGE HOSTILES", 16, Palette.TextLight, TextAlignmentOptions.TopRight, FontStyles.Normal);
            SetRect(_killFeedText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(396f, 108f));

            // Optical Sniper Scope Overlay
            _sniperScopeOverlay = new GameObject("SniperScopeOverlay");
            RectTransform srt = _sniperScopeOverlay.AddComponent<RectTransform>();
            srt.SetParent(rt, false);
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = Vector2.one;
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;
            srt.SetAsFirstSibling();

            Color maskCol = new Color(0.01f, 0.015f, 0.02f, 0.97f);
            var scopeLensMask = CreateSpriteImg(srt, "ScopeCircleMask", _scopeMaskSprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 1100f), maskCol);
            scopeLensMask.raycastTarget = false;
            CreatePanel(srt, "ScopeSideL", new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(-548f, 0f), Vector2.zero, maskCol).raycastTarget = false;
            CreatePanel(srt, "ScopeSideR", new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(548f, 0f), Vector2.zero, maskCol).raycastTarget = false;
            var scopeSideL = srt.Find("ScopeSideL").GetComponent<RectTransform>();
            scopeSideL.anchorMin = new Vector2(0f, 0f); scopeSideL.anchorMax = new Vector2(0.5f, 1f);
            scopeSideL.offsetMin = Vector2.zero; scopeSideL.offsetMax = new Vector2(-550f, 0f);
            var scopeSideR = srt.Find("ScopeSideR").GetComponent<RectTransform>();
            scopeSideR.anchorMin = new Vector2(0.5f, 0f); scopeSideR.anchorMax = new Vector2(1f, 1f);
            scopeSideR.offsetMin = new Vector2(550f, 0f); scopeSideR.offsetMax = Vector2.zero;

            CreatePanel(srt, "ScopeLineH", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 2f), new Color(0f, 0f, 0f, 0.88f)).raycastTarget = false;
            CreatePanel(srt, "ScopeLineV", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2f, 920f), new Color(0f, 0f, 0f, 0.88f)).raycastTarget = false;
            for (int tick = -2; tick <= 2; tick++)
            {
                if (tick == 0) continue;
                CreatePanel(srt, $"MilH_{tick}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(tick * 70f, 0f), new Vector2(2f, 14f), new Color(0f, 0f, 0f, 0.85f)).raycastTarget = false;
                CreatePanel(srt, $"MilV_{tick}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, tick * 70f), new Vector2(14f, 2f), new Color(0f, 0f, 0f, 0.85f)).raycastTarget = false;
            }
            var scopeDot = CreateSpriteImg(srt, "ScopeCenterDot", LoadTouchSprite("KnobCircle"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8f, 8f), Palette.DangerRed);
            scopeDot.raycastTarget = false;
            _sniperScopeOverlay.SetActive(false);

            // Dynamic Crosshair + ADS Center Red-Dot + Hitmarker
            GameObject xhair = new GameObject("Crosshair");
            RectTransform xrt = xhair.AddComponent<RectTransform>();
            xrt.SetParent(rt, false);
            xrt.anchorMin = new Vector2(0.5f, 0.5f);
            xrt.anchorMax = new Vector2(0.5f, 0.5f);
            xrt.sizeDelta = new Vector2(80f, 80f);

            var adsDot = CreateSpriteImg(xrt, "AdsRedDot", LoadTouchSprite("KnobCircle"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f), Palette.DangerRed);
            adsDot.raycastTarget = false;
            Color reflexCol = new Color(Palette.Accent.r, Palette.Accent.g, Palette.Accent.b, 0.72f);
            float brDist = 46f;
            float brLen = 14f;
            Vector2[] brSigns = { new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(-1f, -1f), new Vector2(1f, -1f) };
            for (int b = 0; b < brSigns.Length; b++)
            {
                Vector2 s = brSigns[b];
                var h = CreatePanel(adsDot.rectTransform, $"ReflexH_{b}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(s.x * (brDist - brLen * 0.5f), s.y * brDist), new Vector2(brLen, 2f), reflexCol);
                var v = CreatePanel(adsDot.rectTransform, $"ReflexV_{b}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(s.x * brDist, s.y * (brDist - brLen * 0.5f)), new Vector2(2f, brLen), reflexCol);
                h.raycastTarget = false;
                v.raycastTarget = false;
            }
            _adsCenterDot = adsDot.gameObject;
            _adsCenterDot.SetActive(false);

            // Directional incoming damage arc around crosshair
            GameObject dirArc = new GameObject("DirectionalDamageArc");
            _dirDamageRoot = dirArc.AddComponent<RectTransform>();
            _dirDamageRoot.SetParent(xrt, false);
            _dirDamageRoot.sizeDelta = new Vector2(236f, 236f);
            _dirDamageImg = CreatePanel(_dirDamageRoot, "ArcWedge", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(72f, 12f), Palette.DangerRed);
            _dirDamageImg.raycastTarget = false;
            _dirDamageRoot.gameObject.SetActive(false);

            Vector2[] sizes = { new Vector2(2f, 10f), new Vector2(2f, 10f), new Vector2(10f, 2f), new Vector2(10f, 2f) };
            for (int i = 0; i < 4; i++)
            {
                var img = CreatePanel(xrt, $"Prong_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, sizes[i], Palette.HealthGreen);
                img.raycastTarget = false;
                _crosshairProngs[i] = img.rectTransform;
                _crosshairImgs[i] = img;
            }

            _hitmarkerRoot = new GameObject("Hitmarker");
            RectTransform hrt = _hitmarkerRoot.AddComponent<RectTransform>();
            hrt.SetParent(xrt, false);
            hrt.sizeDelta = new Vector2(32f, 32f);
            for (int i = 0; i < 2; i++)
            {
                var bar = CreatePanel(hrt, $"HitBar_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18f, 3f), Palette.Accent);
                bar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 45f : -45f);
                bar.raycastTarget = false;
                _hitmarkerBars[i] = bar;
            }
            _hitmarkerRoot.SetActive(false);

            // Reload Bar
            var relBg = CreatePanel(rt, "ReloadBarRoot", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -62f), new Vector2(210f, 22f), Palette.PanelDark);
            _reloadBarRoot = relBg.gameObject;
            _reloadBarFill = CreateFilledBar(relBg.rectTransform, "ReloadFill", Palette.Accent);
            TMP_Text relTxt = CreateText(relBg.rectTransform, "ReloadTxt", "RELOADING", 14, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(relTxt.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _reloadBarRoot.SetActive(false);

            // Death Overlay (Respects 3-Revive Limit!)
            var deathBg = CreatePanel(rt, "DeathOverlay", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(580f, 166f), new Color(Palette.DangerRed.r, Palette.DangerRed.g, Palette.DangerRed.b, 0.45f));
            _deathOverlayRoot = deathBg.gameObject;
            _deathTimerText = CreateText(deathBg.rectTransform, "DeathTimer", "ELIMINATED — RESPAWNING", 22, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_deathTimerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(540f, 66f));
            _deathAdReviveBtn = CreateButton(deathBg.rectTransform, "AdReviveBtn", "WATCH AD  —  INSTANT REVIVE", new Vector2(0f, -44f), new Vector2(390f, 44f), () =>
            {
                if (GameLoop.Instance == null || !GameLoop.Instance.UsesLimitedRevives) return;
                AudioManager.Instance?.PlayUiClick();
                AdManager.EnsureExists().ShowRewarded("INSTANT REVIVE + 50 ARMOR", () =>
                {
                    if (GameLoop.Instance != null && GameLoop.Instance.RevivesRemaining <= 0)
                        GameLoop.Instance.GrantBonusRevive(1);
                    GameLoop.Instance?.Player?.ReviveInPlace();
                });
            });
            SetButtonAccentColor(_deathAdReviveBtn, Palette.Accent, Palette.Shadow);
            _deathOverlayRoot.SetActive(false);

            // Floating Popup
            _floatingPopupText = CreateText(rt, "FloatingPopup", "", 24, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            _floatingPopupRect = _floatingPopupText.rectTransform;
            SetRect(_floatingPopupRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(680f, 44f));
            _floatingPopupText.gameObject.SetActive(false);
        }

        private void BuildMiniMapRadar(RectTransform parent)
        {
            var outer = CreateSpriteImg(parent, "MiniMapRadarRoot", LoadTouchSprite("CircleFill"), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(114f, -172f), new Vector2(RadarSizePx, RadarSizePx), new Color(0.05f, 0.08f, 0.11f, 0.86f));
            outer.raycastTarget = false;
            _miniMapRoot = outer.rectTransform;

            var ring = CreateSpriteImg(_miniMapRoot, "RadarRingOuter", LoadTouchSprite("CircleRing"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RadarSizePx, RadarSizePx), new Color(Palette.Accent.r, Palette.Accent.g, Palette.Accent.b, 0.75f));
            ring.raycastTarget = false;

            var ringInner = CreateSpriteImg(_miniMapRoot, "RadarRingInner", LoadTouchSprite("CircleRing"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RadarSizePx * 0.52f, RadarSizePx * 0.52f), new Color(1f, 1f, 1f, 0.16f));
            ringInner.raycastTarget = false;

            CreatePanel(_miniMapRoot, "RadarGridH", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RadarSizePx - 14f, 1f), new Color(1f, 1f, 1f, 0.14f)).raycastTarget = false;
            CreatePanel(_miniMapRoot, "RadarGridV", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1f, RadarSizePx - 14f), new Color(1f, 1f, 1f, 0.14f)).raycastTarget = false;

            // Player Forward Cone indicator & center Triangle/Dot
            var fovL = CreatePanel(_miniMapRoot, "RadarFovL", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-10f, 16f), new Vector2(1f, 34f), new Color(1f, 1f, 1f, 0.25f));
            fovL.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 28f);
            fovL.raycastTarget = false;
            var fovR = CreatePanel(_miniMapRoot, "RadarFovR", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(10f, 16f), new Vector2(1f, 34f), new Color(1f, 1f, 1f, 0.25f));
            fovR.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -28f);
            fovR.raycastTarget = false;

            var pDot = CreateSpriteImg(_miniMapRoot, "RadarPlayerDot", LoadTouchSprite("KnobCircle"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(9f, 9f), Color.white);
            pDot.raycastTarget = false;

            // Extraction / Objective marker
            var objDot = CreateSpriteImg(_miniMapRoot, "RadarObjectiveDot", LoadTouchSprite("KnobCircle"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f), new Color(0.18f, 0.95f, 0.90f, 1f));
            objDot.raycastTarget = false;
            _miniMapObjDot = objDot.rectTransform;
            _miniMapObjDot.gameObject.SetActive(false);

            // Team Rally Support Ping marker
            var rallyDot = CreateSpriteImg(_miniMapRoot, "RadarRallyDot", LoadTouchSprite("KnobCircle"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(11f, 11f), Palette.ArmorBlue);
            rallyDot.raycastTarget = false;
            _miniMapRallyDot = rallyDot.rectTransform;
            _miniMapRallyDot.gameObject.SetActive(false);

            // Pooled entity blips
            Sprite knob = LoadTouchSprite("KnobCircle");
            for (int i = 0; i < 36; i++)
            {
                var blip = CreateSpriteImg(_miniMapRoot, $"RadarBlip_{i}", knob, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(7f, 7f), Palette.DangerRed);
                blip.raycastTarget = false;
                blip.gameObject.SetActive(false);
                _radarBlipPool.Add(blip);
            }

            TMP_Text lbl = CreateText(_miniMapRoot, "RadarLabel", "RADAR", 11, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(lbl.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -12f), new Vector2(120f, 18f));
        }

        private void BuildMobileTouchOverlay(RectTransform parent)
        {
            _mobileTouchRoot = new GameObject("MobileTouchRoot");
            RectTransform mRt = _mobileTouchRoot.AddComponent<RectTransform>();
            mRt.SetParent(parent, false);
            mRt.anchorMin = Vector2.zero;
            mRt.anchorMax = Vector2.one;
            mRt.offsetMin = Vector2.zero;
            mRt.offsetMax = Vector2.zero;

            var lookImg = CreatePanel(mRt, "TouchLookZone", new Vector2(0.35f, 0.0f), new Vector2(1f, 0.88f), Vector2.zero, Vector2.zero, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0f));
            var lookPad = lookImg.gameObject.AddComponent<TouchControlPad>();
            lookPad.kind = TouchPadKind.LookZone;

            var joyZone = CreatePanel(mRt, "VirtualJoystickZone", new Vector2(0f, 0f), new Vector2(0.35f, 0.78f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
            var joyRing = CreateSpriteImg(joyZone.rectTransform, "VirtualJoystick", LoadTouchSprite("CircleRing"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-115f, -75f), new Vector2(184f, 184f), new Color(1f, 1f, 1f, 0.75f));
            joyRing.raycastTarget = false;
            var joyKnob = CreateSpriteImg(joyRing.rectTransform, "JoystickKnob", LoadTouchSprite("KnobCircle"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(74f, 74f), new Color(Palette.Accent.r, Palette.Accent.g, Palette.Accent.b, 0.92f));
            joyKnob.raycastTarget = false;

            var joyPad = joyZone.gameObject.AddComponent<TouchControlPad>();
            joyPad.kind = TouchPadKind.Joystick;
            joyPad.joystickRing = joyRing.rectTransform;
            joyPad.joystickKnob = joyKnob.rectTransform;
            joyPad.joystickRadius = 72f;
            joyPad.dynamicJoystick = true;

            var fireBg = CreateSpriteImg(mRt, "TouchFireBtn", LoadTouchSprite("CircleFill"), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-150f, 298f), new Vector2(150f, 150f), new Color(Palette.DangerRed.r, Palette.DangerRed.g, Palette.DangerRed.b, 0.72f));
            var fireRing = CreateSpriteImg(fireBg.rectTransform, "FireRing", LoadTouchSprite("CircleRing"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(154f, 154f), new Color(1f, 1f, 1f, 0.65f));
            fireRing.raycastTarget = false;
            var fireIcon = CreateSpriteImg(fireBg.rectTransform, "FireIcon", LoadTouchSprite("IconFire"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(78f, 78f), Palette.TextLight);
            fireIcon.raycastTarget = false;
            var firePad = fireBg.gameObject.AddComponent<TouchControlPad>();
            firePad.kind = TouchPadKind.FireButton;

            CreateCircleIconButton(mRt, "TouchJumpBtn", "IconJump", new Vector2(-292f, 388f), 94f, new Color(Palette.PanelDark.r, Palette.PanelDark.g, Palette.PanelDark.b, 0.62f), () => MobileTouchInput.Instance?.TriggerJump());
            CreateCircleIconButton(mRt, "TouchReloadBtn", "IconReload", new Vector2(-318f, 272f), 92f, new Color(Palette.PanelDark.r, Palette.PanelDark.g, Palette.PanelDark.b, 0.62f), () => MobileTouchInput.Instance?.TriggerReload());

            var crouchImg = CreateCircleIconButton(mRt, "TouchCrouchBtn", "IconCrouch", new Vector2(-148f, 444f), 88f, new Color(Palette.PanelDark.r, Palette.PanelDark.g, Palette.PanelDark.b, 0.62f), () =>
            {
                MobileTouchInput.Instance?.CycleStance();
            });
            _crouchBtnLabel = crouchImg;
            _stanceIndicatorText = CreateText(crouchImg.transform.parent as RectTransform, "StanceBadge", "STAND", 11, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_stanceIndicatorText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -10f), new Vector2(76f, 18f));

            var granIcon = CreateCircleIconButton(mRt, "TouchGrenadeBtn", "IconGrenade", new Vector2(-418f, 250f), 88f, new Color(Palette.PanelDark.r, Palette.PanelDark.g, Palette.PanelDark.b, 0.62f), () => MobileTouchInput.Instance?.TriggerGrenade());
            _grenadeBadgeText = CreateText(granIcon.transform.parent as RectTransform, "GrenadeBadge", "2", 18, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_grenadeBadgeText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-10f, 12f), new Vector2(28f, 24f));

            // Tactical Ally Rally / Backup Call Button (same button across Team, Bomb & Zombie!)
            var rallyIcon = CreateCircleIconButton(mRt, "TouchRallyBtn", "KnobCircle", new Vector2(-418f, 366f), 84f, new Color(Palette.ArmorBlue.r * 0.65f, Palette.ArmorBlue.g * 0.72f, Palette.ArmorBlue.b, 0.80f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                MobileTouchInput.Instance?.TriggerRally();
            });
            TMP_Text rallyLbl = CreateText(rallyIcon.transform.parent as RectTransform, "RallyTxt", "HELP!\nALLY", 13, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(rallyLbl.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _touchRallyBtnObj = rallyIcon.transform.parent.gameObject;

            // Contextual Bomb Plant / Defuse Hold Button (appears automatically in Center Zone!)
            var bombHoldBg = CreateSpriteImg(mRt, "TouchBombHoldBtn", LoadTouchSprite("CircleFill"), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 200f), new Vector2(128f, 128f), new Color(Palette.Accent.r, Palette.Accent.g, Palette.Accent.b, 0.90f));
            var bombRing = CreateSpriteImg(bombHoldBg.rectTransform, "BombHoldRing", LoadTouchSprite("CircleRing"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(132f, 132f), Palette.TextLight);
            bombRing.raycastTarget = false;
            _touchBombLabel = CreateText(bombHoldBg.rectTransform, "TouchBombLbl", "PLANT\nC4", 20, Palette.Shadow, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_touchBombLabel.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var bombTrig = bombHoldBg.gameObject.AddComponent<EventTrigger>();
            var bDown = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            bDown.callback.AddListener(_ => { if (MobileTouchInput.Instance != null) MobileTouchInput.Instance.BombActionHeld = true; });
            var bUp = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            bUp.callback.AddListener(_ => { if (MobileTouchInput.Instance != null) MobileTouchInput.Instance.BombActionHeld = false; });
            var bExit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            bExit.callback.AddListener(_ => { if (MobileTouchInput.Instance != null) MobileTouchInput.Instance.BombActionHeld = false; });
            bombTrig.triggers.Add(bDown);
            bombTrig.triggers.Add(bUp);
            bombTrig.triggers.Add(bExit);
            _touchBombBtnObj = bombHoldBg.gameObject;
            _touchBombBtnObj.SetActive(false);

            var scopeIcon = CreateCircleIconButton(mRt, "TouchScopeBtn", "IconScope", new Vector2(-292f, 496f), 88f, new Color(Palette.PanelDark.r, Palette.PanelDark.g, Palette.PanelDark.b, 0.72f), () => MobileTouchInput.Instance?.TriggerScope());
            _touchScopeBtnObj = scopeIcon.transform.parent.gameObject;
            _touchScopeBtnObj.SetActive(false);
        }

        private Sprite LoadTouchSprite(string spriteName)
        {
            Sprite sp = Resources.Load<Sprite>("TouchUI/" + spriteName);
            if (sp != null) return sp;
            Texture2D tex = Resources.Load<Texture2D>("TouchUI/" + spriteName);
            if (tex != null) return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            return _whiteSprite;
        }

        private static Sprite BuildCircularScopeMaskSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] cols = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            float innerR = half * 0.82f;
            float ringOuter = half * 0.85f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    byte a = 0;
                    if (d >= ringOuter) a = 255;
                    else if (d >= innerR) a = (byte)Mathf.RoundToInt(Mathf.Clamp01((d - innerR) / (ringOuter - innerR)) * 255f);
                    cols[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private UnityEngine.UI.Image CreateSpriteImg(RectTransform parent, string name, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.color = color;
            return img;
        }

        private TMP_Text CreateCircleIconButton(RectTransform parent, string name, string iconName, Vector2 pos, float diameter, Color bgColor, System.Action onPress)
        {
            var bg = CreateSpriteImg(parent, name, LoadTouchSprite("CircleFill"), new Vector2(1f, 0f), new Vector2(1f, 0f), pos, new Vector2(diameter, diameter), bgColor);
            var ring = CreateSpriteImg(bg.rectTransform, "Ring", LoadTouchSprite("CircleRing"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(diameter, diameter), new Color(1f, 1f, 1f, 0.52f));
            ring.raycastTarget = false;
            var icon = CreateSpriteImg(bg.rectTransform, "Icon", LoadTouchSprite(iconName), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(diameter * 0.54f, diameter * 0.54f), Palette.TextLight);
            icon.raycastTarget = false;

            var itb = bg.gameObject.AddComponent<InstantTouchButton>();
            itb.Configure(onPress, Palette.Accent);

            TMP_Text lbl = CreateText(bg.rectTransform, "Indicator", "", 12, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(lbl.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return lbl;
        }

        private void BuildPauseMenu(RectTransform root)
        {
            var bg = CreatePanel(root, "PausePanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.78f));
            _pausePanel = bg.gameObject;

            var card = CreatePanel(bg.rectTransform, "PauseCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 540f), Palette.PanelDark);

            TMP_Text header = CreateText(card.rectTransform, "PauseTitle", "MATCH PAUSED", 36, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(460f, 46f));

            _musicSlider = CreateLabeledSlider(card.rectTransform, "AMBIENT / MUSIC VOL", new Vector2(0f, 115f), val => AudioManager.Instance?.SetMusicVolume(val));
            _sfxSlider = CreateLabeledSlider(card.rectTransform, "WEAPON / SFX VOL", new Vector2(0f, 45f), val => AudioManager.Instance?.SetSfxVolume(val));

            var touchBtn = CreateButton(card.rectTransform, "TouchModeBtn", "TOUCH CONTROLS: AUTO", new Vector2(0f, -25f), new Vector2(360f, 48f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                MobileTouchInput.Instance?.CycleMode();
                RefreshTouchModeLabel();
                RefreshTouchControlsVisibility();
            });
            _touchModeLabel = touchBtn.GetComponentInChildren<TMP_Text>();

            CreateButton(card.rectTransform, "ResumeBtn", "RESUME MATCH", new Vector2(0f, -88f), new Vector2(360f, 48f), () => { AudioManager.Instance?.PlayUiClick(); GameLoop.Instance?.Resume(); });
            CreateButton(card.rectTransform, "RestartBtn", "RESTART MATCH", new Vector2(0f, -148f), new Vector2(360f, 48f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                if (NetworkSessionService.IsOnlineActive)
                {
                    if (NetworkSessionService.IsHostOrServer)
                    {
                        GameLoop.Instance?.Resume();
                        NetworkSessionService.Instance?.LaunchOnlineMatch();
                    }
                    else
                    {
                        ShowFloatingPopup("ONLY HOST CAN RESTART ONLINE MATCH", Palette.Accent);
                    }
                    return;
                }
                GameLoop.Instance?.RestartMatch();
            });
            CreateButton(card.rectTransform, "QuitTitleBtn", "QUIT TO TITLE", new Vector2(0f, -208f), new Vector2(360f, 48f), () => { AudioManager.Instance?.PlayUiClick(); GameLoop.Instance?.ReturnToTitle(); });

            _pausePanel.SetActive(false);
        }

        private void BuildEndScreen(RectTransform root)
        {
            var bg = CreatePanel(root, "EndScreenPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.84f));
            _endPanel = bg.gameObject;

            _milestoneFlash = CreatePanel(bg.rectTransform, "MilestoneFlash", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(Palette.Accent.r, Palette.Accent.g, Palette.Accent.b, 0f));
            _milestoneFlash.raycastTarget = false;

            var card = CreatePanel(bg.rectTransform, "EndCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 560f), Palette.PanelDark);
            _endBannerRect = card.rectTransform;
            CreatePanel(card.rectTransform, "EndTopAccent", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 4f), Palette.Accent).raycastTarget = false;

            _endTitleText = CreateText(card.rectTransform, "EndTitle", "VICTORY!", 50, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_endTitleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(740f, 60f));
            _endTitleArText = CreateArabicText(card.rectTransform, "EndTitleAr", 26, Palette.HealthGreen, TextAnchor.MiddleCenter);
            SetRect(_endTitleArText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(740f, 40f));

            _endStatsText = CreateText(card.rectTransform, "EndStats", "", 21, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_endStatsText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 62f), new Vector2(740f, 106f));

            // Points -> Cash Conversion Box
            var convBox = CreatePanel(card.rectTransform, "CashConvertBox", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -34f), new Vector2(720f, 84f), new Color(0.10f, 0.21f, 0.16f, 0.96f));
            _endCashConvertText = CreateText(convBox.rectTransform, "CashConvertTxt", "POINTS -> CASH", 21, Palette.HealthGreen, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_endCashConvertText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            _endLiveText = CreateText(card.rectTransform, "EndLiveInfo", "", 16, Palette.TextMuted, TextAlignmentOptions.Center, FontStyles.Normal);
            SetRect(_endLiveText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -106f), new Vector2(720f, 34f));

            var playAgainBtn = CreateButton(card.rectTransform, "PlayAgainBtn", "DEPLOY AGAIN", new Vector2(-230f, -196f), new Vector2(220f, 56f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                if (NetworkSessionService.IsOnlineActive)
                {
                    if (NetworkSessionService.IsHostOrServer)
                        NetworkSessionService.Instance?.LaunchOnlineMatch();
                    return;
                }
                if (GameLoop.Instance != null && GameLoop.Instance.SelectedMode == GameModeType.StoryCampaign)
                    GameLoop.Instance.LaunchSelectedStoryEpisode();
                else
                    GameLoop.Instance?.RestartMatch();
            });
            _endPlayAgainLabel = playAgainBtn.GetComponentInChildren<TMP_Text>();

            var bonusAdBtn = CreateButton(card.rectTransform, "EndRewardAdBtn", "WATCH AD +$300", new Vector2(0f, -196f), new Vector2(200f, 56f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                AdManager.EnsureExists().ShowRewarded("+$300 WALLET BONUS", () =>
                {
                    GameLoop.Instance?.AddWalletCash(300, "+$300 WALLET CASH!");
                    if (_endCashConvertText != null && GameLoop.Instance != null)
                        _endCashConvertText.text = $"MATCH POINTS: {GameLoop.Instance.LastMatchPoints:N0} PTS  →  CASH: +${GameLoop.Instance.LastCashConverted:N0}\nWALLET BALANCE: ${GameLoop.Instance.WalletCash:N0} (+$300 AD!)";
                    if (_endLiveText != null) _endLiveText.text = "AD REWARD CLAIMED (+$300 TO WALLET)!";
                });
            });
            SetButtonAccentColor(bonusAdBtn, Palette.Accent, Palette.Shadow);
            _endRewardAdLabel = bonusAdBtn.GetComponentInChildren<TMP_Text>();
            if (_endRewardAdLabel != null) _endRewardAdLabel.fontSize = 15;

            var armoryTitleBtn = CreateButton(card.rectTransform, "EndTitleBtn", "MAIN ARMORY", new Vector2(230f, -196f), new Vector2(220f, 56f), () => { AudioManager.Instance?.PlayUiClick(); GameLoop.Instance?.ReturnToTitle(); });
            SetButtonAccentColor(armoryTitleBtn, Palette.ArmorBlue, Palette.Shadow);

            _endPanel.SetActive(false);
        }

        private void BuildStoryBriefingOverlay(RectTransform root)
        {
            var bg = CreatePanel(root, "StoryBriefingPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.04f, 0.06f, 0.90f));
            _storyBriefingPanel = bg.gameObject;

            var card = CreatePanel(bg.rectTransform, "BriefCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 540f), Palette.PanelDark);
            CreatePanel(card.rectTransform, "BriefAccent", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 4f), Palette.Accent).raycastTarget = false;

            TMP_Text tag = CreateText(card.rectTransform, "BriefTag", "CLASSIFIED MISSION BRIEFING  •  PROJECT OMEGA", 14, Palette.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
            tag.characterSpacing = 2.6f;
            SetRect(tag.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(840f, 24f));

            _briefTitleArText = CreateArabicText(card.rectTransform, "BriefTitleAr", 36, Palette.Accent, TextAnchor.MiddleCenter);
            SetRect(_briefTitleArText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(880f, 52f));

            _briefBodyArText = CreateArabicText(card.rectTransform, "BriefBodyAr", 24, Palette.TextLight, TextAnchor.MiddleCenter, FontStyle.Normal);
            SetRect(_briefBodyArText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(840f, 210f));

            _briefIntelArText = CreateArabicText(card.rectTransform, "BriefIntelAr", 17, Palette.HealthGreen, TextAnchor.MiddleCenter);
            SetRect(_briefIntelArText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -108f), new Vector2(910f, 44f));

            var startBtn = CreateButton(card.rectTransform, "BriefStartBtn", "DEPLOY INTO MISSION", new Vector2(0f, -196f), new Vector2(420f, 64f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                CloseStoryBriefing();
            });
            SetButtonAccentColor(startBtn, Palette.HealthGreen, Palette.Shadow);
            var sbTxt = startBtn.GetComponentInChildren<TMP_Text>();
            if (sbTxt != null) sbTxt.fontSize = 22;

            _storyBriefingPanel.SetActive(false);
        }

        public void ShowStoryBriefing(StoryEpisodeDef ep)
        {
            if (_storyBriefingPanel == null || ep == null) return;
            if (_briefTitleArText != null) _briefTitleArText.text = ArabicShaper.Shape($"{ep.code}: {ep.titleAr}");
            if (_briefBodyArText != null) _briefBodyArText.text = ArabicShaper.ShapeParagraph(ep.storyNarrativeAr, 52);
            if (_briefIntelArText != null)
            {
                string goalAr = ep.isAntidoteFinale
                    ? "اهزم عملاق المطرقة والتقط الترياق!"
                    : (ep.requiresExtraction ? "اقضِ على الأعداء واوصل لنقطة الإخلاء" : "صفّ جميع الأعداء في المنطقة");
                _briefIntelArText.text = ArabicShaper.Shape($"{ep.shortDescAr}  •  الهدف: {goalAr}");
            }
            _storyBriefingPanel.SetActive(true);
            IsModalOverlayOpen = true;
            Time.timeScale = 0f;
            GameLoop.Instance?.Player?.SyncCursorState();
        }

        public void CloseStoryBriefing()
        {
            if (_storyBriefingPanel != null) _storyBriefingPanel.SetActive(false);
            IsModalOverlayOpen = (_vipModalPanel != null && _vipModalPanel.activeSelf) || (_adOverlayPanel != null && _adOverlayPanel.activeSelf);
            if (!IsModalOverlayOpen && GameLoop.Instance != null && GameLoop.Instance.State == GameState.Playing)
                Time.timeScale = 1f;
            GameLoop.Instance?.Player?.SyncCursorState();
        }

        private void BuildVipModalOverlay(RectTransform root)
        {
            var bg = CreatePanel(root, "VipModalPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.04f, 0.07f, 0.90f));
            _vipModalPanel = bg.gameObject;

            var card = CreatePanel(bg.rectTransform, "VipModalCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 450f), Palette.PanelDark);
            CreatePanel(card.rectTransform, "VipTopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 4f), Palette.Accent).raycastTarget = false;

            _vipModalTitle = CreateText(card.rectTransform, "VipTitle", "VIP PASS — $1.99", 30, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_vipModalTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(700f, 44f));

            _vipModalDesc = CreateText(card.rectTransform, "VipDesc", "", 18, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_vipModalDesc.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(680f, 190f));

            var buyBtn = CreateButton(card.rectTransform, "VipConfirmBtn", "ACTIVATE VIP PASS ($1.99 TEST)", new Vector2(-165f, -155f), new Vector2(300f, 56f), () =>
            {
                AudioManager.Instance?.PlayBuyConfirm();
                CloseVipModal(true);
            });
            SetButtonAccentColor(buyBtn, Palette.HealthGreen, Palette.Shadow);

            var cancelBtn = CreateButton(card.rectTransform, "VipCancelBtn", "CLOSE", new Vector2(165f, -155f), new Vector2(240f, 56f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                CloseVipModal(false);
            });
            SetButtonAccentColor(cancelBtn, Palette.PanelMid, Palette.TextLight);

            _vipModalPanel.SetActive(false);
        }

        private void OnPurchaseModalRequested(string title, string desc, System.Action<bool> callback)
        {
            if (_vipModalPanel == null)
            {
                callback?.Invoke(true);
                return;
            }
            _vipModalCallback = callback;
            if (_vipModalTitle != null) _vipModalTitle.text = title;
            if (_vipModalDesc != null) _vipModalDesc.text = desc;
            _vipModalPanel.SetActive(true);
            IsModalOverlayOpen = true;
            Time.timeScale = 0f;
            GameLoop.Instance?.Player?.SyncCursorState();
        }

        private void CloseVipModal(bool accepted)
        {
            if (_vipModalPanel != null) _vipModalPanel.SetActive(false);
            var cb = _vipModalCallback;
            _vipModalCallback = null;
            IsModalOverlayOpen = (_adOverlayPanel != null && _adOverlayPanel.activeSelf) || (_storyBriefingPanel != null && _storyBriefingPanel.activeSelf);
            if (!IsModalOverlayOpen && GameLoop.Instance != null && GameLoop.Instance.State == GameState.Playing)
                Time.timeScale = 1f;
            GameLoop.Instance?.Player?.SyncCursorState();
            cb?.Invoke(accepted);
        }

        private void BuildAdOverlay(RectTransform root)
        {
            var bg = CreatePanel(root, "AdOverlayPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.04f, 0.06f, 0.94f));
            _adOverlayPanel = bg.gameObject;

            var card = CreatePanel(bg.rectTransform, "AdCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 430f), Palette.PanelDark);
            CreatePanel(card.rectTransform, "AdAccent", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 4f), Palette.Accent).raycastTarget = false;

            _adKindText = CreateText(card.rectTransform, "AdKind", "SPONSORED REWARDED AD", 26, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_adKindText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(660f, 40f));

            _adDescText = CreateText(card.rectTransform, "AdDesc", "STRIKE ZONE PARTNER AD PREVIEW\nREWARD: +$300 CASH", 20, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_adDescText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 45f), new Vector2(640f, 90f));

            _adCountdownText = CreateText(card.rectTransform, "AdTimer", "REWARD IN 4.0s...", 18, Palette.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_adCountdownText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -25f), new Vector2(560f, 30f));

            var barBg = CreatePanel(card.rectTransform, "AdBarBg", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -64f), new Vector2(540f, 20f), Palette.PanelMid);
            _adProgressFill = CreateFilledBar(barBg.rectTransform, "AdBarFill", Palette.Accent);
            _adProgressFill.fillAmount = 0f;

            _adCloseBtn = CreateButton(card.rectTransform, "AdCloseBtn", "PLEASE WAIT...", new Vector2(0f, -144f), new Vector2(340f, 56f), CloseAdOverlay);
            _adCloseBtnLabel = _adCloseBtn.GetComponentInChildren<TMP_Text>();

            _adOverlayPanel.SetActive(false);
        }

        private void OnAdRequested(AdKind kind, string rewardLabel, float duration, System.Action<bool> callback)
        {
            if (_adOverlayPanel == null)
            {
                callback?.Invoke(true);
                return;
            }
            _activeAdCallback = callback;
            _adRewardReady = false;
            _adOverlayPanel.SetActive(true);
            IsModalOverlayOpen = true;
            Time.timeScale = 0f;
            if (_adCloseBtn != null) SetButtonAccentColor(_adCloseBtn, Palette.PanelMid, Palette.TextLight);
            if (_adCloseBtnLabel != null) _adCloseBtnLabel.outlineWidth = 0.16f;
            GameLoop.Instance?.Player?.SyncCursorState();

            if (_adKindText != null)
                _adKindText.text = kind == AdKind.Rewarded ? "REWARDED VIDEO AD  •  SPONSORED" : "SPONSORED INTERSTITIAL AD";
            if (_adDescText != null)
                _adDescText.text = $"{AdManager.Instance?.ConfiguredPlacementSummary}\n{rewardLabel}";
            StartCoroutine(RunAdCountdownRoutine(kind, duration));
        }

        private IEnumerator RunAdCountdownRoutine(AdKind kind, float duration)
        {
            float elapsed = 0f;
            if (_adCloseBtn != null) _adCloseBtn.interactable = false;
            while (elapsed < duration && _adOverlayPanel != null && _adOverlayPanel.activeSelf)
            {
                elapsed += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, duration));
                if (_adProgressFill != null) _adProgressFill.fillAmount = p;
                float rem = Mathf.Max(0f, duration - elapsed);
                if (_adCountdownText != null)
                    _adCountdownText.text = kind == AdKind.Rewarded ? $"REWARD UNLOCKS IN {rem:F1}s" : $"CONTINUE IN {rem:F1}s";

                if (kind == AdKind.Interstitial && elapsed >= 1.5f && _adCloseBtn != null && !_adCloseBtn.interactable)
                {
                    _adCloseBtn.interactable = true;
                    if (_adCloseBtnLabel != null) _adCloseBtnLabel.text = "SKIP AD";
                }
                else if (!_adCloseBtn.interactable && _adCloseBtnLabel != null)
                {
                    _adCloseBtnLabel.text = $"WAIT ({Mathf.CeilToInt(rem)}s)";
                }
                yield return null;
            }

            _adRewardReady = true;
            if (_adProgressFill != null) _adProgressFill.fillAmount = 1f;
            if (_adCountdownText != null) _adCountdownText.text = kind == AdKind.Rewarded ? "REWARD READY!" : "AD COMPLETE";
            if (_adCloseBtn != null)
            {
                _adCloseBtn.interactable = true;
                SetButtonAccentColor(_adCloseBtn, Palette.HealthGreen, Palette.Shadow);
            }
            if (_adCloseBtnLabel != null)
                _adCloseBtnLabel.text = kind == AdKind.Rewarded ? "CLAIM REWARD" : "CONTINUE";
        }

        private void CloseAdOverlay()
        {
            if (_adOverlayPanel != null) _adOverlayPanel.SetActive(false);
            bool completed = _adRewardReady;
            var cb = _activeAdCallback;
            _activeAdCallback = null;
            IsModalOverlayOpen = (_vipModalPanel != null && _vipModalPanel.activeSelf) || (_storyBriefingPanel != null && _storyBriefingPanel.activeSelf);
            if (!IsModalOverlayOpen && GameLoop.Instance != null && GameLoop.Instance.State == GameState.Playing)
                Time.timeScale = 1f;
            GameLoop.Instance?.Player?.SyncCursorState();
            cb?.Invoke(completed);
        }

        // =========================================================================================
        //  UI FACTORY HELPERS
        // =========================================================================================

        private static void SetButtonAccentColor(UnityEngine.UI.Button btn, Color bgCol, Color textCol)
        {
            if (btn == null) return;
            var img = btn.GetComponent<UnityEngine.UI.Image>();
            if (img != null) img.color = bgCol;
            var cols = btn.colors;
            cols.normalColor = bgCol;
            cols.highlightedColor = bgCol * 1.12f;
            cols.pressedColor = bgCol * 0.85f;
            cols.selectedColor = bgCol;
            btn.colors = cols;
            var lbl = btn.GetComponentInChildren<TMP_Text>();
            if (lbl != null)
                lbl.color = textCol;
        }

        private UnityEngine.UI.Text CreateArabicText(RectTransform parent, string name, int fontSize, Color color, TextAnchor align, FontStyle style = FontStyle.Bold)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            UnityEngine.UI.Text t = go.AddComponent<UnityEngine.UI.Text>();
            t.font = _arabicFont;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.supportRichText = false;
            t.raycastTarget = false;
            var sh = go.AddComponent<UnityEngine.UI.Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(1.4f, -1.4f);
            return t;
        }

        private UnityEngine.UI.Image CreatePanel(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = _whiteSprite;
            img.color = color;
            return img;
        }

        private UnityEngine.UI.Image CreateFilledBar(RectTransform parent, string name, Color color)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(2f, 2f);
            rt.offsetMax = new Vector2(-2f, -2f);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = _whiteSprite;
            img.type = UnityEngine.UI.Image.Type.Filled;
            img.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            img.fillAmount = 1f;
            img.color = color;
            return img;
        }

        private TMP_Text CreateText(RectTransform parent, string name, string text, int size, Color color, TextAlignmentOptions align, FontStyles style)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            TMP_Text tmp = go.AddComponent<TextMeshProUGUI>();
            if (tmp.font == null && TMP_Settings.defaultFontAsset != null)
                tmp.font = TMP_Settings.defaultFontAsset;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = style;
            if (tmp.font != null && tmp.fontSharedMaterial != null && tmp.gameObject.activeInHierarchy)
            {
                tmp.outlineWidth = 0.16f;
                tmp.outlineColor = Palette.Shadow;
            }
            tmp.raycastTarget = false;
            return tmp;
        }

        private UnityEngine.UI.Button CreateButton(RectTransform parent, string name, string label, Vector2 anchoredPos, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            return CreateAnchoredButton(parent, name, label, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, size, onClick);
        }

        private UnityEngine.UI.Button CreateAnchoredButton(RectTransform parent, string name, string label, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var img = CreatePanel(parent, name, anchorMin, anchorMax, anchoredPos, size, Palette.PanelMid);
            var btn = img.gameObject.AddComponent<UnityEngine.UI.Button>();
            var colors = btn.colors;
            colors.normalColor = Palette.PanelMid;
            colors.highlightedColor = Palette.CharacterPrimary;
            colors.pressedColor = Palette.Accent;
            colors.selectedColor = Palette.CharacterPrimary;
            btn.colors = colors;
            btn.onClick.AddListener(onClick);

            TMP_Text txt = CreateText(img.rectTransform, "Label", label, 18, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(txt.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return btn;
        }

        private UnityEngine.UI.Slider CreateLabeledSlider(RectTransform parent, string label, Vector2 anchoredPos, UnityEngine.Events.UnityAction<float> onChanged)
        {
            TMP_Text lbl = CreateText(parent, label + "_Lbl", label, 18, Palette.TextLight, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(lbl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos + new Vector2(0f, 26f), new Vector2(360f, 26f));

            GameObject slGo = new GameObject(label + "_Slider");
            RectTransform rt = slGo.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos - new Vector2(0f, 6f);
            rt.sizeDelta = new Vector2(360f, 22f);

            CreatePanel(rt, "Bg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Palette.PanelMid);
            var fillArea = new GameObject("Fill Area").AddComponent<RectTransform>();
            fillArea.SetParent(rt, false);
            fillArea.anchorMin = Vector2.zero;
            fillArea.anchorMax = Vector2.one;
            fillArea.offsetMin = Vector2.zero;
            fillArea.offsetMax = Vector2.zero;
            var fill = CreatePanel(fillArea, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Palette.Accent);

            var handle = CreatePanel(rt, "Handle", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(18f, 28f), Palette.TextLight);

            var slider = slGo.AddComponent<UnityEngine.UI.Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.75f;
            slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        private UnityEngine.UI.Image CreateInstantAnchoredButton(RectTransform parent, string name, string label, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, System.Action onPress)
        {
            var img = CreatePanel(parent, name, anchorMin, anchorMax, anchoredPos, size, Palette.PanelMid);
            var itb = img.gameObject.AddComponent<InstantTouchButton>();
            itb.Configure(onPress, Palette.Accent);

            TMP_Text txt = CreateText(img.rectTransform, "Label", label, 18, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(txt.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return img;
        }

        private void CreateArabicCredit(RectTransform parent, Vector2 anchoredPos, int fontSize)
        {
            UnityEngine.UI.Text t = CreateArabicText(parent, "DevCreditArabic", fontSize, new Color(Palette.TextLight.r, Palette.TextLight.g, Palette.TextLight.b, 0.85f), TextAnchor.MiddleCenter);
            SetRect(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, new Vector2(460f, 34f));
            t.text = ArabicShaper.Shape("برمجة: أحمد عبد الوهاب");
        }

        private void OnTutShotFired() { if (_tutorialStep == 1) AdvanceTutorialStep(); }
        private void OnTutReload() { if (_tutorialStep == 3) AdvanceTutorialStep(); }
        private void OnTutGrenade() { if (_tutorialStep == 5) AdvanceTutorialStep(); }
        private void OnTutSwitchWeapon() { if (_tutorialStep == 6) AdvanceTutorialStep(); }

        private void AdvanceTutorialStep()
        {
            _tutorialStep = Mathf.Min(7, _tutorialStep + 1);
            AudioManager.Instance?.PlayUiClick();
        }

        private void UpdateTutorialGuide()
        {
            if (_tutorialPanel == null || GameLoop.Instance == null) return;
            bool isEp1 = GameLoop.Instance.SelectedMode == GameModeType.StoryCampaign
                && StoryMissionManager.Instance != null
                && StoryMissionManager.Instance.ActiveEpisode != null
                && StoryMissionManager.Instance.ActiveEpisode.index == 0;

            bool briefingOpen = _storyBriefingPanel != null && _storyBriefingPanel.activeSelf;
            bool show = isEp1 && !_tutorialDismissed && !briefingOpen && _boundPlayer != null && !_boundPlayer.IsDead;
            if (!show)
            {
                if (_tutorialPanel.activeSelf) _tutorialPanel.SetActive(false);
                return;
            }
            if (!_tutorialPanel.activeSelf) _tutorialPanel.SetActive(true);

            // Auto-advance polling for Move (0), Scope (2), Crouch/Crawl (4)
            Vector3 pPos = _boundPlayer.transform.position;
            if (!_tutorialPosInit) { _tutorialLastPlayerPos = pPos; _tutorialPosInit = true; }
            if (_tutorialStep == 0)
            {
                _tutorialMoveAccum += Vector3.Distance(new Vector3(pPos.x, 0f, pPos.z), new Vector3(_tutorialLastPlayerPos.x, 0f, _tutorialLastPlayerPos.z));
                if (_tutorialMoveAccum > 2.2f) AdvanceTutorialStep();
            }
            else if (_tutorialStep == 2 && _boundPlayer.IsScoped)
            {
                AdvanceTutorialStep();
            }
            else if (_tutorialStep == 4 && _boundPlayer.IsCrouching)
            {
                AdvanceTutorialStep();
            }
            else if (_tutorialStep == 7)
            {
                _tutorialDoneTimer += Time.deltaTime;
                if (_tutorialDoneTimer > 5.0f)
                {
                    _tutorialDismissed = true;
                    _tutorialPanel.SetActive(false);
                    return;
                }
            }
            _tutorialLastPlayerPos = pPos;

            string[] stepsAr =
            {
                "تحرّك الآن باستخدام العصا أو مفاتيح WASD",
                "صوّب وأطلق النار على الهدف [Fire]",
                "افتح السكوب للتصويب الدقيق [Scope / RMB]",
                "أعد تعبئة سلاحك الآن [Reload / R]",
                "انحنِ أو ازحف للاحتماء خلف السواتر [C / Z]",
                "ألقِ قنبلة لتفجير مجموعة الأعداء [G]",
                "بدّل بين الرشاش والمسدس والسكين [1 / 2 / 3]",
                "أحسنت! صفِّ الأعداء واعبر البوابة للقطاع التالي"
            };
            if (_tutorialStepBadge != null) _tutorialStepBadge.text = _tutorialStep < 7 ? $"TUTORIAL {_tutorialStep + 1}/7" : "READY!";
            if (_tutorialTextAr != null) _tutorialTextAr.text = ArabicShaper.Shape(stepsAr[Mathf.Clamp(_tutorialStep, 0, stepsAr.Length - 1)]);
        }

        private void UpdateZombieProximityIndicators()
        {
            if (_zombieProxArcs[0] == null) return;
            float[] dirAlpha = { 0f, 0f, 0f, 0f }; // 0=Front, 1=Right, 2=Back, 3=Left

            if (_boundPlayer != null && !_boundPlayer.IsDead && GameLoop.Instance.State == GameState.Playing)
            {
                Vector3 pPos = _boundPlayer.transform.position;
                Vector3 fwd = _boundPlayer.transform.forward; fwd.y = 0f; if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward; fwd.Normalize();
                Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
                const float warnDist = 9.0f;
                bool anyClose = false;

                IReadOnlyList<SoldierBot> bots = SoldierBot.ActiveBots;
                for (int i = 0; i < bots.Count; i++)
                {
                    SoldierBot b = bots[i];
                    if (b == null || b.IsDead || !b.IsZombie || !b.gameObject.activeInHierarchy) continue;
                    Vector3 toZ = b.transform.position - pPos; toZ.y = 0f;
                    float dist = toZ.magnitude;
                    if (dist > warnDist || dist < 0.1f) continue;

                    anyClose = true;
                    float strength = Mathf.Clamp01(1f - (dist / warnDist)) * 0.72f;
                    Vector3 dir = toZ / dist;
                    float dotF = Vector3.Dot(dir, fwd);
                    float dotR = Vector3.Dot(dir, right);
                    int idx = Mathf.Abs(dotF) >= Mathf.Abs(dotR)
                        ? (dotF >= 0f ? 0 : 2)
                        : (dotR >= 0f ? 1 : 3);
                    if (strength > dirAlpha[idx]) dirAlpha[idx] = strength;
                }

                if (anyClose)
                    AudioManager.Instance?.PlayZombieProximityWarning();
            }

            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.time * 12f);
            for (int i = 0; i < 4; i++)
            {
                if (_zombieProxArcs[i] == null) continue;
                float a = Mathf.MoveTowards(_zombieProxArcs[i].color.a, dirAlpha[i] * pulse, Time.deltaTime * 4.5f);
                _zombieProxArcs[i].color = new Color(0.95f, 0.22f, 0.14f, a);
            }
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
