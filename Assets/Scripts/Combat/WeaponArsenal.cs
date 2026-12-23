using System;
using System.Collections.Generic;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Manages the player's 3 CS-style weapon slots (Primary, Sidearm, Knife),
    /// gloved 3D FPS hand grips (FpsHandsRig), multi-stage magazine/pump/bolt reload animations,
    /// eye-aligned ADS sights, look inertia sway, mechanical slide/pump kick, and bulletproof RaycastAll hitscan combat.
    /// </summary>
    public class WeaponArsenal : MonoBehaviour
    {
        [Header("Viewmodel Prefabs")]
        [SerializeField] private GameObject riflePrefab;
        [SerializeField] private GameObject pistolPrefab;
        [SerializeField] private GameObject knifePrefab;
        [SerializeField] private GameObject fpsArmsPrefab;

        [Header("References")]
        [SerializeField] private Transform weaponMount;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private LayerMask hitMask = ~0;

        private readonly WeaponConfig[] _slots = new WeaponConfig[3];
        private readonly int[] _magAmmo = new int[3];
        private readonly int[] _reserveAmmo = new int[3];
        private readonly GameObject[] _viewmodels = new GameObject[3];
        private readonly Transform[] _rightGrips = new Transform[3];
        private readonly Transform[] _leftGrips = new Transform[3];
        private readonly Transform[] _magSockets = new Transform[3];
        private readonly Transform[] _sightAnchors = new Transform[3];
        private readonly Transform[] _muzzleAnchors = new Transform[3];
        private readonly Transform[] _ejectAnchors = new Transform[3];

        public int ActiveSlot { get; private set; } = 0;
        public bool HasPrimary => _slots[0] != null;
        public WeaponConfig ActiveWeapon => _slots[ActiveSlot];
        public int CurrentMag => _magAmmo[ActiveSlot];
        public int CurrentReserve => _reserveAmmo[ActiveSlot];
        public bool IsReloading { get; private set; }
        public float ReloadProgress01 => (IsReloading && ActiveWeapon != null && ActiveWeapon.reloadDuration > 0f)
            ? Mathf.Clamp01(1f - (_reloadTimer / ActiveWeapon.reloadDuration))
            : 0f;
        public bool IsOutOfAmmo => ActiveWeapon != null && ActiveWeapon.magSize > 0 && _magAmmo[ActiveSlot] <= 0 && _reserveAmmo[ActiveSlot] <= 0;
        public float DynamicSpread { get; private set; }
        public int GrenadeCount { get; private set; } = 3;

        private float _nextFireTime;
        private float _nextDryFireSoundTime;
        private float _nextGrenadeTime;
        private float _reloadTimer;
        private bool _playedReloadMagIn;
        private bool _PlayedReloadRack;
        private bool _initialSlotSelected;
        private float _recoilZ;
        private float _recoilPitchVis;
        private float _recoilRollVis;
        private float _knifeSwing;
        private float _equipAnim;
        private float _bobTime;
        private float _strafeSway;
        private Vector2 _lookSway;
        private float _triggerPull01;
        private float _shotgunPumpTimer;
        private float _sustainedSpray;
        private Vector3 _baseMountPos;
        private Light _muzzleLight;
        private PlayerFPSController _owner;
        private FpsHandsRig _handsRig;
        private Transform _eyeAnchor;

        // Animated mechanical weapon sub-parts
        private Transform _hkBaseMag;
        private Vector3 _hkBaseMagRestPos;
        private Transform _akMagTransform;
        private Vector3 _akMagRestPos;
        private Transform _augMagTransform;
        private Vector3 _augMagRestPos;
        private Transform _nf8MagTransform;
        private Vector3 _nf8MagRestPos;
        private Transform _m249BoxTransform;
        private Vector3 _m249BoxRestPos;
        private Transform _minigunBarrelRotor;
        private float _minigunSpinSpeed;
        private Transform _minigunDrumTransform;
        private Vector3 _minigunDrumRestPos;
        private Transform _omniMagTransform;
        private Vector3 _omniMagRestPos;
        private Transform _laserCellTransform;
        private Vector3 _laserCellRestPos;
        private Transform _barrettMagTransform;
        private Vector3 _barrettMagRestPos;
        private Transform _smgMagTransform;
        private Vector3 _smgMagRestPos;
        private Transform _shotgunPumpTransform;
        private Vector3 _shotgunPumpRestPos;
        private Transform _shotgunBoltTransform;
        private Vector3 _shotgunBoltRestPos;
        private Transform _rifleChargingHandle;
        private Vector3 _rifleChargeRestPos;
        private Transform _akBoltTransform;
        private Vector3 _akBoltRestPos;

        private Transform _pistolSlide;
        private Vector3 _pistolSlideRestPos;
        private float _pistolSlideKick;
        private Transform _pistolHammer;
        private Quaternion _pistolHammerRestRot;
        private Transform _pistolTrigger;
        private Quaternion _pistolTriggerRestRot;
        private Quaternion _pistolHipRot = Quaternion.Euler(2f, -12f, 2f);
        private Quaternion _pistolAdsRot = Quaternion.identity;

        private readonly List<GameObject> _hkParts = new List<GameObject>();
        private readonly List<GameObject> _akParts = new List<GameObject>();
        private readonly List<GameObject> _smgParts = new List<GameObject>();
        private readonly List<GameObject> _awpParts = new List<GameObject>();
        private readonly List<GameObject> _shotgunParts = new List<GameObject>();
        private readonly List<GameObject> _augParts = new List<GameObject>();
        private readonly List<GameObject> _nf8Parts = new List<GameObject>();
        private readonly List<GameObject> _m249Parts = new List<GameObject>();
        private readonly List<GameObject> _omniParts = new List<GameObject>();
        private readonly List<GameObject> _minigunParts = new List<GameObject>();
        private readonly List<GameObject> _laserParts = new List<GameObject>();
        private readonly List<GameObject> _barrettParts = new List<GameObject>();
        private readonly List<GameObject> _deagleParts = new List<GameObject>();
        private readonly List<GameObject> _g18cParts = new List<GameObject>();
        private readonly List<GameObject> _m1911Parts = new List<GameObject>();
        private Vector3 _rifleBaseScale = Vector3.one * 1.38f;
        private Vector3 _pistolBaseScale = Vector3.one * 1.5f;

        public event Action ArsenalChanged;
        public event Action<bool> HitConfirmed; // true = headshot
        public event Action OutOfAmmoAttempted;
        public event Action ShotFiredByPlayer;
        public event Action ReloadStartedByPlayer;
        public event Action GrenadeThrownByPlayer;
        public event Action SlotSwitchedByPlayer;

        public bool IsHybridLockedSniper { get; private set; }
        public void ToggleHybridMode()
        {
            if (ActiveWeapon == null || ActiveWeapon.id != "hybrid_sniper_ar") return;
            IsHybridLockedSniper = !IsHybridLockedSniper;
            AudioManager.Instance?.PlayUiClick();
            ArsenalChanged?.Invoke();
        }

        private readonly Dictionary<Renderer, Material[]> _skinOrigMats = new Dictionary<Renderer, Material[]>();
        private readonly Dictionary<Renderer, Material[]> _handOrigMats = new Dictionary<Renderer, Material[]>();
        private Texture2D _activeSkinTex;
        private string _appliedSkinId = "";

        public void Initialize(PlayerFPSController owner, Transform mount, Camera cam, Transform eyeAnchor)
        {
            _owner = owner;
            weaponMount = mount;
            viewCamera = cam;
            _eyeAnchor = eyeAnchor != null ? eyeAnchor : (cam != null ? cam.transform : mount.parent);
            _baseMountPos = weaponMount.localPosition;

            GameObject flashObj = new GameObject("MuzzleFlashLight");
            flashObj.transform.SetParent(weaponMount);
            flashObj.transform.localPosition = new Vector3(0.02f, 0.06f, 0.68f);
            _muzzleLight = flashObj.AddComponent<Light>();
            _muzzleLight.type = LightType.Point;
            _muzzleLight.color = Palette.MuzzleFlash;
            _muzzleLight.intensity = 0f;
            _muzzleLight.range = 7.5f;

            // Default starter loadout: HK416 Rifle + M1911 Sidearm + Combat Knife
            EquipWeaponConfig(WeaponConfig.CreateHK416(), false);
            EquipWeaponConfig(WeaponConfig.CreateM1911(), false);
            EquipWeaponConfig(WeaponConfig.CreateKnife(), false);

            BuildViewmodels();
            BuildFpsHands(eyeAnchor);
            ApplyWeaponVisualVariant(0, _slots[0]?.id ?? "hk416");
            ApplyWeaponVisualVariant(1, _slots[1]?.id ?? "m1911");
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.SkinChanged -= ApplyActiveSkin;
                GameLoop.Instance.SkinChanged += ApplyActiveSkin;
                GameLoop.Instance.PlayerSkinChanged -= ApplyActivePlayerSkin;
                GameLoop.Instance.PlayerSkinChanged += ApplyActivePlayerSkin;
                ApplyActiveSkin(GameLoop.Instance.ActiveSkinId);
                ApplyActivePlayerSkin(GameLoop.Instance.ActivePlayerSkinId);
            }
            SelectSlot(0);
        }

        public void EquipWeaponConfig(WeaponConfig cfg, bool selectAfter = true)
        {
            int s = Mathf.Clamp(cfg.slotIndex, 0, 2);
            _slots[s] = cfg;
            _magAmmo[s] = cfg.magSize;
            _reserveAmmo[s] = cfg.reserveMax;
            IsReloading = false;
            ApplyWeaponVisualVariant(s, cfg.id);
            if (selectAfter) SelectSlot(s);
            ArsenalChanged?.Invoke();
        }

        public void ApplyLoadout(WeaponConfig primary, WeaponConfig secondary)
        {
            if (primary != null) EquipWeaponConfig(primary, false);
            if (secondary != null) EquipWeaponConfig(secondary, false);
            int bonus = GameLoop.Instance != null ? GameLoop.Instance.BonusGrenades : 0;
            GrenadeCount = Mathf.Clamp(3 + bonus, 3, 5);
            SelectSlot(0);
        }

        public void ApplyPistolOnlyLoadout(WeaponConfig secondary)
        {
            _slots[0] = null;
            _magAmmo[0] = 0;
            _reserveAmmo[0] = 0;
            if (_viewmodels[0] != null) _viewmodels[0].SetActive(false);

            EquipWeaponConfig(secondary ?? WeaponConfig.CreateM1911(), false);
            if (_slots[2] == null) EquipWeaponConfig(WeaponConfig.CreateKnife(), false);
            int bonus = GameLoop.Instance != null ? GameLoop.Instance.BonusGrenades : 0;
            GrenadeCount = Mathf.Clamp(2 + bonus, 2, 5);
            SelectSlot(1);
            ArsenalChanged?.Invoke();
        }

        public void RefillAllAmmo()
        {
            for (int i = 0; i < 3; i++)
            {
                if (_slots[i] == null) continue;
                _magAmmo[i] = _slots[i].magSize;
                _reserveAmmo[i] = _slots[i].reserveMax;
            }
            int bonus = GameLoop.Instance != null ? GameLoop.Instance.BonusGrenades : 0;
            GrenadeCount = Mathf.Max(GrenadeCount, Mathf.Clamp(2 + bonus, 2, 5));
            IsReloading = false;
            ArsenalChanged?.Invoke();
        }

        public bool TryThrowGrenade()
        {
            if (GrenadeCount <= 0 || Time.time < _nextGrenadeTime || _owner == null || _owner.IsDead || viewCamera == null)
                return false;
            _owner.ClearSpawnProtectionOnAttack();
            GrenadeCount--;
            _nextGrenadeTime = Time.time + 0.65f;
            Vector3 origin = viewCamera.transform.position + viewCamera.transform.forward * 0.65f + viewCamera.transform.right * 0.16f - Vector3.up * 0.08f;
            Vector3 vel = viewCamera.transform.forward * 16.5f + Vector3.up * 4.4f;
            GrenadeType gType = GameLoop.Instance != null ? GameLoop.Instance.SelectedGrenadeType : GrenadeType.Frag;
            if (NetworkSessionService.IsOnlineActive && NetworkPlayerAvatar.LocalAvatar != null)
                NetworkPlayerAvatar.LocalAvatar.ThrowGrenadeServerRpc(origin, vel);
            else
                FragGrenade.SpawnAndThrow(origin, vel, _owner.Team, _owner.PlayerLabel, true, gType);
            AudioManager.Instance?.PlayGrenadeThrow();
            _recoilZ -= 0.04f;
            GrenadeThrownByPlayer?.Invoke();
            ArsenalChanged?.Invoke();
            return true;
        }

        public void AddGrenades(int count)
        {
            int cap = 4 + (GameLoop.Instance != null ? GameLoop.Instance.BonusGrenades : 0);
            GrenadeCount = Mathf.Clamp(GrenadeCount + count, 0, Mathf.Min(cap, 6));
            ArsenalChanged?.Invoke();
        }

        public void AddReserveAmmo(int rifleAmount, int pistolAmount)
        {
            if (_slots[0] != null)
                _reserveAmmo[0] = Mathf.Min(_slots[0].reserveMax, _reserveAmmo[0] + rifleAmount);
            if (_slots[1] != null)
                _reserveAmmo[1] = Mathf.Min(_slots[1].reserveMax, _reserveAmmo[1] + pistolAmount);
            ArsenalChanged?.Invoke();
        }

        public void SelectSlot(int slot)
        {
            slot = Mathf.Clamp(slot, 0, 2);
            if (_slots[slot] == null) return;
            ActiveSlot = slot;
            IsReloading = false;
            _reloadTimer = 0f;
            _shotgunPumpTimer = 0f;
            _sustainedSpray = 0f;
            _equipAnim = 1f;
            if (_initialSlotSelected)
            {
                AudioManager.Instance?.PlayWeaponDraw();
                SlotSwitchedByPlayer?.Invoke();
            }
            _initialSlotSelected = true;
            for (int i = 0; i < 3; i++)
                if (_viewmodels[i] != null) _viewmodels[i].SetActive(i == ActiveSlot);

            RefreshHandsRigTargets();
            ArsenalChanged?.Invoke();
        }

        private void RefreshHandsRigTargets()
        {
            if (_handsRig == null) return;
            float lWeight = ActiveSlot == 2 ? 0.15f : 1f;
            float rCurl = ActiveSlot == 2 ? 1.05f : (ActiveSlot == 1 ? 0.90f : 0.96f);
            float lCurl = ActiveSlot == 0 ? 0.94f : (ActiveSlot == 1 ? 0.78f : 0.72f);
            _handsRig.SetTargets(_rightGrips[ActiveSlot], _leftGrips[ActiveSlot], _magSockets[ActiveSlot], lWeight, rCurl, lCurl);
        }

        public void TickWeapon(
            float moveSpeedNorm,
            bool isGrounded,
            bool isCrouching,
            bool fireHeld,
            bool firePressed,
            bool altPressed,
            bool reloadPressed,
            float strafeInput = 0f,
            float landDip = 0f,
            float scopeBlend = 0f,
            bool hideViewmodelForScope = false,
            Vector2 lookDelta = default)
        {
            if (ActiveWeapon == null) return;

            _equipAnim = Mathf.Max(0f, _equipAnim - Time.deltaTime * 4.5f);
            _sustainedSpray = Mathf.Max(0f, _sustainedSpray - Time.deltaTime * 3.8f);
            _triggerPull01 = Mathf.Lerp(_triggerPull01, fireHeld ? 1f : 0f, Time.deltaTime * 22f);

            float adsSpreadMult = Mathf.Lerp(1f, 0.16f, scopeBlend);
            float targetSpread = ActiveWeapon.baseSpread * adsSpreadMult;
            if (isCrouching) targetSpread *= 0.65f;
            targetSpread += moveSpeedNorm * ActiveWeapon.moveSpread * adsSpreadMult;
            if (!isGrounded) targetSpread += 0.032f;
            DynamicSpread = Mathf.Lerp(DynamicSpread, targetSpread, Time.deltaTime * 12f);

            // Reloading (3-stage real mechanical audio synced to reload duration!)
            if (IsReloading)
            {
                _reloadTimer -= Time.deltaTime;
                float prog = ActiveWeapon.reloadDuration > 0.01f ? Mathf.Clamp01(1f - (_reloadTimer / ActiveWeapon.reloadDuration)) : 1f;
                if (!_playedReloadMagIn && prog >= 0.54f)
                {
                    _playedReloadMagIn = true;
                    AudioManager.Instance?.PlayReloadMagIn();
                    _recoilZ += 0.010f;
                }
                if (!_PlayedReloadRack && prog >= 0.80f)
                {
                    _PlayedReloadRack = true;
                    AudioManager.Instance?.PlayReloadRack();
                    _recoilZ -= 0.018f;
                }
                if (_reloadTimer <= 0f)
                    CompleteReload();
            }
            else if (reloadPressed && ActiveWeapon.magSize > 0 && _magAmmo[ActiveSlot] < ActiveWeapon.magSize && _reserveAmmo[ActiveSlot] > 0)
            {
                StartReload();
            }

            // Firing or Dry-Fire when out of ammo
            if (!IsReloading && Time.time >= _nextFireTime)
            {
                if (ActiveWeapon.kind == WeaponKind.Knife)
                {
                    if (firePressed) FireKnife(false);
                    else if (altPressed) FireKnife(true);
                }
                else
                {
                    bool trigger = ActiveWeapon.automatic ? fireHeld : firePressed;
                    if (trigger)
                    {
                        if (_magAmmo[ActiveSlot] > 0)
                        {
                            FireGun();
                        }
                        else if (_reserveAmmo[ActiveSlot] > 0)
                        {
                            StartReload();
                        }
                        else if (Time.time >= _nextDryFireSoundTime)
                        {
                            _nextDryFireSoundTime = Time.time + 0.35f;
                            AudioManager.Instance?.PlayDryFire();
                            OutOfAmmoAttempted?.Invoke();
                        }
                    }
                }
            }

            // Procedural viewmodel motion + look inertia sway + exact eye-aligned ADS + mechanical kick & reload parts
            _recoilZ = Mathf.Lerp(_recoilZ, 0f, Time.deltaTime * 15f);
            _recoilPitchVis = Mathf.Lerp(_recoilPitchVis, 0f, Time.deltaTime * 13f);
            _recoilRollVis = Mathf.Lerp(_recoilRollVis, 0f, Time.deltaTime * 12f);
            _pistolSlideKick = Mathf.Lerp(_pistolSlideKick, 0f, Time.deltaTime * 20f);
            _knifeSwing = Mathf.Lerp(_knifeSwing, 0f, Time.deltaTime * 14f);
            if (_muzzleLight != null) _muzzleLight.intensity = Mathf.Lerp(_muzzleLight.intensity, 0f, Time.deltaTime * 52f);

            // Shotgun pump timing (cycles smoothly right after blast)
            float pumpAction01 = 0f;
            if (_shotgunPumpTimer > 0f)
            {
                _shotgunPumpTimer = Mathf.Max(0f, _shotgunPumpTimer - Time.deltaTime);
                float pNorm = 1f - (_shotgunPumpTimer / 0.36f);
                pumpAction01 = Mathf.Sin(Mathf.Clamp01(pNorm) * Mathf.PI);
            }

            float swayScale = (1f - scopeBlend * 0.78f) * ActiveWeapon.swayWeight;
            Vector2 targetSway = new Vector2(
                Mathf.Clamp(-lookDelta.x * 0.0022f * swayScale, -0.022f, 0.022f),
                Mathf.Clamp(-lookDelta.y * 0.0018f * swayScale, -0.018f, 0.018f));
            _lookSway = Vector2.Lerp(_lookSway, targetSway, Time.deltaTime * 10f);

            _bobTime += Time.deltaTime * (moveSpeedNorm > 0.08f ? (isCrouching ? 6.2f : 9.2f) : 1.5f);
            float bobX = Mathf.Sin(_bobTime * 0.5f) * (moveSpeedNorm > 0.08f ? 0.017f * moveSpeedNorm : 0.0022f) * (1f - scopeBlend * 0.72f);
            float bobY = (moveSpeedNorm > 0.08f ? (Mathf.Sin(_bobTime) * 0.011f + Mathf.Cos(_bobTime * 2f) * 0.003f) * moveSpeedNorm : Mathf.Sin(_bobTime) * 0.0024f) * (1f - scopeBlend * 0.72f);
            _strafeSway = Mathf.Lerp(_strafeSway, -strafeInput * 0.018f * (1f - scopeBlend * 0.72f), Time.deltaTime * 10f);

            float rProg = (IsReloading && ActiveWeapon.reloadDuration > 0.01f)
                ? Mathf.Clamp01(1f - (_reloadTimer / ActiveWeapon.reloadDuration))
                : 0f;
            float rArc = IsReloading ? Mathf.Sin(rProg * Mathf.PI) : 0f;
            float reloadDip = -0.085f * rArc;
            float equipDip = -0.105f * Ease.OutCubic(_equipAnim);
            float equipPitch = 15f * _equipAnim;
            float airOffset = isGrounded ? (landDip * 0.45f) : -0.016f;

            // Smooth pistol hip->ADS straight alignment
            if (_viewmodels[1] != null && ActiveSlot == 1)
                _viewmodels[1].transform.localRotation = Quaternion.Slerp(_pistolHipRot, _pistolAdsRot, IsReloading ? 0f : scopeBlend);

            // Smooth unobscured shoulder-tuck ADS so enemies remain 100% visible under zoom (no bulky gun receiver blocking center!)
            Vector3 adsPosOffset = ComputeExactAdsOffset();
            Vector3 curAdsPos = (IsReloading || ActiveSlot == 2) ? Vector3.zero : (adsPosOffset * scopeBlend);
            float adsPitchDown = (ActiveSlot < 2 && !IsReloading) ? 2.2f * scopeBlend : 0f;

            float runFactor = (moveSpeedNorm > 0.60f && !IsReloading && !fireHeld && scopeBlend < 0.25f)
                ? Mathf.Clamp01((moveSpeedNorm - 0.60f) / 0.40f)
                : 0f;
            float runCant = -ActiveWeapon.sprintCant * 1.45f * runFactor;
            float runYaw = -ActiveWeapon.sprintCant * 1.90f * runFactor;
            float runDrop = -0.024f * runFactor;
            float pumpTilt = pumpAction01 * 2.2f;

            weaponMount.localPosition = _baseMountPos + curAdsPos + new Vector3(
                bobX + _strafeSway + _lookSway.x + runFactor * 0.024f,
                bobY + reloadDip + equipDip + airOffset + _lookSway.y + runDrop,
                _recoilZ - pumpAction01 * 0.018f + runFactor * 0.014f);

            weaponMount.localRotation = Quaternion.Euler(
                _recoilPitchVis + (rArc * 15f) + _knifeSwing + equipPitch + adsPitchDown + (moveSpeedNorm * 2.4f * (1f - scopeBlend * 0.75f)) + (_lookSway.y * -240f) - pumpTilt + runFactor * 6.5f,
                _knifeSwing * 0.4f - (rArc * 14f) + runYaw + (_lookSway.x * 260f),
                (rArc * 24f) + runCant + (_strafeSway * 100f) + _recoilRollVis + pumpTilt * 0.6f
            );

            AnimateMechanicalParts(rProg, pumpAction01);

            bool shouldShowModel = !hideViewmodelForScope;
            if (_viewmodels[ActiveSlot] != null && _viewmodels[ActiveSlot].activeSelf != shouldShowModel)
                _viewmodels[ActiveSlot].SetActive(shouldShowModel);
            if (_handsRig != null)
            {
                if (_handsRig.gameObject.activeSelf != shouldShowModel)
                    _handsRig.gameObject.SetActive(shouldShowModel);
                _handsRig.SetReloadState(IsReloading, rProg);
                _handsRig.SetLocomotion(moveSpeedNorm * (1f - scopeBlend * 0.72f), _bobTime);
                _handsRig.SetWeaponActions(_triggerPull01, pumpAction01);
            }
        }

        private Vector3 ComputeExactAdsOffset()
        {
            if (ActiveSlot == 2 || ActiveWeapon == null)
                return Vector3.zero;
            if (ActiveSlot == 1)
                return new Vector3(-0.042f, 0.050f, -0.036f);
            // Tuck non-sniper primaries smoothly below/inward so center target area stays 100% open & bright!
            return new Vector3(-0.044f, -0.030f, -0.030f);
        }

        private void AnimateMechanicalParts(float reloadProg, float pumpAction01)
        {
            if (ActiveSlot == 0 && ActiveWeapon != null)
            {
                // Magazine drop & re-insert motion during reload (0.12..0.75)
                float magDrop = 0f;
                if (IsReloading)
                {
                    if (reloadProg < 0.25f) magDrop = Ease.OutCubic(reloadProg / 0.25f);
                    else if (reloadProg < 0.55f) magDrop = 1f;
                    else if (reloadProg < 0.76f) magDrop = 1f - Ease.OutCubic((reloadProg - 0.55f) / 0.21f);
                }

                if ((ActiveWeapon.id == "hk416" || ActiveWeapon.id == "hybrid_sniper_ar") && _hkBaseMag != null)
                    _hkBaseMag.localPosition = _hkBaseMagRestPos + new Vector3(0f, -0.16f * magDrop, 0f);
                else if (ActiveWeapon.id == "plasma_laser_x" && _laserCellTransform != null)
                    _laserCellTransform.localPosition = _laserCellRestPos + new Vector3(0f, -0.14f * magDrop, 0f);
                else if (ActiveWeapon.id == "barrett_m82_50" && _barrettMagTransform != null)
                    _barrettMagTransform.localPosition = _barrettMagRestPos + new Vector3(0f, -0.18f * magDrop, 0f);
                else if (ActiveWeapon.id == "ak_heavy" && _akMagTransform != null)
                    _akMagTransform.localPosition = _akMagRestPos + new Vector3(-0.02f * magDrop, -0.15f * magDrop, 0f);
                else if (ActiveWeapon.id == "smg_mp" && _smgMagTransform != null)
                    _smgMagTransform.localPosition = _smgMagRestPos + new Vector3(0f, -0.15f * magDrop, 0f);
                else if (ActiveWeapon.id == "aug_bullpup" && _augMagTransform != null)
                    _augMagTransform.localPosition = _augMagRestPos + new Vector3(0f, -1.8f * magDrop, 0f);
                else if (ActiveWeapon.id == "nf8_tactical" && _nf8MagTransform != null)
                    _nf8MagTransform.localPosition = _nf8MagRestPos + new Vector3(0f, 0f, -0.22f * magDrop);
                else if (ActiveWeapon.id == "m249_lmg" && _m249BoxTransform != null)
                    _m249BoxTransform.localPosition = _m249BoxRestPos + new Vector3(0f, -0.14f * magDrop, 0f);
                else if (ActiveWeapon.id == "hybrid_sniper_ar" && _omniMagTransform != null)
                    _omniMagTransform.localPosition = _omniMagRestPos + new Vector3(0f, -0.16f * magDrop, 0f);
                else if (ActiveWeapon.id == "minigun_500")
                {
                    if (_minigunDrumTransform != null)
                        _minigunDrumTransform.localPosition = _minigunDrumRestPos + new Vector3(0f, -0.18f * magDrop, 0f);
                    if (_minigunBarrelRotor != null)
                    {
                        _minigunSpinSpeed = Mathf.Lerp(_minigunSpinSpeed, 0f, Time.deltaTime * 4.5f);
                        _minigunBarrelRotor.Rotate(Vector3.right * (_minigunSpinSpeed * Time.deltaTime), Space.Self);
                    }
                }

                // Bolt / charging handle snap at end of reload or recoil reciprocation
                float chargePull = IsReloading && reloadProg > 0.76f
                    ? Mathf.Sin(((reloadProg - 0.76f) / 0.24f) * Mathf.PI)
                    : 0f;
                if (_rifleChargingHandle != null)
                {
                    float kick = ActiveWeapon.id == "shotgun_m870" ? 0f : (Mathf.Clamp01(-_recoilZ * 18f) * 0.045f + chargePull * 0.065f);
                    _rifleChargingHandle.localPosition = _rifleChargeRestPos + new Vector3(-kick, 0f, 0f);
                }
                if (ActiveWeapon.id == "ak_heavy" && _akBoltTransform != null)
                {
                    float akKick = Mathf.Clamp01(-_recoilZ * 20f) * 0.055f + chargePull * 0.070f;
                    _akBoltTransform.localPosition = _akBoltRestPos + new Vector3(-akKick, 0f, 0f);
                }

                // M870 Shotgun Pump Forend + Bolt slide after each blast
                if (ActiveWeapon.id == "shotgun_m870")
                {
                    if (_shotgunPumpTransform != null)
                        _shotgunPumpTransform.localPosition = _shotgunPumpRestPos + new Vector3(-0.088f * pumpAction01, 0f, 0f);
                    if (_shotgunBoltTransform != null)
                        _shotgunBoltTransform.localPosition = _shotgunBoltRestPos + new Vector3(-0.055f * pumpAction01, 0f, 0f);
                }
            }
            else if (ActiveSlot == 1)
            {
                bool lockedEmpty = !IsReloading && _magAmmo[1] == 0;
                float slideBack = Mathf.Max(_pistolSlideKick, lockedEmpty ? 0.026f : 0f);
                if (IsReloading && reloadProg > 0.76f)
                    slideBack = Mathf.Max(slideBack, Mathf.Sin(((reloadProg - 0.76f) / 0.24f) * Mathf.PI) * 0.030f);

                if (_pistolSlide != null)
                    _pistolSlide.localPosition = _pistolSlideRestPos + new Vector3(0f, 0f, -slideBack);
                if (_pistolHammer != null)
                {
                    float hammerBack = Mathf.Clamp01(slideBack * 32f) * -32f;
                    _pistolHammer.localRotation = _pistolHammerRestRot * Quaternion.Euler(hammerBack, 0f, 0f);
                }
                if (_pistolTrigger != null)
                    _pistolTrigger.localRotation = _pistolTriggerRestRot * Quaternion.Euler(_triggerPull01 * 18f, 0f, 0f);
            }
        }

        private void StartReload()
        {
            if (_owner != null && _owner.IsScoped)
            {
                // Keep scope blend falling off naturally while reloading
            }
            IsReloading = true;
            _playedReloadMagIn = false;
            _PlayedReloadRack = false;
            _reloadTimer = ActiveWeapon.reloadDuration;
            AudioManager.Instance?.PlayReload();
            ReloadStartedByPlayer?.Invoke();
            ArsenalChanged?.Invoke();
        }

        private void CompleteReload()
        {
            IsReloading = false;
            int needed = ActiveWeapon.magSize - _magAmmo[ActiveSlot];
            int take = Mathf.Min(needed, _reserveAmmo[ActiveSlot]);
            _magAmmo[ActiveSlot] += take;
            _reserveAmmo[ActiveSlot] -= take;
            ArsenalChanged?.Invoke();
        }

        public static bool CastBulletRay(
            Vector3 origin,
            Vector3 dir,
            float range,
            TeamSide shooterTeam,
            Transform ignoreRoot,
            bool allowAssist,
            float assistRadius,
            out RaycastHit bestHit,
            out Hitbox bestHitbox)
        {
            int mask = ~(1 << 2); // Ignore Layer 2 (Ignore Raycast / dead ragdoll limbs)
            RaycastHit[] hits = Physics.RaycastAll(origin, dir, range, mask, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            float envDist = range;
            bool hasEnvHit = false;
            RaycastHit envHit = default;

            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit h = hits[i];
                if (ignoreRoot != null && h.transform.IsChildOf(ignoreRoot)) continue;

                Hitbox hb = h.collider.GetComponent<Hitbox>();
                if (hb != null)
                {
                    if (hb.IsValidEnemyTarget(shooterTeam))
                    {
                        bestHit = h;
                        bestHitbox = hb;
                        return true;
                    }
                    // Ally or dead hitbox: do not absorb bullet or stop ray before real cover/enemy
                    continue;
                }

                envDist = h.distance;
                envHit = h;
                hasEnvHit = true;
                break;
            }

            if (allowAssist && assistRadius > 0.005f)
            {
                RaycastHit[] aHits = Physics.SphereCastAll(origin, assistRadius, dir, envDist + 0.12f, mask, QueryTriggerInteraction.Ignore);
                Array.Sort(aHits, (a, b) => a.distance.CompareTo(b.distance));
                for (int i = 0; i < aHits.Length; i++)
                {
                    RaycastHit ah = aHits[i];
                    if (ah.distance > envDist + 0.08f) break;
                    if (ignoreRoot != null && ah.transform.IsChildOf(ignoreRoot)) continue;

                    Hitbox ahb = ah.collider.GetComponent<Hitbox>();
                    if (ahb != null && ahb.IsValidEnemyTarget(shooterTeam))
                    {
                        bestHit = ah;
                        bestHitbox = ahb;
                        return true;
                    }
                }
            }

            bestHit = hasEnvHit ? envHit : default;
            bestHitbox = null;
            return hasEnvHit;
        }

        private void FireGun()
        {
            _owner?.ClearSpawnProtectionOnAttack();
            WeaponConfig cfg = ActiveWeapon;
            // OMNI-X HYBRID stays FULL-AUTO RAPID-FIRE (652 RPM) EVEN WITH SNIPER SCOPE OPEN!
            // Optional [V] toggle lets the player lock into slow Heavy Bolt Sniper (105 dmg / 0.55s) if desired.
            bool isHybridWeapon = cfg.id == "hybrid_sniper_ar";
            bool isHybridScopedAuto = isHybridWeapon && !IsHybridLockedSniper && (_owner != null && _owner.IsScoped);
            bool isHybridHeavyBolt = isHybridWeapon && IsHybridLockedSniper;
            _nextFireTime = Time.time + (isHybridHeavyBolt ? 0.55f : cfg.fireInterval);
            _magAmmo[ActiveSlot]--;
            GameLoop.Instance?.RecordShotFired();
            ShotFiredByPlayer?.Invoke();

            if (cfg.id == "minigun_500")
                _minigunSpinSpeed = 980f;

            bool isShotgun = cfg.id == "shotgun_m870";
            if (isShotgun) _shotgunPumpTimer = 0.36f;

            _sustainedSpray = Mathf.Min(1f, _sustainedSpray + 0.16f);
            float sprayBoost = Mathf.Lerp(1f, cfg.sustainRecoilMult, _sustainedSpray);

            float recoilMult = (_owner != null && _owner.IsScoped) ? 0.58f : 1f;
            float kickScale = isShotgun ? 1.25f : (cfg.id == "awp_sniper" || isHybridHeavyBolt ? 1.35f : (isHybridScopedAuto ? 0.92f : (cfg.id == "minigun_500" ? 0.65f : 1f)));
            _recoilZ = -0.044f * recoilMult * kickScale;
            _recoilPitchVis = -3.4f * recoilMult * kickScale;
            _recoilRollVis = UnityEngine.Random.Range(-1.8f, 1.8f) * recoilMult * kickScale;
            if (ActiveSlot == 1) _pistolSlideKick = 0.032f;

            DynamicSpread += (isShotgun ? 0.018f : (isHybridHeavyBolt ? 0.0012f : (isHybridScopedAuto ? 0.0018f : 0.0065f))) * recoilMult * sprayBoost;
            float yawKick = UnityEngine.Random.Range(-cfg.recoilYaw, cfg.recoilYaw) * recoilMult * sprayBoost;
            _owner?.ApplyRecoil((isHybridHeavyBolt ? 2.1f : (isHybridScopedAuto ? 0.72f : cfg.recoilPitch)) * recoilMult * sprayBoost, yawKick);
            if (_muzzleLight != null) _muzzleLight.intensity = (cfg.id == "smg_mp") ? 0.85f : (isShotgun || cfg.id == "m249_lmg" || cfg.id == "minigun_500" || cfg.id == "awp_sniper" || isHybridHeavyBolt || isHybridScopedAuto ? 4.1f : (ActiveSlot == 1 ? 2.1f : 2.9f));

            Vector3 camOrigin = viewCamera.transform.position;
            Vector3 muzzlePos = _muzzleAnchors[ActiveSlot] != null
                ? _muzzleAnchors[ActiveSlot].position
                : (camOrigin + viewCamera.transform.forward * 0.65f + viewCamera.transform.right * 0.18f - viewCamera.transform.up * 0.14f);
            Vector3 ejectPos = _ejectAnchors[ActiveSlot] != null
                ? _ejectAnchors[ActiveSlot].position
                : (camOrigin + viewCamera.transform.forward * 0.36f + viewCamera.transform.right * 0.19f - viewCamera.transform.up * 0.12f);

            string visualShotId = isHybridHeavyBolt ? "awp_sniper" : cfg.id;
            VfxPool.Instance?.SpawnMuzzleBurst(muzzlePos, viewCamera.transform.forward, visualShotId);
            VfxPool.Instance?.SpawnShellCasing(ejectPos, viewCamera.transform.right, viewCamera.transform.up, viewCamera.transform.forward, isShotgun);
            AudioManager.Instance?.PlayWeaponFire(cfg.kind, transform.position, true, isHybridScopedAuto ? 0.92f : cfg.audioPitch, cfg.audioVolume, visualShotId);

            string pName = _owner != null ? _owner.PlayerLabel : "YOU (SWAT)";
            TeamSide pTeam = _owner != null ? _owner.Team : TeamSide.Swat;
            Transform selfRoot = _owner != null ? _owner.transform : transform;
            Vector3 attackerWorldPos = _owner != null ? _owner.transform.position : camOrigin;

            int pelletCount = Mathf.Max(1, cfg.pellets);
            float effectiveSpread = isHybridHeavyBolt ? 0.0005f : (isHybridScopedAuto ? 0.0014f : (DynamicSpread + cfg.pelletSpread));
            bool anyPelletHit = false;
            bool anyHeadshot = false;
            Vector3 firstEndPoint = camOrigin + viewCamera.transform.forward * cfg.range;

            for (int p = 0; p < pelletCount; p++)
            {
                Vector2 jitter = UnityEngine.Random.insideUnitCircle * effectiveSpread;
                Vector3 dir = (viewCamera.transform.forward + viewCamera.transform.right * jitter.x + viewCamera.transform.up * jitter.y).normalized;
                Vector3 endPoint = camOrigin + dir * cfg.range;

                float assistRadius = isShotgun ? 0.08f : (cfg.id == "awp_sniper" || isHybridHeavyBolt || isHybridScopedAuto ? 0.08f : 0.12f);
                if (CastBulletRay(camOrigin, dir, cfg.range, pTeam, selfRoot, true, assistRadius, out RaycastHit bestHit, out Hitbox bestHb))
                {
                    endPoint = bestHit.point;
                    if (bestHb != null)
                    {
                        int baseDmg = isHybridHeavyBolt ? 105 : (isHybridScopedAuto ? 52 : cfg.damage);
                        int dmg = isShotgun ? ComputeShotgunPelletDamage(baseDmg, bestHit.distance) : baseDmg;
                        if (bestHb.ApplyHit(dmg, isHybridHeavyBolt ? 2.6f : (isHybridScopedAuto ? 2.5f : cfg.headshotMultiplier), pName, pTeam, bestHit.point, bestHit.normal, dir, true, cfg.displayName, attackerWorldPos))
                        {
                            anyPelletHit = true;
                            if (bestHb.isHeadshot) anyHeadshot = true;
                            VfxPool.Instance?.SpawnImpact(bestHit.point, bestHit.normal, true);
                        }
                    }
                    else
                    {
                        VfxPool.Instance?.SpawnImpact(bestHit.point, bestHit.normal, false);
                    }
                }

                if (p == 0) firstEndPoint = endPoint;
                VfxPool.Instance?.SpawnTracer(muzzlePos, endPoint, true, cfg.id);
            }

            if (NetworkSessionService.IsOnlineActive && NetworkPlayerAvatar.LocalAvatar != null)
                NetworkPlayerAvatar.LocalAvatar.FireVisualServerRpc(muzzlePos, firstEndPoint, new Unity.Collections.FixedString32Bytes(cfg.id));

            if (anyPelletHit)
            {
                GameLoop.Instance?.RecordShotHit();
                AudioManager.Instance?.PlayHitmarker(anyHeadshot);
                HitConfirmed?.Invoke(anyHeadshot);
            }

            ArsenalChanged?.Invoke();

            if (_magAmmo[ActiveSlot] == 0 && _reserveAmmo[ActiveSlot] > 0)
                StartReload();
        }

        private static int ComputeShotgunPelletDamage(int basePelletDamage, float dist)
        {
            if (dist <= 16f) return basePelletDamage;
            float t = Mathf.Clamp01((dist - 16f) / 30f);
            return Mathf.Max(5, Mathf.RoundToInt(Mathf.Lerp(basePelletDamage, basePelletDamage * 0.42f, t)));
        }

        private void FireKnife(bool heavy)
        {
            _owner?.ClearSpawnProtectionOnAttack();
            WeaponConfig cfg = ActiveWeapon;
            _nextFireTime = Time.time + (heavy ? cfg.fireInterval * 1.4f : cfg.fireInterval);
            _knifeSwing = heavy ? 58f : 40f;
            AudioManager.Instance?.PlayKnifeStab(heavy, transform.position, true);
            GameLoop.Instance?.RecordShotFired();

            int dmg = heavy ? 95 : cfg.damage;
            Vector3 origin = viewCamera.transform.position;
            Vector3 dir = viewCamera.transform.forward;
            TeamSide pTeam = _owner != null ? _owner.Team : TeamSide.Swat;
            string pName = _owner != null ? _owner.PlayerLabel : "YOU (SWAT)";
            Transform selfRoot = _owner != null ? _owner.transform : transform;
            Vector3 attackerWorldPos = _owner != null ? _owner.transform.position : origin;

            if (CastBulletRay(origin, dir, cfg.range, pTeam, selfRoot, true, 0.16f, out RaycastHit hit, out Hitbox hb))
            {
                if (hb != null)
                {
                    if (hb.ApplyHit(dmg, 1.5f, pName, pTeam, hit.point, hit.normal, dir, true, cfg.displayName, attackerWorldPos))
                    {
                        GameLoop.Instance?.RecordShotHit();
                        AudioManager.Instance?.PlayHitmarker(hb.isHeadshot);
                        HitConfirmed?.Invoke(hb.isHeadshot);
                    }
                    VfxPool.Instance?.SpawnImpact(hit.point, hit.normal, true);
                }
                else
                {
                    VfxPool.Instance?.SpawnImpact(hit.point, hit.normal, false);
                }
            }
        }

        private void BuildViewmodels()
        {
            // Slot 0: Primary Rifle / HK416 / AK-47 / SMG / AWP / Shotgun
            if (riflePrefab != null)
            {
                GameObject r = Instantiate(riflePrefab, weaponMount);
                r.transform.localPosition = new Vector3(-0.015f, -0.002f, 0.085f);
                r.transform.localRotation = Quaternion.Euler(1.5f, -94.5f, -1.5f);
                r.transform.localScale = _rifleBaseScale;
                StripColliders(r);
                _viewmodels[0] = r;

                Transform baseMag = FindDeep(r.transform, "Rifle_HK416_Magazine");
                if (baseMag != null)
                {
                    _hkBaseMag = baseMag;
                    _hkBaseMagRestPos = baseMag.localPosition;
                }

                BuildPrimaryVariants(r.transform);

                _rightGrips[0] = MakeSocket(weaponMount, "Primary_RightGrip", new Vector3(0.015f, -0.072f, 0.044f), new Vector3(26f, -15f, -84f));
                _leftGrips[0]  = MakeSocket(weaponMount, "Primary_LeftGrip",  new Vector3(-0.012f, -0.066f, 0.275f), new Vector3(-4f, 54f, 152f));
                _magSockets[0] = MakeSocket(weaponMount, "Primary_MagSocket", new Vector3(0.00f, -0.13f, 0.14f), new Vector3(12f, 45f, 145f));
                _sightAnchors[0] = MakeSocket(r.transform, "Primary_SightAnchor", new Vector3(0.030f, 0.066f, -0.0028f), Vector3.zero);
                _muzzleAnchors[0] = MakeSocket(r.transform, "Primary_MuzzleAnchor", new Vector3(0.32f, 0.024f, -0.0028f), Vector3.zero);
                _ejectAnchors[0] = MakeSocket(r.transform, "Primary_EjectAnchor", new Vector3(0.06f, 0.028f, 0.012f), Vector3.zero);
            }

            // Slot 1: M1911 / Desert Eagle (animate actual Slider, Hammer & Trigger meshes inside prefab!)
            if (pistolPrefab != null)
            {
                GameObject p = Instantiate(pistolPrefab, weaponMount);
                p.transform.localPosition = new Vector3(0.050f, -0.092f, 0.242f);
                p.transform.localRotation = _pistolHipRot;
                p.transform.localScale = _pistolBaseScale * 1.12f;
                StripColliders(p);
                _viewmodels[1] = p;

                _pistolSlide = FindDeep(p.transform, "Slider");
                if (_pistolSlide != null) _pistolSlideRestPos = _pistolSlide.localPosition;
                _pistolHammer = FindDeep(p.transform, "Hammer");
                if (_pistolHammer != null) _pistolHammerRestRot = _pistolHammer.localRotation;
                _pistolTrigger = FindDeep(p.transform, "Trigger");
                if (_pistolTrigger != null) _pistolTriggerRestRot = _pistolTrigger.localRotation;
                Transform casingPort = FindDeep(p.transform, "CasingExit");

                BuildPistolVariants(p.transform);

                _rightGrips[1] = MakeSocket(weaponMount, "Pistol_RightGrip", new Vector3(0.050f, -0.052f, 0.236f), new Vector3(16f, -14f, -84f));
                _leftGrips[1]  = MakeSocket(weaponMount, "Pistol_LeftGrip",  new Vector3(0.032f, -0.066f, 0.250f), new Vector3(-6f, 44f, 148f));
                _magSockets[1] = MakeSocket(weaponMount, "Pistol_MagSocket", new Vector3(0.046f, -0.145f, 0.236f), new Vector3(0f, 35f, 140f));
                _sightAnchors[1] = MakeSocket(p.transform, "Pistol_SightAnchor", new Vector3(0f, 0.132f, 0.02f), Vector3.zero);
                _muzzleAnchors[1] = MakeSocket(p.transform, "Pistol_MuzzleAnchor", new Vector3(0f, 0.096f, 0.22f), Vector3.zero);
                _ejectAnchors[1] = casingPort != null ? casingPort : MakeSocket(p.transform, "Pistol_EjectAnchor", new Vector3(0.016f, 0.105f, 0.05f), Vector3.zero);
            }

            // Slot 2: Combat Knife
            if (knifePrefab != null)
            {
                GameObject k = Instantiate(knifePrefab, weaponMount);
                k.transform.localPosition = new Vector3(0.02f, -0.055f, 0.12f);
                k.transform.localRotation = Quaternion.Euler(65f, -20f, 15f);
                k.transform.localScale = Vector3.one * 0.55f;
                StripColliders(k);
                _viewmodels[2] = k;

                _rightGrips[2] = MakeSocket(weaponMount, "Knife_RightGrip", new Vector3(0.022f, -0.052f, 0.090f), new Vector3(25f, -18f, -88f));
                _leftGrips[2]  = MakeSocket(weaponMount, "Knife_LeftGuard", new Vector3(-0.26f, -0.15f, 0.05f), new Vector3(12f, 42f, 125f));
                _magSockets[2] = _leftGrips[2];
                _sightAnchors[2] = MakeSocket(k.transform, "Knife_SightAnchor", Vector3.zero, Vector3.zero);
                _muzzleAnchors[2] = MakeSocket(k.transform, "Knife_TipAnchor", new Vector3(0f, 0.2f, 0f), Vector3.zero);
                _ejectAnchors[2] = _muzzleAnchors[2];
            }
        }

        private void BuildFpsHands(Transform eyeAnchor)
        {
            if (fpsArmsPrefab == null || eyeAnchor == null) return;
            GameObject armsObj = Instantiate(fpsArmsPrefab, eyeAnchor);
            armsObj.name = "FpsArmsInstance";
            armsObj.transform.localPosition = new Vector3(0.015f, -1.855f, -0.06f);
            armsObj.transform.localRotation = Quaternion.identity;
            armsObj.transform.localScale = Vector3.one * 1.10f;
            _handsRig = armsObj.AddComponent<FpsHandsRig>();
            _handsRig.InitializeRig();
        }

        public void SetHandsVisible(bool visible)
        {
            if (_handsRig != null)
                _handsRig.gameObject.SetActive(visible);
        }

        private static Transform MakeSocket(Transform parent, string name, Vector3 localPos, Vector3 localEuler)
        {
            GameObject s = new GameObject(name);
            s.transform.SetParent(parent, false);
            s.transform.localPosition = localPos;
            s.transform.localRotation = Quaternion.Euler(localEuler);
            return s.transform;
        }

        private void BuildPrimaryVariants(Transform rifleRoot)
        {
            Material woodMat = ProceduralPbrTextures.CreatePbrMaterial(PbrSurfaceKind.WalnutWood, new Vector2(2f, 2f), new Color(0.56f, 0.33f, 0.16f), 0.12f, 0.42f, 1.1f);
            Material steelMat = ProceduralPbrTextures.CreatePbrMaterial(PbrSurfaceKind.GunMetal, new Vector2(2f, 2f), Palette.WeaponDarkSteel, 0.78f, 0.56f, 0.9f);
            Material polyMat = ProceduralPbrTextures.CreatePbrMaterial(PbrSurfaceKind.PolymerGrip, new Vector2(3f, 3f), new Color(0.14f, 0.15f, 0.17f), 0.22f, 0.38f, 1.2f);
            Material bronzeMat = ProceduralPbrTextures.CreatePbrMaterial(PbrSurfaceKind.GunMetal, new Vector2(2f, 2f), new Color(0.32f, 0.26f, 0.20f), 0.70f, 0.48f, 1.0f);
            Material oliveMat = ProceduralPbrTextures.CreatePbrMaterial(PbrSurfaceKind.PolymerGrip, new Vector2(2f, 2f), Palette.WeaponOlive, 0.25f, 0.42f, 1.0f);

            Mesh boxBevel = ProceduralMeshFactory.GetChamferedBox();
            Mesh holoArch = ProceduralMeshFactory.GetHoloHoodArch();
            Mesh ringMesh = ProceduralMeshFactory.GetTorusRing(0.011f, 0.0020f);
            Mesh stockMesh = ProceduralMeshFactory.GetTaperedStock();
            Mesh bananaMesh = ProceduralMeshFactory.GetCurvedBananaMag();

            // 0. HK416 Tactical: Welded EXPS Holo Optic + Red Dot + Side PEQ + Welded Angled Foregrip + Coaxial Flash Hider + Charging Handle
            _hkParts.Add(MakeMeshPart(rifleRoot, "HK_HoloRail", boxBevel, new Vector3(0.030f, 0.052f, -0.0028f), new Vector3(0.054f, 0.008f, 0.019f), Vector3.zero, polyMat));
            _hkParts.Add(MakeMeshPart(rifleRoot, "HK_HoloArch", holoArch, new Vector3(0.030f, 0.056f, -0.0028f), Vector3.one, Vector3.zero, steelMat));
            _hkParts.Add(MakePart(rifleRoot, "HK_HoloDot", PrimitiveType.Sphere, new Vector3(0.030f, 0.066f, -0.0028f), new Vector3(0.0036f, 0.0036f, 0.0036f), Vector3.zero, Palette.DangerRed, true));
            _hkParts.Add(MakeMeshPart(rifleRoot, "HK_PEQBox", boxBevel, new Vector3(0.180f, 0.033f, 0.0095f), new Vector3(0.048f, 0.012f, 0.013f), Vector3.zero, oliveMat));
            _hkParts.Add(MakePart(rifleRoot, "HK_PEQLaserLens", PrimitiveType.Sphere, new Vector3(0.204f, 0.033f, 0.0115f), new Vector3(0.0044f, 0.0044f, 0.0044f), Vector3.zero, Palette.DangerRed, true));
            _hkParts.Add(MakeMeshPart(rifleRoot, "HK_AngledGrip", boxBevel, new Vector3(0.165f, 0.005f, -0.0028f), new Vector3(0.048f, 0.012f, 0.015f), new Vector3(0f, 0f, -16f), polyMat));
            _hkParts.Add(MakePart(rifleRoot, "HK_FlashHider", PrimitiveType.Cylinder, new Vector3(0.304f, 0.024f, -0.0028f), new Vector3(0.014f, 0.018f, 0.014f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            GameObject hkCharge = MakeMeshPart(rifleRoot, "HK_ChargeHandle", boxBevel, new Vector3(-0.036f, 0.046f, -0.0028f), new Vector3(0.020f, 0.008f, 0.016f), Vector3.zero, steelMat);
            _hkParts.Add(hkCharge);
            _rifleChargingHandle = hkCharge.transform;
            _rifleChargeRestPos = hkCharge.transform.localPosition;

            // 1. AK-47 Vanguard: Real 4K PBR Asset Store model (ArtStore3D Ak47.fbx) with procedural fallback
            GameObject realAkPrefab = Resources.Load<GameObject>("Weapons/AK47_FPS");
            if (realAkPrefab != null)
            {
                GameObject realAk = Instantiate(realAkPrefab, rifleRoot);
                realAk.name = "AK47_Real4K";
                realAk.transform.localPosition = Vector3.zero;
                realAk.transform.localRotation = Quaternion.identity;
                realAk.transform.localScale = Vector3.one;
                foreach (Collider c in realAk.GetComponentsInChildren<Collider>(true))
                    Destroy(c);
                foreach (Renderer r in realAk.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.gameObject.name = "AK_Real4K_Mesh";
                }
                _akParts.Add(realAk);
                _akMagTransform = null;
                _akBoltTransform = null;
            }
            else
            {
            _akParts.Add(MakeMeshPart(rifleRoot, "AK_Receiver", boxBevel, new Vector3(0.032f, 0.016f, -0.0028f), new Vector3(0.175f, 0.044f, 0.028f), Vector3.zero, steelMat));
            _akParts.Add(MakeMeshPart(rifleRoot, "AK_DustCover", boxBevel, new Vector3(0.024f, 0.040f, -0.0028f), new Vector3(0.145f, 0.014f, 0.024f), Vector3.zero, steelMat));
            GameObject akBolt = MakeMeshPart(rifleRoot, "AK_BoltCarrier", boxBevel, new Vector3(0.042f, 0.028f, 0.013f), new Vector3(0.042f, 0.011f, 0.012f), Vector3.zero, bronzeMat);
            _akParts.Add(akBolt);
            _akBoltTransform = akBolt.transform;
            _akBoltRestPos = akBolt.transform.localPosition;
            _akParts.Add(MakeMeshPart(rifleRoot, "AK_WoodStock", stockMesh, new Vector3(-0.056f, -0.004f, -0.0028f), new Vector3(0.74f, 0.88f, 0.96f), new Vector3(0f, 0f, 9f), woodMat));
            _akParts.Add(MakeMeshPart(rifleRoot, "AK_TriggerGuard", boxBevel, new Vector3(-0.002f, -0.014f, -0.0028f), new Vector3(0.032f, 0.014f, 0.008f), Vector3.zero, steelMat));
            _akParts.Add(MakeMeshPart(rifleRoot, "AK_WoodGuardLow", boxBevel, new Vector3(0.165f, 0.011f, -0.0028f), new Vector3(0.115f, 0.023f, 0.027f), Vector3.zero, woodMat));
            _akParts.Add(MakeMeshPart(rifleRoot, "AK_WoodGuardTop", boxBevel, new Vector3(0.165f, 0.031f, -0.0028f), new Vector3(0.098f, 0.015f, 0.022f), Vector3.zero, woodMat));
            _akParts.Add(MakePart(rifleRoot, "AK_Barrel", PrimitiveType.Cylinder, new Vector3(0.245f, 0.022f, -0.0028f), new Vector3(0.014f, 0.145f, 0.014f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel));
            _akParts.Add(MakePart(rifleRoot, "AK_GasTube", PrimitiveType.Cylinder, new Vector3(0.240f, 0.034f, -0.0028f), new Vector3(0.010f, 0.048f, 0.010f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel));
            _akParts.Add(MakeMeshPart(rifleRoot, "AK_GasBlock", boxBevel, new Vector3(0.258f, 0.028f, -0.0028f), new Vector3(0.016f, 0.022f, 0.014f), new Vector3(0f, 0f, -22f), steelMat));
            _akParts.Add(MakeMeshPart(rifleRoot, "AK_FrontPostBase", boxBevel, new Vector3(0.345f, 0.034f, -0.0028f), new Vector3(0.012f, 0.024f, 0.010f), Vector3.zero, steelMat));
            _akParts.Add(MakeMeshPart(rifleRoot, "AK_FrontHood", ringMesh, new Vector3(0.345f, 0.050f, -0.0028f), Vector3.one * 0.85f, Vector3.zero, steelMat));
            _akParts.Add(MakePart(rifleRoot, "AK_TritiumPin", PrimitiveType.Sphere, new Vector3(0.345f, 0.050f, -0.0028f), new Vector3(0.0034f, 0.0034f, 0.0034f), Vector3.zero, Palette.HealthGreen, true));
            _akParts.Add(MakeMeshPart(rifleRoot, "AK_RearSightBase", boxBevel, new Vector3(0.095f, 0.048f, -0.0028f), new Vector3(0.022f, 0.005f, 0.018f), Vector3.zero, steelMat));
            _akParts.Add(MakeMeshPart(rifleRoot, "AK_RearEarL", boxBevel, new Vector3(0.095f, 0.055f, -0.0093f), new Vector3(0.016f, 0.011f, 0.0045f), Vector3.zero, steelMat));
            _akParts.Add(MakeMeshPart(rifleRoot, "AK_RearEarR", boxBevel, new Vector3(0.095f, 0.055f,  0.0037f), new Vector3(0.016f, 0.011f, 0.0045f), Vector3.zero, steelMat));
            _akParts.Add(MakePart(rifleRoot, "AK_SlantComp", PrimitiveType.Cylinder, new Vector3(0.388f, 0.022f, -0.0028f), new Vector3(0.015f, 0.016f, 0.015f), new Vector3(0f, 0f, 82f), Palette.Shadow));
            // Ribbed dust-cover ridges, front barrel band & magazine catch for sharper PBR silhouette
            for (int r = 0; r < 5; r++)
                _akParts.Add(MakeMeshPart(rifleRoot, $"AK_DustRib{r}", boxBevel, new Vector3(-0.024f + r * 0.022f, 0.047f, -0.0028f), new Vector3(0.006f, 0.003f, 0.022f), Vector3.zero, bronzeMat));
            _akParts.Add(MakeMeshPart(rifleRoot, "AK_BarrelBand", boxBevel, new Vector3(0.222f, 0.022f, -0.0028f), new Vector3(0.012f, 0.028f, 0.026f), Vector3.zero, steelMat));
            _akParts.Add(MakeMeshPart(rifleRoot, "AK_HandguardFerrule", boxBevel, new Vector3(0.112f, 0.018f, -0.0028f), new Vector3(0.010f, 0.032f, 0.028f), Vector3.zero, steelMat));
            _akParts.Add(MakeMeshPart(rifleRoot, "AK_MagLatch", boxBevel, new Vector3(0.040f, -0.012f, -0.0028f), new Vector3(0.010f, 0.018f, 0.012f), new Vector3(0f, 0f, -15f), steelMat));
            _akParts.Add(MakeMeshPart(rifleRoot, "AK_ButtPlate", boxBevel, new Vector3(-0.214f, -0.026f, -0.0028f), new Vector3(0.010f, 0.056f, 0.026f), new Vector3(0f, 0f, 9f), steelMat));
            _akParts.Add(MakeMeshPart(rifleRoot, "AK_BakeliteGrip", boxBevel, new Vector3(-0.028f, -0.026f, -0.0028f), new Vector3(0.025f, 0.058f, 0.020f), new Vector3(0f, 0f, 22f), woodMat));
            GameObject akMag = MakeMeshPart(rifleRoot, "AK_BananaMag", bananaMesh, new Vector3(0.068f, -0.024f, -0.0028f), Vector3.one * 1.15f, Vector3.zero, bronzeMat);
            _akParts.Add(akMag);
            _akMagTransform = akMag.transform;
            _akMagRestPos = akMag.transform.localPosition;
            }

            // 2. Spectre Suppressed SMG: Multi-ring baffled matte suppressor, knurled collar, Sleek Circular Micro Reflex Optic, Welded Vertical Grip, Chamfered Stick Mag
            _smgParts.Add(MakePart(rifleRoot, "SMG_Suppressor", PrimitiveType.Cylinder, new Vector3(0.320f, 0.024f, -0.0028f), new Vector3(0.021f, 0.068f, 0.021f), new Vector3(0f, 0f, 90f), Palette.WeaponSuppressor));
            _smgParts.Add(MakePart(rifleRoot, "SMG_SuppCollar", PrimitiveType.Cylinder, new Vector3(0.262f, 0.024f, -0.0028f), new Vector3(0.025f, 0.013f, 0.025f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel));
            for (int sb = 0; sb < 4; sb++)
                _smgParts.Add(MakePart(rifleRoot, $"SMG_SuppRing{sb}", PrimitiveType.Cylinder, new Vector3(0.285f + sb * 0.022f, 0.024f, -0.0028f), new Vector3(0.0235f, 0.004f, 0.0235f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            _smgParts.Add(MakePart(rifleRoot, "SMG_SuppCap", PrimitiveType.Cylinder, new Vector3(0.386f, 0.024f, -0.0028f), new Vector3(0.018f, 0.004f, 0.018f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            _smgParts.Add(MakeMeshPart(rifleRoot, "SMG_ReflexBase", boxBevel, new Vector3(0.035f, 0.052f, -0.0028f), new Vector3(0.036f, 0.008f, 0.016f), Vector3.zero, steelMat));
            _smgParts.Add(MakeMeshPart(rifleRoot, "SMG_ReflexRing", ringMesh, new Vector3(0.035f, 0.065f, -0.0028f), Vector3.one * 1.12f, Vector3.zero, steelMat));
            _smgParts.Add(MakePart(rifleRoot, "SMG_ReflexDot", PrimitiveType.Sphere, new Vector3(0.035f, 0.065f, -0.0028f), new Vector3(0.0036f, 0.0036f, 0.0036f), Vector3.zero, Palette.DangerRed, true));
            _smgParts.Add(MakePart(rifleRoot, "SMG_VerticalGrip", PrimitiveType.Cylinder, new Vector3(0.170f, -0.008f, -0.0028f), new Vector3(0.016f, 0.024f, 0.016f), Vector3.zero, Palette.Shadow));
            GameObject smgMag = MakeMeshPart(rifleRoot, "SMG_StickMag", boxBevel, new Vector3(0.063f, -0.060f, -0.0028f), new Vector3(0.018f, 0.095f, 0.014f), new Vector3(0f, 0f, 8f), polyMat);
            _smgParts.Add(smgMag);
            _smgMagTransform = smgMag.transform;
            _smgMagRestPos = smgMag.transform.localPosition;

            // 3. Phantom AWP Sniper: Full Dedicated OD-Green Precision L96/AWP Chassis (Base AR-15 mesh hidden!)
            _awpParts.Add(MakeMeshPart(rifleRoot, "AWP_ChassisBody", boxBevel, new Vector3(0.058f, 0.012f, -0.0028f), new Vector3(0.265f, 0.044f, 0.032f), Vector3.zero, oliveMat));
            _awpParts.Add(MakeMeshPart(rifleRoot, "AWP_ChassisStock", stockMesh, new Vector3(-0.066f, 0.002f, -0.0028f), new Vector3(0.82f, 0.92f, 1.05f), new Vector3(0f, 0f, 5f), oliveMat));
            _awpParts.Add(MakeMeshPart(rifleRoot, "AWP_Grip", boxBevel, new Vector3(-0.036f, -0.022f, -0.0028f), new Vector3(0.026f, 0.056f, 0.022f), new Vector3(0f, 0f, 16f), oliveMat));
            _awpParts.Add(MakeMeshPart(rifleRoot, "AWP_Receiver", boxBevel, new Vector3(0.036f, 0.034f, -0.0028f), new Vector3(0.145f, 0.028f, 0.026f), Vector3.zero, steelMat));
            _awpParts.Add(MakeMeshPart(rifleRoot, "AWP_BoxMag", boxBevel, new Vector3(0.072f, -0.026f, -0.0028f), new Vector3(0.052f, 0.042f, 0.020f), Vector3.zero, steelMat));
            _awpParts.Add(MakePart(rifleRoot, "AWP_LongBarrel", PrimitiveType.Cylinder, new Vector3(0.295f, 0.028f, -0.0028f), new Vector3(0.016f, 0.165f, 0.016f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel));
            _awpParts.Add(MakeMeshPart(rifleRoot, "AWP_MuzzleBrake", boxBevel, new Vector3(0.455f, 0.028f, -0.0028f), new Vector3(0.042f, 0.020f, 0.022f), Vector3.zero, steelMat));
            _awpParts.Add(MakeMeshPart(rifleRoot, "AWP_ScopeRail", boxBevel, new Vector3(0.040f, 0.051f, -0.0028f), new Vector3(0.120f, 0.008f, 0.017f), Vector3.zero, steelMat));
            _awpParts.Add(MakePart(rifleRoot, "AWP_ScopeTube", PrimitiveType.Cylinder, new Vector3(0.040f, 0.072f, -0.0028f), new Vector3(0.018f, 0.082f, 0.018f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            _awpParts.Add(MakePart(rifleRoot, "AWP_ScopeBell", PrimitiveType.Cylinder, new Vector3(0.124f, 0.072f, -0.0028f), new Vector3(0.025f, 0.030f, 0.025f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel));
            _awpParts.Add(MakePart(rifleRoot, "AWP_ScopeOcular", PrimitiveType.Cylinder, new Vector3(-0.040f, 0.072f, -0.0028f), new Vector3(0.021f, 0.022f, 0.021f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel));
            _awpParts.Add(MakePart(rifleRoot, "AWP_ScopeLens", PrimitiveType.Cylinder, new Vector3(-0.060f, 0.072f, -0.0028f), new Vector3(0.017f, 0.004f, 0.017f), new Vector3(0f, 0f, 90f), new Color(0.08f, 0.55f, 0.42f), true));
            _awpParts.Add(MakePart(rifleRoot, "AWP_ScopeTurretTop", PrimitiveType.Cylinder, new Vector3(0.040f, 0.086f, -0.0028f), new Vector3(0.014f, 0.009f, 0.014f), Vector3.zero, Palette.WeaponDarkSteel));
            _awpParts.Add(MakePart(rifleRoot, "AWP_ScopeTurretSide", PrimitiveType.Cylinder, new Vector3(0.040f, 0.072f, 0.014f), new Vector3(0.013f, 0.008f, 0.013f), new Vector3(90f, 0f, 0f), Palette.WeaponDarkSteel));
            _awpParts.Add(MakePart(rifleRoot, "AWP_ScopeLensFront", PrimitiveType.Cylinder, new Vector3(0.152f, 0.072f, -0.0028f), new Vector3(0.021f, 0.003f, 0.021f), new Vector3(0f, 0f, 90f), new Color(0.06f, 0.62f, 0.48f), true));
            _awpParts.Add(MakeMeshPart(rifleRoot, "AWP_ScopeRingA", boxBevel, new Vector3(0.005f, 0.062f, -0.0028f), new Vector3(0.012f, 0.022f, 0.018f), Vector3.zero, oliveMat));
            _awpParts.Add(MakeMeshPart(rifleRoot, "AWP_ScopeRingB", boxBevel, new Vector3(0.075f, 0.062f, -0.0028f), new Vector3(0.012f, 0.022f, 0.018f), Vector3.zero, oliveMat));
            // Precision barrel fluting rings, recoil buttpad & upper picatinny teeth
            for (int pr = 0; pr < 6; pr++)
                _awpParts.Add(MakeMeshPart(rifleRoot, $"AWP_RailTooth{pr}", boxBevel, new Vector3(-0.010f + pr * 0.020f, 0.056f, -0.0028f), new Vector3(0.009f, 0.004f, 0.016f), Vector3.zero, steelMat));
            for (int fr = 0; fr < 3; fr++)
                _awpParts.Add(MakePart(rifleRoot, $"AWP_BarrelRing{fr}", PrimitiveType.Cylinder, new Vector3(0.240f + fr * 0.065f, 0.028f, -0.0028f), new Vector3(0.0195f, 0.005f, 0.0195f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            _awpParts.Add(MakeMeshPart(rifleRoot, "AWP_ButtPad", boxBevel, new Vector3(-0.200f, -0.014f, -0.0028f), new Vector3(0.012f, 0.064f, 0.030f), new Vector3(0f, 0f, 5f), polyMat));
            _awpParts.Add(MakeMeshPart(rifleRoot, "AWP_MagBase", boxBevel, new Vector3(0.072f, -0.048f, -0.0028f), new Vector3(0.056f, 0.008f, 0.024f), Vector3.zero, polyMat));
            _awpParts.Add(MakePart(rifleRoot, "AWP_BoltShaft", PrimitiveType.Cylinder, new Vector3(0.008f, 0.032f, 0.014f), new Vector3(0.007f, 0.012f, 0.007f), new Vector3(90f, 0f, 0f), Palette.TextLight));
            _awpParts.Add(MakePart(rifleRoot, "AWP_BoltHandle", PrimitiveType.Sphere, new Vector3(0.008f, 0.028f, 0.024f), new Vector3(0.014f, 0.014f, 0.014f), Vector3.zero, Palette.TextLight));
            _awpParts.Add(MakeMeshPart(rifleRoot, "AWP_CheekRest", boxBevel, new Vector3(-0.114f, 0.026f, -0.0028f), new Vector3(0.070f, 0.015f, 0.022f), Vector3.zero, polyMat));
            _awpParts.Add(MakeMeshPart(rifleRoot, "AWP_BipodMount", boxBevel, new Vector3(0.175f, -0.006f, -0.0028f), new Vector3(0.028f, 0.012f, 0.024f), Vector3.zero, steelMat));
            _awpParts.Add(MakePart(rifleRoot, "AWP_BipodL", PrimitiveType.Cylinder, new Vector3(0.204f, -0.006f, -0.0148f), new Vector3(0.006f, 0.036f, 0.006f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            _awpParts.Add(MakePart(rifleRoot, "AWP_BipodR", PrimitiveType.Cylinder, new Vector3(0.204f, -0.006f,  0.0092f), new Vector3(0.006f, 0.036f, 0.006f), new Vector3(0f, 0f, 90f), Palette.Shadow));

            // 4. M870 Tactical Pump-Action Shotgun: Chamfered steel receiver, compact walnut stock, animated bolt & ribbed pump, Ghost-Ring torus aperture + glowing bead + shell saddle
            _shotgunParts.Add(MakeMeshPart(rifleRoot, "Shotgun_Receiver", boxBevel, new Vector3(0.015f, 0.020f, -0.0028f), new Vector3(0.145f, 0.046f, 0.028f), Vector3.zero, steelMat));
            GameObject sgBolt = MakeMeshPart(rifleRoot, "Shotgun_Bolt", boxBevel, new Vector3(0.025f, 0.026f, 0.011f), new Vector3(0.042f, 0.014f, 0.006f), Vector3.zero, bronzeMat);
            _shotgunParts.Add(sgBolt);
            _shotgunBoltTransform = sgBolt.transform;
            _shotgunBoltRestPos = sgBolt.transform.localPosition;
            _shotgunParts.Add(MakeMeshPart(rifleRoot, "Shotgun_Stock", stockMesh, new Vector3(-0.044f, 0.000f, -0.0028f), new Vector3(0.72f, 0.88f, 0.95f), new Vector3(0f, 0f, 8f), woodMat));
            _shotgunParts.Add(MakeMeshPart(rifleRoot, "Shotgun_Grip", boxBevel, new Vector3(-0.045f, -0.024f, -0.0028f), new Vector3(0.025f, 0.056f, 0.020f), new Vector3(0f, 0f, 26f), woodMat));
            _shotgunParts.Add(MakePart(rifleRoot, "Shotgun_HeavyBarrel", PrimitiveType.Cylinder, new Vector3(0.245f, 0.034f, -0.0028f), new Vector3(0.017f, 0.175f, 0.017f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel));
            for (int hs = 0; hs < 6; hs++)
                _shotgunParts.Add(MakePart(rifleRoot, $"Shotgun_HeatRing{hs}", PrimitiveType.Cylinder, new Vector3(0.115f + hs * 0.036f, 0.034f, -0.0028f), new Vector3(0.0205f, 0.0045f, 0.0205f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            _shotgunParts.Add(MakeMeshPart(rifleRoot, "Shotgun_TopRib", boxBevel, new Vector3(0.245f, 0.045f, -0.0028f), new Vector3(0.320f, 0.005f, 0.008f), Vector3.zero, polyMat));
            _shotgunParts.Add(MakePart(rifleRoot, "Shotgun_TubeMag", PrimitiveType.Cylinder, new Vector3(0.215f, 0.013f, -0.0028f), new Vector3(0.015f, 0.145f, 0.015f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel));
            _shotgunParts.Add(MakeMeshPart(rifleRoot, "Shotgun_Clamp", boxBevel, new Vector3(0.340f, 0.024f, -0.0028f), new Vector3(0.016f, 0.032f, 0.019f), Vector3.zero, polyMat));
            _shotgunParts.Add(MakeMeshPart(rifleRoot, "Shotgun_RearGhost", ringMesh, new Vector3(-0.020f, 0.050f, -0.0028f), Vector3.one * 0.75f, Vector3.zero, steelMat));
            _shotgunParts.Add(MakePart(rifleRoot, "Shotgun_FrontBead", PrimitiveType.Sphere, new Vector3(0.410f, 0.050f, -0.0028f), new Vector3(0.005f, 0.005f, 0.005f), Vector3.zero, Palette.Accent, true));

            GameObject pumpRoot = new GameObject("Shotgun_PumpRoot");
            pumpRoot.transform.SetParent(rifleRoot, false);
            pumpRoot.transform.localPosition = new Vector3(0.180f, 0.008f, -0.005f);
            GameObject pf = MakePart(pumpRoot.transform, "Shotgun_PumpForend", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.028f, 0.068f, 0.028f), new Vector3(0f, 0f, 90f), Palette.WoodStock);
            pf.GetComponent<Renderer>().sharedMaterial = woodMat;
            pf.SetActive(true);
            for (int r = 0; r < 4; r++)
                MakePart(pumpRoot.transform, $"Shotgun_Rib{r}", PrimitiveType.Cylinder, new Vector3(-0.042f + r * 0.026f, 0f, 0f), new Vector3(0.030f, 0.005f, 0.030f), new Vector3(0f, 0f, 90f), Palette.Shadow).SetActive(true);
            pumpRoot.SetActive(false);
            _shotgunParts.Add(pumpRoot);
            _shotgunPumpTransform = pumpRoot.transform;
            _shotgunPumpRestPos = pumpRoot.transform.localPosition;

            for (int s = 0; s < 4; s++)
            {
                _shotgunParts.Add(MakePart(rifleRoot, $"Shotgun_Shell{s}", PrimitiveType.Cylinder, new Vector3(-0.012f + s * 0.016f, 0.018f, -0.021f), new Vector3(0.009f, 0.012f, 0.009f), Vector3.zero, Palette.DangerRed));
                _shotgunParts.Add(MakePart(rifleRoot, $"Shotgun_ShellRim{s}", PrimitiveType.Cylinder, new Vector3(-0.012f + s * 0.016f, 0.007f, -0.021f), new Vector3(0.010f, 0.003f, 0.010f), Vector3.zero, Palette.WeaponGold));
            }

            // 5. Steyr AUG A3 Bullpup (User-provided 3D FBX + Digital Camo)
            GameObject augPrefab = Resources.Load<GameObject>("Weapons/AUG_FPS");
            if (augPrefab != null)
            {
                GameObject augInst = Instantiate(augPrefab, rifleRoot, false);
                augInst.name = "AUG_BodyRoot";
                StripColliders(augInst);
                augInst.SetActive(false);
                _augParts.Add(augInst);
                Transform mag = FindDeep(augInst.transform, "AUG_Magazine");
                if (mag != null)
                {
                    _augMagTransform = mag;
                    _augMagRestPos = mag.localPosition;
                }
            }

            // 6. NF-8 Tactical Rifle (Real 3D textured mesh from owned Easy FPS package)
            GameObject nf8Prefab = Resources.Load<GameObject>("Weapons/NF8_FPS");
            if (nf8Prefab != null)
            {
                GameObject nf8Inst = Instantiate(nf8Prefab, rifleRoot, false);
                nf8Inst.name = "NF8_BodyRoot";
                StripColliders(nf8Inst);
                nf8Inst.SetActive(false);
                _nf8Parts.Add(nf8Inst);
                Transform nf8Mag = FindDeep(nf8Inst.transform, "NF8_Magazine");
                if (nf8Mag != null)
                {
                    _nf8MagTransform = nf8Mag;
                    _nf8MagRestPos = nf8Mag.localPosition;
                }
            }

            // 7. M249 SAW Light Machine Gun (Dedicated sculpted heavy LMG with 100-rd box mag, heat shroud, bipod & carry handle)
            _m249Parts.Add(MakeMeshPart(rifleRoot, "M249_Receiver", boxBevel, new Vector3(0.036f, 0.022f, -0.0028f), new Vector3(0.220f, 0.058f, 0.044f), Vector3.zero, steelMat));
            _m249Parts.Add(MakeMeshPart(rifleRoot, "M249_FeedCover", boxBevel, new Vector3(0.036f, 0.056f, -0.0028f), new Vector3(0.160f, 0.014f, 0.038f), Vector3.zero, bronzeMat));
            _m249Parts.Add(MakeMeshPart(rifleRoot, "M249_TopRail", boxBevel, new Vector3(0.022f, 0.066f, -0.0028f), new Vector3(0.095f, 0.007f, 0.018f), Vector3.zero, polyMat));
            for (int mr = 0; mr < 6; mr++)
                _m249Parts.Add(MakeMeshPart(rifleRoot, $"M249_RailTooth{mr}", boxBevel, new Vector3(-0.020f + mr * 0.017f, 0.071f, -0.0028f), new Vector3(0.007f, 0.004f, 0.016f), Vector3.zero, steelMat));
            _m249Parts.Add(MakeMeshPart(rifleRoot, "M249_OpticHood", holoArch, new Vector3(0.018f, 0.070f, -0.0028f), Vector3.one * 0.95f, Vector3.zero, steelMat));
            _m249Parts.Add(MakePart(rifleRoot, "M249_OpticDot", PrimitiveType.Sphere, new Vector3(0.018f, 0.079f, -0.0028f), new Vector3(0.0038f, 0.0038f, 0.0038f), Vector3.zero, Palette.HealthGreen, true));
            _m249Parts.Add(MakeMeshPart(rifleRoot, "M249_Stock", stockMesh, new Vector3(-0.078f, 0.008f, -0.0028f), new Vector3(0.82f, 0.98f, 1.15f), new Vector3(0f, 0f, 4f), polyMat));
            _m249Parts.Add(MakeMeshPart(rifleRoot, "M249_Grip", boxBevel, new Vector3(-0.044f, -0.022f, -0.0028f), new Vector3(0.028f, 0.058f, 0.022f), new Vector3(0f, 0f, 18f), polyMat));
            _m249Parts.Add(MakeMeshPart(rifleRoot, "M249_HeatShroud", boxBevel, new Vector3(0.210f, 0.028f, -0.0028f), new Vector3(0.165f, 0.044f, 0.040f), Vector3.zero, polyMat));
            _m249Parts.Add(MakePart(rifleRoot, "M249_Barrel", PrimitiveType.Cylinder, new Vector3(0.305f, 0.028f, -0.0028f), new Vector3(0.018f, 0.145f, 0.018f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel));
            _m249Parts.Add(MakePart(rifleRoot, "M249_GasTube", PrimitiveType.Cylinder, new Vector3(0.270f, 0.010f, -0.0028f), new Vector3(0.013f, 0.095f, 0.013f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel));
            _m249Parts.Add(MakePart(rifleRoot, "M249_FlashHider", PrimitiveType.Cylinder, new Vector3(0.452f, 0.028f, -0.0028f), new Vector3(0.020f, 0.020f, 0.020f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            _m249Parts.Add(MakeMeshPart(rifleRoot, "M249_CarryHandlePost", boxBevel, new Vector3(0.145f, 0.062f, 0.016f), new Vector3(0.012f, 0.028f, 0.009f), new Vector3(-24f, 0f, 0f), steelMat));
            _m249Parts.Add(MakePart(rifleRoot, "M249_CarryHandleGrip", PrimitiveType.Cylinder, new Vector3(0.145f, 0.078f, 0.024f), new Vector3(0.014f, 0.036f, 0.014f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            _m249Parts.Add(MakeMeshPart(rifleRoot, "M249_BipodClamp", boxBevel, new Vector3(0.285f, 0.012f, -0.0028f), new Vector3(0.022f, 0.022f, 0.044f), Vector3.zero, steelMat));
            _m249Parts.Add(MakePart(rifleRoot, "M249_BipodL", PrimitiveType.Cylinder, new Vector3(0.235f, 0.006f, -0.022f), new Vector3(0.007f, 0.056f, 0.007f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            _m249Parts.Add(MakePart(rifleRoot, "M249_BipodR", PrimitiveType.Cylinder, new Vector3(0.235f, 0.006f,  0.016f), new Vector3(0.007f, 0.056f, 0.007f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            _m249Parts.Add(MakeMeshPart(rifleRoot, "M249_BeltLinks", boxBevel, new Vector3(0.062f, 0.022f, -0.028f), new Vector3(0.042f, 0.018f, 0.014f), new Vector3(18f, 0f, 0f), bronzeMat));
            GameObject m249Box = MakeMeshPart(rifleRoot, "M249_AmmoBox", boxBevel, new Vector3(0.064f, -0.042f, -0.0028f), new Vector3(0.076f, 0.074f, 0.058f), Vector3.zero, oliveMat);
            _m249Parts.Add(m249Box);
            _m249BoxTransform = m249Box.transform;
            _m249BoxRestPos = m249Box.transform.localPosition;

            // 8. Omni-X Hybrid (Built on REAL AAA PBR Rifle_HK416.fbx body + precision sniper barrel, dual-port brake,
            //    machined variable-power scope w/ turret dials & emerald glass, piggyback micro-reflex sight, and slim cyan fiber accents!)
            _omniParts.Add(MakePart(rifleRoot, "OMNI_PrecisionBarrel", PrimitiveType.Cylinder, new Vector3(0.355f, 0.024f, -0.0028f), new Vector3(0.0145f, 0.115f, 0.0145f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel));
            _omniParts.Add(MakeMeshPart(rifleRoot, "OMNI_BarrelCollar", boxBevel, new Vector3(0.268f, 0.024f, -0.0028f), new Vector3(0.026f, 0.024f, 0.024f), Vector3.zero, steelMat));
            for (int bf = 0; bf < 3; bf++)
                _omniParts.Add(MakePart(rifleRoot, $"OMNI_FluteRing{bf}", PrimitiveType.Cylinder, new Vector3(0.312f + bf * 0.048f, 0.024f, -0.0028f), new Vector3(0.018f, 0.0045f, 0.018f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            _omniParts.Add(MakeMeshPart(rifleRoot, "OMNI_BrakeBody", boxBevel, new Vector3(0.468f, 0.024f, -0.0028f), new Vector3(0.048f, 0.020f, 0.022f), Vector3.zero, steelMat));
            _omniParts.Add(MakePart(rifleRoot, "OMNI_BrakePort", PrimitiveType.Cylinder, new Vector3(0.494f, 0.024f, -0.0028f), new Vector3(0.012f, 0.004f, 0.012f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            // Machined variable-power sniper scope + rings + turrets + glass lenses
            _omniParts.Add(MakeMeshPart(rifleRoot, "OMNI_ScopeRailBase", boxBevel, new Vector3(0.042f, 0.052f, -0.0028f), new Vector3(0.118f, 0.008f, 0.020f), Vector3.zero, steelMat));
            _omniParts.Add(MakeMeshPart(rifleRoot, "OMNI_ScopeRingA", boxBevel, new Vector3(0.006f, 0.064f, -0.0028f), new Vector3(0.014f, 0.022f, 0.022f), Vector3.zero, polyMat));
            _omniParts.Add(MakeMeshPart(rifleRoot, "OMNI_ScopeRingB", boxBevel, new Vector3(0.078f, 0.064f, -0.0028f), new Vector3(0.014f, 0.022f, 0.022f), Vector3.zero, polyMat));
            _omniParts.Add(MakePart(rifleRoot, "OMNI_ScopeTube", PrimitiveType.Cylinder, new Vector3(0.042f, 0.074f, -0.0028f), new Vector3(0.019f, 0.080f, 0.019f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            _omniParts.Add(MakePart(rifleRoot, "OMNI_ScopeBell", PrimitiveType.Cylinder, new Vector3(0.122f, 0.074f, -0.0028f), new Vector3(0.026f, 0.028f, 0.026f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel));
            _omniParts.Add(MakePart(rifleRoot, "OMNI_ScopeOcular", PrimitiveType.Cylinder, new Vector3(-0.040f, 0.074f, -0.0028f), new Vector3(0.022f, 0.020f, 0.022f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel));
            _omniParts.Add(MakePart(rifleRoot, "OMNI_ScopeLensBack", PrimitiveType.Cylinder, new Vector3(-0.059f, 0.074f, -0.0028f), new Vector3(0.017f, 0.003f, 0.017f), new Vector3(0f, 0f, 90f), new Color(0.06f, 0.72f, 0.88f), true));
            _omniParts.Add(MakePart(rifleRoot, "OMNI_ScopeLensFront", PrimitiveType.Cylinder, new Vector3(0.150f, 0.074f, -0.0028f), new Vector3(0.021f, 0.003f, 0.021f), new Vector3(0f, 0f, 90f), new Color(0.06f, 0.72f, 0.88f), true));
            _omniParts.Add(MakePart(rifleRoot, "OMNI_TurretTop", PrimitiveType.Cylinder, new Vector3(0.042f, 0.088f, -0.0028f), new Vector3(0.014f, 0.009f, 0.014f), Vector3.zero, Palette.WeaponDarkSteel));
            _omniParts.Add(MakePart(rifleRoot, "OMNI_TurretSide", PrimitiveType.Cylinder, new Vector3(0.042f, 0.074f, 0.014f), new Vector3(0.013f, 0.008f, 0.013f), new Vector3(90f, 0f, 0f), Palette.WeaponDarkSteel));
            // Piggyback micro reflex sight for instant close-quarters AR feel
            _omniParts.Add(MakeMeshPart(rifleRoot, "OMNI_TopDotBase", boxBevel, new Vector3(0.068f, 0.094f, -0.0028f), new Vector3(0.024f, 0.006f, 0.016f), Vector3.zero, steelMat));
            _omniParts.Add(MakeMeshPart(rifleRoot, "OMNI_TopDotArch", holoArch, new Vector3(0.068f, 0.098f, -0.0028f), Vector3.one * 0.62f, Vector3.zero, steelMat));
            _omniParts.Add(MakePart(rifleRoot, "OMNI_TopDotGlow", PrimitiveType.Sphere, new Vector3(0.068f, 0.105f, -0.0028f), new Vector3(0.0030f, 0.0030f, 0.0030f), Vector3.zero, new Color(0.18f, 0.96f, 1.0f), true));
            // Slim recessed cyan fiber-optic tactical rail accents (subtle 2mm chamfered glowing strips!)
            Material cyanAccentMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            cyanAccentMat.color = new Color(0.10f, 0.85f, 1.0f);
            if (cyanAccentMat.HasProperty("_BaseColor")) cyanAccentMat.SetColor("_BaseColor", new Color(0.10f, 0.85f, 1.0f));
            cyanAccentMat.EnableKeyword("_EMISSION");
            if (cyanAccentMat.HasProperty("_EmissionColor")) cyanAccentMat.SetColor("_EmissionColor", new Color(0.12f, 0.88f, 1.0f) * 1.6f);
            _omniParts.Add(MakeMeshPart(rifleRoot, "OMNI_CyanAccentL", boxBevel, new Vector3(0.175f, 0.026f, -0.0195f), new Vector3(0.092f, 0.0028f, 0.0024f), Vector3.zero, cyanAccentMat));
            _omniParts.Add(MakeMeshPart(rifleRoot, "OMNI_CyanAccentR", boxBevel, new Vector3(0.175f, 0.026f,  0.0140f), new Vector3(0.092f, 0.0028f, 0.0024f), Vector3.zero, cyanAccentMat));
            _omniParts.Add(MakeMeshPart(rifleRoot, "OMNI_AngledForegrip", boxBevel, new Vector3(0.185f, 0.002f, -0.0028f), new Vector3(0.048f, 0.013f, 0.016f), new Vector3(0f, 0f, -18f), polyMat));
            _omniParts.Add(MakeMeshPart(rifleRoot, "OMNI_BipodMount", boxBevel, new Vector3(0.228f, 0.004f, -0.0028f), new Vector3(0.026f, 0.012f, 0.024f), Vector3.zero, steelMat));
            _omniParts.Add(MakePart(rifleRoot, "OMNI_BipodL", PrimitiveType.Cylinder, new Vector3(0.256f, 0.004f, -0.0148f), new Vector3(0.0055f, 0.032f, 0.0055f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            _omniParts.Add(MakePart(rifleRoot, "OMNI_BipodR", PrimitiveType.Cylinder, new Vector3(0.256f, 0.004f,  0.0092f), new Vector3(0.0055f, 0.032f, 0.0055f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            // Keep null-safe reference while HK416's real sculpted mag animates on reload!
            _omniMagTransform = null;

            // 9. Vulcan M134 500-Round Minigun (6-barrel spinning rotor, heavy motor housing, chainsaw handle & olive drum!)
            _minigunParts.Add(MakePart(rifleRoot, "MGUN_Motor", PrimitiveType.Cylinder, new Vector3(0.048f, 0.010f, -0.0028f), new Vector3(0.078f, 0.095f, 0.078f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel));
            _minigunParts.Add(MakeMeshPart(rifleRoot, "MGUN_RearGrip", boxBevel, new Vector3(-0.072f, -0.016f, -0.0028f), new Vector3(0.032f, 0.068f, 0.024f), Vector3.zero, polyMat));
            _minigunParts.Add(MakeMeshPart(rifleRoot, "MGUN_TopHandle", boxBevel, new Vector3(0.065f, 0.076f, -0.0028f), new Vector3(0.125f, 0.014f, 0.020f), Vector3.zero, steelMat));
            _minigunParts.Add(MakeMeshPart(rifleRoot, "MGUN_HandlePostA", boxBevel, new Vector3(0.008f, 0.056f, -0.0028f), new Vector3(0.016f, 0.036f, 0.016f), Vector3.zero, steelMat));
            _minigunParts.Add(MakeMeshPart(rifleRoot, "MGUN_HandlePostB", boxBevel, new Vector3(0.120f, 0.056f, -0.0028f), new Vector3(0.016f, 0.036f, 0.016f), Vector3.zero, steelMat));
            GameObject mgDrum = MakePart(rifleRoot, "MGUN_AmmoDrum", PrimitiveType.Cylinder, new Vector3(0.062f, -0.072f, -0.0028f), new Vector3(0.105f, 0.056f, 0.105f), Vector3.zero, Palette.WeaponOlive);
            mgDrum.GetComponent<Renderer>().sharedMaterial = oliveMat;
            _minigunParts.Add(mgDrum);
            _minigunDrumTransform = mgDrum.transform;
            _minigunDrumRestPos = mgDrum.transform.localPosition;

            GameObject rotor = new GameObject("MGUN_BarrelRotor");
            rotor.transform.SetParent(rifleRoot, false);
            rotor.transform.localPosition = new Vector3(0.285f, 0.010f, -0.0028f);
            for (int bi = 0; bi < 6; bi++)
            {
                float ang = (bi / 6f) * Mathf.PI * 2f;
                Vector3 boff = new Vector3(0f, Mathf.Sin(ang) * 0.026f, Mathf.Cos(ang) * 0.026f);
                GameObject br = MakePart(rotor.transform, $"MGUN_B{bi}", PrimitiveType.Cylinder, boff, new Vector3(0.011f, 0.165f, 0.011f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel);
                br.SetActive(true);
            }
            GameObject clampA = MakePart(rotor.transform, "MGUN_ClampA", PrimitiveType.Cylinder, new Vector3(-0.04f, 0f, 0f), new Vector3(0.070f, 0.010f, 0.070f), new Vector3(0f, 0f, 90f), Palette.Shadow);
            clampA.SetActive(true);
            GameObject clampB = MakePart(rotor.transform, "MGUN_ClampB", PrimitiveType.Cylinder, new Vector3(0.09f, 0f, 0f), new Vector3(0.070f, 0.010f, 0.070f), new Vector3(0f, 0f, 90f), Palette.Shadow);
            clampB.SetActive(true);
            GameObject clampC = MakePart(rotor.transform, "MGUN_ClampC", PrimitiveType.Cylinder, new Vector3(0.155f, 0f, 0f), new Vector3(0.068f, 0.010f, 0.068f), new Vector3(0f, 0f, 90f), Palette.Shadow);
            clampC.SetActive(true);
            rotor.SetActive(false);
            _minigunParts.Add(rotor);
            _minigunBarrelRotor = rotor.transform;

            // 10. PULSAR LASER-X (100% UNIQUE Sci-Fi Railgun Energy Rifle — HK416 HIDDEN!
            //     Sleek ceramic-white & graphite bullpup frame, open twin magnetic rails, glowing cyan plasma core,
            //     5 accelerator ring coils, radiator fins, detachable cyan energy cell, crisp digital holo-frame!)
            Material whiteCeramicMat = ProceduralPbrTextures.CreatePbrMaterial(PbrSurfaceKind.PolymerGrip, new Vector2(2f, 2f), new Color(0.84f, 0.88f, 0.92f), 0.25f, 0.62f, 0.8f);
            Material slateGraphiteMat = ProceduralPbrTextures.CreatePbrMaterial(PbrSurfaceKind.GunMetal, new Vector2(2f, 2f), new Color(0.16f, 0.20f, 0.25f), 0.72f, 0.56f, 1.0f);
            Material plasmaMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            plasmaMat.color = new Color(0.08f, 0.92f, 1.0f);
            if (plasmaMat.HasProperty("_BaseColor")) plasmaMat.SetColor("_BaseColor", new Color(0.08f, 0.92f, 1.0f));
            plasmaMat.EnableKeyword("_EMISSION");
            if (plasmaMat.HasProperty("_EmissionColor")) plasmaMat.SetColor("_EmissionColor", new Color(0.10f, 0.92f, 1.0f) * 2.5f);

            // Angular bullpup white ceramic body + dark slate core spine + rear cheek stock
            _laserParts.Add(MakeMeshPart(rifleRoot, "LASER_BodySpine", boxBevel, new Vector3(0.035f, 0.024f, -0.0028f), new Vector3(0.245f, 0.052f, 0.038f), Vector3.zero, slateGraphiteMat));
            _laserParts.Add(MakeMeshPart(rifleRoot, "LASER_TopShell", boxBevel, new Vector3(0.015f, 0.048f, -0.0028f), new Vector3(0.215f, 0.022f, 0.034f), Vector3.zero, whiteCeramicMat));
            _laserParts.Add(MakeMeshPart(rifleRoot, "LASER_CheekStock", stockMesh, new Vector3(-0.082f, 0.018f, -0.0028f), new Vector3(0.72f, 0.96f, 1.15f), new Vector3(0f, 0f, 3f), whiteCeramicMat));
            _laserParts.Add(MakeMeshPart(rifleRoot, "LASER_ButtPad", boxBevel, new Vector3(-0.200f, 0.004f, -0.0028f), new Vector3(0.014f, 0.068f, 0.032f), Vector3.zero, slateGraphiteMat));
            _laserParts.Add(MakeMeshPart(rifleRoot, "LASER_Grip", boxBevel, new Vector3(0.018f, -0.028f, -0.0028f), new Vector3(0.028f, 0.062f, 0.024f), new Vector3(0f, 0f, 20f), slateGraphiteMat));
            _laserParts.Add(MakeMeshPart(rifleRoot, "LASER_ThumbGuard", boxBevel, new Vector3(-0.036f, -0.036f, -0.0028f), new Vector3(0.115f, 0.014f, 0.018f), Vector3.zero, whiteCeramicMat));
            _laserParts.Add(MakeMeshPart(rifleRoot, "LASER_FrontShroudL", boxBevel, new Vector3(0.180f, 0.028f, -0.022f), new Vector3(0.125f, 0.038f, 0.009f), Vector3.zero, whiteCeramicMat));
            _laserParts.Add(MakeMeshPart(rifleRoot, "LASER_FrontShroudR", boxBevel, new Vector3(0.180f, 0.028f,  0.016f), new Vector3(0.125f, 0.038f, 0.009f), Vector3.zero, whiteCeramicMat));
            // Open twin magnetic railgun blades + exposed glowing cyan plasma core rod + 5 floating coils!
            _laserParts.Add(MakeMeshPart(rifleRoot, "LASER_RailTop", boxBevel, new Vector3(0.320f, 0.046f, -0.0028f), new Vector3(0.240f, 0.012f, 0.020f), Vector3.zero, slateGraphiteMat));
            _laserParts.Add(MakeMeshPart(rifleRoot, "LASER_RailBot", boxBevel, new Vector3(0.320f, 0.004f, -0.0028f), new Vector3(0.240f, 0.012f, 0.020f), Vector3.zero, slateGraphiteMat));
            GameObject pCore = MakePart(rifleRoot, "LASER_PlasmaCore", PrimitiveType.Cylinder, new Vector3(0.305f, 0.025f, -0.0028f), new Vector3(0.013f, 0.140f, 0.013f), new Vector3(0f, 0f, 90f), new Color(0.10f, 0.94f, 1.0f), true);
            _laserParts.Add(pCore);
            for (int lc = 0; lc < 5; lc++)
                _laserParts.Add(MakeMeshPart(rifleRoot, $"LASER_Coil{lc}", ringMesh, new Vector3(0.220f + lc * 0.046f, 0.025f, -0.0028f), new Vector3(1.45f, 1.45f, 1.45f), new Vector3(0f, 90f, 0f), plasmaMat));
            // Detachable glowing cyan energy capacitor drum (animates on reload!)
            GameObject laserCell = MakePart(rifleRoot, "LASER_EnergyCell", PrimitiveType.Cylinder, new Vector3(-0.048f, -0.022f, -0.0028f), new Vector3(0.036f, 0.038f, 0.036f), Vector3.zero, new Color(0.08f, 0.92f, 1.0f), true);
            _laserParts.Add(laserCell);
            _laserCellTransform = laserCell.transform;
            _laserCellRestPos = laserCell.transform.localPosition;
            // Side glowing charge level vents
            for (int v = 0; v < 3; v++)
            {
                _laserParts.Add(MakeMeshPart(rifleRoot, $"LASER_VentL{v}", boxBevel, new Vector3(0.055f + v * 0.028f, 0.026f, -0.0225f), new Vector3(0.016f, 0.012f, 0.004f), Vector3.zero, plasmaMat));
                _laserParts.Add(MakeMeshPart(rifleRoot, $"LASER_VentR{v}", boxBevel, new Vector3(0.055f + v * 0.028f, 0.026f,  0.0170f), new Vector3(0.016f, 0.012f, 0.004f), Vector3.zero, plasmaMat));
            }
            // Digital floating holo optic frame
            _laserParts.Add(MakeMeshPart(rifleRoot, "LASER_OpticDeck", boxBevel, new Vector3(0.050f, 0.064f, -0.0028f), new Vector3(0.088f, 0.010f, 0.026f), Vector3.zero, slateGraphiteMat));
            _laserParts.Add(MakeMeshPart(rifleRoot, "LASER_OpticFrame", holoArch, new Vector3(0.050f, 0.070f, -0.0028f), Vector3.one * 1.18f, Vector3.zero, whiteCeramicMat));
            _laserParts.Add(MakePart(rifleRoot, "LASER_HoloDot", PrimitiveType.Sphere, new Vector3(0.050f, 0.082f, -0.0028f), new Vector3(0.0042f, 0.0042f, 0.0042f), Vector3.zero, new Color(0.10f, 0.98f, 1.0f), true));

            // 11. TITAN .50 CAL (100% UNIQUE Massive Barrett M82A1 Anti-Materiel Rifle — HK416 HIDDEN!
            //     Long flat-top stamped steel receiver, thick cheek stock + monopod, side carry handle,
            //     wide angled 10-rd .50 BMG box mag, vented barrel sleeve, huge arrowhead muzzle brake, oversized scope!)
            Material barrettSteelMat = ProceduralPbrTextures.CreatePbrMaterial(PbrSurfaceKind.GunMetal, new Vector2(3f, 2f), new Color(0.24f, 0.25f, 0.27f), 0.78f, 0.50f, 1.0f);
            Material barrettTanMat = ProceduralPbrTextures.CreatePbrMaterial(PbrSurfaceKind.PolymerGrip, new Vector2(2f, 2f), new Color(0.46f, 0.39f, 0.27f), 0.14f, 0.34f, 1.1f);
            _barrettParts.Add(MakeMeshPart(rifleRoot, "B50_UpperRec", boxBevel, new Vector3(0.068f, 0.030f, -0.0028f), new Vector3(0.320f, 0.044f, 0.044f), Vector3.zero, barrettSteelMat));
            _barrettParts.Add(MakeMeshPart(rifleRoot, "B50_LowerRec", boxBevel, new Vector3(0.045f, 0.000f, -0.0028f), new Vector3(0.275f, 0.028f, 0.040f), Vector3.zero, barrettTanMat));
            _barrettParts.Add(MakeMeshPart(rifleRoot, "B50_StockBody", boxBevel, new Vector3(-0.145f, 0.016f, -0.0028f), new Vector3(0.145f, 0.056f, 0.042f), Vector3.zero, barrettTanMat));
            _barrettParts.Add(MakeMeshPart(rifleRoot, "B50_CheekPad", boxBevel, new Vector3(-0.145f, 0.048f, -0.0028f), new Vector3(0.115f, 0.014f, 0.036f), Vector3.zero, polyMat));
            _barrettParts.Add(MakeMeshPart(rifleRoot, "B50_ButtPad", boxBevel, new Vector3(-0.220f, 0.008f, -0.0028f), new Vector3(0.018f, 0.078f, 0.040f), Vector3.zero, polyMat));
            _barrettParts.Add(MakeMeshPart(rifleRoot, "B50_RearGrip", boxBevel, new Vector3(-0.045f, -0.032f, -0.0028f), new Vector3(0.030f, 0.064f, 0.026f), new Vector3(0f, 0f, 18f), polyMat));
            _barrettParts.Add(MakePart(rifleRoot, "B50_Monopod", PrimitiveType.Cylinder, new Vector3(-0.195f, -0.036f, -0.0028f), new Vector3(0.011f, 0.024f, 0.011f), Vector3.zero, Palette.Shadow));
            // Wide detachable 10-round .50 BMG box magazine (animates on reload!)
            GameObject bMag = MakeMeshPart(rifleRoot, "B50_BoxMag", boxBevel, new Vector3(0.095f, -0.046f, -0.0028f), new Vector3(0.082f, 0.082f, 0.032f), new Vector3(0f, 0f, -6f), barrettSteelMat);
            _barrettParts.Add(bMag);
            _barrettMagTransform = bMag.transform;
            _barrettMagRestPos = bMag.transform.localPosition;
            // Side carry handle + long ventilated shroud + massive fluted .50 barrel + huge flat wedge muzzle brake
            _barrettParts.Add(MakeMeshPart(rifleRoot, "B50_CarryBar", boxBevel, new Vector3(0.185f, 0.056f, 0.030f), new Vector3(0.088f, 0.012f, 0.014f), Vector3.zero, polyMat));
            _barrettParts.Add(MakeMeshPart(rifleRoot, "B50_CarryArmA", boxBevel, new Vector3(0.150f, 0.040f, 0.026f), new Vector3(0.010f, 0.028f, 0.016f), Vector3.zero, barrettSteelMat));
            _barrettParts.Add(MakeMeshPart(rifleRoot, "B50_CarryArmB", boxBevel, new Vector3(0.220f, 0.040f, 0.026f), new Vector3(0.010f, 0.028f, 0.016f), Vector3.zero, barrettSteelMat));
            _barrettParts.Add(MakeMeshPart(rifleRoot, "B50_Shroud", boxBevel, new Vector3(0.285f, 0.030f, -0.0028f), new Vector3(0.165f, 0.038f, 0.038f), Vector3.zero, barrettSteelMat));
            _barrettParts.Add(MakePart(rifleRoot, "B50_HeavyBarrel", PrimitiveType.Cylinder, new Vector3(0.455f, 0.030f, -0.0028f), new Vector3(0.024f, 0.165f, 0.024f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel));
            for (int br = 0; br < 4; br++)
                _barrettParts.Add(MakePart(rifleRoot, $"B50_Flute{br}", PrimitiveType.Cylinder, new Vector3(0.390f + br * 0.048f, 0.030f, -0.0028f), new Vector3(0.027f, 0.006f, 0.027f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            // Iconic huge rectangular dual-baffle arrowhead Barrett M82 brake!
            _barrettParts.Add(MakeMeshPart(rifleRoot, "B50_BoxBrake", boxBevel, new Vector3(0.625f, 0.030f, -0.0028f), new Vector3(0.088f, 0.036f, 0.062f), Vector3.zero, barrettSteelMat));
            _barrettParts.Add(MakeMeshPart(rifleRoot, "B50_BrakeSlitA", boxBevel, new Vector3(0.610f, 0.030f, -0.0028f), new Vector3(0.016f, 0.026f, 0.066f), Vector3.zero, polyMat));
            _barrettParts.Add(MakeMeshPart(rifleRoot, "B50_BrakeSlitB", boxBevel, new Vector3(0.642f, 0.030f, -0.0028f), new Vector3(0.016f, 0.026f, 0.066f), Vector3.zero, polyMat));
            // Full-length Picatinny rail + oversized tactical sniper scope w/ sunshade & gold lens
            _barrettParts.Add(MakeMeshPart(rifleRoot, "B50_ScopeRail", boxBevel, new Vector3(0.068f, 0.056f, -0.0028f), new Vector3(0.240f, 0.009f, 0.022f), Vector3.zero, polyMat));
            _barrettParts.Add(MakeMeshPart(rifleRoot, "B50_RingA", boxBevel, new Vector3(0.008f, 0.070f, -0.0028f), new Vector3(0.018f, 0.028f, 0.028f), Vector3.zero, bronzeMat));
            _barrettParts.Add(MakeMeshPart(rifleRoot, "B50_RingB", boxBevel, new Vector3(0.098f, 0.070f, -0.0028f), new Vector3(0.018f, 0.028f, 0.028f), Vector3.zero, bronzeMat));
            _barrettParts.Add(MakePart(rifleRoot, "B50_ScopeTube", PrimitiveType.Cylinder, new Vector3(0.052f, 0.084f, -0.0028f), new Vector3(0.024f, 0.105f, 0.024f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            _barrettParts.Add(MakePart(rifleRoot, "B50_ScopeBell", PrimitiveType.Cylinder, new Vector3(0.160f, 0.084f, -0.0028f), new Vector3(0.033f, 0.042f, 0.033f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel));
            _barrettParts.Add(MakePart(rifleRoot, "B50_ScopeOcular", PrimitiveType.Cylinder, new Vector3(-0.052f, 0.084f, -0.0028f), new Vector3(0.027f, 0.024f, 0.027f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel));
            _barrettParts.Add(MakePart(rifleRoot, "B50_LensBack", PrimitiveType.Cylinder, new Vector3(-0.076f, 0.084f, -0.0028f), new Vector3(0.022f, 0.003f, 0.022f), new Vector3(0f, 0f, 90f), new Color(0.95f, 0.72f, 0.22f), true));
            _barrettParts.Add(MakePart(rifleRoot, "B50_TurretTop", PrimitiveType.Cylinder, new Vector3(0.052f, 0.102f, -0.0028f), new Vector3(0.017f, 0.012f, 0.017f), Vector3.zero, Palette.WeaponGold));
            _barrettParts.Add(MakePart(rifleRoot, "B50_TurretSide", PrimitiveType.Cylinder, new Vector3(0.052f, 0.084f, 0.018f), new Vector3(0.015f, 0.009f, 0.015f), new Vector3(90f, 0f, 0f), Palette.WeaponGold));
            // Heavy folding front bipod legs
            _barrettParts.Add(MakeMeshPart(rifleRoot, "B50_BipodMount", boxBevel, new Vector3(0.320f, 0.002f, -0.0028f), new Vector3(0.036f, 0.018f, 0.034f), Vector3.zero, barrettSteelMat));
            _barrettParts.Add(MakePart(rifleRoot, "B50_BipodL", PrimitiveType.Cylinder, new Vector3(0.380f, -0.004f, -0.022f), new Vector3(0.009f, 0.068f, 0.009f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            _barrettParts.Add(MakePart(rifleRoot, "B50_BipodR", PrimitiveType.Cylinder, new Vector3(0.380f, -0.004f,  0.016f), new Vector3(0.009f, 0.068f, 0.009f), new Vector3(0f, 0f, 90f), Palette.Shadow));
        }

        private void BuildPistolVariants(Transform pistolRoot)
        {
            Material goldMat = ProceduralPbrTextures.CreatePbrMaterial(PbrSurfaceKind.BrushedGold, new Vector2(1f, 1f), Palette.WeaponGold, 0.88f, 0.68f, 0.8f);
            Material polyMat = ProceduralPbrTextures.CreatePbrMaterial(PbrSurfaceKind.PolymerGrip, new Vector2(2f, 2f), Palette.Shadow, 0.18f, 0.36f, 1.2f);
            Mesh boxBevel = ProceduralMeshFactory.GetChamferedBox();

            // Pure Nokobot M1911 sculpted frame already includes an integral front sight blade (no floating sphere).
            _deagleParts.Add(MakeMeshPart(pistolRoot, "Deagle_HeavyBarrel", boxBevel, new Vector3(0f, 0.086f, 0.148f), new Vector3(0.021f, 0.028f, 0.122f), Vector3.zero, goldMat));
            _deagleParts.Add(MakeMeshPart(pistolRoot, "Deagle_Rib", boxBevel, new Vector3(0f, 0.109f, 0.092f), new Vector3(0.015f, 0.010f, 0.184f), Vector3.zero, polyMat));
            _deagleParts.Add(MakeMeshPart(pistolRoot, "Deagle_GripL", boxBevel, new Vector3(-0.0115f, 0.024f, -0.014f), new Vector3(0.005f, 0.060f, 0.032f), new Vector3(14f, 0f, 0f), polyMat));
            _deagleParts.Add(MakeMeshPart(pistolRoot, "Deagle_GripR", boxBevel, new Vector3(0.0115f, 0.024f, -0.014f), new Vector3(0.005f, 0.060f, 0.032f), new Vector3(14f, 0f, 0f), polyMat));
            _deagleParts.Add(MakePart(pistolRoot, "Deagle_FrontDot", PrimitiveType.Sphere, new Vector3(0f, 0.115f, 0.178f), new Vector3(0.0040f, 0.0040f, 0.0040f), Vector3.zero, Palette.Accent, true));

            // G18C Auto Machine Pistol (Sleek boxy polymer slide, extended 24-rd mag & glowing red-dot rear plate)
            _g18cParts.Add(MakeMeshPart(pistolRoot, "G18C_BoxSlide", boxBevel, new Vector3(0f, 0.094f, 0.088f), new Vector3(0.024f, 0.024f, 0.178f), Vector3.zero, polyMat));
            _g18cParts.Add(MakeMeshPart(pistolRoot, "G18C_Rail", boxBevel, new Vector3(0f, 0.074f, 0.148f), new Vector3(0.020f, 0.012f, 0.056f), Vector3.zero, polyMat));
            _g18cParts.Add(MakeMeshPart(pistolRoot, "G18C_ExtMag", boxBevel, new Vector3(0f, -0.036f, -0.026f), new Vector3(0.018f, 0.078f, 0.026f), new Vector3(14f, 0f, 0f), polyMat));
            _g18cParts.Add(MakePart(pistolRoot, "G18C_FrontDot", PrimitiveType.Sphere, new Vector3(0f, 0.112f, 0.172f), new Vector3(0.0042f, 0.0042f, 0.0042f), Vector3.zero, Palette.HealthGreen, true));
            _g18cParts.Add(MakePart(pistolRoot, "G18C_Selector", PrimitiveType.Cylinder, new Vector3(-0.013f, 0.094f, 0.005f), new Vector3(0.006f, 0.0025f, 0.006f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel, false));
        }

        private void ApplyWeaponVisualVariant(int slot, string weaponId)
        {
            if (_viewmodels[slot] == null) return;

            if (slot == 0)
            {
                foreach (var go in _hkParts) if (go != null) go.SetActive(weaponId == "hk416");
                foreach (var go in _akParts) if (go != null) go.SetActive(weaponId == "ak_heavy");
                foreach (var go in _smgParts) if (go != null) go.SetActive(weaponId == "smg_mp");
                foreach (var go in _awpParts) if (go != null) go.SetActive(weaponId == "awp_sniper");
                foreach (var go in _shotgunParts) if (go != null) go.SetActive(weaponId == "shotgun_m870");
                foreach (var go in _augParts) if (go != null) go.SetActive(weaponId == "aug_bullpup");
                foreach (var go in _nf8Parts) if (go != null) go.SetActive(weaponId == "nf8_tactical");
                foreach (var go in _m249Parts) if (go != null) go.SetActive(weaponId == "m249_lmg");
                foreach (var go in _omniParts) if (go != null) go.SetActive(weaponId == "hybrid_sniper_ar");
                foreach (var go in _minigunParts) if (go != null) go.SetActive(weaponId == "minigun_500");
                foreach (var go in _laserParts) if (go != null) go.SetActive(weaponId == "plasma_laser_x");
                foreach (var go in _barrettParts) if (go != null) go.SetActive(weaponId == "barrett_m82_50");

                Vector3 sc = _rifleBaseScale;
                if (weaponId == "smg_mp") sc = new Vector3(_rifleBaseScale.x * 0.78f, _rifleBaseScale.y * 0.96f, _rifleBaseScale.z);
                else if (weaponId == "awp_sniper") sc = new Vector3(_rifleBaseScale.x * 1.15f, _rifleBaseScale.y * 1.05f, _rifleBaseScale.z);
                else if (weaponId == "shotgun_m870") sc = new Vector3(_rifleBaseScale.x * 1.02f, _rifleBaseScale.y * 1.10f, _rifleBaseScale.z * 1.15f);
                else if (weaponId == "m249_lmg") sc = new Vector3(_rifleBaseScale.x * 1.04f, _rifleBaseScale.y * 1.08f, _rifleBaseScale.z * 1.10f);
                _viewmodels[0].transform.localScale = sc;

                // Per-weapon sight, muzzle, eject, and ergonomic hand grip calibration!
                if (_sightAnchors[0] != null)
                {
                    _sightAnchors[0].localPosition = weaponId switch
                    {
                        "awp_sniper" => new Vector3(0.040f, 0.072f, -0.0028f),
                        "ak_heavy" => new Vector3(0.028f, 0.055f, -0.0028f),
                        "smg_mp" => new Vector3(0.035f, 0.065f, -0.0028f),
                        "shotgun_m870" => new Vector3(-0.020f, 0.050f, -0.0028f),
                        "aug_bullpup" => new Vector3(0.065f, 0.055f, -0.0028f),
                        "nf8_tactical" => new Vector3(0.045f, 0.068f, -0.0028f),
                        "m249_lmg" => new Vector3(0.018f, 0.079f, -0.0028f),
                        "hybrid_sniper_ar" => new Vector3(0.042f, 0.074f, -0.0028f),
                        "minigun_500" => new Vector3(0.065f, 0.076f, -0.0028f),
                        "plasma_laser_x" => new Vector3(0.050f, 0.082f, -0.0028f),
                        "barrett_m82_50" => new Vector3(0.052f, 0.084f, -0.0028f),
                        _ => new Vector3(0.030f, 0.066f, -0.0028f) // HK416 Holo reticle exact center
                    };
                }
                if (_hkBaseMag != null)
                    _hkBaseMag.gameObject.SetActive(weaponId == "hk416" || weaponId == "hybrid_sniper_ar" || weaponId == "smg_mp");
                if (_muzzleAnchors[0] != null)
                {
                    _muzzleAnchors[0].localPosition = weaponId switch
                    {
                        "awp_sniper" => new Vector3(0.49f, 0.024f, -0.0028f),
                        "shotgun_m870" => new Vector3(0.42f, 0.034f, -0.0028f),
                        "smg_mp" => new Vector3(0.39f, 0.024f, -0.0028f),
                        "aug_bullpup" => new Vector3(0.34f, 0.028f, -0.0028f),
                        "nf8_tactical" => new Vector3(0.365f, 0.044f, -0.0028f),
                        "m249_lmg" => new Vector3(0.46f, 0.028f, -0.0028f),
                        "hybrid_sniper_ar" => new Vector3(0.495f, 0.024f, -0.0028f),
                        "minigun_500" => new Vector3(0.46f, 0.010f, -0.0028f),
                        "plasma_laser_x" => new Vector3(0.455f, 0.025f, -0.0028f),
                        "barrett_m82_50" => new Vector3(0.668f, 0.030f, -0.0028f),
                        _ => new Vector3(0.32f, 0.024f, -0.0028f)
                    };
                }
                if (_rightGrips[0] != null && _leftGrips[0] != null)
                {
                    if (weaponId == "shotgun_m870")
                    {
                        _rightGrips[0].localPosition = new Vector3(0.015f, -0.074f, 0.040f);
                        _leftGrips[0].localPosition = new Vector3(-0.012f, -0.060f, 0.295f);
                    }
                    else if (weaponId == "smg_mp")
                    {
                        _rightGrips[0].localPosition = new Vector3(0.015f, -0.072f, 0.044f);
                        _leftGrips[0].localPosition = new Vector3(-0.012f, -0.068f, 0.235f);
                    }
                    else if (weaponId == "awp_sniper")
                    {
                        _rightGrips[0].localPosition = new Vector3(0.015f, -0.072f, 0.040f);
                        _leftGrips[0].localPosition = new Vector3(-0.012f, -0.066f, 0.285f);
                    }
                    else if (weaponId == "aug_bullpup")
                    {
                        _rightGrips[0].localPosition = new Vector3(0.015f, -0.068f, 0.095f);
                        _leftGrips[0].localPosition = new Vector3(-0.008f, -0.074f, 0.235f);
                    }
                    else if (weaponId == "m249_lmg")
                    {
                        _rightGrips[0].localPosition = new Vector3(0.016f, -0.076f, 0.036f);
                        _leftGrips[0].localPosition = new Vector3(-0.018f, -0.064f, 0.270f);
                    }
                    else
                    {
                        _rightGrips[0].localPosition = new Vector3(0.015f, -0.072f, 0.044f);
                        _leftGrips[0].localPosition = new Vector3(-0.012f, -0.066f, 0.275f);
                    }
                    RefreshHandsRigTargets();
                }

                Color tint = weaponId switch
                {
                    "smg_mp" => new Color(0.76f, 0.80f, 0.86f),
                    _ => Palette.TextLight
                };
                TintBaseWeapon(_viewmodels[0], tint, weaponId == "hk416" || weaponId == "hybrid_sniper_ar");
                bool showBaseHkMesh = weaponId == "hk416" || weaponId == "smg_mp" || weaponId == "hybrid_sniper_ar";
                SetBaseWeaponRenderersVisible(_viewmodels[0], showBaseHkMesh);
            }
            else if (slot == 1)
            {
                foreach (var go in _m1911Parts) if (go != null) go.SetActive(weaponId == "m1911");
                foreach (var go in _deagleParts) if (go != null) go.SetActive(weaponId == "deagle_gold");
                foreach (var go in _g18cParts) if (go != null) go.SetActive(weaponId == "glock18_auto");
                _viewmodels[1].transform.localScale = weaponId == "deagle_gold" ? _pistolBaseScale * 1.16f : (weaponId == "glock18_auto" ? _pistolBaseScale * 1.08f : _pistolBaseScale * 1.05f);
                if (_sightAnchors[1] != null)
                    _sightAnchors[1].localPosition = weaponId == "deagle_gold" ? new Vector3(0f, 0.138f, 0.02f) : (weaponId == "glock18_auto" ? new Vector3(0f, 0.134f, 0.02f) : new Vector3(0f, 0.130f, 0.02f));
                Color pTint = weaponId == "deagle_gold" ? Palette.WeaponGold : (weaponId == "glock18_auto" ? new Color(0.45f, 0.48f, 0.54f) : Palette.TextLight);
                TintBaseWeapon(_viewmodels[1], pTint, weaponId == "m1911");
            }
        }

        private static GameObject MakePart(Transform parent, string name, PrimitiveType shape, Vector3 localPos, Vector3 localScale, Vector3 localEuler, Color color, bool emissive = false)
        {
            GameObject go = GameObject.CreatePrimitive(shape);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                mat.color = color;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", emissive ? 0.1f : 0.65f);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", emissive ? 0.9f : 0.55f);
                if (emissive)
                {
                    mat.EnableKeyword("_EMISSION");
                    if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", color * 2.2f);
                }
                r.sharedMaterial = mat;
            }
            go.SetActive(false);
            return go;
        }

        private static GameObject MakeMeshPart(Transform parent, string name, Mesh customMesh, Vector3 localPos, Vector3 localScale, Vector3 localEuler, Material sharedMat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = customMesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = sharedMat;
            go.SetActive(false);
            return go;
        }

        private static void SetBaseWeaponRenderersVisible(GameObject root, bool visible)
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || IsVariantPartName(r.name))
                    continue;
                r.enabled = visible;
            }
        }

        private static void TintBaseWeapon(GameObject root, Color tint, bool resetToOriginal)
        {
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || IsVariantPartName(r.name))
                    continue;
                if (resetToOriginal)
                {
                    r.SetPropertyBlock(null);
                }
                else
                {
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor("_BaseColor", tint);
                    mpb.SetColor("_Color", tint);
                    r.SetPropertyBlock(mpb);
                }
            }
        }

        private void OnDestroy()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.SkinChanged -= ApplyActiveSkin;
                GameLoop.Instance.PlayerSkinChanged -= ApplyActivePlayerSkin;
            }
        }

        public void ApplyActivePlayerSkin(string skinId)
        {
            if (_handsRig == null) return;
            PlayerSkinDef sk = PlayerSkinCatalog.GetSkin(string.IsNullOrEmpty(skinId) ? "swat_default" : skinId);
            foreach (Renderer r in _handsRig.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                if (!_handOrigMats.ContainsKey(r))
                    _handOrigMats[r] = r.sharedMaterials;
                if (sk.id == "swat_default")
                {
                    r.sharedMaterials = _handOrigMats[r];
                }
                else
                {
                    Material[] orig = _handOrigMats[r];
                    Material[] cloned = new Material[orig.Length];
                    for (int m = 0; m < orig.Length; m++)
                    {
                        Material src = orig[m];
                        // Preserve original fabric/leather textures on FPS sleeves & gloves while tinting with outfit colorway!
                        Material mat = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                        Color col = (m % 2 == 0) ? sk.suitColor : sk.accentColor;
                        if (sk.id == "gold_commander") col = new Color(0.84f, 0.68f, 0.28f); // brushed satin gold-black tactical glove
                        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
                        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", Mathf.Min(sk.metallic, 0.65f));
                        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", Mathf.Min(sk.smoothness, 0.58f));
                        if (sk.emissionColor.maxColorComponent > 0.01f)
                        {
                            mat.EnableKeyword("_EMISSION");
                            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", sk.emissionColor * 0.45f);
                        }
                        cloned[m] = mat;
                    }
                    r.sharedMaterials = cloned;
                }
            }
        }

        public void ApplyActiveSkin(string skinId)
        {
            if (string.IsNullOrEmpty(skinId)) skinId = "standard";
            WeaponSkinDef sk = WeaponSkinCatalog.GetSkin(skinId);
            _appliedSkinId = sk.id;
            _activeSkinTex = !string.IsNullOrEmpty(sk.texturePath) ? Resources.Load<Texture2D>(sk.texturePath) : null;

            for (int s = 0; s <= 1; s++)
            {
                GameObject root = _viewmodels[s];
                if (root == null) continue;
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    string n = r.name;
                    if (n.Contains("Glow") || n.Contains("Dot") || n.Contains("Reticle") || n.Contains("Flash") || n.Contains("Muzzle") || n.Contains("Rail")) continue;
                    if (!_skinOrigMats.ContainsKey(r))
                        _skinOrigMats[r] = r.sharedMaterials;

                    if (sk.id == "standard" || (_activeSkinTex == null && sk.tint == Color.white))
                    {
                        r.sharedMaterials = _skinOrigMats[r];
                    }
                    else
                    {
                        Material[] orig = _skinOrigMats[r];
                        Material[] cloned = new Material[orig.Length];
                        for (int m = 0; m < orig.Length; m++)
                        {
                            Material src = orig[m];
                            Shader sh = src != null ? src.shader : (Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                            Material mat = new Material(sh);
                            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", sk.tint);
                            if (mat.HasProperty("_Color")) mat.SetColor("_Color", sk.tint);
                            if (_activeSkinTex != null)
                            {
                                if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", _activeSkinTex); mat.SetTextureScale("_BaseMap", new Vector2(2f, 2f)); }
                                if (mat.HasProperty("_MainTex")) { mat.SetTexture("_MainTex", _activeSkinTex); mat.SetTextureScale("_MainTex", new Vector2(2f, 2f)); }
                            }
                            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", sk.metallic);
                            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", sk.smoothness);
                            if (sk.emissionColor.maxColorComponent > 0.01f)
                            {
                                mat.EnableKeyword("_EMISSION");
                                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", sk.emissionColor);
                            }
                            cloned[m] = mat;
                        }
                        r.sharedMaterials = cloned;
                    }
                }
            }
        }

        private static bool IsVariantPartName(string n)
        {
            return n.StartsWith("HK_") || n.StartsWith("AK_") || n.StartsWith("AK47_") || n == "Ak47" || n.StartsWith("SMG_") ||
                   n.StartsWith("AWP_") || n.StartsWith("Shotgun_") || n.StartsWith("AUG_") ||
                   n.StartsWith("NF8_") || n.StartsWith("M249_") || n.StartsWith("OMNI_") || n.StartsWith("MGUN_") || n.StartsWith("LASER_") || n.StartsWith("B50_") || n.StartsWith("G18C_") ||
                   n.StartsWith("Deagle_") || n.StartsWith("Pistol_");
        }

        private static Transform FindDeep(Transform parent, string name)
        {
            if (parent.name == name) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform res = FindDeep(parent.GetChild(i), name);
                if (res != null) return res;
            }
            return null;
        }

        private static void StripColliders(GameObject go)
        {
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
                Destroy(c);
        }
    }
}
