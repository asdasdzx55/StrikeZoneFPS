using System;
using System.Collections;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Manages the player's 3 CS-style weapon slots (Primary, Sidearm, Knife),
    /// viewmodel recoil/sway/reload animations, and hitscan combat.
    /// </summary>
    public class WeaponArsenal : MonoBehaviour
    {
        [Header("Viewmodel Prefabs")]
        [SerializeField] private GameObject riflePrefab;
        [SerializeField] private GameObject pistolPrefab;
        [SerializeField] private GameObject knifePrefab;

        [Header("References")]
        [SerializeField] private Transform weaponMount;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private LayerMask hitMask = ~0;

        private readonly WeaponConfig[] _slots = new WeaponConfig[3];
        private readonly int[] _magAmmo = new int[3];
        private readonly int[] _reserveAmmo = new int[3];
        private readonly GameObject[] _viewmodels = new GameObject[3];

        public int ActiveSlot { get; private set; } = 0;
        public WeaponConfig ActiveWeapon => _slots[ActiveSlot];
        public int CurrentMag => _magAmmo[ActiveSlot];
        public int CurrentReserve => _reserveAmmo[ActiveSlot];
        public bool IsReloading { get; private set; }
        public float DynamicSpread { get; private set; }

        private float _nextFireTime;
        private float _reloadTimer;
        private float _recoilZ;
        private float _recoilPitchVis;
        private float _knifeSwing;
        private float _bobTime;
        private Vector3 _baseMountPos;
        private Light _muzzleLight;
        private PlayerFPSController _owner;

        public event Action ArsenalChanged;
        public event Action<bool> HitConfirmed; // true = headshot

        public void Initialize(PlayerFPSController owner, Transform mount, Camera cam)
        {
            _owner = owner;
            weaponMount = mount;
            viewCamera = cam;
            _baseMountPos = weaponMount.localPosition;

            GameObject flashObj = new GameObject("MuzzleFlashLight");
            flashObj.transform.SetParent(weaponMount);
            flashObj.transform.localPosition = new Vector3(0.05f, 0.05f, 0.7f);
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
            ArsenalChanged?.Invoke();
        }

        public void TickWeapon(float moveSpeedNorm, bool isGrounded, bool isCrouching, bool fireHeld, bool firePressed, bool altPressed, bool reloadPressed)
        {
            if (ActiveWeapon == null) return;

            // Spread calculation (tighter when crouching or still, wider when moving/jumping)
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

            // Firing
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
                            FireGun();
                        else if (_reserveAmmo[ActiveSlot] > 0)
                            StartReload();
                    }
                }
            }

            // Procedural viewmodel motion (bob + recoil recovery + reload dip + knife slash)
            _recoilZ = Mathf.Lerp(_recoilZ, 0f, Time.deltaTime * 14f);
            _recoilPitchVis = Mathf.Lerp(_recoilPitchVis, 0f, Time.deltaTime * 12f);
            _knifeSwing = Mathf.Lerp(_knifeSwing, 0f, Time.deltaTime * 14f);
            if (_muzzleLight != null) _muzzleLight.intensity = Mathf.Lerp(_muzzleLight.intensity, 0f, Time.deltaTime * 28f);

            _bobTime += Time.deltaTime * (moveSpeedNorm > 0.1f ? 9f : 1.6f);
            float bobX = Mathf.Cos(_bobTime * 0.5f) * (moveSpeedNorm > 0.1f ? 0.014f * moveSpeedNorm : 0.002f);
            float bobY = Mathf.Sin(_bobTime) * (moveSpeedNorm > 0.1f ? 0.012f * moveSpeedNorm : 0.003f);
            float reloadDip = IsReloading ? -0.14f : 0f;

            weaponMount.localPosition = _baseMountPos + new Vector3(bobX, bobY + reloadDip, _recoilZ);
            float reloadPitch = IsReloading ? 32f : 0f;
            weaponMount.localRotation = Quaternion.Euler(_recoilPitchVis + reloadPitch + _knifeSwing, _knifeSwing * 0.4f, 0f);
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
            ArsenalChanged?.Invoke();
        }

        private void FireGun()
        {
            WeaponConfig cfg = ActiveWeapon;
            _nextFireTime = Time.time + cfg.fireInterval;
            _magAmmo[ActiveSlot]--;
            GameLoop.Instance?.RecordShotFired();

            // Visual recoil + camera kick
            _recoilZ = -0.055f;
            _recoilPitchVis = -4.5f;
            DynamicSpread += 0.012f;
            _owner?.ApplyRecoil(cfg.recoilPitch, UnityEngine.Random.Range(-cfg.recoilYaw, cfg.recoilYaw));
            if (_muzzleLight != null) _muzzleLight.intensity = 4.5f;

            Vector3 muzzlePos = viewCamera.transform.position + viewCamera.transform.forward * 0.7f + viewCamera.transform.right * 0.18f - viewCamera.transform.up * 0.14f;
            VfxPool.Instance?.SpawnMuzzleBurst(muzzlePos, viewCamera.transform.forward);
            AudioManager.Instance?.PlayWeaponFire(cfg.kind, transform.position, true);

            // Hitscan ray with dynamic CS-style spread
            Vector2 jitter = UnityEngine.Random.insideUnitCircle * DynamicSpread;
            Vector3 dir = (viewCamera.transform.forward + viewCamera.transform.right * jitter.x + viewCamera.transform.up * jitter.y).normalized;
            Vector3 endPoint = viewCamera.transform.position + dir * cfg.range;

            if (Physics.Raycast(viewCamera.transform.position, dir, out RaycastHit hit, cfg.range, hitMask, QueryTriggerInteraction.Ignore))
            {
                endPoint = hit.point;
                Hitbox hb = hit.collider.GetComponent<Hitbox>();
                if (hb != null && hb.ownerPlayer == null)
                {
                    bool hitRegistered = hb.ApplyHit(cfg.damage, cfg.headshotMultiplier, "YOU (SWAT)", TeamSide.Swat, hit.point, hit.normal, true);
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
            if (Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward, out RaycastHit hit, cfg.range, hitMask, QueryTriggerInteraction.Ignore))
            {
                Hitbox hb = hit.collider.GetComponent<Hitbox>();
                if (hb != null && hb.ownerPlayer == null)
                {
                    if (hb.ApplyHit(dmg, 1.5f, "YOU (SWAT)", TeamSide.Swat, hit.point, hit.normal, true))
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
            // Slot 0: HK416 Rifle (FBX length is along +X, so rotate Y=-90 to point downrange +Z)
            if (riflePrefab != null)
            {
                GameObject r = Instantiate(riflePrefab, weaponMount);
                r.transform.localPosition = new Vector3(0.02f, -0.05f, 0.14f);
                r.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                r.transform.localScale = Vector3.one * 1.55f;
                StripColliders(r);
                _viewmodels[0] = r;
            }

            // Slot 1: M1911 Pistol (already faces +Z)
            if (pistolPrefab != null)
            {
                GameObject p = Instantiate(pistolPrefab, weaponMount);
                p.transform.localPosition = new Vector3(0.03f, -0.04f, 0.12f);
                p.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
                p.transform.localScale = Vector3.one * 1.5f;
                StripColliders(p);
                _viewmodels[1] = p;
            }

            // Slot 2: Combat Knife (blade points +Y, tilt forward toward +Z)
            if (knifePrefab != null)
            {
                GameObject k = Instantiate(knifePrefab, weaponMount);
                k.transform.localPosition = new Vector3(0.05f, -0.10f, 0.18f);
                k.transform.localRotation = Quaternion.Euler(65f, -20f, 15f);
                k.transform.localScale = Vector3.one * 0.55f;
                StripColliders(k);
                _viewmodels[2] = k;
            }
        }

        private static void StripColliders(GameObject go)
        {
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
                Destroy(c);
        }
    }
}
