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
    /// Title screen, Combat HUD (crosshair, vitals, ammo, scoreboard, kill feed),
    /// Buy Menu (B), Pause Menu (ESC + Audio sliders), and End Screen (Cloud Save &amp; Rank).
    /// </summary>
    public class TacticalHUD : MonoBehaviour
    {
        private Sprite _whiteSprite;
        private Canvas _canvas;
        private CanvasGroup _fadeOverlay;

        private GameObject _titlePanel;
        private TMP_Text _titlePromptText;

        private GameObject _hudPanel;
        private TMP_Text _swatScoreText;
        private TMP_Text _hostileScoreText;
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

        private RectTransform[] _crosshairProngs = new RectTransform[4];
        private UnityEngine.UI.Image[] _crosshairImgs = new UnityEngine.UI.Image[4];
        private GameObject _hitmarkerRoot;
        private UnityEngine.UI.Image[] _hitmarkerBars = new UnityEngine.UI.Image[2];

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

                if (GameLoop.Instance.Player != null)
                {
                    GameLoop.Instance.Player.VitalsChanged += RefreshVitals;
                    GameLoop.Instance.Player.DamageTaken += TriggerDamageFlash;
                    if (GameLoop.Instance.Player.Arsenal != null)
                    {
                        GameLoop.Instance.Player.Arsenal.ArsenalChanged += RefreshWeaponHud;
                        GameLoop.Instance.Player.Arsenal.HitConfirmed += TriggerHitmarker;
                    }
                }
                ApplyStateImmediate(GameLoop.Instance.State);
            }

            if (LiveServiceBridge.Instance != null)
                LiveServiceBridge.Instance.LiveInfoUpdated += RefreshLiveEndText;

            RefreshScoresAndCash();
            RefreshVitals();
            RefreshWeaponHud();
        }

        private void OnDestroy()
        {
            if (LiveServiceBridge.Instance != null)
                LiveServiceBridge.Instance.LiveInfoUpdated -= RefreshLiveEndText;
            if (GameLoop.Instance == null) return;
            GameLoop.Instance.StateChanged -= OnStateChanged;
            GameLoop.Instance.ScoresChanged -= RefreshScoresAndCash;
            GameLoop.Instance.KillLogged -= OnKillLogged;
            GameLoop.Instance.BuyMenuToggled -= OnBuyMenuToggled;
            GameLoop.Instance.FloatingBannerRequested -= ShowFloatingPopup;
        }

        private void Update()
        {
            if (GameLoop.Instance == null) return;

            if (GameLoop.Instance.State == GameState.Title && _titlePromptText != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI / 0.8f);
                Color c = Palette.TextLight;
                c.a = Mathf.Lerp(0.45f, 1.0f, pulse);
                _titlePromptText.color = c;
            }

            if (GameLoop.Instance.State == GameState.Playing)
            {
                if (_timerText != null)
                {
                    int secs = Mathf.CeilToInt(GameLoop.Instance.MatchTimeRemaining);
                    _timerText.text = $"{secs / 60:00}:{secs % 60:00}";
                }

                // Dynamic CS Crosshair expansion
                if (GameLoop.Instance.Player != null && GameLoop.Instance.Player.Arsenal != null)
                {
                    float spread = GameLoop.Instance.Player.Arsenal.DynamicSpread;
                    float offset = 9f + spread * 460f;
                    _crosshairProngs[0].anchoredPosition = new Vector2(0f, offset);
                    _crosshairProngs[1].anchoredPosition = new Vector2(0f, -offset);
                    _crosshairProngs[2].anchoredPosition = new Vector2(-offset, 0f);
                    _crosshairProngs[3].anchoredPosition = new Vector2(offset, 0f);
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

            if (state == GameState.Paused && AudioManager.Instance != null)
            {
                if (_musicSlider != null) _musicSlider.SetValueWithoutNotify(AudioManager.Instance.musicVol);
                if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(AudioManager.Instance.sfxVol);
            }

            if (state == GameState.Ended)
                StartCoroutine(PlayEndMilestoneMoment());
        }

        private IEnumerator PlayEndMilestoneMoment()
        {
            GameLoop gl = GameLoop.Instance;
            bool won = gl != null && gl.LastMatchWon;
            _endTitleText.text = won ? "VICTORY" : "DEFEAT";
            _endTitleText.color = won ? Palette.Accent : Palette.DangerRed;

            if (gl != null)
            {
                _endStatsText.text =
                    $"TEAM SCORE   SWAT {gl.SwatScore}  :  {gl.HostileScore} HOSTILE\n" +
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
        }

        private void RefreshScoresAndCash()
        {
            if (GameLoop.Instance == null) return;
            if (_swatScoreText != null) _swatScoreText.text = $"SWAT  {GameLoop.Instance.SwatScore}";
            if (_hostileScoreText != null) _hostileScoreText.text = $"{GameLoop.Instance.HostileScore}  HOSTILE";
            if (_cashText != null) _cashText.text = $"${GameLoop.Instance.PlayerCash}";
            if (_buyCashText != null) _buyCashText.text = $"AVAILABLE CASH: ${GameLoop.Instance.PlayerCash}";
        }

        private void RefreshVitals()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.Player == null) return;
            PlayerFPSController p = GameLoop.Instance.Player;
            if (_healthText != null) _healthText.text = p.Health.ToString();
            if (_armorText != null) _armorText.text = p.Armor.ToString();

            float targetHp = (float)p.Health / Mathf.Max(1, p.MaxHealth);
            float targetArm = (float)p.Armor / Mathf.Max(1, p.MaxArmor);

            if (_healthFill != null)
            {
                if (_hpTween != null) StopCoroutine(_hpTween);
                float startHp = _healthFill.fillAmount;
                _hpTween = StartCoroutine(Ease.Tween(0.3f, t => _healthFill.fillAmount = Mathf.Lerp(startHp, targetHp, t), Ease.OutCubic, false));
            }
            if (_armorFill != null)
            {
                if (_armorTween != null) StopCoroutine(_armorTween);
                float startArm = _armorFill.fillAmount;
                _armorTween = StartCoroutine(Ease.Tween(0.3f, t => _armorFill.fillAmount = Mathf.Lerp(startArm, targetArm, t), Ease.OutCubic, false));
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
                _ammoText.text = w.magSize > 0 ? $"{ars.CurrentMag} / {ars.CurrentReserve}" : "MELEE";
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
            _damageFlashRoutine = StartCoroutine(Ease.Tween(0.28f, t =>
            {
                Color c = Palette.DangerRed;
                c.a = Mathf.Lerp(0.45f, 0f, t);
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
            yield return Ease.Tween(0.85f, t =>
            {
                _floatingPopupRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(110f, 165f, t));
                _floatingPopupText.color = new Color(col.r, col.g, col.b, Mathf.Lerp(1f, 0f, t));
            }, Ease.OutCubic, true);
            _floatingPopupText.gameObject.SetActive(false);
        }

        private void EnsureEventSystem()
        {
            EventSystem es = FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                es = esObj.AddComponent<EventSystem>();
                esObj.AddComponent<InputSystemUIInputModule>();
            }
            else if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                var old = es.GetComponent<StandaloneInputModule>();
                if (old != null) Destroy(old);
                es.gameObject.AddComponent<InputSystemUIInputModule>();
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

            // Damage vignette
            _damageVignette = CreatePanel(root, "DamageVignette", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(Palette.DangerRed.r, Palette.DangerRed.g, Palette.DangerRed.b, 0f));
            _damageVignette.raycastTarget = false;

            BuildTitleScreen(root);
            BuildCombatHud(root);
            BuildBuyMenu(root);
            BuildPauseMenu(root);
            BuildEndScreen(root);

            // Fade overlay on top of everything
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

            var scrim = CreatePanel(rt, "TitleScrim", new Vector2(0.18f, 0.44f), new Vector2(0.82f, 0.72f), Vector2.zero, Vector2.zero, Palette.PanelDark);
            scrim.raycastTarget = false;
            var accentTop = CreatePanel(scrim.rectTransform, "TitleAccentTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 3f), Palette.Accent);
            accentTop.raycastTarget = false;
            var accentBot = CreatePanel(scrim.rectTransform, "TitleAccentBot", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 2f), new Vector2(0f, 3f), Palette.Accent);
            accentBot.raycastTarget = false;

            TMP_Text title = CreateText(rt, "GameTitle", "STRIKE ZONE", 74, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(title.rectTransform, new Vector2(0.5f, 0.61f), new Vector2(0.5f, 0.61f), Vector2.zero, new Vector2(900f, 95f));

            TMP_Text sub = CreateText(rt, "Subtitle", "DUST & STEEL DEPOT  —  TACTICAL ARENA", 22, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            sub.characterSpacing = 6f;
            SetRect(sub.rectTransform, new Vector2(0.5f, 0.50f), new Vector2(0.5f, 0.50f), Vector2.zero, new Vector2(820f, 40f));

            var promptBg = CreatePanel(rt, "PromptScrim", new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(560f, 52f), Palette.PanelDark);
            promptBg.raycastTarget = false;
            _titlePromptText = CreateText(rt, "StartPrompt", "PRESS ANY KEY OR CLICK TO DEPLOY", 22, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            _titlePromptText.characterSpacing = 4f;
            SetRect(_titlePromptText.rectTransform, new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(560f, 44f));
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

            // Top Center Scoreboard
            var topBar = CreatePanel(rt, "TopScoreboard", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(560f, 76f), Palette.PanelDark);
            topBar.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            _swatScoreText = CreateText(topBar.rectTransform, "SwatScore", "SWAT  0", 28, Palette.ArmorBlue, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(_swatScoreText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(115f, 10f), new Vector2(180f, 40f));

            _timerText = CreateText(topBar.rectTransform, "MatchTimer", "03:00", 30, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_timerText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(130f, 42f));

            _hostileScoreText = CreateText(topBar.rectTransform, "HostileScore", "0  HOSTILE", 28, Palette.DangerRed, TextAlignmentOptions.Right, FontStyles.Bold);
            SetRect(_hostileScoreText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-115f, 10f), new Vector2(190f, 40f));

            TMP_Text goalLbl = CreateText(topBar.rectTransform, "GoalLabel", "FIRST TO 15 KILLS  |  [B] BUY  [R] RELOAD  [ESC] PAUSE", 14, Palette.TextMuted, TextAlignmentOptions.Center, FontStyles.Normal);
            SetRect(goalLbl.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(520f, 22f));

            // Bottom-Left Vitals (HP & Armor)
            var vitals = CreatePanel(rt, "VitalsPanel", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(32f, 32f), new Vector2(360f, 110f), Palette.PanelDark);
            vitals.rectTransform.pivot = new Vector2(0f, 0f);

            TMP_Text hpLbl = CreateText(vitals.rectTransform, "HpLbl", "HP", 18, Palette.HealthGreen, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(hpLbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -26f), new Vector2(46f, 28f));
            _healthText = CreateText(vitals.rectTransform, "HpVal", "100", 30, Palette.TextLight, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(_healthText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(95f, -28f), new Vector2(80f, 36f));
            var hpBg = CreatePanel(vitals.rectTransform, "HpBarBg", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(240f, -28f), new Vector2(180f, 16f), Palette.PanelMid);
            _healthFill = CreateFilledBar(hpBg.rectTransform, "HpFill", Palette.HealthGreen);

            TMP_Text armLbl = CreateText(vitals.rectTransform, "ArmLbl", "AP", 18, Palette.ArmorBlue, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(armLbl.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 32f), new Vector2(46f, 28f));
            _armorText = CreateText(vitals.rectTransform, "ArmVal", "50", 26, Palette.TextLight, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(_armorText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(95f, 32f), new Vector2(80f, 32f));
            var armBg = CreatePanel(vitals.rectTransform, "ArmBarBg", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(240f, 32f), new Vector2(180f, 14f), Palette.PanelMid);
            _armorFill = CreateFilledBar(armBg.rectTransform, "ArmFill", Palette.ArmorBlue);

            // Bottom-Right Weapon, Ammo & Cash
            var ammoBox = CreatePanel(rt, "AmmoPanel", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32f, 32f), new Vector2(360f, 110f), Palette.PanelDark);
            ammoBox.rectTransform.pivot = new Vector2(1f, 0f);
            _cashText = CreateText(ammoBox.rectTransform, "CashText", "$800", 26, Palette.HealthGreen, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(_cashText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(90f, -28f), new Vector2(150f, 34f));
            _ammoText = CreateText(ammoBox.rectTransform, "AmmoText", "30 / 90", 34, Palette.Accent, TextAlignmentOptions.Right, FontStyles.Bold);
            SetRect(_ammoText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-105f, -30f), new Vector2(170f, 40f));
            _weaponNameText = CreateText(ammoBox.rectTransform, "WeaponName", "[1] HK416 TACTICAL", 18, Palette.TextLight, TextAlignmentOptions.Right, FontStyles.Bold);
            SetRect(_weaponNameText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-180f, 26f), new Vector2(320f, 28f));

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

            // Floating Popup
            _floatingPopupText = CreateText(rt, "FloatingPopup", "", 24, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            _floatingPopupRect = _floatingPopupText.rectTransform;
            SetRect(_floatingPopupRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(560f, 44f));
            _floatingPopupText.gameObject.SetActive(false);
        }

        private void BuildBuyMenu(RectTransform root)
        {
            var bg = CreatePanel(root, "BuyMenuPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 520f), Palette.PanelDark);
            _buyPanel = bg.gameObject;

            TMP_Text header = CreateText(bg.rectTransform, "BuyHeader", "TACTICAL ARMORY  [B]", 32, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(640f, 44f));

            _buyCashText = CreateText(bg.rectTransform, "BuyCash", "AVAILABLE CASH: $800", 22, Palette.HealthGreen, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(_buyCashText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(500f, 32f));

            CreateButton(bg.rectTransform, "BuyHK416", "HK416 TACTICAL RIFLE  —  $2,700", new Vector2(0f, 95f), new Vector2(560f, 52f), () => TryBuyWeapon(WeaponConfig.CreateHK416()));
            CreateButton(bg.rectTransform, "BuyAK", "VANGUARD AK-47  —  $2,500", new Vector2(0f, 30f), new Vector2(560f, 52f), () => TryBuyWeapon(WeaponConfig.CreateHeavyRifle()));
            CreateButton(bg.rectTransform, "BuySMG", "SPECTRE COMPACT SMG  —  $1,400", new Vector2(0f, -35f), new Vector2(560f, 52f), () => TryBuyWeapon(WeaponConfig.CreateCompactSmg()));
            CreateButton(bg.rectTransform, "BuyArmor", "KEVLAR ARMOR (+50 AP)  —  $650", new Vector2(0f, -100f), new Vector2(560f, 52f), TryBuyArmor);
            CreateButton(bg.rectTransform, "BuyMedAmmo", "MEDKIT + FULL AMMO  —  $300", new Vector2(0f, -165f), new Vector2(560f, 52f), TryBuySupply);
            CreateButton(bg.rectTransform, "CloseBuy", "CLOSE  [B]", new Vector2(0f, -225f), new Vector2(240f, 42f), () => GameLoop.Instance?.SetBuyMenu(false));
            _buyPanel.SetActive(false);
        }

        private void BuildPauseMenu(RectTransform root)
        {
            var bg = CreatePanel(root, "PausePanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.78f));
            _pausePanel = bg.gameObject;

            var card = CreatePanel(bg.rectTransform, "PauseCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 480f), Palette.PanelDark);

            TMP_Text header = CreateText(card.rectTransform, "PauseTitle", "MATCH PAUSED", 36, Palette.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(460f, 46f));

            _musicSlider = CreateLabeledSlider(card.rectTransform, "AMBIENT / MUSIC VOL", new Vector2(0f, 80f), val => AudioManager.Instance?.SetMusicVolume(val));
            _sfxSlider = CreateLabeledSlider(card.rectTransform, "WEAPON / SFX VOL", new Vector2(0f, 10f), val => AudioManager.Instance?.SetSfxVolume(val));

            CreateButton(card.rectTransform, "ResumeBtn", "RESUME MATCH", new Vector2(0f, -70f), new Vector2(360f, 50f), () => { AudioManager.Instance?.PlayUiClick(); GameLoop.Instance?.Resume(); });
            CreateButton(card.rectTransform, "RestartBtn", "RESTART MATCH", new Vector2(0f, -132f), new Vector2(360f, 50f), () => { AudioManager.Instance?.PlayUiClick(); GameLoop.Instance?.RestartMatch(); });
            CreateButton(card.rectTransform, "QuitTitleBtn", "QUIT TO TITLE", new Vector2(0f, -194f), new Vector2(360f, 50f), () => { AudioManager.Instance?.PlayUiClick(); GameLoop.Instance?.ReturnToTitle(); });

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

        private void CreateButton(RectTransform parent, string name, string label, Vector2 anchoredPos, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var img = CreatePanel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, size, Palette.PanelMid);
            var btn = img.gameObject.AddComponent<UnityEngine.UI.Button>();
            var colors = btn.colors;
            colors.normalColor = Palette.PanelMid;
            colors.highlightedColor = Palette.CharacterPrimary;
            colors.pressedColor = Palette.Accent;
            colors.selectedColor = Palette.CharacterPrimary;
            btn.colors = colors;
            btn.onClick.AddListener(onClick);

            TMP_Text txt = CreateText(img.rectTransform, "Label", label, 20, Palette.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            SetRect(txt.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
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

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
