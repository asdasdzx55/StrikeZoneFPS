using System.Collections.Generic;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Centralized audio manager with pooled 2D/3D sources and static MusicVol/SFXVol gain layer.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Imported Asset Store Audio Clips")]
        [SerializeField] private AudioClip rifleShotClip;
        [SerializeField] private AudioClip pistolShotClip;

        [Range(0f, 1f)] public float musicVol = 0.65f;
        [Range(0f, 1f)] public float sfxVol = 0.85f;

        private AudioSource _ambientSource;
        private AudioSource _uiSource;
        private readonly List<AudioSource> _worldPool = new List<AudioSource>();

        private AudioClip _blipClip;
        private AudioClip _headshotClip;
        private AudioClip _hitmarkerClip;
        private AudioClip _knifeLightClip;
        private AudioClip _knifeHeavyClip;
        private AudioClip _reloadClip;
        private AudioClip _reloadMagInClip;
        private AudioClip _dryFireClip;
        private AudioClip _bodyHitClip;
        private AudioClip _playerHitGruntClip;
        private AudioClip _weaponDrawClip;
        private AudioClip _killConfirmClip;
        private AudioClip _headshotKillConfirmClip;
        private readonly List<AudioClip> _enemyDeathClips = new List<AudioClip>();
        private AudioClip _zombieGrowlClip;
        private AudioClip _zombieGrowlAltClip;
        private readonly List<AudioClip> _zombieGroanClips = new List<AudioClip>();
        private readonly List<AudioClip> _zombieAttackClips = new List<AudioClip>();
        private readonly List<AudioClip> _zombieDeathClips = new List<AudioClip>();
        private AudioClip _bossRoarClip;
        private AudioClip _zombieAttackClip;
        private AudioClip _zombieDeathClip;
        private AudioClip _grenadeThrowClip;
        private AudioClip _explosionClip;
        private AudioClip _shotgunClip;
        private AudioClip _reloadRackClip;
        private AudioClip _footstepClip;
        private readonly Dictionary<string, AudioClip> _weaponShots = new Dictionary<string, AudioClip>();
        private AudioClip _winStingClip;
        private AudioClip _loseStingClip;
        private AudioClip _menuIntroTheme;
        private AudioClip _combatTheme;
        private AudioClip _startupStingClip;
        private AudioClip _ambientClip;
        private AudioClip _uiClickClip;

        private static bool _sessionIntroPlayed;
        private float _lastZombieGroanTime = -10f;
        private float _lastZombieAttackTime = -10f;
        private float _lastPlayerGruntTime = -10f;
        private float _lastZombieWarnTime = -10f;
        private float _targetMusicGain = 0.50f;
        private bool _subscribedToGameLoop;

        public int RealZombieClipCount => _zombieGroanClips.Count + _zombieAttackClips.Count + _zombieDeathClips.Count + (_bossRoarClip != null && _bossRoarClip.name.Contains("zombie") ? 1 : 0);
        public bool HasRealReloadClips => _reloadClip != null && _reloadClip.name.Contains("reload_") && _reloadMagInClip != null && _reloadRackClip != null && _reloadRackClip.name.Contains("reload_");
        public bool HasRealKillConfirm => _killConfirmClip != null && _headshotKillConfirmClip != null;
        public int RealEnemyDeathClipCount => _enemyDeathClips.Count;
        public bool HasRealHitmarker => _hitmarkerClip != null && _hitmarkerClip.name.Contains("hitmarker_");
        public bool HasRealMenuTheme => _menuIntroTheme != null;
        public bool HasRealCombatTheme => _combatTheme != null;
        public bool IsMusicPlaying => _ambientSource != null && _ambientSource.isPlaying;
        public string CurrentMusicClipName => _ambientSource != null && _ambientSource.clip != null ? _ambientSource.clip.name : "";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            musicVol = PlayerPrefs.GetFloat("StrikeZone_MusicVol", 0.65f);
            sfxVol = PlayerPrefs.GetFloat("StrikeZone_SFXVol", 0.85f);

            _blipClip = AudioSynth.CreateBlip();
            _headshotClip = AudioSynth.CreateHeadshotDink();
            AudioClip realHitmarker = Resources.Load<AudioClip>("Audio/hitmarker_real");
            _hitmarkerClip = realHitmarker != null ? realHitmarker : AudioSynth.CreateHitmarker();
            _knifeLightClip = AudioSynth.CreateKnifeSlash(false);
            _knifeHeavyClip = AudioSynth.CreateKnifeSlash(true);

            // Load real studio weapon reload / rack / draw / hit / kill / enemy death clips
            AudioClip realMagOut = Resources.Load<AudioClip>("Audio/reload_mag_out");
            AudioClip realMagIn = Resources.Load<AudioClip>("Audio/reload_mag_in");
            AudioClip realRack = Resources.Load<AudioClip>("Audio/reload_rack");
            AudioClip realDraw = Resources.Load<AudioClip>("Audio/weapon_draw");
            AudioClip realGrunt = Resources.Load<AudioClip>("Audio/player_hit_grunt");
            _reloadClip = realMagOut != null ? realMagOut : AudioSynth.CreateReloadClick();
            _reloadMagInClip = realMagIn != null ? realMagIn : _reloadClip;
            _reloadRackClip = realRack != null ? realRack : AudioSynth.CreateReloadRack();
            _weaponDrawClip = realDraw != null ? realDraw : AudioSynth.CreateReloadRack();
            _playerHitGruntClip = realGrunt;
            _killConfirmClip = Resources.Load<AudioClip>("Audio/kill_confirm") ?? _headshotClip;
            _headshotKillConfirmClip = Resources.Load<AudioClip>("Audio/headshot_kill_confirm") ?? _headshotClip;
            for (int i = 0; i < 2; i++)
            {
                AudioClip ed = Resources.Load<AudioClip>($"Audio/enemy_death_{i}");
                if (ed != null) _enemyDeathClips.Add(ed);
            }

            _dryFireClip = AudioSynth.CreateDryFireClick();
            _bodyHitClip = AudioSynth.CreateBodyHitThump();

            // Load real CC0 human-recorded zombie audio files from Resources/Audio (with synth fallbacks)
            for (int i = 0; i < 4; i++)
            {
                AudioClip g = Resources.Load<AudioClip>($"Audio/zombie_groan_{i}");
                if (g != null) _zombieGroanClips.Add(g);
            }
            for (int i = 0; i < 2; i++)
            {
                AudioClip a = Resources.Load<AudioClip>($"Audio/zombie_attack_{i}");
                if (a != null) _zombieAttackClips.Add(a);
                AudioClip d = Resources.Load<AudioClip>($"Audio/zombie_death_{i}");
                if (d != null) _zombieDeathClips.Add(d);
            }
            AudioClip realBoss = Resources.Load<AudioClip>("Audio/zombie_boss_roar");

            _zombieGrowlClip = _zombieGroanClips.Count > 0 ? _zombieGroanClips[0] : AudioSynth.CreateZombieGrowl(0);
            _zombieGrowlAltClip = _zombieGroanClips.Count > 1 ? _zombieGroanClips[1] : AudioSynth.CreateZombieGrowl(1);
            _bossRoarClip = realBoss != null ? realBoss : AudioSynth.CreateBossZombieRoar();
            _zombieAttackClip = _zombieAttackClips.Count > 0 ? _zombieAttackClips[0] : AudioSynth.CreateZombieAttackBite();
            _zombieDeathClip = _zombieDeathClips.Count > 0 ? _zombieDeathClips[0] : AudioSynth.CreateZombieDeathGroan();

            _grenadeThrowClip = AudioSynth.CreateGrenadeThrow();
            _explosionClip = AudioSynth.CreateExplosionBoom();
            _shotgunClip = AudioSynth.CreateShotgunBlast();
            _footstepClip = AudioSynth.CreateFootstepClip();
            string[] ids = { "hk416", "ak_heavy", "smg_mp", "awp_sniper", "m1911", "deagle_gold", "nf8_tactical", "m249_lmg", "glock18_auto", "hybrid_sniper_ar", "minigun_500", "plasma_laser_x", "barrett_m82_50" };
            for (int i = 0; i < ids.Length; i++)
                _weaponShots[ids[i]] = AudioSynth.CreateWeaponProfileShot(ids[i]);
            _winStingClip = AudioSynth.CreateMilestoneSting(true);
            _loseStingClip = AudioSynth.CreateMilestoneSting(false);
            _startupStingClip = AudioSynth.CreateMilestoneSting(true);

            // Load real CC0 game-start/menu intro theme & combat track
            _menuIntroTheme = Resources.Load<AudioClip>("Audio/menu_intro_theme");
            _combatTheme = Resources.Load<AudioClip>("Audio/combat_theme");
            _ambientClip = _menuIntroTheme != null ? _menuIntroTheme : AudioSynth.CreateAmbientDepotLoop();
            _uiClickClip = AudioSynth.CreateUiClick();

            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.clip = _ambientClip;
            _ambientSource.loop = true;
            _ambientSource.spatialBlend = 0f;
            _targetMusicGain = 0.50f;
            _ambientSource.volume = _targetMusicGain * musicVol;
            _ambientSource.Play();

            _uiSource = gameObject.AddComponent<AudioSource>();
            _uiSource.spatialBlend = 0f;

            for (int i = 0; i < 16; i++)
            {
                GameObject srcObj = new GameObject($"WorldAudio_{i}");
                srcObj.transform.SetParent(transform);
                AudioSource src = srcObj.AddComponent<AudioSource>();
                src.spatialBlend = 1f;
                src.minDistance = 4f;
                src.maxDistance = 48f;
                src.rolloffMode = AudioRolloffMode.Linear;
                _worldPool.Add(src);
            }

            if (!_sessionIntroPlayed)
            {
                _sessionIntroPlayed = true;
                PlayStartupIntroSound();
            }
        }

        private void Start()
        {
            TryBindGameLoop();
            if (GameLoop.Instance != null)
                ApplyMusicForState(GameLoop.Instance.State);
        }

        private void OnDestroy()
        {
            if (_subscribedToGameLoop && GameLoop.Instance != null)
                GameLoop.Instance.StateChanged -= ApplyMusicForState;
            _subscribedToGameLoop = false;
        }

        private void Update()
        {
            if (!_subscribedToGameLoop) TryBindGameLoop();
            if (_ambientSource != null)
            {
                float want = _targetMusicGain * musicVol;
                if (Mathf.Abs(_ambientSource.volume - want) > 0.004f)
                    _ambientSource.volume = Mathf.MoveTowards(_ambientSource.volume, want, Time.unscaledDeltaTime * 0.55f);
            }
        }

        private void TryBindGameLoop()
        {
            if (_subscribedToGameLoop || GameLoop.Instance == null) return;
            GameLoop.Instance.StateChanged += ApplyMusicForState;
            _subscribedToGameLoop = true;
        }

        public void ApplyMusicForState(GameState state)
        {
            if (_ambientSource == null) return;
            AudioClip desiredClip = _menuIntroTheme != null ? _menuIntroTheme : _ambientClip;
            float desiredGain = 0.50f;

            if (state == GameState.Playing)
            {
                GameModeType mode = GameLoop.Instance != null ? GameLoop.Instance.SelectedMode : GameModeType.StoryCampaign;
                bool useBattle = (mode == GameModeType.TeamDeathmatch || mode == GameModeType.BombDefusal) && _combatTheme != null;
                desiredClip = useBattle ? _combatTheme : (_menuIntroTheme != null ? _menuIntroTheme : _ambientClip);
                desiredGain = useBattle ? 0.14f : 0.18f;
            }
            else if (state == GameState.Paused)
            {
                desiredGain = 0.10f;
            }
            else if (state == GameState.Ended)
            {
                desiredClip = _menuIntroTheme != null ? _menuIntroTheme : _ambientClip;
                desiredGain = 0.24f;
            }

            _targetMusicGain = desiredGain;
            if (desiredClip != null && _ambientSource.clip != desiredClip)
            {
                _ambientSource.clip = desiredClip;
                _ambientSource.loop = true;
                _ambientSource.volume = desiredGain * musicVol * 0.35f;
                _ambientSource.Play();
            }
            else if (!_ambientSource.isPlaying && desiredClip != null)
            {
                _ambientSource.Play();
            }
        }

        public void PlayStartupIntroSound() => Play2D(_startupStingClip, 0.52f * Mathf.Max(0.35f, musicVol), 0.96f);

        public void SetMusicVolume(float value)
        {
            musicVol = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat("StrikeZone_MusicVol", musicVol);
            if (_ambientSource != null)
                _ambientSource.volume = _targetMusicGain * musicVol;
        }

        public void SetSfxVolume(float value)
        {
            sfxVol = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat("StrikeZone_SFXVol", sfxVol);
        }

        public void PlayUiClick() => Play2D(_uiClickClip, 0.7f, 1.0f);
        public void PlayBuyConfirm() => Play2D(_blipClip, 0.75f, Random.Range(0.95f, 1.06f));
        public void PlayHitmarker(bool headshot) => Play2D(headshot ? _headshotClip : _hitmarkerClip, headshot ? 0.90f : 0.78f, Random.Range(0.96f, 1.05f));
        public void PlayKillConfirm(bool headshot, bool boss = false)
        {
            AudioClip clip = headshot ? _headshotKillConfirmClip : _killConfirmClip;
            Play2D(clip, boss ? 1.0f : (headshot ? 0.96f : 0.88f), boss ? 0.90f : Random.Range(0.98f, 1.03f));
        }
        public void PlaySoldierDeath(Vector3 pos)
        {
            if (_enemyDeathClips.Count == 0) return;
            AudioClip clip = _enemyDeathClips[Random.Range(0, _enemyDeathClips.Count)];
            Play3D(clip, pos, 0.82f, Random.Range(0.90f, 1.06f));
        }
        public void PlayReload() => Play2D(_reloadClip, 0.86f, Random.Range(0.96f, 1.04f));
        public void PlayReloadMagIn() => Play2D(_reloadMagInClip, 0.88f, Random.Range(0.96f, 1.04f));
        public void PlayReloadRack() => Play2D(_reloadRackClip, 0.84f, Random.Range(0.96f, 1.04f));
        public void PlayWeaponDraw() => Play2D(_weaponDrawClip, 0.52f, Random.Range(0.96f, 1.06f));
        public void PlayFootstep(float speedNorm) => Play2D(_footstepClip, Mathf.Lerp(0.18f, 0.34f, speedNorm), Random.Range(0.90f, 1.12f));
        public void PlayDryFire() => Play2D(_dryFireClip, 0.78f, Random.Range(0.96f, 1.04f));
        public void PlayBodyHit()
        {
            Play2D(_bodyHitClip, 0.80f, Random.Range(0.92f, 1.08f));
            if (_playerHitGruntClip != null && Time.unscaledTime - _lastPlayerGruntTime > 0.65f)
            {
                _lastPlayerGruntTime = Time.unscaledTime;
                Play2D(_playerHitGruntClip, 0.42f, Random.Range(0.92f, 1.06f));
            }
        }

        public void PlayZombieGroan(Vector3 pos, bool boss)
        {
            if (!boss && Time.time - _lastZombieGroanTime < 0.75f) return;
            _lastZombieGroanTime = Time.time;
            AudioClip clip = boss
                ? _bossRoarClip
                : (_zombieGroanClips.Count > 0 ? _zombieGroanClips[Random.Range(0, _zombieGroanClips.Count)] : (Random.value > 0.5f ? _zombieGrowlClip : _zombieGrowlAltClip));
            Play3D(clip, pos, boss ? 0.96f : 0.78f, boss ? Random.Range(0.64f, 0.76f) : Random.Range(0.84f, 1.08f));
        }

        public void PlayZombieAttack(Vector3 pos, bool boss = false)
        {
            if (!boss && Time.time - _lastZombieAttackTime < 0.18f) return;
            _lastZombieAttackTime = Time.time;
            AudioClip clip = boss
                ? _bossRoarClip
                : (_zombieAttackClips.Count > 0 ? _zombieAttackClips[Random.Range(0, _zombieAttackClips.Count)] : _zombieAttackClip);
            Play3D(clip, pos, boss ? 0.98f : 0.88f, boss ? 0.70f : Random.Range(0.86f, 1.08f));
        }

        public void PlayZombieDeath(Vector3 pos, bool boss)
        {
            AudioClip clip = boss
                ? _bossRoarClip
                : (_zombieDeathClips.Count > 0 ? _zombieDeathClips[Random.Range(0, _zombieDeathClips.Count)] : _zombieDeathClip);
            Play3D(clip, pos, boss ? 0.98f : 0.82f, boss ? 0.58f : Random.Range(0.84f, 1.04f));
        }
        public void PlayGrenadeThrow() => Play2D(_grenadeThrowClip, 0.8f, Random.Range(0.95f, 1.06f));
        public void PlayExplosion(Vector3 pos) => Play3D(_explosionClip, pos, 1.0f, Random.Range(0.92f, 1.06f));
        public void PlayMilestone(bool victory)
        {
            AudioClip c = victory ? _winStingClip : _loseStingClip;
            if (c != null && _uiSource != null)
                _uiSource.PlayOneShot(c, Mathf.Max(0.75f, sfxVol) * 1.0f);
            else
                Play2D(c, 1.0f, 1f);
        }
        public void PlayBombTick(Vector3 pos, bool urgent) => Play3D(_blipClip, pos, urgent ? 0.85f : 0.58f, urgent ? 1.48f : 1.08f);
        public void PlayZombieProximityWarning()
        {
            if (Time.unscaledTime - _lastZombieWarnTime < 2.2f) return;
            _lastZombieWarnTime = Time.unscaledTime;
            Play2D(_blipClip, 0.28f, 0.62f);
        }
        public void PlayTeamAlertPing() => Play2D(_blipClip, 0.78f, 1.32f);

        public void PlayWeaponFire(WeaponKind kind, Vector3 pos, bool isPlayer, float pitchMult = 1f, float volMult = 1f, string weaponId = null)
        {
            if (weaponId == "shotgun_m870" && _shotgunClip != null)
            {
                float sVol = 0.85f * volMult;
                float sPitch = Random.Range(0.95f, 1.05f);
                if (isPlayer) Play2D(_shotgunClip, sVol, sPitch);
                else Play3D(_shotgunClip, pos, sVol * 0.72f, sPitch);
                return;
            }
            if (!string.IsNullOrEmpty(weaponId) && _weaponShots.TryGetValue(weaponId, out AudioClip profileClip) && profileClip != null)
            {
                float pVol = (weaponId == "smg_mp" ? 0.56f : (weaponId == "awp_sniper" ? 0.90f : (weaponId == "m249_lmg" ? 0.82f : (weaponId == "glock18_auto" ? 0.62f : 0.74f)))) * volMult;
                float pPitch = Random.Range(0.96f, 1.04f) * pitchMult;
                if (isPlayer) Play2D(profileClip, pVol, pPitch);
                else Play3D(profileClip, pos, pVol * 0.74f, pPitch);
                return;
            }
            AudioClip clip = kind switch
            {
                WeaponKind.Pistol => pistolShotClip != null ? pistolShotClip : _blipClip,
                WeaponKind.Knife => _knifeLightClip,
                _ => rifleShotClip != null ? rifleShotClip : _blipClip
            };
            float vol = (kind == WeaponKind.Rifle ? 0.55f : 0.65f) * volMult;
            float pitch = Random.Range(0.94f, 1.06f) * pitchMult;
            if (isPlayer) Play2D(clip, vol, pitch);
            else Play3D(clip, pos, vol * 0.72f, pitch);
        }

        public void PlayKnifeStab(bool heavy, Vector3 pos, bool isPlayer)
        {
            AudioClip clip = heavy ? _knifeHeavyClip : _knifeLightClip;
            if (isPlayer) Play2D(clip, 0.8f, Random.Range(0.92f, 1.08f));
            else Play3D(clip, pos, 0.6f, Random.Range(0.92f, 1.08f));
        }

        public void Play2D(AudioClip clip, float baseVolume, float pitch = 1f)
        {
            if (clip == null || _uiSource == null) return;
            _uiSource.pitch = pitch;
            _uiSource.PlayOneShot(clip, baseVolume * sfxVol);
        }

        public void Play3D(AudioClip clip, Vector3 worldPos, float baseVolume, float pitch = 1f)
        {
            if (clip == null) return;
            AudioSource src = AcquireWorldSource();
            src.transform.position = worldPos;
            src.pitch = pitch;
            src.volume = baseVolume * sfxVol;
            src.clip = clip;
            src.Play();
        }

        private AudioSource AcquireWorldSource()
        {
            for (int i = 0; i < _worldPool.Count; i++)
                if (!_worldPool[i].isPlaying) return _worldPool[i];
            return _worldPool[0];
        }
    }
}
