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
    /// Complete uGUI + TextMeshPro tactical shell and HUD:
    /// Title screen, Combat HUD (crosshair, reload bar, vitals, ammo, quick-swap, kill feed),
    /// Mobile Touch Controls (joystick, swipe-look, fire-aim, reload, jump, crouch),
    /// Buy Menu, Pause Menu (Audio sliders + Touch HUD toggle), and End Screen.
    /// </summary>
    public class TacticalHUD : MonoBehaviour
    {
        public static bool IsModalOverlayOpen { get; private set; }

        private Sprite _whiteSprite;
        private Sprite _scopeMaskSprite;
        private Canvas _canvas;
        private CanvasGroup _fadeOverlay;

        private GameObject _titlePanel;
        private TMP_Text _titlePromptText;
        private UnityEngine.UI.Image _modeTdmBtnImg;
        private UnityEngine.UI.Image _modeZombieBtnImg;
        private UnityEngine.UI.Image _modeStoryBtnImg;
        private UnityEngine.UI.Image _sideSwatBtnImg;
        private UnityEngine.UI.Image _sideHostileBtnImg;
        private readonly UnityEngine.UI.Image[] _timerBtnImgs = new UnityEngine.UI.Image[4];
        private readonly UnityEngine.UI.Image[] _diffBtnImgs = new UnityEngine.UI.Image[3];
        private readonly UnityEngine.UI.Image[] _mapCardImgs = new UnityEngine.UI.Image[3];
        private readonly UnityEngine.UI.Button[] _episodeBtns = new UnityEngine.UI.Button[10];
        private GameObject _arenaMapsRoot;
        private GameObject _storyEpisodesRoot;
        private TMP_Text _storyEpisodeDescText;
        private UnityEngine.UI.Button _lobbyVipBtn;
        private TMP_Text _lobbyVipBtnLabel;
        private readonly float[] _timerOptions = { 120f, 180f, 300f, 480f };
        private readonly UnityEngine.UI.Image[] _primaryBtnImgs = new UnityEngine.UI.Image[5];
        private readonly UnityEngine.UI.Image[] _secondaryBtnImgs = new UnityEngine.UI.Image[2];
        private TMP_Text _armoryStatText;
        private GameObject _spawnShieldObj;
        private TMP_Text _spawnShieldText;
        private GameModeType _draftMode = GameModeType.TeamDeathmatch;
        private TeamSide _draftSide = TeamSide.Swat;
        private float _draftDuration = 180f;
        private int _draftMap;
        private int _draftPrimary;
        private int _draftSecondary;
        private int _draftDifficulty = 1;

        private GameObject _hudPanel;
        private TMP_Text _swatScoreText;
        private TMP_Text _hostileScoreText;
        private TMP_Text _goalLabelText;
        private TMP_Text _timerText;
        private TMP_Text _healthText;
        private TMP_Text _armorText;
        private UnityEngine.UI.Image _healthFill;
        private UnityEngine.UI.Image _armorFill;
        private TMP_Text _ammoText;
        private TMP_Text _weaponNameText;
        private TMP_Text _killsBadgeText;
        private TMP_Text _killFeedText;
        private TMP_Text _floatingPopupText;
        private RectTransform _floatingPopupRect;
        private UnityEngine.UI.Image _damageVignette;
        private GameObject _sniperScopeOverlay;
        private GameObject _adsCenterDot;

        private GameObject _reloadBarRoot;
        private UnityEngine.UI.Image _reloadBarFill;
        private GameObject _deathOverlayRoot;
        private TMP_Text _deathTimerText;

        private RectTransform[] _crosshairProngs = new RectTransform[4];
        private UnityEngine.UI.Image[] _crosshairImgs = new UnityEngine.UI.Image[4];
        private GameObject _hitmarkerRoot;
        private UnityEngine.UI.Image[] _hitmarkerBars = new UnityEngine.UI.Image[2];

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
        private TMP_Text _endStatsText;
        private TMP_Text _endLiveText;
        private UnityEngine.UI.Image _milestoneFlash;

        private GameObject _storyShopBtnObj;
        private TMP_Text _storyShopBtnLabel;
        private GameObject _storyObjectiveObj;
        private TMP_Text _storyObjectiveText;
        private GameObject _storyShopPanel;
        private TMP_Text _storyShopCashText;
        private TMP_Text _storyShopStatusText;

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
        private TMP_Text _endPlayAgainLabel;
        private TMP_Text _endRewardAdLabel;

        private GameObject _storyBriefingPanel;
        private TMP_Text _briefTitleText;
        private TMP_Text _briefBodyText;
        private TMP_Text _briefIntelText;

        private Coroutine _hpTween;
        private Coroutine _armorTween;
        private Coroutine _popupRoutine;
        private Coroutine _hitmarkerRoutine;
        private Coroutine _damageFlashRoutine;
        private PlayerFPSController _boundPlayer;

        private void Awake()
        {
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Color32[] pixels = {
                new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255),
                new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255)
            };
            tex.SetPixels32(pixels);
            tex.Apply();
            _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
            _scopeMaskSprite = BuildCircularScopeMaskSprite(256);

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

                if (GameLoop.Instance.Player != null)
                    BindPlayer(GameLoop.Instance.Player);
                ApplyStateImmediate(GameLoop.Instance.State);
                RefreshTitleLobbyVisuals();
            }

            if (LiveServiceBridge.Instance != null)
                LiveServiceBridge.Instance.LiveInfoUpdated += RefreshLiveEndText;

            AdManager.EnsureExists().AdRequested += OnAdRequested;
            StoreManager.EnsureExists().PurchaseModalRequested += OnPurchaseModalRequested;
            StoreManager.Instance.VipStatusChanged += RefreshTitleLobbyVisuals;

            RefreshScoresAndCash();
            RefreshVitals();
            RefreshWeaponHud();
            RefreshDeathOverlay();
            RefreshTouchControlsVisibility();
        }

        private void BindPlayer(PlayerFPSController player)
        {
            if (player == null || _boundPlayer == player) return;
            UnbindPlayer();
            _boundPlayer = player;
            _boundPlayer.VitalsChanged += RefreshVitals;
            _boundPlayer.DamageTaken += TriggerDamageFlash;
            _boundPlayer.DeathStateChanged += RefreshDeathOverlay;
            if (_boundPlayer.Arsenal != null)
            {
                _boundPlayer.Arsenal.ArsenalChanged += RefreshWeaponHud;
                _boundPlayer.Arsenal.HitConfirmed += TriggerHitmarker;
                _boundPlayer.Arsenal.OutOfAmmoAttempted += OnOutOfAmmoAttempted;
            }
            RefreshVitals();
            RefreshWeaponHud();
            RefreshDeathOverlay();
        }

        private void UnbindPlayer()
        {
            if (_boundPlayer == null) return;
            _boundPlayer.VitalsChanged -= RefreshVitals;
            _boundPlayer.DamageTaken -= TriggerDamageFlash;
            _boundPlayer.DeathStateChanged -= RefreshDeathOverlay;
            if (_boundPlayer.Arsenal != null)
            {
                _boundPlayer.Arsenal.ArsenalChanged -= RefreshWeaponHud;
                _boundPlayer.Arsenal.HitConfirmed -= TriggerHitmarker;
                _boundPlayer.Arsenal.OutOfAmmoAttempted -= OnOutOfAmmoAttempted;
            }
            _boundPlayer = null;
        }

        private void OnDestroy()
        {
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
                float s = 1f + 0.035f * Mathf.Sin(Time.unscaledTime * Mathf.PI / 0.8f);
                _titlePromptText.rectTransform.localScale = Vector3.one * s;
            }

            if (GameLoop.Instance.State == GameState.Playing)
            {
                if (GameLoop.Instance.SelectedMode == GameModeType.StoryCampaign && Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame)
                {
                    if (_adOverlayPanel == null || !_adOverlayPanel.activeSelf)
                        SetStoryShopOpen(_storyShopPanel == null || !_storyShopPanel.activeSelf);
                }

                if (_storyObjectiveObj != null)
                {
                    bool isStory = GameLoop.Instance.SelectedMode == GameModeType.StoryCampaign;
                    if (_storyObjectiveObj.activeSelf != isStory) _storyObjectiveObj.SetActive(isStory);
                    if (_storyShopBtnObj != null && _storyShopBtnObj.activeSelf != isStory) _storyShopBtnObj.SetActive(isStory);
                    if (isStory && _storyObjectiveText != null && StoryMissionManager.Instance != null)
                        _storyObjectiveText.text = $"OBJECTIVE:  {StoryMissionManager.Instance.ObjectiveText}";
                }

                if (_timerText != null)
                {
                    int secs = Mathf.CeilToInt(GameLoop.Instance.MatchTimeRemaining);
                    _timerText.text = $"{secs / 60:00}:{secs % 60:00}";
                }

                PlayerFPSController player = GameLoop.Instance.Player;
                if (player != null)
                {
                    if (player.IsDead && _deathTimerText != null)
                        _deathTimerText.text = $"ELIMINATED — RESPAWNING IN {player.RespawnTimeRemaining:F1}s";

                    if (_spawnShieldObj != null)
                    {
                        bool shielded = !player.IsDead && player.HasSpawnProtection;
                        if (_spawnShieldObj.activeSelf != shielded) _spawnShieldObj.SetActive(shielded);
                        if (shielded && _spawnShieldText != null)
                            _spawnShieldText.text = $"SPAWN SHIELD  {player.SpawnProtectionRemaining:F1}s";
                    }

                    if (player.Arsenal != null)
                    {
                        float spread = player.Arsenal.DynamicSpread;
                        float offset = (9f + spread * 460f) * Mathf.Lerp(1f, 0.55f, player.ScopeBlend);
                        _crosshairProngs[0].anchoredPosition = new Vector2(0f, offset);
                        _crosshairProngs[1].anchoredPosition = new Vector2(0f, -offset);
                        _crosshairProngs[2].anchoredPosition = new Vector2(-offset, 0f);
                        _crosshairProngs[3].anchoredPosition = new Vector2(offset, 0f);

                        // Highlight crosshair red whenever aimed on an opposing enemy for intuitive aim
                        bool targetLocked = false;
                        Camera mainCam = Camera.main;
                        if (mainCam != null && player.Arsenal.ActiveWeapon != null && player.Arsenal.ActiveWeapon.kind != WeaponKind.Knife)
                        {
                            if (Physics.SphereCast(mainCam.transform.position, 0.12f, mainCam.transform.forward, out RaycastHit aimHit, 120f, ~0, QueryTriggerInteraction.Ignore))
                            {
                                Hitbox ahb = aimHit.collider.GetComponent<Hitbox>();
                                if (ahb != null && ahb.ownerBot != null && !ahb.ownerBot.IsDead && ahb.ownerBot.Team != player.Team)
                                    targetLocked = true;
                            }
                        }
                        Color xCol = targetLocked ? Palette.DangerRed : Palette.HealthGreen;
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
            if (state != GameState.Playing && _storyShopPanel != null && _storyShopPanel.activeSelf)
                SetStoryShopOpen(false);
            if (state != GameState.Playing && _storyBriefingPanel != null && _storyBriefingPanel.activeSelf)
                CloseStoryBriefing();
            RefreshTouchControlsVisibility();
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
            _endTitleText.text = won ? (story ? "MISSION COMPLETE!" : (zombie ? "SURVIVED!" : "VICTORY")) : (story ? "MISSION FAILED" : "DEFEAT");
            _endTitleText.color = won ? Palette.Accent : Palette.DangerRed;

            if (gl != null)
            {
                string epBadge = StoryMissionManager.Instance != null && StoryMissionManager.Instance.ActiveEpisode != null
                    ? StoryMissionManager.Instance.ActiveEpisode.code : "EP 01";
                string topLine = story
                    ? (gl.JustUnlockedNextEpisode
                        ? $"{epBadge} COMPLETE  •  NEXT EPISODE UNLOCKED!  •  CASH: ${gl.PlayerCash}"
                        : $"{epBadge}  •  CASH: ${gl.PlayerCash}")
                    : (zombie
                        ? $"ZOMBIES KILLED: {gl.ZombieKills}    FINAL WAVE: {gl.ZombieWave}"
                        : $"TEAM SCORE   SWAT {gl.SwatScore}  :  {gl.HostileScore} HOSTILE");
                _endStatsText.text =
                    $"{topLine}\n" +
                    $"KILLS: {gl.PlayerKills}    HEADSHOTS: {gl.PlayerHeadshots}    DEATHS: {gl.PlayerDeaths}\n" +
                    $"ACCURACY: {gl.AccuracyPercent:F0}%    MATCH SCORE: {gl.MatchScore}";
            }
            if (_endPlayAgainLabel != null)
                _endPlayAgainLabel.text = story ? (won ? "NEXT EPISODE" : "RETRY EPISODE") : "DEPLOY AGAIN";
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
            _mobileTouchRoot.SetActive(playing && touchOn);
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
            if (gl.SelectedMode == GameModeType.StoryCampaign)
            {
                bool vip = StoreManager.Instance != null && StoreManager.Instance.HasVipPass;
                StoryEpisodeDef ep = StoryMissionManager.Instance != null && StoryMissionManager.Instance.ActiveEpisode != null
                    ? StoryMissionManager.Instance.ActiveEpisode
                    : StoryMissionManager.GetEpisode(gl.SelectedStoryEpisode);
                if (_swatScoreText != null)
                {
                    _swatScoreText.text = vip ? "VIP  $FREE" : $"CASH  ${gl.PlayerCash}";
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
                    _goalLabelText.text = $"{ep.title}  |  [B] FIELD SHOP  [R] RELOAD  [G] FRAG";
                if (_storyShopBtnLabel != null)
                    _storyShopBtnLabel.text = vip ? "SHOP (VIP $0)" : $"SHOP ${gl.PlayerCash}";
                if (_storyShopCashText != null)
                    _storyShopCashText.text = vip ? "VIP PASS ACTIVE: ALL WEAPONS FREE ($0)!" : $"AVAILABLE CASH:  ${gl.PlayerCash}";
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
                    _goalLabelText.text = "ZOMBIE SURVIVAL  |  SURVIVE UNTIL TIMER ENDS";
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
                    _goalLabelText.text = $"FIRST TO {gl.TargetKills} KILLS  |  [RMB] SCOPE  [R] RELOAD";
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
            _deathOverlayRoot.SetActive(GameLoop.Instance.Player.IsDead);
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
                _hudGrenadeText.text = $"[G] FRAG x{ars.GrenadeCount}";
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
            _damageFlashRoutine = StartCoroutine(Ease.Tween(0.32f, t =>
            {
                Color c = Palette.DangerRed;
                c.a = Mathf.Lerp(0.55f, 0f, t);
                _damageVignette.color = c;
            }, Ease.OutCubic, false));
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
                uiMod.pointerBehavior = UIPointerBehavior.AllPointersAsIs;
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
            BuildStoryShopOverlay(root);
            BuildAdOverlay(root);
            BuildVipModalOverlay(root);
            BuildStoryBriefingOverlay(root);

            var fadeImg = CreatePanel(root, "TransitionFade", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Palette.Shadow);
            fadeImg.raycastTarget = false;
            _fadeOverlay = fadeImg.gameObject.AddComponent<CanvasGroup>();
            _fadeOverlay.alpha = 0f;
            _fadeOverlay.blocksRaycasts = false;
        }

        private void BuildTitleScreen(RectTransform root)
        {
            _titlePanel = new GameObject("TitleScreen");
            RectTransform rt = _titlePanel.AddComponent<RectTransform>();
            rt.SetParent(root, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var card = CreatePanel(rt, "TitleLobbyCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1620f, 900f), new Color(0.06f, 0.08f, 0.11f, 0.94f));
            var accentTop = CreatePanel(card.rectTransform, "TitleAccentTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 4f), Palette.Accent);
            accentTop.raycastTarget = false;
            var accentBot = CreatePanel(card.rectTransform, "TitleAccentBot", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 2f), new Vector2(0f, 4f), Palette.Accent);
            accentBot.raycastTarget = false;

            TMP_Text title = CreateText(card.rectTransform, "GameTitle", "STRIKE ZONE", 52, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 405f), new Vector2(820f, 60f));

            TMP_Text sub = CreateText(card.rectTransform, "Subtitle", "TACTICAL COMMAND  •  CHOOSE ARENA & VISUAL WEAPON ARMORY", 15, Palette.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
            sub.characterSpacing = 3.2f;
            SetRect(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 366f), new Vector2(1100f, 24f));

            CreatePanel(card.rectTransform, "HeaderDiv", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 342f), new Vector2(1500f, 2f), new Color(Palette.Accent.r, Palette.Accent.g, Palette.Accent.b, 0.45f)).raycastTarget = false;
            CreatePanel(card.rectTransform, "ColDiv", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(2f, 560f), new Color(1f, 1f, 1f, 0.10f)).raycastTarget = false;

            // === LEFT COLUMN: MATCH MODE, TEAM, TIMER, DIFFICULTY & 3 VISUAL ARENA MAP CARDS ===
            TMP_Text modeLbl = CreateText(card.rectTransform, "ModeLbl", "MODE", 17, Palette.TextLight, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(modeLbl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-695f, 294f), new Vector2(120f, 30f));
            var tdmBtn = CreateButton(card.rectTransform, "ModeTdmBtn", "TEAM MATCH", new Vector2(-512f, 294f), new Vector2(172f, 42f), () => { AudioManager.Instance?.PlayUiClick(); _draftMode = GameModeType.TeamDeathmatch; GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty); });
            var zomBtn = CreateButton(card.rectTransform, "ModeZombieBtn", "ZOMBIE SURVIVAL", new Vector2(-332f, 294f), new Vector2(174f, 42f), () => { AudioManager.Instance?.PlayUiClick(); _draftMode = GameModeType.ZombieSurvival; GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty); });
            var storyBtn = CreateButton(card.rectTransform, "ModeStoryBtn", "STORY CAMPAIGN", new Vector2(-150f, 294f), new Vector2(174f, 42f), () => { AudioManager.Instance?.PlayUiClick(); _draftMode = GameModeType.StoryCampaign; GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty); });
            _modeTdmBtnImg = tdmBtn.GetComponent<UnityEngine.UI.Image>();
            _modeZombieBtnImg = zomBtn.GetComponent<UnityEngine.UI.Image>();
            _modeStoryBtnImg = storyBtn.GetComponent<UnityEngine.UI.Image>();

            TMP_Text sideLbl = CreateText(card.rectTransform, "SideLbl", "SIDE", 17, Palette.TextLight, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(sideLbl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-695f, 242f), new Vector2(120f, 30f));
            var swatBtn = CreateButton(card.rectTransform, "SideSwatBtn", "SWAT (BLUE)", new Vector2(-470f, 242f), new Vector2(264f, 42f), () => { AudioManager.Instance?.PlayUiClick(); _draftSide = TeamSide.Swat; GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty); });
            var hostBtn = CreateButton(card.rectTransform, "SideHostileBtn", "HOSTILE (RED)", new Vector2(-190f, 242f), new Vector2(264f, 42f), () => { AudioManager.Instance?.PlayUiClick(); _draftSide = TeamSide.Hostile; GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty); });
            _sideSwatBtnImg = swatBtn.GetComponent<UnityEngine.UI.Image>();
            _sideHostileBtnImg = hostBtn.GetComponent<UnityEngine.UI.Image>();

            TMP_Text timeLbl = CreateText(card.rectTransform, "TimeLbl", "TIMER", 17, Palette.TextLight, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(timeLbl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-695f, 190f), new Vector2(120f, 30f));
            string[] timeNames = { "2 MIN", "3 MIN", "5 MIN", "8 MIN" };
            for (int i = 0; i < 4; i++)
            {
                float dur = _timerOptions[i];
                var tb = CreateButton(card.rectTransform, $"TimerBtn_{i}", timeNames[i], new Vector2(-536f + i * 135f, 190f), new Vector2(124f, 40f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _draftDuration = dur;
                    GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty);
                });
                _timerBtnImgs[i] = tb.GetComponent<UnityEngine.UI.Image>();
            }

            TMP_Text diffLbl = CreateText(card.rectTransform, "DiffLbl", "DIFFICULTY", 17, Palette.TextLight, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(diffLbl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-695f, 138f), new Vector2(120f, 30f));
            string[] diffNames = { "EASY", "MEDIUM", "HARD" };
            for (int i = 0; i < 3; i++)
            {
                int dIdx = i;
                var db = CreateButton(card.rectTransform, $"DiffBtn_{i}", diffNames[i], new Vector2(-512f + i * 180f, 138f), new Vector2(168f, 40f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _draftDifficulty = dIdx;
                    GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty);
                });
                _diffBtnImgs[i] = db.GetComponent<UnityEngine.UI.Image>();
            }

            // Container A: 3 Arena Maps (TDM & Zombie Survival)
            _arenaMapsRoot = new GameObject("ArenaMapsRoot");
            var amRt = _arenaMapsRoot.AddComponent<RectTransform>();
            amRt.SetParent(card.rectTransform, false);
            amRt.anchorMin = new Vector2(0.5f, 0.5f);
            amRt.anchorMax = new Vector2(0.5f, 0.5f);
            amRt.sizeDelta = Vector2.zero;

            TMP_Text mapLbl = CreateText(amRt, "MapLbl", "SELECT ARENA MAP (CLICK IMAGE OR CARD)", 17, Palette.Accent, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(mapLbl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-395f, 82f), new Vector2(720f, 28f));

            string[] mapNames = { "HANGAR DEPOT", "DESERT WIDE", "MILITARY BASE" };
            string[] mapTags = { "COMPACT CQB", "WIDE 92x92", "HUGE 220x220" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                _mapCardImgs[i] = CreateVisualChoiceCard(
                    amRt,
                    $"MapCard_{i}",
                    $"LobbyUI/Map_{i}",
                    mapNames[i],
                    mapTags[i],
                    new Vector2(-645f + i * 250f, -44f),
                    new Vector2(236f, 206f),
                    false,
                    () =>
                    {
                        AudioManager.Instance?.PlayUiClick();
                        _draftMap = idx;
                        GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty);
                    });
            }

            // Container B: 10 Unlockable Story Episodes Grid (Story Campaign Mode)
            _storyEpisodesRoot = new GameObject("StoryEpisodesRoot");
            var seRt = _storyEpisodesRoot.AddComponent<RectTransform>();
            seRt.SetParent(card.rectTransform, false);
            seRt.anchorMin = new Vector2(0.5f, 0.5f);
            seRt.anchorMax = new Vector2(0.5f, 0.5f);
            seRt.sizeDelta = Vector2.zero;

            TMP_Text epHdr = CreateText(seRt, "EpLbl", "SELECT STORY EPISODE (10 MISSIONS — BEAT ONE TO UNLOCK NEXT)", 15, Palette.Accent, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(epHdr.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-395f, 82f), new Vector2(720f, 28f));

            for (int i = 0; i < 10; i++)
            {
                int epIdx = i;
                int col = i % 5;
                int row = i / 5;
                Vector2 epPos = new Vector2(-672f + col * 138f, 22f - row * 82f);
                StoryEpisodeDef epDef = StoryMissionManager.GetEpisode(i);
                var eb = CreateButton(seRt, $"EpBtn_{i}", $"{epDef.code}", epPos, new Vector2(128f, 70f), () =>
                {
                    if (GameLoop.Instance != null && GameLoop.Instance.IsEpisodeUnlocked(epIdx))
                    {
                        AudioManager.Instance?.PlayUiClick();
                        GameLoop.Instance.SetStoryEpisode(epIdx);
                    }
                    else
                    {
                        AudioManager.Instance?.PlayDryFire();
                    }
                });
                var ebTxt = eb.GetComponentInChildren<TMP_Text>();
                if (ebTxt != null) ebTxt.fontSize = 15;
                _episodeBtns[i] = eb;
            }
            _storyEpisodeDescText = CreateText(seRt, "EpDescTxt", "", 14, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_storyEpisodeDescText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-395f, -132f), new Vector2(720f, 44f));
            _storyEpisodesRoot.SetActive(false);

            // === RIGHT COLUMN: VISUAL WEAPON ARMORY CARDS (5 PRIMARY + 2 SIDEARM) ===
            TMP_Text primLbl = CreateText(card.rectTransform, "PrimaryLibLbl", "PRIMARY WEAPON ARMORY", 17, Palette.Accent, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(primLbl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(398f, 294f), new Vector2(720f, 30f));

            string[] primSprites = { "LobbyUI/Wep_HK416", "LobbyUI/Wep_AK47", "LobbyUI/Wep_SMG", "LobbyUI/Wep_AWP", "LobbyUI/Wep_Shotgun" };
            string[] primNames = { "HK416 TACTICAL", "VANGUARD AK-47", "SPECTRE SMG", "PHANTOM AWP", "M870 SHOTGUN" };
            string[] primTags = { "AUTO • 1.5x SCOPE", "DMG 38 • 1.4x", "SILENCED • HIGH RPM", "SNIPER • 3.4x SCOPE", "8 PELLETS • PUMP" };
            Vector2[] primCenters = {
                new Vector2(150f, 194f), new Vector2(398f, 194f), new Vector2(646f, 194f),
                new Vector2(214f, 40f),  new Vector2(582f, 40f)
            };
            Vector2[] primSizes = {
                new Vector2(234f, 140f), new Vector2(234f, 140f), new Vector2(234f, 140f),
                new Vector2(354f, 140f), new Vector2(354f, 140f)
            };
            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                _primaryBtnImgs[i] = CreateVisualChoiceCard(
                    card.rectTransform,
                    $"PrimaryCard_{i}",
                    primSprites[i],
                    primNames[i],
                    primTags[i],
                    primCenters[i],
                    primSizes[i],
                    true,
                    () =>
                    {
                        AudioManager.Instance?.PlayUiClick();
                        _draftPrimary = idx;
                        GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty);
                    });
            }

            TMP_Text secLbl = CreateText(card.rectTransform, "SidearmLibLbl", "SIDEARM PISTOL ARMORY", 17, Palette.Accent, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(secLbl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(398f, -66f), new Vector2(720f, 30f));

            string[] secSprites = { "LobbyUI/Wep_M1911", "LobbyUI/Wep_Deagle" };
            string[] secNames = { "M1911 SIDEARM", "GOLDEN DESERT EAGLE" };
            string[] secTags = { "RAPID • 12 MAG", "HIGH CALIBER • GOLD" };
            for (int i = 0; i < 2; i++)
            {
                int idx = i;
                _secondaryBtnImgs[i] = CreateVisualChoiceCard(
                    card.rectTransform,
                    $"SecondaryCard_{i}",
                    secSprites[i],
                    secNames[i],
                    secTags[i],
                    new Vector2(214f + i * 368f, -158f),
                    new Vector2(354f, 134f),
                    true,
                    () =>
                    {
                        AudioManager.Instance?.PlayUiClick();
                        _draftSecondary = idx;
                        GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty);
                    });
            }

            // === BOTTOM FOOTER: LOADOUT SUMMARY + PLAY CTA + ARABIC CREDIT ===
            _armoryStatText = CreateText(card.rectTransform, "ArmoryStatLine", "", 15, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_armoryStatText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -268f), new Vector2(1460f, 28f));

            var playBtn = CreateButton(card.rectTransform, "StartMatchBtn", "PLAY  —  START MATCH", new Vector2(-180f, -336f), new Vector2(440f, 68f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap, _draftPrimary, _draftSecondary, _draftDifficulty);
                GameLoop.Instance?.BeginMatchFromLobby();
            });
            SetButtonAccentColor(playBtn, Palette.HealthGreen, Palette.Shadow);
            _titlePromptText = playBtn.GetComponentInChildren<TMP_Text>();
            if (_titlePromptText != null) _titlePromptText.fontSize = 24;

            _lobbyVipBtn = CreateButton(card.rectTransform, "LobbyVipBtn", "VIP PASS: NO ADS + ALL GUNS ($1.99)", new Vector2(290f, -336f), new Vector2(420f, 68f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                StoreManager.EnsureExists().RequestPurchaseVip();
            });
            SetButtonAccentColor(_lobbyVipBtn, Palette.Accent, Palette.Shadow);
            _lobbyVipBtnLabel = _lobbyVipBtn.GetComponentInChildren<TMP_Text>();
            if (_lobbyVipBtnLabel != null) _lobbyVipBtnLabel.fontSize = 18;

            CreateArabicCredit(card.rectTransform, new Vector2(0f, -406f), 20);
        }

        private UnityEngine.UI.Image CreateVisualChoiceCard(RectTransform parent, string name, string resourcePath, string titleText, string badgeText, Vector2 pos, Vector2 size, bool preserveAspect, System.Action onClick)
        {
            GameObject cardObj = new GameObject(name);
            RectTransform rt = cardObj.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            // Outer frame image changes color to Accent Gold when selected
            var borderImg = cardObj.AddComponent<UnityEngine.UI.Image>();
            borderImg.sprite = _whiteSprite;
            borderImg.color = Palette.PanelMid;

            var btn = cardObj.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = borderImg;
            btn.onClick.AddListener(() => onClick?.Invoke());

            // Inner dark background card inset by 4px so border glows crisply around it
            var inner = CreatePanel(rt, "InnerBg", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-8f, -8f), new Color(0.10f, 0.13f, 0.18f, 0.96f));
            inner.raycastTarget = false;

            Sprite sp = Resources.Load<Sprite>(resourcePath);
            if (sp == null)
            {
                Texture2D t = Resources.Load<Texture2D>(resourcePath);
                if (t != null) sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f));
            }

            var previewImg = CreateSpriteImg(rt, "PreviewImg", sp != null ? sp : _whiteSprite,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -(size.y * 0.34f) - 4f),
                new Vector2(size.x - 20f, size.y * 0.56f),
                Color.white);
            previewImg.preserveAspect = preserveAspect;
            previewImg.raycastTarget = false;

            TMP_Text titleLbl = CreateText(rt, "CardTitle", titleText, 16, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(titleLbl.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(size.x - 14f, 24f));
            titleLbl.raycastTarget = false;

            TMP_Text badgeLbl = CreateText(rt, "CardTag", badgeText, 12, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(badgeLbl.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(size.x - 14f, 18f));
            badgeLbl.raycastTarget = false;

            return borderImg;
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
            if (_modeTdmBtnImg != null) _modeTdmBtnImg.color = _draftMode == GameModeType.TeamDeathmatch ? Palette.Accent : Palette.PanelMid;
            if (_modeZombieBtnImg != null) _modeZombieBtnImg.color = _draftMode == GameModeType.ZombieSurvival ? Palette.ZombieSkin : Palette.PanelMid;
            if (_modeStoryBtnImg != null) _modeStoryBtnImg.color = _draftMode == GameModeType.StoryCampaign ? Palette.HealthGreen : Palette.PanelMid;
            if (_sideSwatBtnImg != null) _sideSwatBtnImg.color = _draftSide == TeamSide.Swat ? Palette.ArmorBlue : Palette.PanelMid;
            if (_sideHostileBtnImg != null) _sideHostileBtnImg.color = _draftSide == TeamSide.Hostile ? Palette.DangerRed : Palette.PanelMid;
            for (int i = 0; i < _diffBtnImgs.Length; i++)
            {
                if (_diffBtnImgs[i] == null) continue;
                Color sel = i == 0 ? Palette.HealthGreen : (i == 2 ? Palette.DangerRed : Palette.Accent);
                _diffBtnImgs[i].color = _draftDifficulty == i ? sel : Palette.PanelMid;
            }
            for (int i = 0; i < _mapCardImgs.Length; i++)
            {
                if (_mapCardImgs[i] != null)
                    _mapCardImgs[i].color = _draftMap == i ? (i == 2 ? Palette.HealthGreen : Palette.Accent) : new Color(0.20f, 0.24f, 0.30f, 0.9f);
            }
            for (int i = 0; i < _timerBtnImgs.Length; i++)
            {
                if (_timerBtnImgs[i] != null)
                    _timerBtnImgs[i].color = Mathf.Abs(_draftDuration - _timerOptions[i]) < 5f ? Palette.Accent : Palette.PanelMid;
            }
            for (int i = 0; i < _primaryBtnImgs.Length; i++)
            {
                if (_primaryBtnImgs[i] != null)
                    _primaryBtnImgs[i].color = _draftPrimary == i ? Palette.Accent : new Color(0.20f, 0.24f, 0.30f, 0.9f);
            }
            for (int i = 0; i < _secondaryBtnImgs.Length; i++)
            {
                if (_secondaryBtnImgs[i] != null)
                    _secondaryBtnImgs[i].color = _draftSecondary == i ? Palette.Accent : new Color(0.20f, 0.24f, 0.30f, 0.9f);
            }
            bool isStory = _draftMode == GameModeType.StoryCampaign;
            bool vip = StoreManager.Instance != null && StoreManager.Instance.HasVipPass;
            if (_arenaMapsRoot != null) _arenaMapsRoot.SetActive(!isStory);
            if (_storyEpisodesRoot != null) _storyEpisodesRoot.SetActive(isStory);

            int selEp = GameLoop.Instance != null ? GameLoop.Instance.SelectedStoryEpisode : 0;
            int unlEp = GameLoop.Instance != null ? GameLoop.Instance.UnlockedStoryEpisode : 0;
            for (int i = 0; i < _episodeBtns.Length; i++)
            {
                if (_episodeBtns[i] == null) continue;
                bool unlocked = i <= unlEp;
                bool selected = i == selEp;
                StoryEpisodeDef epd = StoryMissionManager.GetEpisode(i);
                var lbl = _episodeBtns[i].GetComponentInChildren<TMP_Text>();
                if (lbl != null)
                    lbl.text = unlocked ? $"{epd.code}\n{epd.sceneName.Replace("Outpost", "").Replace("Campaign", "Route")}" : $"{epd.code}\nLOCKED";
                Color col = selected ? Palette.Accent : (unlocked ? new Color(0.18f, 0.34f, 0.28f, 0.96f) : new Color(0.12f, 0.14f, 0.17f, 0.90f));
                Color tCol = selected ? Palette.Shadow : (unlocked ? Palette.TextLight : Palette.TextMuted);
                SetButtonAccentColor(_episodeBtns[i], col, tCol);
                if (lbl != null) lbl.fontSize = 13;
            }
            if (_storyEpisodeDescText != null)
            {
                StoryEpisodeDef epd = StoryMissionManager.GetEpisode(selEp);
                _storyEpisodeDescText.text = $"{epd.code}: {epd.title}   •   {epd.shortDesc}";
            }
            if (_lobbyVipBtn != null && _lobbyVipBtnLabel != null)
            {
                SetButtonAccentColor(_lobbyVipBtn, vip ? Palette.HealthGreen : Palette.Accent, Palette.Shadow);
                _lobbyVipBtnLabel.text = vip ? "VIP PASS ACTIVE ✓  (NO ADS + ALL GUNS)" : $"VIP PASS: NO ADS + ALL GUNS ({StoreManager.VipPriceText})";
            }

            if (_armoryStatText != null)
            {
                string diffDesc = _draftDifficulty switch { 0 => "EASY", 2 => "HARD", _ => "MEDIUM" };
                string secDesc = _draftSecondary == 1 ? "DESERT EAGLE" : "M1911";
                if (isStory)
                {
                    StoryEpisodeDef epd = StoryMissionManager.GetEpisode(selEp);
                    _armoryStatText.text = vip
                        ? $"STORY [{diffDesc}] {epd.code}: VIP ACTIVE — ALL WEAPONS FREE ($0) • ZERO ADS"
                        : $"STORY [{diffDesc}] {epd.code}: START WITH {secDesc} ($450) • BUY WEAPONS IN SHOP";
                }
                else
                {
                    string mapDesc = _draftMap switch { 1 => "DESERT WIDE", 2 => "MILITARY BASE (HUGE 220x220)", _ => "HANGAR DEPOT" };
                    string primDesc = _draftPrimary switch
                    {
                        1 => "AK-47 (DMG 38 • AUTO)",
                        2 => "SPECTRE SMG (SILENCED)",
                        3 => "AWP SNIPER (3.4x SCOPE)",
                        4 => "M870 SHOTGUN (8 PELLETS)",
                        _ => "HK416 TACTICAL"
                    };
                    _armoryStatText.text = $"READY [{diffDesc}]:  {mapDesc}   •   {primDesc}   +   {secDesc}   +   3 HE FRAGS";
                }
            }
        }

        private void BuildCombatHud(RectTransform root)
        {
            _hudPanel = new GameObject("CombatHud");
            RectTransform rt = _hudPanel.AddComponent<RectTransform>();
            rt.SetParent(root, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            // Mobile Touch Root (placed behind top/bottom interactive HUD buttons)
            BuildMobileTouchOverlay(rt);

            // Top-Left Instant Utility Button (Pause — 0ms response on touch down) + Story Field Shop button
            CreateInstantAnchoredButton(rt, "TopPauseBtn", "II PAUSE", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(96f, -48f), new Vector2(128f, 48f), () => { AudioManager.Instance?.PlayUiClick(); GameLoop.Instance?.Pause(); });
            var shopBtnImg = CreateInstantAnchoredButton(rt, "TopShopBtn", "SHOP $450", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(252f, -48f), new Vector2(156f, 48f), () => { AudioManager.Instance?.PlayUiClick(); SetStoryShopOpen(true); });
            shopBtnImg.color = Palette.WeaponOlive;
            _storyShopBtnObj = shopBtnImg.gameObject;
            _storyShopBtnLabel = shopBtnImg.GetComponentInChildren<TMP_Text>();
            _storyShopBtnObj.SetActive(false);

            // Top Center Scoreboard + Story Objective Strip
            var topBar = CreatePanel(rt, "TopScoreboard", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(650f, 78f), Palette.PanelDark);
            topBar.rectTransform.pivot = new Vector2(0.5f, 1f);
            _swatScoreText = CreateText(topBar.rectTransform, "SwatScore", "SWAT  0", 23, Palette.ArmorBlue, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(_swatScoreText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(138f, 12f), new Vector2(236f, 40f));

            _timerText = CreateText(topBar.rectTransform, "MatchTimer", "03:00", 30, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_timerText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(130f, 42f));

            _hostileScoreText = CreateText(topBar.rectTransform, "HostileScore", "0  HOSTILE", 23, Palette.DangerRed, TextAlignmentOptions.Right, FontStyles.Bold);
            SetRect(_hostileScoreText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-138f, 12f), new Vector2(236f, 40f));

            _goalLabelText = CreateText(topBar.rectTransform, "GoalLabel", "FIRST TO 15 KILLS  |  [B] BUY  [R] RELOAD  [ESC] PAUSE", 14, Palette.TextMuted, TextAlignmentOptions.Center, FontStyles.Normal);
            SetRect(_goalLabelText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(600f, 22f));

            var objBg = CreatePanel(rt, "StoryObjectiveBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(650f, 34f), new Color(0.08f, 0.11f, 0.15f, 0.90f));
            objBg.rectTransform.pivot = new Vector2(0.5f, 1f);
            _storyObjectiveObj = objBg.gameObject;
            _storyObjectiveText = CreateText(objBg.rectTransform, "StoryObjectiveTxt", "OBJECTIVE: SECTOR 1", 15, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_storyObjectiveText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _storyObjectiveObj.SetActive(false);

            // Bottom-Left Vitals (HP & Armor)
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

            // Spawn Protection Shield Banner above Vitals (counts down 3.0s)
            var shieldBg = CreatePanel(rt, "SpawnShieldPanel", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(32f, 148f), new Vector2(300f, 34f), new Color(Palette.ArmorBlue.r * 0.45f, Palette.ArmorBlue.g * 0.55f, Palette.ArmorBlue.b * 0.85f, 0.86f));
            shieldBg.rectTransform.pivot = new Vector2(0f, 0f);
            _spawnShieldObj = shieldBg.gameObject;
            _spawnShieldText = CreateText(shieldBg.rectTransform, "SpawnShieldTxt", "SPAWN SHIELD  3.0s", 16, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_spawnShieldText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _spawnShieldObj.SetActive(false);

            // Bottom-Right Weapon, Ammo & Quick Swap Buttons
            var ammoBox = CreatePanel(rt, "AmmoPanel", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32f, 28f), new Vector2(360f, 110f), Palette.PanelDark);
            ammoBox.rectTransform.pivot = new Vector2(1f, 0f);
            _killsBadgeText = CreateText(ammoBox.rectTransform, "KillsBadgeText", "KILLS: 0", 22, Palette.HealthGreen, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(_killsBadgeText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(90f, -28f), new Vector2(150f, 34f));
            _ammoText = CreateText(ammoBox.rectTransform, "AmmoText", "30 / 90", 34, Palette.Accent, TextAlignmentOptions.Right, FontStyles.Bold);
            SetRect(_ammoText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-105f, -30f), new Vector2(170f, 40f));
            _weaponNameText = CreateText(ammoBox.rectTransform, "WeaponName", "[1] HK416 TACTICAL", 18, Palette.TextLight, TextAlignmentOptions.Right, FontStyles.Bold);
            SetRect(_weaponNameText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-180f, 26f), new Vector2(320f, 28f));

            // Instant-Tap Weapon Slot Pills & Frag counter (bottom-right HUD)
            CreateInstantAnchoredButton(rt, "Slot1Btn", "1 RIFLE", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-342f, 166f), new Vector2(108f, 44f), () => GameLoop.Instance?.Player?.Arsenal?.SelectSlot(0));
            CreateInstantAnchoredButton(rt, "Slot2Btn", "2 PISTOL", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-224f, 166f), new Vector2(114f, 44f), () => GameLoop.Instance?.Player?.Arsenal?.SelectSlot(1));
            CreateInstantAnchoredButton(rt, "Slot3Btn", "3 KNIFE", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-104f, 166f), new Vector2(110f, 44f), () => GameLoop.Instance?.Player?.Arsenal?.SelectSlot(2));
            _hudGrenadeText = CreateText(rt, "HudGrenadeLbl", "[G] FRAG x2", 15, Palette.Accent, TextAlignmentOptions.Right, FontStyles.Bold);
            SetRect(_hudGrenadeText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-104f, 206f), new Vector2(120f, 24f));

            // Top-Right Kill Feed
            var kfBg = CreatePanel(rt, "KillFeedPanel", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -24f), new Vector2(420f, 128f), Palette.PanelDark);
            kfBg.rectTransform.pivot = new Vector2(1f, 1f);
            _killFeedText = CreateText(kfBg.rectTransform, "KillFeedText", "MATCH LIVE — ENGAGE HOSTILES", 16, Palette.TextLight, TextAlignmentOptions.TopRight, FontStyles.Normal);
            SetRect(_killFeedText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(396f, 108f));

            // Circular Sniper Optical Scope Lens & Hairline Reticle (active when AWP zoomed)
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
            _adsCenterDot = adsDot.gameObject;
            _adsCenterDot.SetActive(false);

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

            // Reload Progress Bar under crosshair
            var relBg = CreatePanel(rt, "ReloadBarRoot", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -62f), new Vector2(210f, 22f), Palette.PanelDark);
            _reloadBarRoot = relBg.gameObject;
            _reloadBarFill = CreateFilledBar(relBg.rectTransform, "ReloadFill", Palette.Accent);
            TMP_Text relTxt = CreateText(relBg.rectTransform, "ReloadTxt", "RELOADING", 14, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(relTxt.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _reloadBarRoot.SetActive(false);

            // Death Overlay + Optional Rewarded Ad Instant Revive
            var deathBg = CreatePanel(rt, "DeathOverlay", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(560f, 144f), new Color(Palette.DangerRed.r, Palette.DangerRed.g, Palette.DangerRed.b, 0.42f));
            _deathOverlayRoot = deathBg.gameObject;
            _deathTimerText = CreateText(deathBg.rectTransform, "DeathTimer", "ELIMINATED — RESPAWNING", 25, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_deathTimerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(530f, 42f));
            var adRevBtn = CreateButton(deathBg.rectTransform, "AdReviveBtn", "WATCH AD  —  INSTANT REVIVE", new Vector2(0f, -32f), new Vector2(360f, 44f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                AdManager.EnsureExists().ShowRewarded("INSTANT REVIVE + 50 ARMOR", () =>
                {
                    GameLoop.Instance?.Player?.ReviveInPlace();
                });
            });
            SetButtonAccentColor(adRevBtn, Palette.Accent, Palette.Shadow);
            _deathOverlayRoot.SetActive(false);

            // Floating Popup
            _floatingPopupText = CreateText(rt, "FloatingPopup", "", 24, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            _floatingPopupRect = _floatingPopupText.rectTransform;
            SetRect(_floatingPopupRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(640f, 44f));
            _floatingPopupText.gameObject.SetActive(false);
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

            // Right half invisible look zone (behind circular action buttons)
            var lookImg = CreatePanel(mRt, "TouchLookZone", new Vector2(0.35f, 0.0f), new Vector2(1f, 0.88f), Vector2.zero, Vector2.zero, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0f));
            var lookPad = lookImg.gameObject.AddComponent<TouchControlPad>();
            lookPad.kind = TouchPadKind.LookZone;

            // Left Dynamic Floating Joystick Region (snaps ring to thumb touch point!)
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

            // Sleek Circular Fire Button (Right side — translucent crimson + crosshair icon + drag-to-aim!)
            var fireBg = CreateSpriteImg(mRt, "TouchFireBtn", LoadTouchSprite("CircleFill"), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-150f, 298f), new Vector2(150f, 150f), new Color(Palette.DangerRed.r, Palette.DangerRed.g, Palette.DangerRed.b, 0.72f));
            var fireRing = CreateSpriteImg(fireBg.rectTransform, "FireRing", LoadTouchSprite("CircleRing"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(154f, 154f), new Color(1f, 1f, 1f, 0.65f));
            fireRing.raycastTarget = false;
            var fireIcon = CreateSpriteImg(fireBg.rectTransform, "FireIcon", LoadTouchSprite("IconFire"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(78f, 78f), Palette.TextLight);
            fireIcon.raycastTarget = false;
            var firePad = fireBg.gameObject.AddComponent<TouchControlPad>();
            firePad.kind = TouchPadKind.FireButton;

            // Instant Circular Frosted Action Buttons (0ms trigger on PointerDown!)
            CreateCircleIconButton(mRt, "TouchJumpBtn", "IconJump", new Vector2(-292f, 388f), 94f, new Color(Palette.PanelDark.r, Palette.PanelDark.g, Palette.PanelDark.b, 0.62f), () => MobileTouchInput.Instance?.TriggerJump());
            CreateCircleIconButton(mRt, "TouchReloadBtn", "IconReload", new Vector2(-318f, 272f), 92f, new Color(Palette.PanelDark.r, Palette.PanelDark.g, Palette.PanelDark.b, 0.62f), () => MobileTouchInput.Instance?.TriggerReload());

            var crouchImg = CreateCircleIconButton(mRt, "TouchCrouchBtn", "IconCrouch", new Vector2(-148f, 444f), 88f, new Color(Palette.PanelDark.r, Palette.PanelDark.g, Palette.PanelDark.b, 0.62f), () =>
            {
                MobileTouchInput.Instance?.ToggleCrouch();
                if (_crouchBtnLabel != null && MobileTouchInput.Instance != null)
                    _crouchBtnLabel.color = MobileTouchInput.Instance.CrouchToggled ? Palette.Accent : Palette.TextLight;
            });
            _crouchBtnLabel = crouchImg;

            var granIcon = CreateCircleIconButton(mRt, "TouchGrenadeBtn", "IconGrenade", new Vector2(-418f, 250f), 88f, new Color(Palette.PanelDark.r, Palette.PanelDark.g, Palette.PanelDark.b, 0.62f), () => MobileTouchInput.Instance?.TriggerGrenade());
            _grenadeBadgeText = CreateText(granIcon.transform.parent as RectTransform, "GrenadeBadge", "2", 18, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_grenadeBadgeText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-10f, 12f), new Vector2(28f, 24f));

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

            // Hidden tiny TMP proxy if label reference needed (e.g., Crouch indicator)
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
            CreateButton(card.rectTransform, "RestartBtn", "RESTART MATCH", new Vector2(0f, -148f), new Vector2(360f, 48f), () => { AudioManager.Instance?.PlayUiClick(); GameLoop.Instance?.RestartMatch(); });
            CreateButton(card.rectTransform, "QuitTitleBtn", "QUIT TO TITLE", new Vector2(0f, -208f), new Vector2(360f, 48f), () => { AudioManager.Instance?.PlayUiClick(); GameLoop.Instance?.ReturnToTitle(); });

            _pausePanel.SetActive(false);
        }

        private void BuildEndScreen(RectTransform root)
        {
            var bg = CreatePanel(root, "EndScreenPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.82f));
            _endPanel = bg.gameObject;

            _milestoneFlash = CreatePanel(bg.rectTransform, "MilestoneFlash", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(Palette.Accent.r, Palette.Accent.g, Palette.Accent.b, 0f));
            _milestoneFlash.raycastTarget = false;

            var card = CreatePanel(bg.rectTransform, "EndCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 500f), Palette.PanelDark);
            _endBannerRect = card.rectTransform;

            _endTitleText = CreateText(card.rectTransform, "EndTitle", "VICTORY", 56, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_endTitleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(680f, 70f));

            _endStatsText = CreateText(card.rectTransform, "EndStats", "", 22, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_endStatsText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(680f, 140f));

            _endLiveText = CreateText(card.rectTransform, "EndLiveInfo", "", 18, Palette.TextMuted, TextAlignmentOptions.Center, FontStyles.Normal);
            SetRect(_endLiveText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -76f), new Vector2(680f, 40f));

            var playAgainBtn = CreateButton(card.rectTransform, "PlayAgainBtn", "DEPLOY AGAIN", new Vector2(-210f, -168f), new Vector2(210f, 54f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                if (GameLoop.Instance != null && GameLoop.Instance.SelectedMode == GameModeType.StoryCampaign)
                    GameLoop.Instance.LaunchSelectedStoryEpisode();
                else
                    GameLoop.Instance?.RestartMatch();
            });
            _endPlayAgainLabel = playAgainBtn.GetComponentInChildren<TMP_Text>();
            var bonusAdBtn = CreateButton(card.rectTransform, "EndRewardAdBtn", "WATCH AD +$300", new Vector2(0f, -168f), new Vector2(180f, 54f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                AdManager.EnsureExists().ShowRewarded("+$300 BONUS CASH", () =>
                {
                    GameLoop.Instance?.AddStoryCash(300, "+$300 AD BONUS!");
                    RefreshScoresAndCash();
                    if (_endLiveText != null) _endLiveText.text = "AD REWARD CLAIMED (+$300 CASH)!";
                });
            });
            SetButtonAccentColor(bonusAdBtn, Palette.Accent, Palette.Shadow);
            _endRewardAdLabel = bonusAdBtn.GetComponentInChildren<TMP_Text>();
            if (_endRewardAdLabel != null) _endRewardAdLabel.fontSize = 15;
            CreateButton(card.rectTransform, "EndTitleBtn", "MAIN TITLE", new Vector2(210f, -168f), new Vector2(210f, 54f), () => { AudioManager.Instance?.PlayUiClick(); GameLoop.Instance?.ReturnToTitle(); });

            _endPanel.SetActive(false);
        }

        private void BuildStoryShopOverlay(RectTransform root)
        {
            var bg = CreatePanel(root, "StoryShopPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.80f));
            _storyShopPanel = bg.gameObject;

            var card = CreatePanel(bg.rectTransform, "StoryShopCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1060f, 640f), Palette.PanelDark);
            CreatePanel(card.rectTransform, "ShopAccentTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 4f), Palette.Accent).raycastTarget = false;

            TMP_Text header = CreateText(card.rectTransform, "ShopTitle", "STORY FIELD ARMORY  —  BUY WEAPONS WITH CASH", 30, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(980f, 42f));

            _storyShopCashText = CreateText(card.rectTransform, "ShopCash", "AVAILABLE CASH:  $450", 24, Palette.HealthGreen, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_storyShopCashText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(600f, 32f));

            _storyShopStatusText = CreateText(card.rectTransform, "ShopStatus", "START WITH PISTOL — EARN CASH BY CLEARING SECTORS", 16, Palette.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_storyShopStatusText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(900f, 26f));

            (string id, string label)[] items = {
                ("smg_mp", "SPECTRE SMG (SILENCED)   —   $500"),
                ("shotgun_m870", "M870 SHOTGUN (8 PELLETS)   —   $650"),
                ("hk416", "HK416 TACTICAL RIFLE   —   $850"),
                ("ak_heavy", "VANGUARD AK-47 RIFLE   —   $1000"),
                ("awp_sniper", "PHANTOM AWP SNIPER   —   $1350"),
                ("deagle_gold", "GOLDEN DESERT EAGLE   —   $450"),
                ("armor_med", "FULL KEVLAR + MEDKIT   —   $250"),
                ("ammo_frag", "FULL AMMO + FRAGS   —   $200")
            };

            for (int i = 0; i < items.Length; i++)
            {
                string itemId = items[i].id;
                int col = i % 2;
                int row = i / 2;
                Vector2 pos = new Vector2(col == 0 ? -245f : 245f, 118f - row * 74f);
                CreateButton(card.rectTransform, $"ShopItem_{itemId}", items[i].label, pos, new Vector2(465f, 58f), () =>
                {
                    if (GameLoop.Instance != null && GameLoop.Instance.TryPurchaseStoryItem(itemId, out string msg))
                    {
                        if (_storyShopStatusText != null)
                        {
                            _storyShopStatusText.text = msg;
                            _storyShopStatusText.color = Palette.HealthGreen;
                        }
                        RefreshScoresAndCash();
                    }
                    else if (_storyShopStatusText != null)
                    {
                        AudioManager.Instance?.PlayDryFire();
                        _storyShopStatusText.text = "NOT ENOUGH CASH! CLEAR MORE ENEMIES OR WATCH AD";
                        _storyShopStatusText.color = Palette.DangerRed;
                    }
                });
            }

            var adBtn = CreateButton(card.rectTransform, "ShopWatchAdBtn", "WATCH AD   (+$350 CASH)", new Vector2(-245f, -242f), new Vector2(420f, 58f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                AdManager.EnsureExists().ShowRewarded("+$350 FIELD CASH", () =>
                {
                    GameLoop.Instance?.AddStoryCash(350, "+$350 AD REWARD!");
                    RefreshScoresAndCash();
                    if (_storyShopStatusText != null)
                    {
                        _storyShopStatusText.text = "CLAIMED +$350 CASH FROM REWARDED AD!";
                        _storyShopStatusText.color = Palette.Accent;
                    }
                });
            });
            SetButtonAccentColor(adBtn, Palette.Accent, Palette.Shadow);

            var resumeBtn = CreateButton(card.rectTransform, "ShopCloseBtn", "RESUME MISSION", new Vector2(245f, -242f), new Vector2(420f, 58f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                SetStoryShopOpen(false);
            });
            SetButtonAccentColor(resumeBtn, Palette.HealthGreen, Palette.Shadow);

            _storyShopPanel.SetActive(false);
        }

        private void SetStoryShopOpen(bool open)
        {
            if (_storyShopPanel == null) return;
            _storyShopPanel.SetActive(open);
            IsModalOverlayOpen = open || (_adOverlayPanel != null && _adOverlayPanel.activeSelf) || (_vipModalPanel != null && _vipModalPanel.activeSelf) || (_storyBriefingPanel != null && _storyBriefingPanel.activeSelf);
            Time.timeScale = IsModalOverlayOpen ? 0f : 1f;
            if (open) RefreshScoresAndCash();
            GameLoop.Instance?.Player?.SyncCursorState();
        }

        private void BuildStoryBriefingOverlay(RectTransform root)
        {
            var bg = CreatePanel(root, "StoryBriefingPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.04f, 0.06f, 0.90f));
            _storyBriefingPanel = bg.gameObject;

            var card = CreatePanel(bg.rectTransform, "BriefCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 520f), Palette.PanelDark);
            CreatePanel(card.rectTransform, "BriefAccent", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 4f), Palette.Accent).raycastTarget = false;

            TMP_Text tag = CreateText(card.rectTransform, "BriefTag", "CLASSIFIED MISSION BRIEFING  •  PROJECT OMEGA", 15, Palette.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
            tag.characterSpacing = 2.6f;
            SetRect(tag.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(820f, 26f));

            _briefTitleText = CreateText(card.rectTransform, "BriefTitle", "EP 01: THE SECRET DEPOT", 34, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_briefTitleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -76f), new Vector2(840f, 48f));

            _briefBodyText = CreateText(card.rectTransform, "BriefBody", "", 21, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Normal);
            SetRect(_briefBodyText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(800f, 180f));

            _briefIntelText = CreateText(card.rectTransform, "BriefIntel", "", 17, Palette.HealthGreen, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_briefIntelText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -98f), new Vector2(820f, 40f));

            var startBtn = CreateButton(card.rectTransform, "BriefStartBtn", "DEPLOY INTO MISSION", new Vector2(0f, -184f), new Vector2(400f, 62f), () =>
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
            if (_briefTitleText != null) _briefTitleText.text = $"{ep.code}:  {ep.title}";
            if (_briefBodyText != null) _briefBodyText.text = ep.storyNarrative;
            if (_briefIntelText != null)
            {
                string goal = ep.isAntidoteFinale
                    ? "KILL OMEGA HAMMER TITAN & GRAB THE ANTIDOTE!"
                    : (ep.requiresExtraction ? "CLEAR ALL ENEMIES & REACH EXTRACTION" : "ELIMINATE ALL ENEMIES");
                _briefIntelText.text = $"INTEL:  {ep.shortDesc}   •   GOAL:  {goal}";
            }
            _storyBriefingPanel.SetActive(true);
            IsModalOverlayOpen = true;
            Time.timeScale = 0f;
            GameLoop.Instance?.Player?.SyncCursorState();
        }

        public void CloseStoryBriefing()
        {
            if (_storyBriefingPanel != null) _storyBriefingPanel.SetActive(false);
            IsModalOverlayOpen = (_storyShopPanel != null && _storyShopPanel.activeSelf) || (_vipModalPanel != null && _vipModalPanel.activeSelf) || (_adOverlayPanel != null && _adOverlayPanel.activeSelf);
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
            IsModalOverlayOpen = (_storyShopPanel != null && _storyShopPanel.activeSelf) || (_adOverlayPanel != null && _adOverlayPanel.activeSelf) || (_storyBriefingPanel != null && _storyBriefingPanel.activeSelf);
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

            _adDescText = CreateText(card.rectTransform, "AdDesc", "STRIKE ZONE PARTNER AD PREVIEW\nREWARD: +$350 CASH", 20, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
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
            {
                lbl.color = textCol;
                lbl.outlineWidth = textCol == Palette.Shadow ? 0f : 0.16f;
            }
        }

        private void CloseAdOverlay()
        {
            if (_adOverlayPanel != null) _adOverlayPanel.SetActive(false);
            bool completed = _adRewardReady;
            var cb = _activeAdCallback;
            _activeAdCallback = null;
            IsModalOverlayOpen = (_storyShopPanel != null && _storyShopPanel.activeSelf) || (_vipModalPanel != null && _vipModalPanel.activeSelf) || (_storyBriefingPanel != null && _storyBriefingPanel.activeSelf);
            if (!IsModalOverlayOpen && GameLoop.Instance != null && GameLoop.Instance.State == GameState.Playing)
                Time.timeScale = 1f;
            GameLoop.Instance?.Player?.SyncCursorState();
            cb?.Invoke(completed);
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
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = style;
            tmp.outlineWidth = 0.16f;
            tmp.outlineColor = Palette.Shadow;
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

            var bg = CreatePanel(rt, "Bg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Palette.PanelMid);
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
            Font arFont = Resources.Load<Font>("Fonts/Tahoma");
            if (arFont == null) arFont = Font.CreateDynamicFontFromOSFont("Tahoma", fontSize);
            GameObject go = new GameObject("DevCreditArabic");
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(560f, 34f);

            UnityEngine.UI.Text t = go.AddComponent<UnityEngine.UI.Text>();
            t.font = arFont;
            t.fontSize = fontSize;
            t.color = new Color(Palette.TextLight.r, Palette.TextLight.g, Palette.TextLight.b, 0.85f);
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            t.text = ArabicShaper.Shape("برمجة: أحمد عبد الوهاب");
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
