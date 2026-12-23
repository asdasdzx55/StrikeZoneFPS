using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Services.Authentication;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Networked representation of a connected player across desktop and mobile.
    /// Owning client drives transform smoothly with local FPS controls (NetworkTransform AuthorityMode.Owner)
    /// while Host validates hits, spawn shield, health, armor, deaths, team-base respawns, and kill attribution.
    /// </summary>
    public class NetworkPlayerAvatar : NetworkBehaviour
    {
        public static NetworkPlayerAvatar LocalAvatar { get; private set; }
        private static readonly List<NetworkPlayerAvatar> AllAvatars = new List<NetworkPlayerAvatar>();
        public static IReadOnlyList<NetworkPlayerAvatar> ActiveAvatars => AllAvatars;

        [Header("3rd-Person Avatar Rig (Shown ONLY on Remote Clients)")]
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Animator animator;
        [SerializeField] private Renderer[] teamTintRenderers;
        [SerializeField] private Collider[] hitboxColliders;
        [SerializeField] private GameObject rifleProp;
        [SerializeField] private BotHealthBar overheadHealthBar;

        public readonly NetworkVariable<int> NetTeam = new NetworkVariable<int>((int)TeamSide.Swat);
        public readonly NetworkVariable<int> NetTeamSlot = new NetworkVariable<int>(0);
        public readonly NetworkVariable<int> NetHealth = new NetworkVariable<int>(100);
        public readonly NetworkVariable<int> NetArmor = new NetworkVariable<int>(25);
        public readonly NetworkVariable<bool> NetIsDead = new NetworkVariable<bool>(false);
        public readonly NetworkVariable<bool> NetSpawnProtected = new NetworkVariable<bool>(false);
        public readonly NetworkVariable<bool> NetIsCrouching = new NetworkVariable<bool>(false);
        public readonly NetworkVariable<bool> NetHoldingObjective = new NetworkVariable<bool>(false);
        public readonly NetworkVariable<float> NetAimPitch = new NetworkVariable<float>(0f);
        public readonly NetworkVariable<int> NetKills = new NetworkVariable<int>(0);
        public readonly NetworkVariable<FixedString32Bytes> NetWeaponId = new NetworkVariable<FixedString32Bytes>("hk416");
        public readonly NetworkVariable<FixedString32Bytes> NetPlayerSkinId = new NetworkVariable<FixedString32Bytes>("swat_default");
        public readonly NetworkVariable<FixedString32Bytes> NetPlayerName = new NetworkVariable<FixedString32Bytes>("PLAYER");

        private static readonly int SpeedParam = Animator.StringToHash("Speed");
        private Vector3 _lastPos;
        private float _smoothedAnimSpeed;
        private string _lastSentWeaponId = "";
        private bool _lastSentCrouch;
        private bool _lastSentObjHold;
        private float _lastSentPitch;
        private float _nextPoseSyncTime;
        private float _hostRespawnAt;
        private bool _hostPendingRespawn;
        private float _hostSpawnShieldUntil;
        private bool _lastRemoteVisible;
        private NetworkTransform _netTransform;

        private Transform _remoteMuzzlePoint;
        private AvatarWeaponIK _avatarIk;
        private readonly Dictionary<string, List<GameObject>> _remoteWeaponVariants = new Dictionary<string, List<GameObject>>();
        private readonly List<Renderer> _baseRifleRenderers = new List<Renderer>();
        private string _activeRemoteWeaponVisualId = "";
        private bool _wasEverSpawned;

        private void Awake()
        {
            _netTransform = GetComponent<NetworkTransform>();
            foreach (SkinnedMeshRenderer smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr != null) smr.updateWhenOffscreen = true;
            }
            if (rifleProp != null)
            {
                foreach (Renderer r in rifleProp.GetComponentsInChildren<Renderer>(true))
                    if (r != null) _baseRifleRenderers.Add(r);

                BuildRemoteWeaponVariants();
                GameObject muz = new GameObject("AvatarMuzzlePoint");
                muz.transform.SetParent(rifleProp.transform, false);
                muz.transform.localPosition = new Vector3(0.45f, 0.02f, 0f);
                _remoteMuzzlePoint = muz.transform;
            }
            if (animator != null && animator.isHuman)
            {
                _avatarIk = animator.gameObject.GetComponent<AvatarWeaponIK>();
                if (_avatarIk == null) _avatarIk = animator.gameObject.AddComponent<AvatarWeaponIK>();
                _avatarIk.Initialize(animator, this, rifleProp != null ? rifleProp.transform : null, _remoteMuzzlePoint);
            }
        }

        public static bool TryGetByClientId(ulong clientId, out NetworkPlayerAvatar avatar)
        {
            for (int i = 0; i < AllAvatars.Count; i++)
            {
                if (AllAvatars[i] != null && AllAvatars[i].OwnerClientId == clientId)
                {
                    avatar = AllAvatars[i];
                    return true;
                }
            }
            avatar = null;
            return false;
        }

        public override void OnNetworkSpawn()
        {
            _wasEverSpawned = true;
            if (!AllAvatars.Contains(this)) AllAvatars.Add(this);
            _lastPos = transform.position;
            _lastRemoteVisible = false;

            NetTeam.OnValueChanged += OnTeamChanged;
            NetTeamSlot.OnValueChanged += OnTeamSlotChanged;
            NetHealth.OnValueChanged += OnVitalsChanged;
            NetIsDead.OnValueChanged += OnDeadChanged;
            NetWeaponId.OnValueChanged += OnWeaponChanged;
            NetPlayerSkinId.OnValueChanged += OnPlayerSkinNetChanged;
            NetIsCrouching.OnValueChanged += OnCrouchChanged;

            if (IsOwner)
            {
                LocalAvatar = this;
                SetRemoteVisualsActive(false);

                TeamSide preferred = NetworkSessionService.Instance != null
                    ? NetworkSessionService.Instance.OnlinePreferredSide
                    : TeamSide.Swat;
                string myName = $"P-{OwnerClientId + 1}";
                string wId = GameLoop.Instance?.Player?.Arsenal?.ActiveWeapon?.id ?? "m1911";
                string pid = AuthenticationService.Instance != null && AuthenticationService.Instance.IsSignedIn
                    ? (AuthenticationService.Instance.PlayerId ?? "")
                    : "";
                string mySkin = GameLoop.Instance != null ? GameLoop.Instance.ActivePlayerSkinId : "swat_default";
                _lastSentWeaponId = wId;
                RequestInitAvatarServerRpc((int)preferred, new FixedString32Bytes(myName), new FixedString32Bytes(wId), new FixedString64Bytes(pid), new FixedString32Bytes(mySkin));
            }
            else
            {
                EnsureTeamAvatarVisual((TeamSide)NetTeam.Value);
                overheadHealthBar?.Initialize((TeamSide)NetTeam.Value);
                RefreshTeamColor();
                ApplyRemoteWeaponVisual(NetWeaponId.Value.ToString());
                ApplyRemoteCrouchPose(NetIsCrouching.Value);
                RefreshRemoteVisibility(force: true);
                RefreshRemoteHealthBar();
            }
        }

        public override void OnNetworkDespawn()
        {
            CleanupAvatarLocalState();
            NetTeam.OnValueChanged -= OnTeamChanged;
            NetTeamSlot.OnValueChanged -= OnTeamSlotChanged;
            NetHealth.OnValueChanged -= OnVitalsChanged;
            NetIsDead.OnValueChanged -= OnDeadChanged;
            NetWeaponId.OnValueChanged -= OnWeaponChanged;
            NetPlayerSkinId.OnValueChanged -= OnPlayerSkinNetChanged;
            NetIsCrouching.OnValueChanged -= OnCrouchChanged;
        }

        public override void OnDestroy()
        {
            CleanupAvatarLocalState();
            base.OnDestroy();
        }

        private void CleanupAvatarLocalState()
        {
            AllAvatars.Remove(this);
            if (LocalAvatar == this) LocalAvatar = null;
            _lastRemoteVisible = false;
            SetRemoteVisualsActive(false);
        }

        public static void CleanupAllOnLocalShutdown()
        {
            for (int i = AllAvatars.Count - 1; i >= 0; i--)
            {
                NetworkPlayerAvatar av = AllAvatars[i];
                if (av != null)
                {
                    av._lastRemoteVisible = false;
                    av.SetRemoteVisualsActive(false);
                }
            }
            AllAvatars.Clear();
            LocalAvatar = null;
        }

        public static void ForceDespawnClientOnServer(ulong clientId, out string leftPlayerName)
        {
            leftPlayerName = $"P-{clientId + 1}";
            for (int i = AllAvatars.Count - 1; i >= 0; i--)
            {
                NetworkPlayerAvatar av = AllAvatars[i];
                if (av == null)
                {
                    AllAvatars.RemoveAt(i);
                    continue;
                }
                if (av.OwnerClientId != clientId) continue;

                string syncedName = av.NetPlayerName.Value.ToString();
                if (!string.IsNullOrEmpty(syncedName))
                    leftPlayerName = syncedName;

                av.CleanupAvatarLocalState();
                if (av.NetworkObject != null && av.NetworkObject.IsSpawned)
                    av.NetworkObject.Despawn(true);
                else
                    Destroy(av.gameObject);
            }
        }

        private void RefreshRemoteVisibility(bool force = false)
        {
            if (IsOwner) return;
            bool matchLive = (NetworkMatchSync.Instance != null && NetworkMatchSync.Instance.NetMatchPhase.Value == 1)
                || (GameLoop.Instance != null && GameLoop.Instance.State == GameState.Playing);
            bool show = matchLive && !NetIsDead.Value;
            if (!force && show == _lastRemoteVisible) return;
            _lastRemoteVisible = show;
            SetRemoteVisualsActive(show);
        }

        public static void RefreshAllRemoteIndicators()
        {
            for (int i = 0; i < AllAvatars.Count; i++)
            {
                NetworkPlayerAvatar av = AllAvatars[i];
                if (av == null || av.IsOwner) continue;
                av.RefreshTeamColor();
                av.overheadHealthBar?.SetTeamColor((TeamSide)av.NetTeam.Value);
                av.ApplyRemoteWeaponVisual(av.NetWeaponId.Value.ToString());
                av.ApplyRemoteCrouchPose(av.NetIsCrouching.Value);
                av.RefreshRemoteVisibility(force: true);
                av.RefreshRemoteHealthBar();
            }
        }

        public void SyncPositionAndLoadoutImmediate()
        {
            if (!IsOwner) return;
            PlayerFPSController player = GameLoop.Instance != null ? GameLoop.Instance.Player : null;
            if (player != null)
            {
                if (_netTransform != null && _netTransform.CanCommitToTransform)
                    _netTransform.Teleport(player.transform.position, player.transform.rotation, Vector3.one);
                else
                    transform.SetPositionAndRotation(player.transform.position, player.transform.rotation);

                string wId = player.Arsenal?.ActiveWeapon?.id ?? "m1911";
                if (wId != _lastSentWeaponId)
                {
                    _lastSentWeaponId = wId;
                    if (IsSpawned) UpdateWeaponServerRpc(new FixedString32Bytes(wId));
                }
            }
        }

        private void SetRemoteVisualsActive(bool active)
        {
            if (visualRoot != null) visualRoot.SetActive(active);
            if (overheadHealthBar != null)
            {
                if (overheadHealthBar.gameObject != gameObject)
                    overheadHealthBar.gameObject.SetActive(active);
                overheadHealthBar.SetHealthRatio(Mathf.Clamp01(NetHealth.Value / 100f), active && !NetIsDead.Value && NetHealth.Value > 0);
            }
            if (hitboxColliders != null)
            {
                bool enableHb = active && !NetIsDead.Value;
                for (int i = 0; i < hitboxColliders.Length; i++)
                {
                    if (hitboxColliders[i] == null) continue;
                    hitboxColliders[i].enabled = enableHb;
                }
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void RequestInitAvatarServerRpc(int preferredTeamInt, FixedString32Bytes pName, FixedString32Bytes weaponId, FixedString64Bytes playerServiceId, FixedString32Bytes playerSkinId)
        {
            NetworkSessionService.Instance?.RegisterClientPlayerIdOnServer(OwnerClientId, playerServiceId.ToString());
            TeamSide assigned = ResolveBalancedTeamOnServer(OwnerClientId, (TeamSide)preferredTeamInt, out int slot);
            NetTeam.Value = (int)assigned;
            NetTeamSlot.Value = slot;
            NetPlayerName.Value = pName;
            NetWeaponId.Value = weaponId;
            NetPlayerSkinId.Value = playerSkinId.Length > 0 ? playerSkinId : new FixedString32Bytes("swat_default");
            NetHealth.Value = 100;
            NetArmor.Value = 25;
            NetIsDead.Value = false;
            NetSpawnProtected.Value = true;
            _hostSpawnShieldUntil = Time.time + 2.5f;
            _hostPendingRespawn = false;

            ApplyAssignedTeamOwnerRpc((int)assigned, slot);
        }

        public TeamSide ResolveBalancedTeamOnServer(ulong requesterClientId, TeamSide hostPreferred, out int slot)
        {
            bool isZombie = NetworkMatchSync.Instance != null && NetworkMatchSync.Instance.NetMode.Value == (int)GameModeType.ZombieSurvival;
            if (isZombie)
            {
                int zSlot = 0;
                for (int i = 0; i < AllAvatars.Count; i++)
                {
                    if (AllAvatars[i] != null && AllAvatars[i].OwnerClientId < requesterClientId) zSlot++;
                }
                slot = zSlot;
                return TeamSide.Swat;
            }

            if (requesterClientId == NetworkManager.ServerClientId)
            {
                slot = 0;
                return hostPreferred == TeamSide.Hostile ? TeamSide.Hostile : TeamSide.Swat;
            }

            int swatCount = 0;
            int hostileCount = 0;
            for (int i = 0; i < AllAvatars.Count; i++)
            {
                NetworkPlayerAvatar av = AllAvatars[i];
                if (av == null || av.OwnerClientId == requesterClientId) continue;
                if ((TeamSide)av.NetTeam.Value == TeamSide.Hostile) hostileCount++;
                else swatCount++;
            }
            TeamSide chosen = swatCount <= hostileCount ? TeamSide.Swat : TeamSide.Hostile;
            slot = chosen == TeamSide.Swat ? swatCount : hostileCount;
            return chosen;
        }

        public static void RebalanceAllAvatarsForModeOnServer(GameModeType mode)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
            TeamSide hostSide = NetworkSessionService.Instance != null && NetworkSessionService.Instance.OnlinePreferredSide == TeamSide.Hostile
                ? TeamSide.Hostile
                : TeamSide.Swat;

            // Deterministic ordering: Host FIRST, then non-host clients sorted by OwnerClientId ascending.
            var sorted = new List<NetworkPlayerAvatar>();
            for (int i = 0; i < AllAvatars.Count; i++)
                if (AllAvatars[i] != null) sorted.Add(AllAvatars[i]);
            sorted.Sort((a, b) =>
            {
                bool aHost = a.OwnerClientId == NetworkManager.ServerClientId;
                bool bHost = b.OwnerClientId == NetworkManager.ServerClientId;
                if (aHost != bHost) return aHost ? -1 : 1;
                return a.OwnerClientId.CompareTo(b.OwnerClientId);
            });

            if (mode == GameModeType.ZombieSurvival)
            {
                for (int i = 0; i < sorted.Count; i++)
                {
                    NetworkPlayerAvatar av = sorted[i];
                    av.NetTeam.Value = (int)TeamSide.Swat;
                    av.NetTeamSlot.Value = i;
                    av.NetHealth.Value = 100;
                    av.NetArmor.Value = 25;
                    av.NetIsDead.Value = false;
                    av.NetKills.Value = 0;
                    av.NetSpawnProtected.Value = true;
                    av._hostSpawnShieldUntil = Time.time + 3.0f;
                    av._hostPendingRespawn = false;
                }
                return;
            }

            // PvP: Host occupies preferred side FIRST, then joining clients strictly balance into minority side (1v1 = guaranteed Swat vs Hostile).
            int swatCount = 0;
            int hostileCount = 0;
            for (int i = 0; i < sorted.Count; i++)
            {
                NetworkPlayerAvatar av = sorted[i];
                TeamSide t;
                int slot;
                if (av.OwnerClientId == NetworkManager.ServerClientId)
                {
                    t = hostSide;
                }
                else
                {
                    t = swatCount <= hostileCount ? TeamSide.Swat : TeamSide.Hostile;
                }

                if (t == TeamSide.Hostile) slot = hostileCount++;
                else slot = swatCount++;

                av.NetTeam.Value = (int)t;
                av.NetTeamSlot.Value = slot;
                av.NetHealth.Value = 100;
                av.NetArmor.Value = 25;
                av.NetIsDead.Value = false;
                av.NetKills.Value = 0;
                av.NetSpawnProtected.Value = true;
                av._hostSpawnShieldUntil = Time.time + 2.5f;
                av._hostPendingRespawn = false;
            }
        }

        [Rpc(SendTo.Owner)]
        private void ApplyAssignedTeamOwnerRpc(int teamInt, int slot)
        {
            TeamSide assigned = (TeamSide)teamInt;
            if (NetworkSessionService.Instance != null)
                NetworkSessionService.Instance.OnlinePreferredSide = assigned;
            if (GameLoop.Instance != null)
                GameLoop.Instance.ApplyOnlineAssignedTeam(assigned, slot);
        }

        private void Update()
        {
            if (_wasEverSpawned && (!IsSpawned || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening))
            {
                CleanupAvatarLocalState();
                return;
            }
            if (!IsSpawned) return;

            if (!IsOwner)
            {
                RefreshRemoteVisibility();
                float dist = (transform.position - _lastPos).magnitude;
                _lastPos = transform.position;
                float rawSpeed = (dist > 3.5f || Time.deltaTime <= 0.0001f) ? 0f : (dist / Time.deltaTime);
                _smoothedAnimSpeed = Mathf.Lerp(_smoothedAnimSpeed, Mathf.Clamp(rawSpeed, 0f, 6.2f), Time.deltaTime * 11f);
                if (animator != null && animator.enabled)
                    animator.SetFloat(SpeedParam, NetIsDead.Value ? 0f : _smoothedAnimSpeed);
            }

            if (IsServer)
            {
                if (NetSpawnProtected.Value && Time.time >= _hostSpawnShieldUntil)
                    NetSpawnProtected.Value = false;

                if (_hostPendingRespawn && Time.time >= _hostRespawnAt)
                {
                    _hostPendingRespawn = false;
                    NetIsDead.Value = false;
                    NetHealth.Value = 100;
                    NetArmor.Value = 25;
                    NetSpawnProtected.Value = true;
                    _hostSpawnShieldUntil = Time.time + 2.5f;

                    Vector3 spPos = Vector3.zero;
                    Quaternion spRot = Quaternion.identity;
                    if (GameLoop.Instance != null)
                        GameLoop.Instance.GetDeterministicTeamSpawn((TeamSide)NetTeam.Value, NetTeamSlot.Value, out spPos, out spRot);
                    TriggerOwnerRespawnAtRpc(spPos, spRot);
                }
            }
        }

        private void LateUpdate()
        {
            if (!IsSpawned || !IsOwner) return;
            PlayerFPSController player = GameLoop.Instance != null ? GameLoop.Instance.Player : null;
            if (player != null)
            {
                float jump = Vector3.SqrMagnitude(transform.position - player.transform.position);
                if (jump > 9f && _netTransform != null && _netTransform.CanCommitToTransform)
                    _netTransform.Teleport(player.transform.position, player.transform.rotation, Vector3.one);
                else
                    transform.SetPositionAndRotation(player.transform.position, player.transform.rotation);

                string wId = player.Arsenal?.ActiveWeapon?.id ?? "m1911";
                if (wId != _lastSentWeaponId)
                {
                    _lastSentWeaponId = wId;
                    UpdateWeaponServerRpc(new FixedString32Bytes(wId));
                }

                if (Time.time >= _nextPoseSyncTime)
                {
                    bool crouch = player.IsCrouching;
                    float pitch = player.LookPitch;
                    if (crouch != _lastSentCrouch || Mathf.Abs(pitch - _lastSentPitch) > 2.2f)
                    {
                        _lastSentCrouch = crouch;
                        _lastSentPitch = pitch;
                        _nextPoseSyncTime = Time.time + 0.08f;
                        UpdatePoseServerRpc(crouch, pitch);
                    }
                }

                bool wantsObjHold = GameLoop.Instance != null && GameLoop.Instance.SelectedMode == GameModeType.BombDefusal
                    && BombObjectiveController.Instance != null && BombObjectiveController.Instance.CanLocalPlayerInteract
                    && ((UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.eKey.isPressed)
                        || (MobileTouchInput.Instance != null && MobileTouchInput.Instance.BombActionHeld));
                if (wantsObjHold != _lastSentObjHold)
                {
                    _lastSentObjHold = wantsObjHold;
                    UpdateObjectiveHoldServerRpc(wantsObjHold);
                }
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void UpdateWeaponServerRpc(FixedString32Bytes weaponId)
        {
            NetWeaponId.Value = weaponId;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void UpdatePoseServerRpc(bool crouching, float aimPitch)
        {
            NetIsCrouching.Value = crouching;
            NetAimPitch.Value = aimPitch;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void UpdateObjectiveHoldServerRpc(bool holding)
        {
            NetHoldingObjective.Value = holding;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void ClearSpawnProtectionServerRpc()
        {
            NetSpawnProtected.Value = false;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void RequestMedkitHealServerRpc(int maxHp)
        {
            if (NetIsDead.Value) return;
            NetHealth.Value = Mathf.Clamp(maxHp, 100, 200);
            NotifyHealedOwnerRpc(NetHealth.Value);
        }

        [Rpc(SendTo.Owner)]
        private void NotifyHealedOwnerRpc(int nextHp)
        {
            GameLoop.Instance?.Player?.ApplyNetworkHeal(nextHp);
        }

        public void ScheduleHostDeathOnServer()
        {
            if (!IsServer || _hostPendingRespawn) return;
            NetIsDead.Value = true;
            NetSpawnProtected.Value = false;
            _hostPendingRespawn = true;
            _hostRespawnAt = Time.time + 2.5f;
        }

        [Rpc(SendTo.Owner)]
        private void TriggerOwnerRespawnAtRpc(Vector3 spawnPos, Quaternion spawnRot)
        {
            if (GameLoop.Instance?.Player != null)
            {
                GameLoop.Instance.Player.RespawnAt(spawnPos, spawnRot);
                SyncPositionAndLoadoutImmediate();
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void FireVisualServerRpc(Vector3 muzzlePos, Vector3 endPoint, FixedString32Bytes weaponId)
        {
            if (NetSpawnProtected.Value) NetSpawnProtected.Value = false;
            FireVisualNotOwnerRpc(muzzlePos, endPoint, weaponId);
        }

        [Rpc(SendTo.NotOwner)]
        private void FireVisualNotOwnerRpc(Vector3 muzzlePos, Vector3 endPoint, FixedString32Bytes weaponId)
        {
            _avatarIk?.RecordShotRecoil();
            Vector3 useMuzzle = _remoteMuzzlePoint != null ? _remoteMuzzlePoint.position : muzzlePos;
            Vector3 dir = (endPoint - useMuzzle).sqrMagnitude > 0.001f ? (endPoint - useMuzzle).normalized : transform.forward;
            VfxPool.Instance?.SpawnMuzzleBurst(useMuzzle, dir, weaponId.ToString());
            VfxPool.Instance?.SpawnTracer(useMuzzle, endPoint, false, weaponId.ToString());
            AudioManager.Instance?.PlayWeaponFire(WeaponKind.Rifle, transform.position, false, 1f, 0.85f, weaponId.ToString());
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void RequestHitPlayerServerRpc(ulong targetClientId, int damage, bool headshot, Vector3 hitPoint, Vector3 hitNormal, Vector3 attackerWorldPos, FixedString32Bytes weaponName)
        {
            if (NetworkMatchSync.Instance == null || NetworkMatchSync.Instance.NetMatchPhase.Value != 1) return;
            if (NetIsDead.Value) return;
            if (NetSpawnProtected.Value) NetSpawnProtected.Value = false;
            if (!TryGetByClientId(targetClientId, out NetworkPlayerAvatar target) || target == null || target.NetIsDead.Value) return;
            if (target.NetSpawnProtected.Value) return;

            TeamSide myTeam = (TeamSide)NetTeam.Value;
            TeamSide tgtTeam = (TeamSide)target.NetTeam.Value;
            if (SoldierBot.AreAllied(myTeam, tgtTeam)) return;

            int clampedDmg = Mathf.Clamp(damage, 1, 320);
            int curArmor = target.NetArmor.Value;
            int absorb = Mathf.Min(curArmor, Mathf.RoundToInt(clampedDmg * 0.35f));
            target.NetArmor.Value = curArmor - absorb;
            int hpLoss = Mathf.Max(2, clampedDmg - absorb);
            int nextHp = Mathf.Max(0, target.NetHealth.Value - hpLoss);
            target.NetHealth.Value = nextHp;

            Vector3 srcPos = attackerWorldPos == default ? transform.position : attackerWorldPos;
            target.NotifyDamagedOwnerRpc(nextHp, target.NetArmor.Value, nextHp <= 0, NetPlayerName.Value, hitPoint, hitNormal, srcPos);

            if (nextHp <= 0)
            {
                target.NetIsDead.Value = true;
                target.NetSpawnProtected.Value = false;
                target._hostPendingRespawn = true;
                target._hostRespawnAt = Time.time + 2.5f;

                NetworkMatchSync.Instance?.ReportKillOnServer(
                    myTeam,
                    NetPlayerName.Value.ToString(),
                    target.NetPlayerName.Value.ToString(),
                    weaponName.ToString(),
                    headshot,
                    OwnerClientId);
            }
        }

        [Rpc(SendTo.Owner)]
        private void NotifyDamagedOwnerRpc(int nextHp, int nextArmor, bool killed, FixedString32Bytes attackerName, Vector3 hitPoint, Vector3 hitNormal, Vector3 attackerWorldPos)
        {
            VfxPool.Instance?.SpawnImpact(hitPoint, hitNormal, true);
            GameLoop.Instance?.Player?.ApplyNetworkVitals(nextHp, nextArmor, killed, attackerName.ToString(), attackerWorldPos);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void RequestHitBotServerRpc(int botIndex, int damage, bool headshot, Vector3 hitPoint, Vector3 hitNormal, Vector3 hitDir, FixedString32Bytes weaponName)
        {
            if (NetIsDead.Value || NetworkMatchSync.Instance == null) return;
            if (NetSpawnProtected.Value) NetSpawnProtected.Value = false;
            SoldierBot bot = NetworkMatchSync.Instance.GetBotByNetworkIndex(botIndex);
            if (bot == null || bot.IsDead) return;

            int clamped = Mathf.Clamp(damage, 1, 350);
            bot.TakeDamage(clamped, headshot, NetPlayerName.Value.ToString(), (TeamSide)NetTeam.Value, hitPoint, hitNormal, hitDir, false, weaponName.ToString(), OwnerClientId);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void ThrowGrenadeServerRpc(Vector3 origin, Vector3 velocity)
        {
            if (NetSpawnProtected.Value) NetSpawnProtected.Value = false;
            FragGrenade.SpawnAndThrow(origin, velocity, (TeamSide)NetTeam.Value, NetPlayerName.Value.ToString(), false);
            SpawnGrenadeVisualClientRpc(origin, velocity, NetTeam.Value);
        }

        [Rpc(SendTo.NotServer)]
        private void SpawnGrenadeVisualClientRpc(Vector3 origin, Vector3 velocity, int teamInt)
        {
            FragGrenade.SpawnVisualOnly(origin, velocity, (TeamSide)teamInt);
        }

        public void ApplyExternalDamageOnServer(int amount, string attackerName, TeamSide attackerTeam, Vector3 hitPoint, Vector3 hitNormal, Vector3 attackerWorldPos = default, string weaponName = "RIFLE")
        {
            if (!IsServer || NetworkMatchSync.Instance == null || NetworkMatchSync.Instance.NetMatchPhase.Value != 1) return;
            if (NetIsDead.Value || NetSpawnProtected.Value || SoldierBot.AreAllied(attackerTeam, (TeamSide)NetTeam.Value)) return;

            int curArmor = NetArmor.Value;
            int absorb = Mathf.Min(curArmor, Mathf.RoundToInt(amount * 0.35f));
            NetArmor.Value = curArmor - absorb;
            int hpLoss = Mathf.Max(2, amount - absorb);
            int nextHp = Mathf.Max(0, NetHealth.Value - hpLoss);
            NetHealth.Value = nextHp;

            NotifyDamagedOwnerRpc(nextHp, NetArmor.Value, nextHp <= 0, new FixedString32Bytes(attackerName ?? "BOT"), hitPoint, hitNormal, attackerWorldPos);

            if (nextHp <= 0)
            {
                NetIsDead.Value = true;
                NetSpawnProtected.Value = false;
                _hostPendingRespawn = true;
                _hostRespawnAt = Time.time + 2.5f;

                NetworkMatchSync.Instance?.ReportKillOnServer(
                    attackerTeam,
                    attackerName,
                    NetPlayerName.Value.ToString(),
                    weaponName,
                    false);
            }
        }

        private void OnTeamChanged(int _, int nextTeam)
        {
            if (IsOwner)
            {
                GameLoop.Instance?.ApplyOnlineAssignedTeam((TeamSide)nextTeam, NetTeamSlot.Value);
            }
            else
            {
                EnsureTeamAvatarVisual((TeamSide)nextTeam);
                RefreshTeamColor();
                overheadHealthBar?.SetTeamColor((TeamSide)nextTeam);
                RefreshRemoteHealthBar();
            }
        }

        private void OnTeamSlotChanged(int _, int nextSlot)
        {
            if (IsOwner && GameLoop.Instance != null && GameLoop.Instance.State == GameState.Playing)
                GameLoop.Instance.ApplyOnlineAssignedTeam((TeamSide)NetTeam.Value, nextSlot);
        }

        private void OnVitalsChanged(int _, int __)
        {
            if (!IsOwner) RefreshRemoteHealthBar();
        }

        private void OnDeadChanged(bool _, bool isDead)
        {
            if (!IsOwner)
                RefreshRemoteVisibility(force: true);
        }

        private void OnWeaponChanged(FixedString32Bytes _, FixedString32Bytes nextWeapon)
        {
            if (!IsOwner)
                ApplyRemoteWeaponVisual(nextWeapon.ToString());
        }

        private void OnCrouchChanged(bool _, bool crouching)
        {
            if (!IsOwner)
                ApplyRemoteCrouchPose(crouching);
        }

        private void ApplyRemoteCrouchPose(bool crouching)
        {
            if (visualRoot != null)
            {
                visualRoot.transform.localScale = crouching ? new Vector3(1f, 0.78f, 1f) : Vector3.one;
            }
            if (hitboxColliders != null && hitboxColliders.Length >= 2)
            {
                if (hitboxColliders[0] is CapsuleCollider bodyCol)
                {
                    bodyCol.center = new Vector3(0f, crouching ? 0.64f : 0.88f, 0f);
                    bodyCol.height = crouching ? 0.92f : 1.32f;
                }
                if (hitboxColliders[1] is SphereCollider headCol)
                {
                    headCol.center = new Vector3(0f, crouching ? 1.18f : 1.62f, 0f);
                }
            }
        }

        private void EnsureTeamAvatarVisual(TeamSide targetTeam)
        {
            if (visualRoot == null) return;
            bool isSwatTarget = targetTeam == TeamSide.Swat;
            bool currentlySwat = false;
            foreach (Transform t in visualRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && t.name == "ArmorBlack_HelmetShell") { currentlySwat = true; break; }
            }
            if (currentlySwat == isSwatTarget) return;

            string resPath = isSwatTarget ? "Characters/SwatVisual" : "Characters/HostileVisual";
            GameObject prefab = Resources.Load<GameObject>(resPath);
            if (prefab == null) return;

            if (rifleProp != null && rifleProp.transform.IsChildOf(visualRoot.transform))
                rifleProp.transform.SetParent(transform, true);

            GameObject oldVis = visualRoot;
            GameObject newVis = Instantiate(prefab, transform);
            newVis.name = "VisualRoot";
            newVis.transform.localPosition = oldVis.transform.localPosition;
            newVis.transform.localRotation = oldVis.transform.localRotation;
            newVis.transform.localScale = oldVis.transform.localScale;

            Transform extraRifle = newVis.transform.Find("BotRifleMount");
            if (extraRifle != null) Destroy(extraRifle.gameObject);

            if (rifleProp != null)
            {
                rifleProp.transform.SetParent(newVis.transform, false);
                rifleProp.transform.localPosition = new Vector3(0.14f, 1.25f, 0.25f);
                rifleProp.transform.localRotation = Quaternion.identity;
            }

            oldVis.SetActive(false);
            Destroy(oldVis);
            visualRoot = newVis;
            animator = visualRoot.GetComponentInChildren<Animator>(true);
            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.Rebind();
            }
            if (animator != null && animator.isHuman)
            {
                _avatarIk = animator.gameObject.GetComponent<AvatarWeaponIK>();
                if (_avatarIk == null) _avatarIk = animator.gameObject.AddComponent<AvatarWeaponIK>();
                _avatarIk.Initialize(animator, this, rifleProp != null ? rifleProp.transform : null, _remoteMuzzlePoint);
            }
            var tintList = new List<Renderer>();
            foreach (Renderer r in visualRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                if (rifleProp != null && r.transform.IsChildOf(rifleProp.transform)) continue;
                string rn = r.name.ToLowerInvariant();
                if (rn.Contains("shirt") || rn.Contains("pants") || rn.Contains("vest") || r.name.StartsWith("ArmorGold_"))
                    tintList.Add(r);
            }
            teamTintRenderers = tintList.ToArray();
        }

        private void OnPlayerSkinNetChanged(FixedString32Bytes _, FixedString32Bytes __) => RefreshTeamColor();

        private void RefreshTeamColor()
        {
            if (teamTintRenderers == null) return;
            PlayerSkinDef sk = PlayerSkinCatalog.GetSkin(NetPlayerSkinId.Value.ToString());
            bool isHostile = (TeamSide)NetTeam.Value == TeamSide.Hostile;
            bool keepNative = sk.id == "swat_default" || (!isHostile && sk.id == "gold_commander");
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            for (int i = 0; i < teamTintRenderers.Length; i++)
            {
                Renderer r = teamTintRenderers[i];
                if (r == null) continue;
                if (keepNative)
                {
                    r.SetPropertyBlock(null);
                    continue;
                }
                r.GetPropertyBlock(mpb);
                bool isArmorPlate = r.name.StartsWith("ArmorGold_");
                Color col = isArmorPlate ? sk.accentColor : sk.suitColor;
                if (sk.id == "desert_recon") col = isArmorPlate ? new Color(0.84f, 0.72f, 0.46f) : new Color(0.46f, 0.39f, 0.28f);
                else if (sk.id == "jungle_ranger") col = isArmorPlate ? new Color(0.42f, 0.56f, 0.30f) : new Color(0.18f, 0.25f, 0.14f);
                else if (sk.id == "arctic_ghost") col = isArmorPlate ? new Color(0.62f, 0.78f, 0.94f) : new Color(0.84f, 0.89f, 0.94f);
                else if (sk.id == "shadow_ops") col = isArmorPlate ? new Color(0.76f, 0.12f, 0.14f) : new Color(0.09f, 0.10f, 0.12f);
                mpb.SetColor("_BaseColor", col);
                mpb.SetColor("_Color", col);
                r.SetPropertyBlock(mpb);
            }
        }

        private void RefreshRemoteHealthBar()
        {
            if (overheadHealthBar != null)
                overheadHealthBar.SetHealthRatio(Mathf.Clamp01(NetHealth.Value / 100f), !NetIsDead.Value && NetHealth.Value > 0);
        }

        private void BuildRemoteWeaponVariants()
        {
            if (rifleProp == null) return;
            Transform root = rifleProp.transform;
            _remoteWeaponVariants["ak_heavy"] = new List<GameObject>
            {
                MakeRemotePart(root, "RemAK_Stock", PrimitiveType.Cube, new Vector3(-0.105f, -0.008f, -0.005f), new Vector3(0.11f, 0.036f, 0.018f), Vector3.zero, Palette.WoodStock),
                MakeRemotePart(root, "RemAK_Guard", PrimitiveType.Cube, new Vector3(0.155f, 0.008f, -0.005f), new Vector3(0.115f, 0.024f, 0.019f), Vector3.zero, Palette.WoodStock),
                MakeRemotePart(root, "RemAK_Mag", PrimitiveType.Cube, new Vector3(0.068f, -0.058f, -0.005f), new Vector3(0.026f, 0.092f, 0.014f), new Vector3(0f, 0f, 18f), Palette.WeaponGold)
            };
            _remoteWeaponVariants["smg_mp"] = new List<GameObject>
            {
                MakeRemotePart(root, "RemSMG_Supp", PrimitiveType.Cylinder, new Vector3(0.32f, 0.016f, -0.005f), new Vector3(0.019f, 0.055f, 0.019f), new Vector3(0f, 0f, 90f), Palette.WeaponSuppressor)
            };
            _remoteWeaponVariants["awp_sniper"] = new List<GameObject>
            {
                MakeRemotePart(root, "RemAWP_Barrel", PrimitiveType.Cylinder, new Vector3(0.36f, 0.016f, -0.005f), new Vector3(0.011f, 0.085f, 0.011f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel),
                MakeRemotePart(root, "RemAWP_Scope", PrimitiveType.Cylinder, new Vector3(0.035f, 0.062f, -0.005f), new Vector3(0.018f, 0.072f, 0.018f), new Vector3(0f, 0f, 90f), Palette.Shadow)
            };
            _remoteWeaponVariants["shotgun_m870"] = new List<GameObject>
            {
                MakeRemotePart(root, "RemSG_Body", PrimitiveType.Cube, new Vector3(0.02f, 0.015f, -0.005f), new Vector3(0.145f, 0.044f, 0.028f), Vector3.zero, Palette.WeaponDarkSteel),
                MakeRemotePart(root, "RemSG_Stock", PrimitiveType.Cube, new Vector3(-0.12f, -0.005f, -0.005f), new Vector3(0.14f, 0.038f, 0.022f), new Vector3(0f, 0f, 12f), Palette.WoodStock),
                MakeRemotePart(root, "RemSG_Barrel", PrimitiveType.Cylinder, new Vector3(0.24f, 0.028f, -0.005f), new Vector3(0.017f, 0.165f, 0.017f), new Vector3(0f, 0f, 90f), Palette.WeaponDarkSteel),
                MakeRemotePart(root, "RemSG_Pump", PrimitiveType.Cylinder, new Vector3(0.17f, 0.008f, -0.005f), new Vector3(0.026f, 0.065f, 0.026f), new Vector3(0f, 0f, 90f), Palette.WoodStock)
            };
            _remoteWeaponVariants["pistol"] = new List<GameObject>
            {
                MakeRemotePart(root, "RemP_Slide", PrimitiveType.Cube, new Vector3(0.05f, 0.02f, -0.005f), new Vector3(0.11f, 0.026f, 0.020f), Vector3.zero, Palette.WeaponDarkSteel),
                MakeRemotePart(root, "RemP_Grip", PrimitiveType.Cube, new Vector3(0.01f, -0.022f, -0.005f), new Vector3(0.028f, 0.062f, 0.018f), new Vector3(0f, 0f, 14f), Palette.Shadow)
            };
        }

        private static GameObject MakeRemotePart(Transform parent, string name, PrimitiveType shape, Vector3 pos, Vector3 scale, Vector3 euler, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(shape);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                Material m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                m.color = color;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.55f);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.45f);
                r.sharedMaterial = m;
            }
            go.SetActive(false);
            return go;
        }

        private void ApplyRemoteWeaponVisual(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId)) weaponId = "hk416";
            if (_activeRemoteWeaponVisualId == weaponId || rifleProp == null) return;
            _activeRemoteWeaponVisualId = weaponId;

            bool isKnife = weaponId == "knife";
            bool isPistol = weaponId == "m1911" || weaponId == "deagle_gold" || weaponId == "glock18_auto";
            bool isShotgun = weaponId == "shotgun_m870";

            rifleProp.SetActive(!isKnife);
            foreach (var kv in _remoteWeaponVariants)
            {
                bool showGroup = (kv.Key == weaponId) || (kv.Key == "pistol" && isPistol);
                for (int i = 0; i < kv.Value.Count; i++)
                    if (kv.Value[i] != null) kv.Value[i].SetActive(showGroup);
            }

            bool showBaseHkMesh = !isKnife && !isPistol && !isShotgun;
            for (int i = 0; i < _baseRifleRenderers.Count; i++)
                if (_baseRifleRenderers[i] != null) _baseRifleRenderers[i].enabled = showBaseHkMesh;
        }

        /// <summary>
        /// Drives realistic 2-handed humanoid arm grip & vertical aim pitch on remote players.
        /// </summary>
        private sealed class AvatarWeaponIK : MonoBehaviour
        {
            private Animator _anim;
            private NetworkPlayerAvatar _avatar;
            private Transform _rifleMount;
            private Transform _muzzle;
            private float _recoilKick;

            public void Initialize(Animator anim, NetworkPlayerAvatar av, Transform rifleMount, Transform muzzle)
            {
                _anim = anim;
                _avatar = av;
                _rifleMount = rifleMount;
                _muzzle = muzzle;
            }

            public void RecordShotRecoil() => _recoilKick = Mathf.Min(0.06f, _recoilKick + 0.03f);

            private void OnAnimatorIK(int layerIndex)
            {
                if (_anim == null || !_anim.isHuman || _avatar == null || _avatar.IsOwner) return;

                bool active = !_avatar.NetIsDead.Value && _rifleMount != null && _rifleMount.gameObject.activeInHierarchy;
                if (!active)
                {
                    _anim.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
                    _anim.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
                    _anim.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0f);
                    _anim.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0f);
                    return;
                }

                Transform chest = _anim.GetBoneTransform(HumanBodyBones.UpperChest) ?? _anim.GetBoneTransform(HumanBodyBones.Chest);
                if (chest == null) return;

                _recoilKick = Mathf.Lerp(_recoilKick, 0f, Time.deltaTime * 14f);
                float pitchRad = Mathf.Clamp(_avatar.NetAimPitch.Value * -Mathf.Deg2Rad, -0.55f, 0.55f);

                Transform root = _anim.transform;
                Vector3 charR = root.right;
                Vector3 charU = root.up;
                Vector3 charF = root.forward;

                float crouchDrop = _avatar.NetIsCrouching.Value ? -0.14f : 0f;
                Vector3 mountPos = chest.position
                    + charR * 0.14f
                    + charU * (-0.075f + crouchDrop + _recoilKick * 0.3f)
                    + charF * (0.245f - _recoilKick);

                Vector3 aimDir = (charF - charR * 0.18f + charU * (0.03f + Mathf.Sin(pitchRad) + _recoilKick * 3.5f)).normalized;
                _rifleMount.position = mountPos;
                _rifleMount.rotation = Quaternion.LookRotation(aimDir, charU) * Quaternion.Euler(0f, -90f, 0f);

                if (_muzzle != null)
                {
                    _muzzle.position = mountPos + aimDir * 0.44f + charU * 0.04f;
                    _muzzle.rotation = Quaternion.LookRotation(aimDir, charU);
                }

                Vector3 rightGrip = mountPos - aimDir * 0.05f - charU * 0.045f;
                Vector3 leftGrip = mountPos + aimDir * 0.23f - charU * 0.015f;
                Vector3 rightElbow = chest.position + charR * 0.42f - charU * 0.22f - charF * 0.04f;
                Vector3 leftElbow = chest.position - charR * 0.34f - charU * 0.22f + charF * 0.08f;

                _anim.SetIKPositionWeight(AvatarIKGoal.RightHand, 1f);
                _anim.SetIKPosition(AvatarIKGoal.RightHand, rightGrip);
                _anim.SetIKPositionWeight(AvatarIKGoal.LeftHand, 1f);
                _anim.SetIKPosition(AvatarIKGoal.LeftHand, leftGrip);
                _anim.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0.85f);
                _anim.SetIKHintPosition(AvatarIKHint.RightElbow, rightElbow);
                _anim.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0.85f);
                _anim.SetIKHintPosition(AvatarIKHint.LeftElbow, leftElbow);
            }
        }
    }
}
