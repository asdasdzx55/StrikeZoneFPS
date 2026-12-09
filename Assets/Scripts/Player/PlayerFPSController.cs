using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StrikeZone
{
    /// <summary>
    /// Counter-Strike style first-person controller using CharacterController,
    /// Input System, Cinemachine 3.x camera switching, and Cinemachine Impulse recoil/hit kicks.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerFPSController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float runSpeed = 6.2f;
        [SerializeField] private float walkSpeed = 3.2f;
        [SerializeField] private float crouchSpeed = 2.8f;
        [SerializeField] private float jumpHeight = 1.25f;
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float mouseSensitivity = 0.16f;

        [Header("Health & Armor")]
        [SerializeField] private int maxHealth = 100;
        [SerializeField] private int maxArmor = 100;

        [Header("Scene Rig")]
        [SerializeField] private Transform eyeAnchor;
        [SerializeField] private Transform weaponMount;
        [SerializeField] private CinemachineCamera fpsCamera;
        [SerializeField] private CinemachineCamera titleOrbitCamera;
        [SerializeField] private CinemachineImpulseSource impulseSource;
        [SerializeField] private WeaponArsenal arsenal;

        public int Health { get; private set; }
        public int Armor { get; private set; }
        public int MaxHealth => maxHealth;
        public int MaxArmor => maxArmor;
        public bool IsDead { get; private set; }
        public float SpeedNorm { get; private set; }
        public WeaponArsenal Arsenal => arsenal;

        private CharacterController _cc;
        private float _yaw;
        private float _pitch;
        private float _verticalVel;
        private float _recoilRecoveryPitch;
        private float _respawnTimer;
        private Vector3 _spawnPos;
        private Quaternion _spawnRot;

        // Optional automated verification input override (never active unless invoked via script)
        private Vector2 _injectedMove;
        private bool _hasInjectedMove;

        public event Action VitalsChanged;
        public event Action DamageTaken;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _spawnPos = transform.position;
            _spawnRot = transform.rotation;
            _yaw = transform.eulerAngles.y;

            Health = maxHealth;
            Armor = 50;

            if (impulseSource == null)
                impulseSource = GetComponent<CinemachineImpulseSource>();
        }

        private void Start()
        {
            GameLoop.Instance?.RegisterPlayer(this);
            if (arsenal != null && weaponMount != null)
                arsenal.Initialize(this, weaponMount, Camera.main);

            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged += OnGameStateChanged;
                OnGameStateChanged(GameLoop.Instance.State);
            }
            VitalsChanged?.Invoke();
        }

        private void OnDestroy()
        {
            if (GameLoop.Instance != null)
                GameLoop.Instance.StateChanged -= OnGameStateChanged;
        }

        private void OnGameStateChanged(GameState state)
        {
            bool playing = state == GameState.Playing;
            if (fpsCamera != null) fpsCamera.Priority = playing ? 20 : 5;
            if (titleOrbitCamera != null) titleOrbitCamera.Priority = playing ? 5 : 20;
            if (weaponMount != null) weaponMount.gameObject.SetActive(playing && !IsDead);
        }

        private void Update()
        {
            if (GameLoop.Instance == null) return;

            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (GameLoop.Instance.State == GameState.Title)
            {
                if (titleOrbitCamera != null)
                {
                    titleOrbitCamera.transform.RotateAround(Vector3.zero, Vector3.up, 5.2f * Time.unscaledDeltaTime);
                    titleOrbitCamera.transform.LookAt(new Vector3(0f, 1.5f, 0f));
                }
                if ((kb != null && kb.anyKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame))
                {
                    AudioManager.Instance?.PlayUiClick();
                    GameLoop.Instance.StartRun();
                }
                return;
            }

            if (GameLoop.Instance.State == GameState.Playing)
            {
                if (kb != null && kb.escapeKey.wasPressedThisFrame)
                {
                    if (GameLoop.Instance.BuyMenuOpen) GameLoop.Instance.SetBuyMenu(false);
                    else GameLoop.Instance.Pause();
                    return;
                }
                if (kb != null && kb.bKey.wasPressedThisFrame)
                {
                    AudioManager.Instance?.PlayUiClick();
                    GameLoop.Instance.ToggleBuyMenu();
                }
            }
            else if (GameLoop.Instance.State == GameState.Paused)
            {
                if (kb != null && kb.escapeKey.wasPressedThisFrame)
                    GameLoop.Instance.Resume();
                return;
            }
            else
            {
                return;
            }

            if (IsDead)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                    Respawn();
                return;
            }

            bool menuOpen = GameLoop.Instance.BuyMenuOpen;

            // Mouse look
            if (!menuOpen && mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue();
                _yaw += delta.x * mouseSensitivity;
                _pitch = Mathf.Clamp(_pitch - delta.y * mouseSensitivity, -82f, 82f);
            }

            // Smooth recoil recovery
            if (_recoilRecoveryPitch > 0.01f)
            {
                float rec = Mathf.Min(_recoilRecoveryPitch, Time.deltaTime * 10f);
                _pitch = Mathf.Clamp(_pitch + rec, -82f, 82f);
                _recoilRecoveryPitch -= rec;
            }

            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (eyeAnchor != null)
            {
                bool crouch = !menuOpen && kb != null && (kb.leftCtrlKey.isPressed || kb.cKey.isPressed);
                float targetEyeY = crouch ? 1.12f : 1.62f;
                Vector3 ep = eyeAnchor.localPosition;
                ep.y = Mathf.Lerp(ep.y, targetEyeY, Time.deltaTime * 12f);
                eyeAnchor.localPosition = ep;
                eyeAnchor.localRotation = Quaternion.Euler(_pitch, 0f, 0f);

                _cc.height = Mathf.Lerp(_cc.height, crouch ? 1.3f : 1.85f, Time.deltaTime * 12f);
                _cc.center = new Vector3(0f, _cc.height * 0.5f, 0f);
            }

            // Movement
            Vector2 moveInput = Vector2.zero;
            if (_hasInjectedMove)
            {
                moveInput = _injectedMove;
            }
            else if (!menuOpen && kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveInput.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveInput.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveInput.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveInput.x -= 1f;
            }
            if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();

            bool isWalk = kb != null && kb.leftShiftKey.isPressed;
            bool isCrouch = kb != null && (kb.leftCtrlKey.isPressed || kb.cKey.isPressed);
            float baseSpeed = isCrouch ? crouchSpeed : (isWalk ? walkSpeed : runSpeed);
            float weapMult = arsenal != null && arsenal.ActiveWeapon != null ? arsenal.ActiveWeapon.moveSpeedMult : 1f;
            float speed = baseSpeed * weapMult;

            Vector3 horizMove = (transform.forward * moveInput.y + transform.right * moveInput.x) * speed;

            if (_cc.isGrounded && _verticalVel < 0f)
                _verticalVel = -2f;
            if (!menuOpen && _cc.isGrounded && kb != null && kb.spaceKey.wasPressedThisFrame)
                _verticalVel = Mathf.Sqrt(jumpHeight * -2f * gravity);

            _verticalVel += gravity * Time.deltaTime;
            Vector3 motion = horizMove + Vector3.up * _verticalVel;
            _cc.Move(motion * Time.deltaTime);

            SpeedNorm = Mathf.Clamp01(horizMove.magnitude / runSpeed);

            // Weapon controls
            if (arsenal != null)
            {
                if (!menuOpen && kb != null)
                {
                    if (kb.digit1Key.wasPressedThisFrame) arsenal.SelectSlot(0);
                    else if (kb.digit2Key.wasPressedThisFrame) arsenal.SelectSlot(1);
                    else if (kb.digit3Key.wasPressedThisFrame) arsenal.SelectSlot(2);
                }

                bool fireHeld = !menuOpen && mouse != null && mouse.leftButton.isPressed;
                bool firePressed = !menuOpen && mouse != null && mouse.leftButton.wasPressedThisFrame;
                bool altPressed = !menuOpen && mouse != null && mouse.rightButton.wasPressedThisFrame;
                bool reloadPressed = !menuOpen && kb != null && kb.rKey.wasPressedThisFrame;
                arsenal.TickWeapon(SpeedNorm, _cc.isGrounded, isCrouch, fireHeld, firePressed, altPressed, reloadPressed);
            }
        }

        public void ApplyRecoil(float pitchKick, float yawKick)
        {
            _pitch = Mathf.Clamp(_pitch - pitchKick, -82f, 82f);
            _yaw += yawKick;
            _recoilRecoveryPitch += pitchKick * 0.55f;
            if (impulseSource != null)
                impulseSource.GenerateImpulse(new Vector3(0f, -0.05f, -0.08f) * pitchKick);
        }

        public bool TakeDamage(int amount, bool headshot, string attackerName, TeamSide attackerTeam, Vector3 hitPoint)
        {
            if (IsDead || attackerTeam == TeamSide.Swat) return false;
            if (GameLoop.Instance == null || GameLoop.Instance.State != GameState.Playing) return false;

            int armorAbsorb = Mathf.Min(Armor, Mathf.RoundToInt(amount * 0.45f));
            Armor -= armorAbsorb;
            int hpLoss = Mathf.Max(1, amount - armorAbsorb);
            Health = Mathf.Max(0, Health - hpLoss);

            if (impulseSource != null)
                impulseSource.GenerateImpulse(new Vector3(0.18f, 0.14f, -0.18f));

            DamageTaken?.Invoke();
            VitalsChanged?.Invoke();

            if (Health <= 0)
            {
                IsDead = true;
                _respawnTimer = 2.6f;
                if (weaponMount != null) weaponMount.gameObject.SetActive(false);
                GameLoop.Instance.RegisterKill(TeamSide.Hostile, attackerName, "YOU (SWAT)", "AK-47", headshot, false, true);
            }
            return true;
        }

        public void AddArmor(int amount)
        {
            Armor = Mathf.Clamp(Armor + amount, 0, maxArmor);
            VitalsChanged?.Invoke();
        }

        public void HealFull()
        {
            Health = maxHealth;
            VitalsChanged?.Invoke();
        }

        public void Respawn()
        {
            IsDead = false;
            Health = maxHealth;
            Armor = Mathf.Max(Armor, 50);
            _cc.enabled = false;
            transform.position = _spawnPos;
            transform.rotation = _spawnRot;
            _yaw = _spawnRot.eulerAngles.y;
            _pitch = 0f;
            _verticalVel = 0f;
            _cc.enabled = true;
            arsenal?.RefillAllAmmo();
            if (weaponMount != null && GameLoop.Instance != null && GameLoop.Instance.State == GameState.Playing)
                weaponMount.gameObject.SetActive(true);
            VitalsChanged?.Invoke();
        }

        public void SetInjectedMove(Vector2 move, bool active)
        {
            _injectedMove = move;
            _hasInjectedMove = active;
        }
    }
}
