using System;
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
        public WeaponConfig ActiveWeapon => _slots[ActiveSlot];
        public int CurrentMag => _magAmmo[ActiveSlot];
        public int CurrentReserve => _reserveAmmo[ActiveSlot];
        public bool IsReloading { get; private set; }
        public float ReloadProgress01 => (IsReloading && ActiveWeapon != null && ActiveWeapon.reloadDuration > 0f)
            ? Mathf.Clamp01(1f - (_reloadTimer / ActiveWeapon.reloadDuration))
            : 0f;
        public bool IsOutOfAmmo => ActiveWeapon != null && ActiveWeapon.magSize > 0 && _magAmmo[ActiveSlot] <= 0 && _reserveAmmo[ActiveSlot] <= 0;
        public float DynamicSpread { get; private set; }

        private float _nextFireTime;
        private float _nextDryFireSoundTime;
        private float _reloadTimer;
        private float _recoilZ;
        private float _recoilPitchVis;
        private float _knifeSwing;
        private float _bobTime;
        private Vector3 _baseMountPos;
        private Light _muzzleLight;
        private PlayerFPSController _owner;
        private FpsHandsRig _handsRig;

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
            SelectSlot(0);
        }

        public void EquipWeaponConfig(WeaponConfig cfg, bool selectAfter = true)
        {
            int s = Mathf.Clamp(cfg.slotIndex, 0, 2);
            _slots[s] = cfg;
            _magAmmo[s] = cfg.magSize;
            _reserveAmmo[s] = cfg.reserveMax;
            IsReloading = false;
            if (selectAfter) SelectSlot(s);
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
            IsReloading = false;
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
            for (int i = 0; i < 3; i++)
                if (_viewmodels[i] != null) _viewmodels[i].SetActive(i == ActiveSlot);

            if (_handsRig != null)
            {
                float lWeight = ActiveSlot == 2 ? 0.15f : 1f;
                float rCurl = ActiveSlot == 2 ? 1.05f : (ActiveSlot == 1 ? 1.05f : 0.95f);
                float lCurl = ActiveSlot == 0 ? 0.92f : (ActiveSlot == 1 ? 0.98f : 0.72f);
                _handsRig.SetTargets(_rightGrips[ActiveSlot], _leftGrips[ActiveSlot], _magSockets[ActiveSlot], lWeight, rCurl, lCurl);
            }

            ArsenalChanged?.Invoke();
        }

        public void TickWeapon(float moveSpeedNorm, bool isGrounded, bool isCrouching, bool fireHeld, bool firePressed, bool altPressed, bool reloadPressed)
        {
            if (ActiveWeapon == null) return;

            float targetSpread = ActiveWeapon.baseSpread;
            if (isCrouching) targetSpread *= 0.65f;
            targetSpread += moveSpeedNorm * ActiveWeapon.moveSpread;
            if (!isGrounded) targetSpread += 0.045f;
            DynamicSpread = Mathf.Lerp(DynamicSpread, targetSpread, Time.deltaTime * 10f);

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

            // Procedural viewmodel motion + reload tilt
            _recoilZ = Mathf.Lerp(_recoilZ, 0f, Time.deltaTime * 14f);
            _recoilPitchVis = Mathf.Lerp(_recoilPitchVis, 0f, Time.deltaTime * 12f);
            _knifeSwing = Mathf.Lerp(_knifeSwing, 0f, Time.deltaTime * 14f);
            if (_muzzleLight != null) _muzzleLight.intensity = Mathf.Lerp(_muzzleLight.intensity, 0f, Time.deltaTime * 28f);

            _bobTime += Time.deltaTime * (moveSpeedNorm > 0.1f ? 9f : 1.6f);
            float bobX = Mathf.Cos(_bobTime * 0.5f) * (moveSpeedNorm > 0.1f ? 0.012f * moveSpeedNorm : 0.002f);
            float bobY = Mathf.Sin(_bobTime) * (moveSpeedNorm > 0.1f ? 0.010f * moveSpeedNorm : 0.0025f);

            float rProg = ReloadProgress01;
            float rArc = IsReloading ? Mathf.Sin(rProg * Mathf.PI) : 0f;
            float reloadDip = -0.09f * rArc;

            weaponMount.localPosition = _baseMountPos + new Vector3(bobX, bobY + reloadDip, _recoilZ);
            weaponMount.localRotation = Quaternion.Euler(
                _recoilPitchVis + (rArc * 16f) + _knifeSwing,
                _knifeSwing * 0.4f - (rArc * 14f),
                rArc * 22f
            );

            if (_handsRig != null)
                _handsRig.SetReloadState(IsReloading, rProg);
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

            _recoilZ = -0.052f;
            _recoilPitchVis = -4.2f;
            DynamicSpread += 0.012f;
            _owner?.ApplyRecoil(cfg.recoilPitch, UnityEngine.Random.Range(-cfg.recoilYaw, cfg.recoilYaw));
            if (_muzzleLight != null) _muzzleLight.intensity = 4.5f;

            Vector3 muzzlePos = viewCamera.transform.position + viewCamera.transform.forward * 0.65f + viewCamera.transform.right * 0.18f - viewCamera.transform.up * 0.14f;
            VfxPool.Instance?.SpawnMuzzleBurst(muzzlePos, viewCamera.transform.forward);
            AudioManager.Instance?.PlayWeaponFire(cfg.kind, transform.position, true);

            Vector2 jitter = UnityEngine.Random.insideUnitCircle * DynamicSpread;
            Vector3 dir = (viewCamera.transform.forward + viewCamera.transform.right * jitter.x + viewCamera.transform.up * jitter.y).normalized;
            Vector3 endPoint = viewCamera.transform.position + dir * cfg.range;

            if (Physics.Raycast(viewCamera.transform.position, dir, out RaycastHit hit, cfg.range, hitMask, QueryTriggerInteraction.Ignore))
            {
                endPoint = hit.point;
                Hitbox hb = hit.collider.GetComponent<Hitbox>();
                if (hb != null && hb.ownerPlayer == null)
                {
                    bool hitRegistered = hb.ApplyHit(cfg.damage, cfg.headshotMultiplier, "YOU (SWAT)", TeamSide.Swat, hit.point, hit.normal, dir, true);
                    if (hitRegistered)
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

            VfxPool.Instance?.SpawnTracer(muzzlePos, endPoint, true);
            ArsenalChanged?.Invoke();

            if (_magAmmo[ActiveSlot] == 0 && _reserveAmmo[ActiveSlot] > 0)
                StartReload();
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
                    if (hb.ApplyHit(dmg, 1.5f, "YOU (SWAT)", TeamSide.Swat, hit.point, hit.normal, dir, true))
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
            // Slot 0: HK416 Rifle
            if (riflePrefab != null)
            {
                GameObject r = Instantiate(riflePrefab, weaponMount);
                r.transform.localPosition = new Vector3(0.01f, -0.02f, 0.14f);
                r.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                r.transform.localScale = Vector3.one * 1.55f;
                StripColliders(r);
                _viewmodels[0] = r;

                _rightGrips[0] = MakeSocket(weaponMount, "HK_RightGrip", new Vector3(0.015f, -0.056f, 0.055f), new Vector3(26f, -15f, -84f));
                _leftGrips[0]  = MakeSocket(weaponMount, "HK_LeftGrip",  new Vector3(-0.024f, -0.060f, 0.275f), new Vector3(-8f, 64f, 148f));
                _magSockets[0] = MakeSocket(weaponMount, "HK_MagSocket", new Vector3(0.00f, -0.11f, 0.14f), new Vector3(0f, 45f, 145f));
            }

            // Slot 1: M1911 Pistol
            if (pistolPrefab != null)
            {
                GameObject p = Instantiate(pistolPrefab, weaponMount);
                p.transform.localPosition = new Vector3(-0.01f, -0.02f, 0.08f);
                p.transform.localRotation = Quaternion.identity;
                p.transform.localScale = Vector3.one * 1.5f;
                StripColliders(p);
                _viewmodels[1] = p;

                _rightGrips[1] = MakeSocket(weaponMount, "M1911_RightGrip", new Vector3(0.004f, -0.045f, 0.042f), new Vector3(28f, -12f, -86f));
                _leftGrips[1]  = MakeSocket(weaponMount, "M1911_LeftGrip",  new Vector3(-0.018f, -0.058f, 0.048f), new Vector3(-10f, 58f, 148f));
                _magSockets[1] = MakeSocket(weaponMount, "M1911_MagSocket", new Vector3(-0.01f, -0.13f, 0.05f), new Vector3(0f, 40f, 140f));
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

        private static void StripColliders(GameObject go)
        {
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
                Destroy(c);
        }
    }
}
