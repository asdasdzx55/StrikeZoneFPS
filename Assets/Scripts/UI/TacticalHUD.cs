using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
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
        private Sprite _whiteSprite;
        private Canvas _canvas;
        private CanvasGroup _fadeOverlay;

        private GameObject _titlePanel;
        private TMP_Text _titlePromptText;
        private UnityEngine.UI.Image _modeTdmBtnImg;
        private UnityEngine.UI.Image _modeZombieBtnImg;
        private UnityEngine.UI.Image _sideSwatBtnImg;
        private UnityEngine.UI.Image _sideHostileBtnImg;
        private readonly UnityEngine.UI.Image[] _timerBtnImgs = new UnityEngine.UI.Image[4];
        private UnityEngine.UI.Image _mapDepotBtnImg;
        private UnityEngine.UI.Image _mapDesertBtnImg;
        private readonly float[] _timerOptions = { 120f, 180f, 300f, 480f };
        private GameModeType _draftMode = GameModeType.TeamDeathmatch;
        private TeamSide _draftSide = TeamSide.Swat;
        private float _draftDuration = 180f;
        private int _draftMap;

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
        private TMP_Text _cashText;
        private TMP_Text _killFeedText;
        private TMP_Text _floatingPopupText;
        private RectTransform _floatingPopupRect;
        private UnityEngine.UI.Image _damageVignette;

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

        private GameObject _buyPanel;
        private TMP_Text _buyCashText;

        private GameObject _pausePanel;
        private UnityEngine.UI.Slider _musicSlider;
        private UnityEngine.UI.Slider _sfxSlider;

        private GameObject _endPanel;
        private RectTransform _endBannerRect;
        private TMP_Text _endTitleText;
        private TMP_Text _endStatsText;
        private TMP_Text _endLiveText;
        private UnityEngine.UI.Image _milestoneFlash;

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
                GameLoop.Instance.BuyMenuToggled += OnBuyMenuToggled;
                GameLoop.Instance.FloatingBannerRequested += ShowFloatingPopup;
                GameLoop.Instance.PlayerRegistered += BindPlayer;
                GameLoop.Instance.LobbyOptionsChanged += RefreshTitleLobbyVisuals;

                _draftMode = GameLoop.Instance.SelectedMode;
                _draftSide = GameLoop.Instance.PlayerTeam;
                _draftDuration = GameLoop.Instance.SelectedDurationSeconds;
                _draftMap = GameLoop.Instance.SelectedMapIndex;

                if (GameLoop.Instance.Player != null)
                    BindPlayer(GameLoop.Instance.Player);
                ApplyStateImmediate(GameLoop.Instance.State);
                RefreshTitleLobbyVisuals();
            }

            if (LiveServiceBridge.Instance != null)
                LiveServiceBridge.Instance.LiveInfoUpdated += RefreshLiveEndText;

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
            if (LiveServiceBridge.Instance != null)
                LiveServiceBridge.Instance.LiveInfoUpdated -= RefreshLiveEndText;
            UnbindPlayer();
            if (GameLoop.Instance == null) return;
            GameLoop.Instance.StateChanged -= OnStateChanged;
            GameLoop.Instance.ScoresChanged -= RefreshScoresAndCash;
            GameLoop.Instance.KillLogged -= OnKillLogged;
            GameLoop.Instance.BuyMenuToggled -= OnBuyMenuToggled;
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

                    if (player.Arsenal != null)
                    {
                        float spread = player.Arsenal.DynamicSpread;
                        float offset = 9f + spread * 460f;
                        _crosshairProngs[0].anchoredPosition = new Vector2(0f, offset);
                        _crosshairProngs[1].anchoredPosition = new Vector2(0f, -offset);
                        _crosshairProngs[2].anchoredPosition = new Vector2(-offset, 0f);
                        _crosshairProngs[3].anchoredPosition = new Vector2(offset, 0f);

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
            _buyPanel.SetActive(state == GameState.Playing && GameLoop.Instance != null && GameLoop.Instance.BuyMenuOpen);
            _pausePanel.SetActive(state == GameState.Paused);
            _endPanel.SetActive(state == GameState.Ended);
            RefreshTouchControlsVisibility();
            if (state == GameState.Playing) RefreshScoresAndCash();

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
            _endTitleText.text = won ? (zombie ? "SURVIVED!" : "VICTORY") : "DEFEAT";
            _endTitleText.color = won ? Palette.Accent : Palette.DangerRed;

            if (gl != null)
            {
                string topLine = zombie
                    ? $"ZOMBIES KILLED: {gl.ZombieKills}    FINAL WAVE: {gl.ZombieWave}"
                    : $"TEAM SCORE   SWAT {gl.SwatScore}  :  {gl.HostileScore} HOSTILE";
                _endStatsText.text =
                    $"{topLine}\n" +
                    $"KILLS: {gl.PlayerKills}    HEADSHOTS: {gl.PlayerHeadshots}    DEATHS: {gl.PlayerDeaths}\n" +
                    $"ACCURACY: {gl.AccuracyPercent:F0}%    MATCH SCORE: {gl.MatchScore}";
            }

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
        }

        private void RefreshLiveEndText()
        {
            if (_endLiveText == null) return;
            if (LiveServiceBridge.Instance != null)
                _endLiveText.text = $"{LiveServiceBridge.Instance.LastSaveStatus}  |  {LiveServiceBridge.Instance.LastRankDisplay}";
            else
                _endLiveText.text = "Offline Session";
        }

        private void OnBuyMenuToggled(bool open)
        {
            if (_buyPanel != null) _buyPanel.SetActive(open);
            if (open && _buyCashText != null && GameLoop.Instance != null)
                _buyCashText.text = $"AVAILABLE CASH: ${GameLoop.Instance.PlayerCash}";
            RefreshTouchControlsVisibility();
            GameLoop.Instance?.Player?.SyncCursorState();
        }

        private void RefreshTouchControlsVisibility()
        {
            if (_mobileTouchRoot == null) return;
            bool playing = GameLoop.Instance != null && GameLoop.Instance.State == GameState.Playing && !GameLoop.Instance.BuyMenuOpen;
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
            if (gl.SelectedMode == GameModeType.ZombieSurvival)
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
                    _goalLabelText.text = $"FIRST TO {gl.TargetKills} KILLS  |  [B] BUY  [R] RELOAD";
            }

            if (_cashText != null) _cashText.text = $"${gl.PlayerCash}";
            if (_buyCashText != null) _buyCashText.text = $"AVAILABLE CASH: ${gl.PlayerCash}";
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
            BuildBuyMenu(root);
            BuildPauseMenu(root);
            BuildEndScreen(root);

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

            var card = CreatePanel(rt, "TitleLobbyCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940f, 700f), Palette.PanelDark);
            var accentTop = CreatePanel(card.rectTransform, "TitleAccentTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 4f), Palette.Accent);
            accentTop.raycastTarget = false;
            var accentBot = CreatePanel(card.rectTransform, "TitleAccentBot", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 2f), new Vector2(0f, 4f), Palette.Accent);
            accentBot.raycastTarget = false;

            TMP_Text title = CreateText(card.rectTransform, "GameTitle", "STRIKE ZONE", 62, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(820f, 74f));

            TMP_Text sub = CreateText(card.rectTransform, "Subtitle", "SELECT MODE, SIDE, ARENA & TIMER", 17, Palette.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
            sub.characterSpacing = 3.5f;
            SetRect(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(780f, 28f));

            // Row 1: Game Mode (Team Match vs Zombie Survival)
            TMP_Text modeLbl = CreateText(card.rectTransform, "ModeLbl", "GAME MODE", 18, Palette.TextLight, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(modeLbl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-280f, 154f), new Vector2(220f, 34f));
            var tdmBtn = CreateButton(card.rectTransform, "ModeTdmBtn", "TEAM MATCH (CS)", new Vector2(-30f, 154f), new Vector2(250f, 50f), () => { AudioManager.Instance?.PlayUiClick(); _draftMode = GameModeType.TeamDeathmatch; GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap); });
            var zomBtn = CreateButton(card.rectTransform, "ModeZombieBtn", "ZOMBIE SURVIVAL", new Vector2(240f, 154f), new Vector2(250f, 50f), () => { AudioManager.Instance?.PlayUiClick(); _draftMode = GameModeType.ZombieSurvival; GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap); });
            _modeTdmBtnImg = tdmBtn.GetComponent<UnityEngine.UI.Image>();
            _modeZombieBtnImg = zomBtn.GetComponent<UnityEngine.UI.Image>();

            // Row 2: Team Side (SWAT vs HOSTILE)
            TMP_Text sideLbl = CreateText(card.rectTransform, "SideLbl", "PLAY WITH", 18, Palette.TextLight, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(sideLbl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-280f, 88f), new Vector2(220f, 34f));
            var swatBtn = CreateButton(card.rectTransform, "SideSwatBtn", "SWAT (BLUE)", new Vector2(-30f, 88f), new Vector2(250f, 50f), () => { AudioManager.Instance?.PlayUiClick(); _draftSide = TeamSide.Swat; GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap); });
            var hostBtn = CreateButton(card.rectTransform, "SideHostileBtn", "HOSTILE (RED)", new Vector2(240f, 88f), new Vector2(250f, 50f), () => { AudioManager.Instance?.PlayUiClick(); _draftSide = TeamSide.Hostile; GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap); });
            _sideSwatBtnImg = swatBtn.GetComponent<UnityEngine.UI.Image>();
            _sideHostileBtnImg = hostBtn.GetComponent<UnityEngine.UI.Image>();

            // Row 3: Arena Map (Hangar Depot vs Wide Desert Compound)
            TMP_Text mapLbl = CreateText(card.rectTransform, "MapLbl", "ARENA MAP", 18, Palette.TextLight, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(mapLbl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-280f, 22f), new Vector2(220f, 34f));
            var depotBtn = CreateButton(card.rectTransform, "MapDepotBtn", "HANGAR DEPOT", new Vector2(-30f, 22f), new Vector2(250f, 50f), () => { AudioManager.Instance?.PlayUiClick(); _draftMap = 0; GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap); });
            var desertBtn = CreateButton(card.rectTransform, "MapDesertBtn", "DESERT WIDE", new Vector2(240f, 22f), new Vector2(250f, 50f), () => { AudioManager.Instance?.PlayUiClick(); _draftMap = 1; GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap); });
            _mapDepotBtnImg = depotBtn.GetComponent<UnityEngine.UI.Image>();
            _mapDesertBtnImg = desertBtn.GetComponent<UnityEngine.UI.Image>();

            // Row 4: Match Timer
            TMP_Text timeLbl = CreateText(card.rectTransform, "TimeLbl", "MATCH TIMER", 18, Palette.TextLight, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(timeLbl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-280f, -44f), new Vector2(220f, 34f));
            string[] timeNames = { "2 MIN", "3 MIN", "5 MIN", "8 MIN" };
            for (int i = 0; i < 4; i++)
            {
                float dur = _timerOptions[i];
                var tb = CreateButton(card.rectTransform, $"TimerBtn_{i}", timeNames[i], new Vector2(-95f + i * 124f, -44f), new Vector2(112f, 48f), () =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    _draftDuration = dur;
                    GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap);
                });
                _timerBtnImgs[i] = tb.GetComponent<UnityEngine.UI.Image>();
            }

            // Big Start Match Button (tappable on Phone & PC!)
            var playBtn = CreateButton(card.rectTransform, "StartMatchBtn", "PLAY  —  START MATCH", new Vector2(0f, -158f), new Vector2(460f, 74f), () =>
            {
                AudioManager.Instance?.PlayUiClick();
                GameLoop.Instance?.SetLobbyOptions(_draftMode, _draftSide, _draftDuration, _draftMap);
                GameLoop.Instance?.BeginMatchFromLobby();
            });
            var playImg = playBtn.GetComponent<UnityEngine.UI.Image>();
            playImg.color = Palette.HealthGreen;
            var pColors = playBtn.colors;
            pColors.normalColor = Palette.HealthGreen;
            pColors.highlightedColor = Palette.Accent;
            pColors.pressedColor = Palette.Props;
            playBtn.colors = pColors;
            _titlePromptText = playBtn.GetComponentInChildren<TMP_Text>();
            if (_titlePromptText != null)
            {
                _titlePromptText.fontSize = 26;
                _titlePromptText.color = Palette.Shadow;
                _titlePromptText.outlineWidth = 0f;
            }

            CreateArabicCredit(card.rectTransform, new Vector2(0f, -245f), 20);
        }

        private void RefreshTitleLobbyVisuals()
        {
            if (GameLoop.Instance != null)
            {
                _draftMode = GameLoop.Instance.SelectedMode;
                _draftSide = GameLoop.Instance.PlayerTeam;
                _draftDuration = GameLoop.Instance.SelectedDurationSeconds;
                _draftMap = GameLoop.Instance.SelectedMapIndex;
            }
            if (_modeTdmBtnImg != null) _modeTdmBtnImg.color = _draftMode == GameModeType.TeamDeathmatch ? Palette.Accent : Palette.PanelMid;
            if (_modeZombieBtnImg != null) _modeZombieBtnImg.color = _draftMode == GameModeType.ZombieSurvival ? Palette.ZombieSkin : Palette.PanelMid;
            if (_sideSwatBtnImg != null) _sideSwatBtnImg.color = _draftSide == TeamSide.Swat ? Palette.ArmorBlue : Palette.PanelMid;
            if (_sideHostileBtnImg != null) _sideHostileBtnImg.color = _draftSide == TeamSide.Hostile ? Palette.DangerRed : Palette.PanelMid;
            if (_mapDepotBtnImg != null) _mapDepotBtnImg.color = _draftMap == 0 ? Palette.Accent : Palette.PanelMid;
            if (_mapDesertBtnImg != null) _mapDesertBtnImg.color = _draftMap == 1 ? Palette.DesertSand : Palette.PanelMid;
            for (int i = 0; i < _timerBtnImgs.Length; i++)
            {
                if (_timerBtnImgs[i] != null)
                    _timerBtnImgs[i].color = Mathf.Abs(_draftDuration - _timerOptions[i]) < 5f ? Palette.Accent : Palette.PanelMid;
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

            // Top-Left Instant Utility Buttons (Buy & Pause — 0ms response on touch down)
            CreateInstantAnchoredButton(rt, "TopPauseBtn", "II PAUSE", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(96f, -48f), new Vector2(128f, 48f), () => { AudioManager.Instance?.PlayUiClick(); GameLoop.Instance?.Pause(); });
            CreateInstantAnchoredButton(rt, "TopBuyBtn", "$ BUY", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(236f, -48f), new Vector2(128f, 48f), () => { AudioManager.Instance?.PlayUiClick(); GameLoop.Instance?.ToggleBuyMenu(); });

            // Top Center Scoreboard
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

            // Bottom-Right Weapon, Ammo & Quick Swap Buttons
            var ammoBox = CreatePanel(rt, "AmmoPanel", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32f, 28f), new Vector2(360f, 110f), Palette.PanelDark);
            ammoBox.rectTransform.pivot = new Vector2(1f, 0f);
            _cashText = CreateText(ammoBox.rectTransform, "CashText", "$800", 26, Palette.HealthGreen, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(_cashText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(90f, -28f), new Vector2(150f, 34f));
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

            // Dynamic Crosshair + Hitmarker
            GameObject xhair = new GameObject("Crosshair");
            RectTransform xrt = xhair.AddComponent<RectTransform>();
            xrt.SetParent(rt, false);
            xrt.anchorMin = new Vector2(0.5f, 0.5f);
            xrt.anchorMax = new Vector2(0.5f, 0.5f);
            xrt.sizeDelta = new Vector2(80f, 80f);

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

            // Death Overlay
            var deathBg = CreatePanel(rt, "DeathOverlay", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(540f, 92f), new Color(Palette.DangerRed.r, Palette.DangerRed.g, Palette.DangerRed.b, 0.35f));
            _deathOverlayRoot = deathBg.gameObject;
            _deathTimerText = CreateText(deathBg.rectTransform, "DeathTimer", "ELIMINATED — RESPAWNING", 26, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_deathTimerText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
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

        private void BuildBuyMenu(RectTransform root)
        {
            var bg = CreatePanel(root, "BuyMenuPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(740f, 620f), Palette.PanelDark);
            _buyPanel = bg.gameObject;

            TMP_Text header = CreateText(bg.rectTransform, "BuyHeader", "TACTICAL ARMORY  [B]", 32, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(640f, 44f));

            _buyCashText = CreateText(bg.rectTransform, "BuyCash", "AVAILABLE CASH: $800", 22, Palette.HealthGreen, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_buyCashText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -82f), new Vector2(500f, 32f));

            CreateButton(bg.rectTransform, "BuyAK", "VANGUARD AK-47 (WOOD)  —  $2,500", new Vector2(0f, 165f), new Vector2(580f, 46f), () => TryBuyWeapon(WeaponConfig.CreateHeavyRifle()));
            CreateButton(bg.rectTransform, "BuySMG", "SPECTRE SUPPRESSED SMG  —  $1,400", new Vector2(0f, 110f), new Vector2(580f, 46f), () => TryBuyWeapon(WeaponConfig.CreateCompactSmg()));
            CreateButton(bg.rectTransform, "BuyAWP", "PHANTOM AWP SNIPER (SCOPE)  —  $3,600", new Vector2(0f, 55f), new Vector2(580f, 46f), () => TryBuyWeapon(WeaponConfig.CreateSniperAwp()));
            CreateButton(bg.rectTransform, "BuyDeagle", "GOLDEN DESERT EAGLE  —  $700", new Vector2(0f, 0f), new Vector2(580f, 46f), () => TryBuyWeapon(WeaponConfig.CreateDesertEagle()));
            CreateButton(bg.rectTransform, "BuyGrenade", "HE FRAG GRENADES (+2)  —  $300", new Vector2(0f, -55f), new Vector2(580f, 46f), TryBuyGrenades);
            CreateButton(bg.rectTransform, "BuyArmor", "KEVLAR ARMOR (+50 AP)  —  $650", new Vector2(0f, -110f), new Vector2(580f, 46f), TryBuyArmor);
            CreateButton(bg.rectTransform, "BuyMedAmmo", "MEDKIT + FULL AMMO  —  $300", new Vector2(0f, -165f), new Vector2(580f, 46f), TryBuySupply);
            CreateButton(bg.rectTransform, "CloseBuy", "CLOSE  [B]", new Vector2(0f, -245f), new Vector2(260f, 46f), () => GameLoop.Instance?.SetBuyMenu(false));
            _buyPanel.SetActive(false);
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

            CreateButton(card.rectTransform, "PlayAgainBtn", "DEPLOY AGAIN", new Vector2(-150f, -168f), new Vector2(260f, 54f), () => { AudioManager.Instance?.PlayUiClick(); GameLoop.Instance?.RestartMatch(); });
            CreateButton(card.rectTransform, "EndTitleBtn", "MAIN TITLE", new Vector2(150f, -168f), new Vector2(260f, 54f), () => { AudioManager.Instance?.PlayUiClick(); GameLoop.Instance?.ReturnToTitle(); });

            _endPanel.SetActive(false);
        }

        private void TryBuyWeapon(WeaponConfig cfg)
        {
            if (GameLoop.Instance == null || GameLoop.Instance.Player == null) return;
            if (!GameLoop.Instance.TrySpendCash(cfg.cost))
            {
                ShowFloatingPopup("INSUFFICIENT CASH", Palette.DangerRed);
                return;
            }
            GameLoop.Instance.Player.Arsenal.EquipWeaponConfig(cfg, true);
            AudioManager.Instance?.PlayBuyConfirm();
            ShowFloatingPopup($"EQUIPPED {cfg.displayName}", Palette.HealthGreen);
            GameLoop.Instance.SetBuyMenu(false);
        }

        private void TryBuyGrenades()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.Player == null) return;
            if (!GameLoop.Instance.TrySpendCash(300))
            {
                ShowFloatingPopup("INSUFFICIENT CASH", Palette.DangerRed);
                return;
            }
            GameLoop.Instance.Player.Arsenal?.AddGrenades(2);
            AudioManager.Instance?.PlayBuyConfirm();
            ShowFloatingPopup("+2 HE FRAG GRENADES", Palette.Accent);
        }

        private void TryBuyArmor()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.Player == null) return;
            if (GameLoop.Instance.Player.Armor >= GameLoop.Instance.Player.MaxArmor) return;
            if (!GameLoop.Instance.TrySpendCash(650))
            {
                ShowFloatingPopup("INSUFFICIENT CASH", Palette.DangerRed);
                return;
            }
            GameLoop.Instance.Player.AddArmor(50);
            AudioManager.Instance?.PlayBuyConfirm();
            ShowFloatingPopup("+50 KEVLAR ARMOR", Palette.ArmorBlue);
        }

        private void TryBuySupply()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.Player == null) return;
            if (!GameLoop.Instance.TrySpendCash(300))
            {
                ShowFloatingPopup("INSUFFICIENT CASH", Palette.DangerRed);
                return;
            }
            GameLoop.Instance.Player.HealFull();
            GameLoop.Instance.Player.Arsenal.RefillAllAmmo();
            AudioManager.Instance?.PlayBuyConfirm();
            ShowFloatingPopup("FULL HEALTH & AMMO", Palette.HealthGreen);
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
