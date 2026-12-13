using System;
using System.Collections.Generic;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Manages the player's 3 CS-style weapon slots (Primary, Sidearm, Knife),
    /// gloved 3D FPS hand grips (FpsHandsRig), two-stage reload animation, dry-fire state, and hitscan combat.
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
        private float _recoilZ;
        private float _recoilPitchVis;
        private float _knifeSwing;
        private float _equipAnim;
        private float _bobTime;
        private float _strafeSway;
        private Vector3 _baseMountPos;
        private Light _muzzleLight;
        private PlayerFPSController _owner;
        private FpsHandsRig _handsRig;

        private readonly List<GameObject> _akParts = new List<GameObject>();
        private readonly List<GameObject> _smgParts = new List<GameObject>();
        private readonly List<GameObject> _awpParts = new List<GameObject>();
        private readonly List<GameObject> _shotgunParts = new List<GameObject>();
        private readonly List<GameObject> _deagleParts = new List<GameObject>();
        private Vector3 _rifleBaseScale = Vector3.one * 1.55f;
        private Vector3 _pistolBaseScale = Vector3.one * 1.5f;

        public event Action ArsenalChanged;
        public event Action<bool> HitConfirmed; // true = headshot
        public event Action OutOfAmmoAttempted;

        public void Initialize(PlayerFPSController owner, Transform mount, Camera cam, Transform eyeAnchor)
        {
            _owner = owner;
            weaponMount = mount;
            viewCamera = cam;
            _baseMountPos = weaponMount.localPosition;

            GameObject flashObj = new GameObject("MuzzleFlashLight");
            flashObj.transform.SetParent(weaponMount);
            flashObj.transform.localPosition = new Vector3(0.02f, 0.06f, 0.68f);
            _muzzleLight = flashObj.AddComponent<Light>();
            _muzzleLight.type = LightType.Point;
            _muzzleLight.color = Palette.MuzzleFlash;
            _muzzleLight.intensity = 0f;
            _muzzleLight.range = 6.5f;

            // Default starter loadout: HK416 Rifle + M1911 Sidearm + Combat Knife
            EquipWeaponConfig(WeaponConfig.CreateHK416(), false);
            EquipWeaponConfig(WeaponConfig.CreateM1911(), false);
            EquipWeaponConfig(WeaponConfig.CreateKnife(), false);

            BuildViewmodels();
            BuildFpsHands(eyeAnchor);
            ApplyWeaponVisualVariant(0, _slots[0]?.id ?? "hk416");
            ApplyWeaponVisualVariant(1, _slots[1]?.id ?? "m1911");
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
            GrenadeCount = 3;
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
            GrenadeCount = 2;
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
            GrenadeCount = Mathf.Max(GrenadeCount, 2);
            IsReloading = false;
            ArsenalChanged?.Invoke();
        }

        public bool TryThrowGrenade()
        {
            if (GrenadeCount <= 0 || Time.time < _nextGrenadeTime || _owner == null || _owner.IsDead || viewCamera == null)
                return false;
            GrenadeCount--;
            _nextGrenadeTime = Time.time + 0.65f;
            Vector3 origin = viewCamera.transform.position + viewCamera.transform.forward * 0.65f + viewCamera.transform.right * 0.16f - Vector3.up * 0.08f;
            Vector3 vel = viewCamera.transform.forward * 16.5f + Vector3.up * 4.4f;
            if (NetworkSessionService.IsOnlineActive && NetworkPlayerAvatar.LocalAvatar != null)
                NetworkPlayerAvatar.LocalAvatar.ThrowGrenadeServerRpc(origin, vel);
            else
                FragGrenade.SpawnAndThrow(origin, vel, _owner.Team, _owner.PlayerLabel, true);
            AudioManager.Instance?.PlayGrenadeThrow();
            _recoilZ -= 0.04f;
            ArsenalChanged?.Invoke();
            return true;
        }

        public void AddGrenades(int count)
        {
            GrenadeCount = Mathf.Clamp(GrenadeCount + count, 0, 4);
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
            _equipAnim = 1f;
            for (int i = 0; i < 3; i++)
                if (_viewmodels[i] != null) _viewmodels[i].SetActive(i == ActiveSlot);

            if (_handsRig != null)
            {
                float lWeight = ActiveSlot == 2 ? 0.15f : 1f;
                float rCurl = ActiveSlot == 2 ? 1.05f : (ActiveSlot == 1 ? 0.90f : 0.95f);
                float lCurl = ActiveSlot == 0 ? 0.92f : (ActiveSlot == 1 ? 0.76f : 0.72f);
                _handsRig.SetTargets(_rightGrips[ActiveSlot], _leftGrips[ActiveSlot], _magSockets[ActiveSlot], lWeight, rCurl, lCurl);
            }

            ArsenalChanged?.Invoke();
        }

        public void TickWeapon(float moveSpeedNorm, bool isGrounded, bool isCrouching, bool fireHeld, bool firePressed, bool altPressed, bool reloadPressed, float strafeInput = 0f, float landDip = 0f, float scopeBlend = 0f, bool hideViewmodelForScope = false)
        {
            if (ActiveWeapon == null) return;

            _equipAnim = Mathf.Max(0f, _equipAnim - Time.deltaTime * 4.5f);

            float adsSpreadMult = Mathf.Lerp(1f, 0.28f, scopeBlend);
            float targetSpread = ActiveWeapon.baseSpread * adsSpreadMult;
            if (isCrouching) targetSpread *= 0.65f;
            targetSpread += moveSpeedNorm * ActiveWeapon.moveSpread * adsSpreadMult;
            if (!isGrounded) targetSpread += 0.032f;
            DynamicSpread = Mathf.Lerp(DynamicSpread, targetSpread, Time.deltaTime * 12f);

            // Reloading
            if (IsReloading)
            {
                _reloadTimer -= Time.deltaTime;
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

            // Procedural viewmodel motion + equip raise + ADS alignment + reload tilt
            _recoilZ = Mathf.Lerp(_recoilZ, 0f, Time.deltaTime * 15f);
            _recoilPitchVis = Mathf.Lerp(_recoilPitchVis, 0f, Time.deltaTime * 13f);
            _knifeSwing = Mathf.Lerp(_knifeSwing, 0f, Time.deltaTime * 14f);
            if (_muzzleLight != null) _muzzleLight.intensity = Mathf.Lerp(_muzzleLight.intensity, 0f, Time.deltaTime * 28f);

            float swayScale = 1f - scopeBlend * 0.75f;
            _bobTime += Time.deltaTime * (moveSpeedNorm > 0.08f ? (isCrouching ? 6.2f : 9.2f) : 1.5f);
            float bobX = Mathf.Sin(_bobTime * 0.5f) * (moveSpeedNorm > 0.08f ? 0.018f * moveSpeedNorm : 0.002f) * swayScale;
            float bobY = (moveSpeedNorm > 0.08f ? (Mathf.Sin(_bobTime) * 0.012f + Mathf.Cos(_bobTime * 2f) * 0.003f) * moveSpeedNorm : Mathf.Sin(_bobTime) * 0.0025f) * swayScale;
            _strafeSway = Mathf.Lerp(_strafeSway, -strafeInput * 0.020f * swayScale, Time.deltaTime * 10f);

            float rProg = (IsReloading && ActiveWeapon.reloadDuration > 0.01f)
                ? Mathf.Clamp01(1f - (_reloadTimer / ActiveWeapon.reloadDuration))
                : 0f;
            float rArc = IsReloading ? Mathf.Sin(rProg * Mathf.PI) : 0f;
            float reloadDip = -0.09f * rArc;
            float equipDip = -0.11f * Ease.OutCubic(_equipAnim);
            float equipPitch = 16f * _equipAnim;
            float airOffset = isGrounded ? (landDip * 0.45f) : -0.018f;

            Vector3 adsPosOffset = ActiveSlot == 1
                ? new Vector3(-0.048f, 0.020f, -0.040f)
                : new Vector3(-0.026f, 0.012f, -0.032f);
            Vector3 curAdsPos = IsReloading || ActiveSlot == 2 ? Vector3.zero : adsPosOffset * scopeBlend;
            float adsYawPistol = (ActiveSlot == 1 && !IsReloading) ? 10.5f * scopeBlend : 0f;

            float runCant = (moveSpeedNorm > 0.35f && !IsReloading && !fireHeld && scopeBlend < 0.25f) ? -6.0f * moveSpeedNorm : 0f;
            float runYaw = (moveSpeedNorm > 0.35f && !IsReloading && !fireHeld && scopeBlend < 0.25f) ? -4.0f * moveSpeedNorm : 0f;

            weaponMount.localPosition = _baseMountPos + curAdsPos + new Vector3(bobX + _strafeSway, bobY + reloadDip + equipDip + airOffset, _recoilZ);
            weaponMount.localRotation = Quaternion.Euler(
                _recoilPitchVis + (rArc * 16f) + _knifeSwing + equipPitch + (moveSpeedNorm * 2.5f * swayScale),
                _knifeSwing * 0.4f - (rArc * 14f) + runYaw + adsYawPistol,
                (rArc * 22f) + runCant + (_strafeSway * 110f)
            );

            bool shouldShowModel = !hideViewmodelForScope;
            if (_viewmodels[ActiveSlot] != null && _viewmodels[ActiveSlot].activeSelf != shouldShowModel)
                _viewmodels[ActiveSlot].SetActive(shouldShowModel);
            if (_handsRig != null)
            {
                if (_handsRig.gameObject.activeSelf != shouldShowModel)
                    _handsRig.gameObject.SetActive(shouldShowModel);
                _handsRig.SetReloadState(IsReloading, rProg);
                _handsRig.SetLocomotion(moveSpeedNorm * swayScale, _bobTime);
            }
        }

        private void StartReload()
        {
            IsReloading = true;
            _reloadTimer = ActiveWeapon.reloadDuration;
            AudioManager.Instance?.PlayReload();
            ArsenalChanged?.Invoke();
        }

        private void CompleteReload()
        {
            IsReloading = false;
            int needed = ActiveWeapon.magSize - _magAmmo[ActiveSlot];
            int take = Mathf.Min(needed, _reserveAmmo[ActiveSlot]);
            _magAmmo[ActiveSlot] += take;
            _reserveAmmo[ActiveSlot] -= take;
            AudioManager.Instance?.PlayReload();
            ArsenalChanged?.Invoke();
        }

        private void FireGun()
        {
            WeaponConfig cfg = ActiveWeapon;
            _nextFireTime = Time.time + cfg.fireInterval;
            _magAmmo[ActiveSlot]--;
            GameLoop.Instance?.RecordShotFired();

            bool isShotgun = cfg.pellets > 1;
            float recoilMult = (_owner != null && _owner.IsScoped) ? 0.65f : 1f;
            float kickScale = isShotgun ? 1.18f : 1f;
            _recoilZ = -0.042f * recoilMult * kickScale;
            _recoilPitchVis = -3.2f * recoilMult * kickScale;
            DynamicSpread += (isShotgun ? 0.018f : 0.007f) * recoilMult;
            _owner?.ApplyRecoil(cfg.recoilPitch * recoilMult, UnityEngine.Random.Range(-cfg.recoilYaw, cfg.recoilYaw) * recoilMult);
            if (_muzzleLight != null) _muzzleLight.intensity = isShotgun ? 6.8f : 5.2f;

            Vector3 camOrigin = viewCamera.transform.position;
            Vector3 muzzlePos = camOrigin + viewCamera.transform.forward * 0.65f + viewCamera.transform.right * 0.18f - viewCamera.transform.up * 0.14f;
            Vector3 ejectPos = camOrigin + viewCamera.transform.forward * 0.36f + viewCamera.transform.right * 0.19f - viewCamera.transform.up * 0.12f;
            VfxPool.Instance?.SpawnMuzzleBurst(muzzlePos, viewCamera.transform.forward);
            VfxPool.Instance?.SpawnShellCasing(ejectPos, viewCamera.transform.right, viewCamera.transform.up, viewCamera.transform.forward, isShotgun);
            AudioManager.Instance?.PlayWeaponFire(cfg.kind, transform.position, true, cfg.audioPitch, cfg.audioVolume, cfg.id);

            string pName = _owner != null ? _owner.PlayerLabel : "YOU (SWAT)";
            TeamSide pTeam = _owner != null ? _owner.Team : TeamSide.Swat;

            int pelletCount = Mathf.Max(1, cfg.pellets);
            float effectiveSpread = DynamicSpread + cfg.pelletSpread;
            bool anyPelletHit = false;
            bool anyHeadshot = false;
            Vector3 firstEndPoint = camOrigin + viewCamera.transform.forward * cfg.range;

            for (int p = 0; p < pelletCount; p++)
            {
                Vector2 jitter = UnityEngine.Random.insideUnitCircle * effectiveSpread;
                Vector3 dir = (viewCamera.transform.forward + viewCamera.transform.right * jitter.x + viewCamera.transform.up * jitter.y).normalized;
                Vector3 endPoint = camOrigin + dir * cfg.range;

                bool rayHitEnv = Physics.Raycast(camOrigin, dir, out RaycastHit hit, cfg.range, hitMask, QueryTriggerInteraction.Ignore);
                Hitbox directHb = rayHitEnv ? hit.collider.GetComponent<Hitbox>() : null;

                if (directHb != null && directHb.IsValidEnemyTarget(pTeam))
                {
                    endPoint = hit.point;
                    int dmg = isShotgun ? ComputeShotgunPelletDamage(cfg.damage, hit.distance) : cfg.damage;
                    if (directHb.ApplyHit(dmg, cfg.headshotMultiplier, pName, pTeam, hit.point, hit.normal, dir, true, cfg.displayName))
                    {
                        anyPelletHit = true;
                        if (directHb.isHeadshot) anyHeadshot = true;
                    }
                    VfxPool.Instance?.SpawnImpact(hit.point, hit.normal, true);
                }
                else
                {
                    float maxCheckDist = rayHitEnv ? hit.distance + 0.25f : cfg.range;
                    float assistRadius = isShotgun ? 0.09f : 0.14f;
                    bool assistMatched = false;
                    if (Physics.SphereCast(camOrigin, assistRadius, dir, out RaycastHit assistHit, maxCheckDist, hitMask, QueryTriggerInteraction.Ignore))
                    {
                        Hitbox ahb = assistHit.collider.GetComponent<Hitbox>();
                        if (ahb != null && ahb.IsValidEnemyTarget(pTeam))
                        {
                            endPoint = assistHit.point;
                            int dmg = isShotgun ? ComputeShotgunPelletDamage(cfg.damage, assistHit.distance) : cfg.damage;
                            if (ahb.ApplyHit(dmg, cfg.headshotMultiplier, pName, pTeam, assistHit.point, assistHit.normal, dir, true, cfg.displayName))
                            {
                                anyPelletHit = true;
                                if (ahb.isHeadshot) anyHeadshot = true;
                            }
                            VfxPool.Instance?.SpawnImpact(assistHit.point, assistHit.normal, true);
                            assistMatched = true;
                        }
                    }
                    if (!assistMatched && rayHitEnv)
                    {
                        endPoint = hit.point;
                        VfxPool.Instance?.SpawnImpact(hit.point, hit.normal, false);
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
            WeaponConfig cfg = ActiveWeapon;
            _nextFireTime = Time.time + (heavy ? cfg.fireInterval * 1.4f : cfg.fireInterval);
            _knifeSwing = heavy ? 55f : 38f;
            AudioManager.Instance?.PlayKnifeStab(heavy, transform.position, true);
            GameLoop.Instance?.RecordShotFired();

            int dmg = heavy ? 95 : cfg.damage;
            Vector3 dir = viewCamera.transform.forward;
            if (Physics.Raycast(viewCamera.transform.position, dir, out RaycastHit hit, cfg.range, hitMask, QueryTriggerInteraction.Ignore))
            {
                Hitbox hb = hit.collider.GetComponent<Hitbox>();
                if (hb != null && hb.ownerPlayer == null)
                {
                    string pName = _owner != null ? _owner.PlayerLabel : "YOU (SWAT)";
                    TeamSide pTeam = _owner != null ? _owner.Team : TeamSide.Swat;
                    if (hb.ApplyHit(dmg, 1.5f, pName, pTeam, hit.point, hit.normal, dir, true))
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
            // Slot 0: Primary Rifle / AK-47 / SMG / AWP base
            if (riflePrefab != null)
            {
                GameObject r = Instantiate(riflePrefab, weaponMount);
                r.transform.localPosition = new Vector3(0.01f, -0.02f, 0.14f);
                r.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                r.transform.localScale = _rifleBaseScale;
                StripColliders(r);
                _viewmodels[0] = r;

                BuildPrimaryVariants(r.transform);

                _rightGrips[0] = MakeSocket(weaponMount, "HK_RightGrip", new Vector3(0.015f, -0.056f, 0.055f), new Vector3(26f, -15f, -84f));
                _leftGrips[0]  = MakeSocket(weaponMount, "HK_LeftGrip",  new Vector3(-0.024f, -0.060f, 0.275f), new Vector3(-8f, 64f, 148f));
                _magSockets[0] = MakeSocket(weaponMount, "HK_MagSocket", new Vector3(0.00f, -0.11f, 0.14f), new Vector3(0f, 45f, 145f));
            }

            // Slot 1: M1911 / Desert Eagle (sleek 3/4 CS-style angled pistol profile forward of hands)
            if (pistolPrefab != null)
            {
                GameObject p = Instantiate(pistolPrefab, weaponMount);
                p.transform.localPosition = new Vector3(0.052f, -0.028f, 0.255f);
                p.transform.localRotation = Quaternion.Euler(2f, -12f, 2f);
                p.transform.localScale = _pistolBaseScale * 1.12f;
                StripColliders(p);
                _viewmodels[1] = p;

                BuildPistolVariants(p.transform);

                _rightGrips[1] = MakeSocket(weaponMount, "M1911_RightGrip", new Vector3(0.048f, -0.072f, 0.195f), new Vector3(14f, -14f, -84f));
                _leftGrips[1]  = MakeSocket(weaponMount, "M1911_LeftGrip",  new Vector3(0.014f, -0.092f, 0.218f), new Vector3(-8f, 44f, 148f));
                _magSockets[1] = MakeSocket(weaponMount, "M1911_MagSocket", new Vector3(0.04f, -0.15f, 0.20f), new Vector3(0f, 35f, 140f));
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
            }
        }

        private void BuildFpsHands(Transform eyeAnchor)
        {
            if (fpsArmsPrefab == null || eyeAnchor == null) return;
            GameObject armsObj = Instantiate(fpsArmsPrefab, eyeAnchor);
            armsObj.name = "FpsArmsInstance";
            armsObj.transform.localPosition = new Vector3(0.01f, -1.84f, -0.04f);
            armsObj.transform.localRotation = Quaternion.identity;
            armsObj.transform.localScale = Vector3.one * 1.18f;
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
            // Measured HK416 local bounds: x=-0.16..0.30, y=-0.05..0.07, z=-0.02..0.01 (center z=-0.005).
            // 1. AK-47 sleek wood stock, handguard & curved banana mag
            _akParts.Add(MakePart(rifleRoot, "AK_WoodStock", PrimitiveType.Cube, new Vector3(-0.105f, -0.008f, -0.005f), new Vector3(0.110f, 0.036f, 0.018f), Vector3.zero, Palette.WoodStock));
            _akParts.Add(MakePart(rifleRoot, "AK_WoodGuard", PrimitiveType.Cube, new Vector3(0.155f, 0.008f, -0.005f), new Vector3(0.115f, 0.024f, 0.019f), Vector3.zero, Palette.WoodStock));
            _akParts.Add(MakePart(rifleRoot, "AK_BananaMag", PrimitiveType.Cube, new Vector3(0.068f, -0.058f, -0.005f), new Vector3(0.026f, 0.092f, 0.014f), new Vector3(0f, 0f, 18f), Palette.WeaponGold));

            // 2. Spectre Suppressed SMG suppressor
            _smgParts.Add(MakePart(rifleRoot, "SMG_Suppressor", PrimitiveType.Cylinder, new Vector3(0.335f, 0.016f, -0.005f), new Vector3(0.017f, 0.045f, 0.017f), new Vector3(0f, 0f, 90f), Palette.WeaponSuppressor));

            // 3. Phantom AWP extended bore barrel + sleek mounted Sniper Scope
            _awpParts.Add(MakePart(rifleRoot, "AWP_LongBarrel", PrimitiveType.Cylinder, new Vector3(0.360f, 0.016f, -0.005f), new Vector3(0.010f, 0.075f, 0.010f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel));
            _awpParts.Add(MakePart(rifleRoot, "AWP_ScopeTube", PrimitiveType.Cylinder, new Vector3(0.035f, 0.062f, -0.005f), new Vector3(0.016f, 0.065f, 0.016f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            _awpParts.Add(MakePart(rifleRoot, "AWP_ScopeRingA", PrimitiveType.Cube, new Vector3(0.000f, 0.048f, -0.005f), new Vector3(0.012f, 0.018f, 0.014f), Vector3.zero, Palette.WeaponOlive));
            _awpParts.Add(MakePart(rifleRoot, "AWP_ScopeRingB", PrimitiveType.Cube, new Vector3(0.070f, 0.048f, -0.005f), new Vector3(0.012f, 0.018f, 0.014f), Vector3.zero, Palette.WeaponOlive));

            // 4. M870 Tactical Pump-Action Shotgun (clean dedicated shotgun receiver, angled stock, twin tubes, ribbed cylinder pump, bolt, red 12g side-saddle)
            _shotgunParts.Add(MakePart(rifleRoot, "Shotgun_Receiver", PrimitiveType.Cube, new Vector3(0.015f, 0.018f, -0.005f), new Vector3(0.145f, 0.048f, 0.030f), Vector3.zero, Palette.WeaponDarkSteel));
            _shotgunParts.Add(MakePart(rifleRoot, "Shotgun_Bolt", PrimitiveType.Cube, new Vector3(0.025f, 0.024f, 0.010f), new Vector3(0.044f, 0.016f, 0.004f), Vector3.zero, Palette.TextMuted));
            _shotgunParts.Add(MakePart(rifleRoot, "Shotgun_Stock", PrimitiveType.Cube, new Vector3(-0.125f, -0.004f, -0.005f), new Vector3(0.145f, 0.040f, 0.024f), new Vector3(0f, 0f, 12f), Palette.WoodStock));
            _shotgunParts.Add(MakePart(rifleRoot, "Shotgun_Buttpad", PrimitiveType.Cube, new Vector3(-0.194f, -0.018f, -0.005f), new Vector3(0.014f, 0.052f, 0.026f), new Vector3(0f, 0f, 12f), Palette.Shadow));
            _shotgunParts.Add(MakePart(rifleRoot, "Shotgun_Grip", PrimitiveType.Cube, new Vector3(-0.048f, -0.026f, -0.005f), new Vector3(0.028f, 0.062f, 0.022f), new Vector3(0f, 0f, 26f), Palette.WoodStock));
            _shotgunParts.Add(MakePart(rifleRoot, "Shotgun_TriggerGuard", PrimitiveType.Cube, new Vector3(-0.015f, -0.016f, -0.005f), new Vector3(0.036f, 0.020f, 0.010f), Vector3.zero, Palette.Shadow));
            _shotgunParts.Add(MakePart(rifleRoot, "Shotgun_HeavyBarrel", PrimitiveType.Cylinder, new Vector3(0.245f, 0.032f, -0.005f), new Vector3(0.017f, 0.175f, 0.017f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel));
            _shotgunParts.Add(MakePart(rifleRoot, "Shotgun_TubeMag", PrimitiveType.Cylinder, new Vector3(0.215f, 0.011f, -0.005f), new Vector3(0.015f, 0.145f, 0.015f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel));
            _shotgunParts.Add(MakePart(rifleRoot, "Shotgun_Clamp", PrimitiveType.Cube, new Vector3(0.340f, 0.022f, -0.005f), new Vector3(0.016f, 0.034f, 0.020f), Vector3.zero, Palette.Shadow));
            _shotgunParts.Add(MakePart(rifleRoot, "Shotgun_FrontBead", PrimitiveType.Sphere, new Vector3(0.410f, 0.043f, -0.005f), new Vector3(0.007f, 0.007f, 0.007f), Vector3.zero, Palette.Accent));
            _shotgunParts.Add(MakePart(rifleRoot, "Shotgun_PumpForend", PrimitiveType.Cylinder, new Vector3(0.180f, 0.008f, -0.005f), new Vector3(0.028f, 0.068f, 0.028f), new Vector3(0f, 0f, 90f), Palette.WoodStock));
            for (int r = 0; r < 4; r++)
                _shotgunParts.Add(MakePart(rifleRoot, $"Shotgun_Rib{r}", PrimitiveType.Cylinder, new Vector3(0.138f + r * 0.026f, 0.008f, -0.005f), new Vector3(0.030f, 0.005f, 0.030f), new Vector3(0f, 0f, 90f), Palette.Shadow));
            for (int s = 0; s < 4; s++)
            {
                _shotgunParts.Add(MakePart(rifleRoot, $"Shotgun_Shell{s}", PrimitiveType.Cylinder, new Vector3(-0.012f + s * 0.016f, 0.018f, -0.021f), new Vector3(0.009f, 0.012f, 0.009f), Vector3.zero, Palette.DangerRed));
                _shotgunParts.Add(MakePart(rifleRoot, $"Shotgun_ShellRim{s}", PrimitiveType.Cylinder, new Vector3(-0.012f + s * 0.016f, 0.007f, -0.021f), new Vector3(0.010f, 0.003f, 0.010f), Vector3.zero, Palette.WeaponGold));
            }
        }

        private void BuildPistolVariants(Transform pistolRoot)
        {
            // Measured M1911 local bounds: x=-0.01..0.01, y=-0.03..0.12, z=-0.04..0.19 (+Z forward).
            _deagleParts.Add(MakePart(pistolRoot, "Deagle_HeavyBarrel", PrimitiveType.Cube, new Vector3(0f, 0.082f, 0.145f), new Vector3(0.020f, 0.026f, 0.115f), Vector3.zero, Palette.WeaponGold));
            _deagleParts.Add(MakePart(pistolRoot, "Deagle_Rib", PrimitiveType.Cube, new Vector3(0f, 0.122f, 0.090f), new Vector3(0.015f, 0.008f, 0.185f), Vector3.zero, Palette.WeaponDarkSteel));
        }

        private void ApplyWeaponVisualVariant(int slot, string weaponId)
        {
            if (_viewmodels[slot] == null) return;

            if (slot == 0)
            {
                foreach (var go in _akParts) if (go != null) go.SetActive(weaponId == "ak_heavy");
                foreach (var go in _smgParts) if (go != null) go.SetActive(weaponId == "smg_mp");
                foreach (var go in _awpParts) if (go != null) go.SetActive(weaponId == "awp_sniper");
                foreach (var go in _shotgunParts) if (go != null) go.SetActive(weaponId == "shotgun_m870");

                Vector3 sc = _rifleBaseScale;
                if (weaponId == "smg_mp") sc = new Vector3(_rifleBaseScale.x * 0.78f, _rifleBaseScale.y * 0.96f, _rifleBaseScale.z);
                else if (weaponId == "awp_sniper") sc = new Vector3(_rifleBaseScale.x * 1.15f, _rifleBaseScale.y * 1.05f, _rifleBaseScale.z);
                else if (weaponId == "shotgun_m870") sc = new Vector3(_rifleBaseScale.x * 1.02f, _rifleBaseScale.y * 1.10f, _rifleBaseScale.z * 1.15f);
                _viewmodels[0].transform.localScale = sc;

                Color tint = weaponId switch
                {
                    "ak_heavy" => Palette.WeaponDarkSteel,
                    "smg_mp" => Palette.WeaponOlive,
                    "awp_sniper" => Palette.WeaponOlive,
                    "shotgun_m870" => Palette.WeaponDarkSteel,
                    _ => Palette.TextLight
                };
                TintBaseWeapon(_viewmodels[0], tint, weaponId == "hk416");
                SetBaseWeaponRenderersVisible(_viewmodels[0], weaponId != "shotgun_m870");
            }
            else if (slot == 1)
            {
                foreach (var go in _deagleParts) if (go != null) go.SetActive(weaponId == "deagle_gold");
                _viewmodels[1].transform.localScale = weaponId == "deagle_gold" ? _pistolBaseScale * 1.12f : _pistolBaseScale;
                TintBaseWeapon(_viewmodels[1], weaponId == "deagle_gold" ? Palette.WeaponGold : Palette.TextLight, weaponId != "deagle_gold");
            }
        }

        private static GameObject MakePart(Transform parent, string name, PrimitiveType shape, Vector3 localPos, Vector3 localScale, Vector3 localEuler, Color color)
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
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.55f);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.48f);
                r.sharedMaterial = mat;
            }
            go.SetActive(false);
            return go;
        }

        private static void SetBaseWeaponRenderersVisible(GameObject root, bool visible)
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || r.name.StartsWith("AK_") || r.name.StartsWith("SMG_") || r.name.StartsWith("AWP_") || r.name.StartsWith("Shotgun_") || r.name.StartsWith("Deagle_"))
                    continue;
                r.enabled = visible;
            }
        }

        private static void TintBaseWeapon(GameObject root, Color tint, bool resetToOriginal)
        {
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || r.name.StartsWith("AK_") || r.name.StartsWith("SMG_") || r.name.StartsWith("AWP_") || r.name.StartsWith("Shotgun_") || r.name.StartsWith("Deagle_"))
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

        private static void StripColliders(GameObject go)
        {
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
                Destroy(c);
        }
    }
}
