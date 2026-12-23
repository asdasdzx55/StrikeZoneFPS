using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StrikeZone
{
    /// <summary>
    /// Counter-Strike style first-person controller supporting both Desktop (Keyboard/Mouse)
    /// and Mobile Touch Controls (MobileTouchInput), with Cinemachine 3.x cameras and death fall animation.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerFPSController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float runSpeed = 6.2f;
        [SerializeField] private float walkSpeed = 3.2f;
        [SerializeField] private float crouchSpeed = 2.8f;
        [SerializeField] private float crawlSpeed = 2.05f;
        [SerializeField] private float jumpHeight = 1.25f;
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float mouseSensitivity = 0.16f;
        [SerializeField] private float touchLookSensitivity = 0.34f;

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

        public Vector3 InitialSceneSpawnPos { get; private set; }
        public Quaternion InitialSceneSpawnRot { get; private set; }
        public int Health { get; private set; }
        public int Armor { get; private set; }
        public int MaxHealth => maxHealth;
        public int MaxArmor => maxArmor;
        public TeamSide Team { get; private set; } = TeamSide.Swat;
        public string PlayerLabel => Team == TeamSide.Hostile ? "YOU (HOSTILE)" : "YOU (SWAT)";
        public bool IsDead { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsCrawling { get; private set; }
        public int StanceIndex { get; private set; } // 0=Stand, 1=Crouch, 2=Crawl/Prone
        public float LookPitch => _pitch;
        public float SpeedNorm { get; private set; }
        public float RespawnTimeRemaining => Mathf.Max(0f, _respawnTimer);
        public WeaponArsenal Arsenal => arsenal;
        public bool IsScoped => _isScoped;
        public bool IsSniperScope => _isScoped && arsenal != null && arsenal.ActiveWeapon != null && (arsenal.ActiveWeapon.id == "awp_sniper" || arsenal.ActiveWeapon.id == "hybrid_sniper_ar");
        public float ScopeBlend => _scopeBlend;
        public float SpawnProtectionRemaining { get; private set; }
        public bool HasSpawnProtection => (NetworkSessionService.IsOnlineActive && NetworkPlayerAvatar.LocalAvatar != null && NetworkPlayerAvatar.LocalAvatar.IsSpawned)
            ? NetworkPlayerAvatar.LocalAvatar.NetSpawnProtected.Value
            : (SpawnProtectionRemaining > 0f);

        private CharacterController _cc;
        private float _defaultCcRadius = 0.35f;
        private bool _proneToggled;
        private float _yaw;
        private float _pitch;
        private float _deathRoll;
        private float _verticalVel;
        private float _recoilRecoveryPitch;
        private float _respawnTimer;
        private Vector3 _spawnPos;
        private Quaternion _spawnRot;
        private float _bobTime;
        private float _landDip;
        private float _strafeRoll;
        private bool _wasGrounded = true;
        private bool _isScoped;
        private float _scopeBlend;
        private bool _noRevivesDefeatPending;

        private Vector2 _injectedMove;
        private bool _hasInjectedMove;
        private int _lastStepHalfCycle;

        public event Action VitalsChanged;
        public event Action DamageTaken;
        public event Action<Vector3> DirectionalHitReceived;
        public event Action DeathStateChanged;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (_cc != null)
            {
                _defaultCcRadius = 0.24f;
                _cc.radius = _defaultCcRadius;
                _cc.skinWidth = Mathf.Min(_cc.skinWidth, 0.025f);
                _cc.stepOffset = Mathf.Max(_cc.stepOffset, 0.42f);
                _cc.slopeLimit = Mathf.Max(_cc.slopeLimit, 48f);
            }
            InitialSceneSpawnPos = transform.position;
            InitialSceneSpawnRot = transform.rotation;
            _spawnPos = transform.position;
            _spawnRot = transform.rotation;
            _yaw = transform.eulerAngles.y;

            Health = maxHealth;
            Armor = GameLoop.Instance != null ? GameLoop.Instance.StartingArmor : 25;

            if (impulseSource == null)
                impulseSource = GetComponent<CinemachineImpulseSource>();
        }

        private void Start()
        {
            if (fpsCamera != null)
            {
                fpsCamera.Lens.FieldOfView = 68f;
                fpsCamera.Lens.NearClipPlane = 0.02f;
            }
            if (Camera.main != null)
                Camera.main.nearClipPlane = 0.02f;
            GameLoop.Instance?.RegisterPlayer(this);
            if (arsenal != null && weaponMount != null)
                arsenal.Initialize(this, weaponMount, Camera.main, eyeAnchor);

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
            MobileTouchInput.Instance?.ResetTransientInputs();
            if (fpsCamera != null) fpsCamera.Priority = playing ? 20 : 5;
            if (titleOrbitCamera != null) titleOrbitCamera.Priority = playing ? 5 : 20;
            bool showViewmodel = playing && !IsDead;
            if (weaponMount != null) weaponMount.gameObject.SetActive(showViewmodel);
            arsenal?.SetHandsVisible(showViewmodel);
            SyncCursorState();
        }

        public void SyncCursorState()
        {
            if (GameLoop.Instance == null) return;
            bool touchOn = MobileTouchInput.Instance != null && MobileTouchInput.Instance.IsTouchActive;
            bool adOpen = AdManager.Instance != null && AdManager.Instance.IsAdShowing;
            bool modalOpen = TacticalHUD.IsModalOverlayOpen;
            bool lockCursor = !touchOn && !adOpen && !modalOpen && GameLoop.Instance.State == GameState.Playing;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
        }

        private void Update()
        {
            if (GameLoop.Instance == null) return;

            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            MobileTouchInput touch = MobileTouchInput.Instance;
            bool touchMode = touch != null && touch.IsTouchActive;

            if (GameLoop.Instance.State == GameState.Title)
            {
                if (titleOrbitCamera != null)
                {
                    titleOrbitCamera.transform.RotateAround(Vector3.zero, Vector3.up, 5.2f * Time.unscaledDeltaTime);
                    titleOrbitCamera.transform.LookAt(new Vector3(0f, 1.5f, 0f));
                }
                if (kb != null && !TacticalHUD.IsAnyInputFieldFocused && !TacticalHUD.IsModalOverlayOpen && !TacticalHUD.IsOnOnlineTab && kb.enterKey.wasPressedThisFrame)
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
                    GameLoop.Instance.Pause();
                    return;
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

            // Player death camera collapse animation
            if (IsDead)
            {
                _respawnTimer -= Time.deltaTime;
                if (eyeAnchor != null)
                {
                    Vector3 ep = eyeAnchor.localPosition;
                    ep.y = Mathf.Lerp(ep.y, 0.26f, Time.deltaTime * 6f);
                    eyeAnchor.localPosition = ep;
                    _deathRoll = Mathf.Lerp(_deathRoll, 58f, Time.deltaTime * 6f);
                    _pitch = Mathf.Lerp(_pitch, -22f, Time.deltaTime * 5f);
                    eyeAnchor.localRotation = Quaternion.Euler(_pitch, 0f, _deathRoll);
                }
                if (_respawnTimer <= 0f)
                {
                    if (_noRevivesDefeatPending)
                    {
                        _noRevivesDefeatPending = false;
                        GameLoop.Instance?.EndMatch(false);
                    }
                    else if (!NetworkSessionService.IsOnlineActive)
                    {
                        Respawn();
                    }
                    else if (_respawnTimer <= -2.2f)
                    {
                        // Emergency lag-safety fallback if Server RPC hasn't arrived after 4.7s
                        Respawn();
                    }
                }
                return;
            }

            if (SpawnProtectionRemaining > 0f)
                SpawnProtectionRemaining = Mathf.Max(0f, SpawnProtectionRemaining - Time.deltaTime);

            // Mouse & Touch Look + Soft Aim-Assist Friction & Magnetism
            float curFov = fpsCamera != null ? fpsCamera.Lens.FieldOfView : 68f;
            float fovSensScale = Mathf.Clamp(curFov / 68f, 0.30f, 1f);
            float assistFriction = EvaluateAimAssist(out float assistYawStep, out float assistPitchStep);
            Vector2 lookStep = Vector2.zero;

            if (!touchMode && mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue();
                float s = mouseSensitivity * fovSensScale * assistFriction;
                lookStep += delta * s;
                _yaw += delta.x * s;
                _pitch = Mathf.Clamp(_pitch - delta.y * s, -82f, 82f);
            }
            if (touch != null)
            {
                Vector2 tDelta = touch.ConsumeLookDelta();
                if (tDelta.sqrMagnitude > 0.0001f)
                {
                    float s = touchLookSensitivity * fovSensScale * assistFriction;
                    lookStep += tDelta * s;
                    _yaw += tDelta.x * s;
                    _pitch = Mathf.Clamp(_pitch - tDelta.y * s, -82f, 82f);
                }
            }

            if (assistYawStep != 0f || assistPitchStep != 0f)
            {
                _yaw += assistYawStep;
                _pitch = Mathf.Clamp(_pitch + assistPitchStep, -82f, 82f);
            }

            if (_recoilRecoveryPitch > 0.01f)
            {
                float rec = Mathf.Min(_recoilRecoveryPitch, Time.deltaTime * 14f);
                _pitch = Mathf.Clamp(_pitch + rec, -82f, 82f);
                _recoilRecoveryPitch -= rec;
            }

            if (kb != null && kb.zKey.wasPressedThisFrame)
                _proneToggled = !_proneToggled;

            bool crouchKb = kb != null && (kb.leftCtrlKey.isPressed || kb.cKey.isPressed);
            if (crouchKb) _proneToggled = false;
            int touchStance = touch != null ? touch.StanceMode : 0;

            int desiredStance = (_proneToggled || touchStance == 2) ? 2 : ((crouchKb || touchStance == 1) ? 1 : 0);
            bool jumpInput = _cc.isGrounded && ((kb != null && kb.spaceKey.wasPressedThisFrame) || (touch != null && touch.ConsumeJumpPressed()));
            if (jumpInput && desiredStance > 0 && CanFitHeight(1.88f))
            {
                _proneToggled = false;
                if (touch != null) touch.ResetStance();
                desiredStance = 0;
                jumpInput = false;
            }

            if (desiredStance == 0 && !CanFitHeight(1.86f))
                desiredStance = CanFitHeight(1.14f) ? 1 : 2;
            else if (desiredStance == 1 && !CanFitHeight(1.14f))
                desiredStance = 2;

            StanceIndex = desiredStance;
            IsCrawling = desiredStance == 2;
            IsCrouching = desiredStance >= 1;

            if ((kb != null && kb.qKey.wasPressedThisFrame) || (touch != null && touch.ConsumeRallyPressed()))
                GameLoop.Instance.TriggerTeamRally();

            // Movement (Keyboard + Touch Joystick)
            Vector2 moveInput = Vector2.zero;
            if (_hasInjectedMove)
            {
                moveInput = _injectedMove;
            }
            else
            {
                if (kb != null)
                {
                    if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveInput.y += 1f;
                    if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveInput.y -= 1f;
                    if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveInput.x += 1f;
                    if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveInput.x -= 1f;
                }
                if (touch != null && touch.MoveAxis.sqrMagnitude > 0.01f)
                    moveInput += touch.MoveAxis;
            }
            if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();

            bool isWalk = kb != null && kb.leftShiftKey.isPressed;
            float baseSpeed = IsCrawling ? crawlSpeed : (IsCrouching ? crouchSpeed : (isWalk ? walkSpeed : runSpeed));
            float weapMult = arsenal != null && arsenal.ActiveWeapon != null ? arsenal.ActiveWeapon.moveSpeedMult : 1f;
            float speed = baseSpeed * weapMult;

            Vector3 horizMove = (transform.forward * moveInput.y + transform.right * moveInput.x) * speed;

            if (_cc.isGrounded && _verticalVel < 0f)
                _verticalVel = -2f;

            bool jumpPressed = !IsCrouching && jumpInput;
            if (jumpPressed)
                _verticalVel = Mathf.Sqrt(jumpHeight * -2f * gravity);

            _verticalVel += gravity * Time.deltaTime;
            Vector3 motion = horizMove + Vector3.up * _verticalVel;
            _cc.Move(motion * Time.deltaTime);

            if (!_wasGrounded && _cc.isGrounded)
                _landDip = -0.095f;
            _wasGrounded = _cc.isGrounded;

            SpeedNorm = Mathf.Lerp(SpeedNorm, Mathf.Clamp01(horizMove.magnitude / runSpeed), Time.deltaTime * 10f);
            _bobTime += Time.deltaTime * (SpeedNorm > 0.08f ? (IsCrawling ? 5.2f : (IsCrouching ? 6.2f : 9.2f)) : 1.4f);
            _landDip = Mathf.Lerp(_landDip, 0f, Time.deltaTime * 11f);
            _strafeRoll = Mathf.Lerp(_strafeRoll, -moveInput.x * 1.4f, Time.deltaTime * 10f);

            if (_cc.isGrounded && SpeedNorm > 0.28f && !IsCrouching)
            {
                int halfCycle = Mathf.FloorToInt(_bobTime / Mathf.PI);
                if (halfCycle != _lastStepHalfCycle)
                {
                    _lastStepHalfCycle = halfCycle;
                    AudioManager.Instance?.PlayFootstep(SpeedNorm);
                }
            }

            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (eyeAnchor != null)
            {
                float targetEyeY = IsCrawling ? 0.40f : (IsCrouching ? 0.92f : 1.62f);
                float bobX = SpeedNorm > 0.08f ? Mathf.Sin(_bobTime * 0.5f) * 0.014f * SpeedNorm : 0f;
                float bobY = SpeedNorm > 0.08f ? (Mathf.Sin(_bobTime) * 0.018f + Mathf.Cos(_bobTime * 2f) * 0.004f) * SpeedNorm : Mathf.Sin(_bobTime) * 0.003f;
                Vector3 ep = eyeAnchor.localPosition;
                ep.x = Mathf.Lerp(ep.x, bobX, Time.deltaTime * 12f);
                ep.y = Mathf.Lerp(ep.y, targetEyeY + bobY + _landDip, Time.deltaTime * 12f);
                eyeAnchor.localPosition = ep;
                eyeAnchor.localRotation = Quaternion.Euler(_pitch, 0f, _strafeRoll);

                float targetRadius = IsCrawling ? 0.18f : (IsCrouching ? 0.22f : _defaultCcRadius);
                float targetHeight = IsCrawling ? 0.58f : (IsCrouching ? 1.08f : 1.85f);
                _cc.radius = Mathf.Lerp(_cc.radius, targetRadius, Time.deltaTime * 12f);
                _cc.height = Mathf.Lerp(_cc.height, targetHeight, Time.deltaTime * 12f);
                _cc.center = new Vector3(0f, _cc.height * 0.5f, 0f);
            }

            // Weapon Controls (Desktop + Touch) + Scope/ADS + Frag Grenades
            if (arsenal != null)
            {
                if (kb != null)
                {
                    if (kb.digit1Key.wasPressedThisFrame) { _isScoped = false; arsenal.SelectSlot(0); }
                    else if (kb.digit2Key.wasPressedThisFrame) { _isScoped = false; arsenal.SelectSlot(1); }
                    else if (kb.digit3Key.wasPressedThisFrame) { _isScoped = false; arsenal.SelectSlot(2); }
                    else if (kb.gKey.wasPressedThisFrame || kb.digit4Key.wasPressedThisFrame) arsenal.TryThrowGrenade();
                    else if (kb.vKey.wasPressedThisFrame && arsenal.ActiveWeapon != null && arsenal.ActiveWeapon.id == "hybrid_sniper_ar") arsenal.ToggleHybridMode();
                }

                if (touch != null && touch.ConsumeGrenadePressed())
                    arsenal.TryThrowGrenade();

                bool hasZoom = arsenal.ActiveWeapon != null && arsenal.ActiveWeapon.zoomFov > 0f && !arsenal.IsReloading;
                if (hasZoom && ((mouse != null && mouse.rightButton.wasPressedThisFrame) || (touch != null && touch.ConsumeScopePressed())))
                    _isScoped = !_isScoped;
                else if (!hasZoom)
                    _isScoped = false;

                float adsLerpSpd = arsenal.ActiveWeapon != null ? arsenal.ActiveWeapon.adsSpeed : 14f;
                _scopeBlend = Mathf.Lerp(_scopeBlend, (_isScoped && hasZoom) ? 1f : 0f, Time.deltaTime * adsLerpSpd);

                if (fpsCamera != null)
                {
                    float runFovBoost = (!_isScoped && !IsCrouching && SpeedNorm > 0.55f) ? Mathf.Lerp(0f, 3.2f, (SpeedNorm - 0.55f) / 0.45f) : 0f;
                    float targetFov = (_isScoped && hasZoom) ? arsenal.ActiveWeapon.zoomFov : (68f + runFovBoost);
                    fpsCamera.Lens.FieldOfView = Mathf.Lerp(fpsCamera.Lens.FieldOfView, targetFov, Time.deltaTime * adsLerpSpd);
                    if (fpsCamera.Lens.NearClipPlane > 0.03f) fpsCamera.Lens.NearClipPlane = 0.02f;
                }

                bool fireHeld = (!touchMode && mouse != null && mouse.leftButton.isPressed) || (touch != null && touch.FireHeld);
                bool firePressed = (!touchMode && mouse != null && mouse.leftButton.wasPressedThisFrame) || (touch != null && touch.ConsumeFirePressed());
                bool altPressed = !touchMode && mouse != null && mouse.rightButton.wasPressedThisFrame;
                bool reloadPressed = (kb != null && kb.rKey.wasPressedThisFrame) || (touch != null && touch.ConsumeReloadPressed());
                bool hideForSniper = IsSniperScope && _scopeBlend > 0.68f;
                arsenal.TickWeapon(SpeedNorm, _cc.isGrounded, IsCrouching, fireHeld, firePressed, altPressed, reloadPressed, moveInput.x, _landDip, _scopeBlend, hideForSniper, lookStep);
            }
        }

        private bool CanFitHeight(float desiredHeight)
        {
            if (_cc == null || _cc.height >= desiredHeight - 0.05f) return true;
            float r = Mathf.Min(_cc.radius, 0.26f);
            Vector3 origin = transform.position + Vector3.up * (r + 0.08f);
            float dist = Mathf.Max(0.1f, desiredHeight - r * 2f - 0.05f);
            RaycastHit[] hits = Physics.SphereCastAll(origin, r, Vector3.up, dist, ~(1 << 2), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                if (!hits[i].transform.IsChildOf(transform)) return false;
            }
            return true;
        }

        private float EvaluateAimAssist(out float yawStep, out float pitchStep)
        {
            yawStep = 0f;
            pitchStep = 0f;
            if (eyeAnchor == null || arsenal == null || arsenal.ActiveWeapon == null || arsenal.ActiveWeapon.kind == WeaponKind.Knife)
                return 1f;

            Vector3 camPos = eyeAnchor.position;
            Vector3 camFwd = eyeAnchor.forward;
            var bots = SoldierBot.ActiveBots;
            float bestAng = 5.0f;
            Vector3 bestDir = Vector3.zero;

            for (int i = 0; i < bots.Count; i++)
            {
                SoldierBot b = bots[i];
                if (b == null || b.IsDead || SoldierBot.AreAllied(b.Team, Team)) continue;
                Vector3 center = b.transform.position + Vector3.up * (b.IsBossZombie ? 1.55f : 1.25f);
                Vector3 toBot = center - camPos;
                float dist = toBot.magnitude;
                if (dist < 1.2f || dist > 52f) continue;
                Vector3 dir = toBot / dist;
                float ang = Vector3.Angle(camFwd, dir);
                if (ang < bestAng)
                {
                    if (Physics.Raycast(camPos, dir, out RaycastHit hit, dist - 0.35f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (!hit.transform.IsChildOf(b.transform)) continue;
                    }
                    bestAng = ang;
                    bestDir = dir;
                }
            }

            if (NetworkSessionService.IsOnlineActive)
            {
                var avatars = NetworkPlayerAvatar.ActiveAvatars;
                for (int i = 0; i < avatars.Count; i++)
                {
                    NetworkPlayerAvatar av = avatars[i];
                    if (av == null || av.IsOwner || av.NetIsDead.Value || SoldierBot.AreAllied((TeamSide)av.NetTeam.Value, Team)) continue;
                    Vector3 center = av.transform.position + Vector3.up * 1.25f;
                    Vector3 toAv = center - camPos;
                    float dist = toAv.magnitude;
                    if (dist < 1.2f || dist > 52f) continue;
                    Vector3 dir = toAv / dist;
                    float ang = Vector3.Angle(camFwd, dir);
                    if (ang < bestAng)
                    {
                        if (Physics.Raycast(camPos, dir, out RaycastHit hit, dist - 0.35f, ~0, QueryTriggerInteraction.Ignore))
                        {
                            if (!hit.transform.IsChildOf(av.transform)) continue;
                        }
                        bestAng = ang;
                        bestDir = dir;
                    }
                }
            }

            if (bestDir == Vector3.zero) return 1f;

            // Gentle swipe friction near target + subtle magnetism when scoping or firing on mobile/PC
            float friction = Mathf.Lerp(0.68f, 0.92f, bestAng / 5.0f);
            bool activeEngage = _isScoped || (MobileTouchInput.Instance != null && MobileTouchInput.Instance.FireHeld);
            if (activeEngage && bestAng > 0.35f)
            {
                Quaternion targetRot = Quaternion.LookRotation(bestDir, Vector3.up);
                Vector3 tEuler = targetRot.eulerAngles;
                float targetPitch = tEuler.x > 180f ? tEuler.x - 360f : tEuler.x;
                float dy = Mathf.DeltaAngle(_yaw, tEuler.y);
                float dp = targetPitch - _pitch;
                float pull = Mathf.Min(1f, Time.deltaTime * (MobileTouchInput.Instance != null && MobileTouchInput.Instance.IsTouchActive ? 5.5f : 3.2f));
                yawStep = dy * pull;
                pitchStep = dp * pull;
            }
            return friction;
        }

        public void ApplyRecoil(float pitchKick, float yawKick)
        {
            _pitch = Mathf.Clamp(_pitch - pitchKick, -82f, 82f);
            _yaw += yawKick;
            _recoilRecoveryPitch += pitchKick * 0.78f;
            if (impulseSource != null)
                impulseSource.GenerateImpulse(new Vector3(0f, -0.04f, -0.06f) * pitchKick);
        }

        public void ApplyExplosionShake(float intensity01)
        {
            if (impulseSource != null && intensity01 > 0.01f)
                impulseSource.GenerateImpulse(new Vector3(0.18f, 0.32f, -0.25f) * Mathf.Clamp01(intensity01) * 2.2f);
        }

        public bool TakeDamage(int amount, bool headshot, string attackerName, TeamSide attackerTeam, Vector3 hitPoint, Vector3 attackerWorldPos = default)
        {
            if (NetworkSessionService.IsPureClient) return false;
            if (IsDead || HasSpawnProtection || SoldierBot.AreAllied(attackerTeam, Team)) return false;
            if (GameLoop.Instance == null || GameLoop.Instance.State != GameState.Playing) return false;

            float absorbRatio = GameLoop.Instance != null ? GameLoop.Instance.ArmorAbsorbRatio : 0.35f;
            int armorAbsorb = Mathf.Min(Armor, Mathf.RoundToInt(amount * absorbRatio));
            Armor -= armorAbsorb;
            int hpLoss = Mathf.Max(2, amount - armorAbsorb);
            Health = Mathf.Max(0, Health - hpLoss);

            if (NetworkSessionService.IsHostOrServer && NetworkPlayerAvatar.LocalAvatar != null)
            {
                NetworkPlayerAvatar.LocalAvatar.NetHealth.Value = Health;
                NetworkPlayerAvatar.LocalAvatar.NetArmor.Value = Armor;
            }

            AudioManager.Instance?.PlayBodyHit();
            if (impulseSource != null)
                impulseSource.GenerateImpulse(new Vector3(0.22f, 0.16f, -0.22f));

            DamageTaken?.Invoke();
            if (attackerWorldPos != default)
                DirectionalHitReceived?.Invoke(attackerWorldPos);
            VitalsChanged?.Invoke();

            if (Health <= 0)
            {
                IsDead = true;
                _isScoped = false;
                MobileTouchInput.Instance?.ResetTransientInputs();
                bool online = NetworkSessionService.IsOnlineActive;
                bool limitedRevives = GameLoop.Instance.UsesLimitedRevives;
                bool canRevive = online || !limitedRevives || GameLoop.Instance.TryConsumeRevive();
                _noRevivesDefeatPending = limitedRevives && !canRevive;
                float respawnDelay = !limitedRevives
                    ? (GameLoop.Instance.SelectedMode == GameModeType.BombDefusal ? 3.5f : 2.5f)
                    : (canRevive ? 2.5f : 3.2f);
                _respawnTimer = respawnDelay;
                _deathRoll = 0f;
                if (online && NetworkSessionService.IsHostOrServer && NetworkPlayerAvatar.LocalAvatar != null)
                    NetworkPlayerAvatar.LocalAvatar.ScheduleHostDeathOnServer();
                if (weaponMount != null) weaponMount.gameObject.SetActive(false);
                arsenal?.SetHandsVisible(false);
                BombObjectiveController.Instance?.OnPlayerCarrierKilled(transform.position);
                DeathStateChanged?.Invoke();
                GameLoop.Instance.RegisterKill(attackerTeam, attackerName, PlayerLabel, attackerTeam == TeamSide.Zombie ? "CLAWS" : "AK-47", headshot, false, true);
            }
            return true;
        }

        public void ApplyNetworkVitals(int nextHp, int nextArmor, bool killed, string attackerName, Vector3 attackerWorldPos = default)
        {
            if (IsDead && !killed) return;
            Health = Mathf.Clamp(nextHp, 0, maxHealth);
            Armor = Mathf.Clamp(nextArmor, 0, maxArmor);

            AudioManager.Instance?.PlayBodyHit();
            if (impulseSource != null)
                impulseSource.GenerateImpulse(new Vector3(0.22f, 0.16f, -0.22f));

            DamageTaken?.Invoke();
            if (attackerWorldPos != default)
                DirectionalHitReceived?.Invoke(attackerWorldPos);
            VitalsChanged?.Invoke();

            if (killed && !IsDead)
            {
                IsDead = true;
                _isScoped = false;
                MobileTouchInput.Instance?.ResetTransientInputs();
                _noRevivesDefeatPending = false;
                _respawnTimer = 2.5f;
                _deathRoll = 0f;
                if (weaponMount != null) weaponMount.gameObject.SetActive(false);
                arsenal?.SetHandsVisible(false);
                BombObjectiveController.Instance?.OnPlayerCarrierKilled(transform.position);
                DeathStateChanged?.Invoke();
            }
        }

        public void ApplyNetworkHeal(int nextHp)
        {
            Health = Mathf.Clamp(nextHp, 0, maxHealth);
            VitalsChanged?.Invoke();
        }

        public void ClearSpawnProtectionOnAttack()
        {
            if (SpawnProtectionRemaining > 0f)
                SpawnProtectionRemaining = 0f;
            if (NetworkSessionService.IsOnlineActive && NetworkPlayerAvatar.LocalAvatar != null && NetworkPlayerAvatar.LocalAvatar.NetSpawnProtected.Value)
                NetworkPlayerAvatar.LocalAvatar.ClearSpawnProtectionServerRpc();
        }

        public void ActivateSpawnProtection(float duration = 3.0f)
        {
            SpawnProtectionRemaining = Mathf.Max(SpawnProtectionRemaining, duration);
        }

        public void ClearSpawnProtectionForTest()
        {
            SpawnProtectionRemaining = 0f;
        }

        public void ConfigureForMatch(TeamSide team, float shieldDuration = 3.0f)
        {
            Team = team;
            ActivateSpawnProtection(shieldDuration);
        }

        public void TeleportTo(Vector3 pos, Quaternion rot)
        {
            _proneToggled = false;
            IsCrawling = false;
            IsCrouching = false;
            StanceIndex = 0;
            MobileTouchInput.Instance?.ResetStance();
            if (_cc != null)
            {
                _cc.enabled = false;
                _cc.radius = _defaultCcRadius;
                _cc.height = 1.85f;
                _cc.center = new Vector3(0f, 0.925f, 0f);
            }
            transform.position = pos;
            transform.rotation = rot;
            _yaw = rot.eulerAngles.y;
            _pitch = 0f;
            _verticalVel = 0f;
            if (_cc != null) _cc.enabled = true;
        }

        public void RespawnAt(Vector3 pos, Quaternion rot)
        {
            SetRespawnPoint(pos, rot);
            Respawn();
        }

        public void SwapSpawnWithBot(SoldierBot bot)
        {
            if (bot == null) return;
            Vector3 oldPos = _spawnPos;
            Quaternion oldRot = _spawnRot;
            _spawnPos = bot.SpawnPos;
            _spawnRot = bot.SpawnRot;
            bot.SetSpawnPoint(oldPos, oldRot);

            _cc.enabled = false;
            transform.position = _spawnPos;
            transform.rotation = _spawnRot;
            _yaw = _spawnRot.eulerAngles.y;
            _pitch = 0f;
            _cc.enabled = true;
        }

        public void HealBonus(int amount)
        {
            if (IsDead) return;
            Health = Mathf.Clamp(Health + amount, 0, maxHealth);
            VitalsChanged?.Invoke();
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

        public void RefillArmorAndHealth()
        {
            Health = maxHealth;
            Armor = maxArmor;
            VitalsChanged?.Invoke();
        }

        public void SetRespawnPoint(Vector3 pos, Quaternion rot)
        {
            _spawnPos = pos;
            _spawnRot = rot;
        }

        public void ReviveInPlace()
        {
            IsDead = false;
            _noRevivesDefeatPending = false;
            _deathRoll = 0f;
            _respawnTimer = 0f;
            Health = maxHealth;
            Armor = Mathf.Max(Armor, 50);
            _pitch = 0f;
            _verticalVel = 0f;
            if (eyeAnchor != null)
            {
                eyeAnchor.localPosition = new Vector3(0f, 1.62f, 0f);
                eyeAnchor.localRotation = Quaternion.identity;
            }
            ActivateSpawnProtection(3.5f);
            bool showViewmodel = GameLoop.Instance != null && GameLoop.Instance.State == GameState.Playing;
            if (weaponMount != null) weaponMount.gameObject.SetActive(showViewmodel);
            arsenal?.SetHandsVisible(showViewmodel);
            DeathStateChanged?.Invoke();
            VitalsChanged?.Invoke();
        }

        public void Respawn()
        {
            IsDead = false;
            _proneToggled = false;
            IsCrawling = false;
            IsCrouching = false;
            StanceIndex = 0;
            MobileTouchInput.Instance?.ResetStance();
            _noRevivesDefeatPending = false;
            _deathRoll = 0f;
            Health = maxHealth;
            Armor = Mathf.Max(Armor, GameLoop.Instance != null ? GameLoop.Instance.StartingArmor : 25);
            _cc.enabled = false;
            _cc.radius = _defaultCcRadius;
            _cc.height = 1.85f;
            _cc.center = new Vector3(0f, 0.925f, 0f);
            transform.position = _spawnPos;
            transform.rotation = _spawnRot;
            _yaw = _spawnRot.eulerAngles.y;
            _pitch = 0f;
            _verticalVel = 0f;
            if (eyeAnchor != null)
            {
                eyeAnchor.localPosition = new Vector3(0f, 1.62f, 0f);
                eyeAnchor.localRotation = Quaternion.identity;
            }
            _cc.enabled = true;
            arsenal?.RefillAllAmmo();
            ActivateSpawnProtection(NetworkSessionService.IsOnlineActive ? 2.5f : 3.0f);
            if (NetworkSessionService.IsHostOrServer && NetworkPlayerAvatar.LocalAvatar != null)
            {
                NetworkPlayerAvatar.LocalAvatar.NetHealth.Value = Health;
                NetworkPlayerAvatar.LocalAvatar.NetArmor.Value = Armor;
                NetworkPlayerAvatar.LocalAvatar.NetIsDead.Value = false;
                NetworkPlayerAvatar.LocalAvatar.NetSpawnProtected.Value = true;
            }
            bool showViewmodel = GameLoop.Instance != null && GameLoop.Instance.State == GameState.Playing;
            if (weaponMount != null) weaponMount.gameObject.SetActive(showViewmodel);
            arsenal?.SetHandsVisible(showViewmodel);
            DeathStateChanged?.Invoke();
            VitalsChanged?.Invoke();
        }

        public void SetInjectedMove(Vector2 move, bool active)
        {
            _injectedMove = move;
            _hasInjectedMove = active;
        }
    }
}
