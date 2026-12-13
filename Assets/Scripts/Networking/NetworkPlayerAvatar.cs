using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Networked representation of a connected player across desktop and mobile.
    /// Owning client drives transform smoothly with local FPS controls (NetworkTransform AuthorityMode.Owner)
    /// while Host validates hits, health, armor, deaths, respawns, and kill attribution.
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
        public readonly NetworkVariable<int> NetHealth = new NetworkVariable<int>(100);
        public readonly NetworkVariable<int> NetArmor = new NetworkVariable<int>(25);
        public readonly NetworkVariable<bool> NetIsDead = new NetworkVariable<bool>(false);
        public readonly NetworkVariable<int> NetKills = new NetworkVariable<int>(0);
        public readonly NetworkVariable<FixedString32Bytes> NetWeaponId = new NetworkVariable<FixedString32Bytes>("hk416");
        public readonly NetworkVariable<FixedString32Bytes> NetPlayerName = new NetworkVariable<FixedString32Bytes>("PLAYER");

        private static readonly int SpeedParam = Animator.StringToHash("Speed");
        private Vector3 _lastPos;
        private float _smoothedAnimSpeed;
        private string _lastSentWeaponId = "";
        private float _hostRespawnAt;
        private bool _hostPendingRespawn;
        private bool _lastRemoteVisible;
        private NetworkTransform _netTransform;

        private void Awake()
        {
            _netTransform = GetComponent<NetworkTransform>();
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
            if (!AllAvatars.Contains(this)) AllAvatars.Add(this);
            _lastPos = transform.position;

            NetTeam.OnValueChanged += OnTeamChanged;
            NetHealth.OnValueChanged += OnVitalsChanged;
            NetIsDead.OnValueChanged += OnDeadChanged;

            if (IsOwner)
            {
                LocalAvatar = this;
                SetRemoteVisualsActive(false);

                TeamSide preferred = NetworkSessionService.Instance != null
                    ? NetworkSessionService.Instance.OnlinePreferredSide
                    : TeamSide.Swat;
                string myName = $"P-{OwnerClientId + 1}";
                string wId = GameLoop.Instance?.Player?.Arsenal?.ActiveWeapon?.id ?? "m1911";
                _lastSentWeaponId = wId;
                RequestInitAvatarServerRpc((int)preferred, new FixedString32Bytes(myName), new FixedString32Bytes(wId));
            }
            else
            {
                RefreshRemoteVisibility(force: true);
                RefreshTeamColor();
                overheadHealthBar?.Initialize((TeamSide)NetTeam.Value);
                RefreshRemoteHealthBar();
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

        public override void OnNetworkDespawn()
        {
            AllAvatars.Remove(this);
            if (LocalAvatar == this) LocalAvatar = null;

            NetTeam.OnValueChanged -= OnTeamChanged;
            NetHealth.OnValueChanged -= OnVitalsChanged;
            NetIsDead.OnValueChanged -= OnDeadChanged;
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
                for (int i = 0; i < hitboxColliders.Length; i++)
                    if (hitboxColliders[i] != null) hitboxColliders[i].enabled = active && !NetIsDead.Value;
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void RequestInitAvatarServerRpc(int preferredTeamInt, FixedString32Bytes pName, FixedString32Bytes weaponId)
        {
            TeamSide assigned = ResolveBalancedTeamOnServer(OwnerClientId, (TeamSide)preferredTeamInt);
            NetTeam.Value = (int)assigned;
            NetPlayerName.Value = pName;
            NetWeaponId.Value = weaponId;
            NetHealth.Value = 100;
            NetArmor.Value = 25;
            NetIsDead.Value = false;

            ApplyAssignedTeamOwnerRpc((int)assigned);
        }

        public TeamSide ResolveBalancedTeamOnServer(ulong requesterClientId, TeamSide hostPreferred)
        {
            bool isZombie = NetworkMatchSync.Instance != null && NetworkMatchSync.Instance.NetMode.Value == (int)GameModeType.ZombieSurvival;
            if (isZombie) return TeamSide.Swat;

            if (requesterClientId == NetworkManager.ServerClientId)
                return hostPreferred == TeamSide.Hostile ? TeamSide.Hostile : TeamSide.Swat;

            int swatCount = 0;
            int hostileCount = 0;
            for (int i = 0; i < AllAvatars.Count; i++)
            {
                NetworkPlayerAvatar av = AllAvatars[i];
                if (av == null || av.OwnerClientId == requesterClientId) continue;
                if ((TeamSide)av.NetTeam.Value == TeamSide.Hostile) hostileCount++;
                else swatCount++;
            }
            return swatCount <= hostileCount ? TeamSide.Swat : TeamSide.Hostile;
        }

        public static void RebalanceAllAvatarsForModeOnServer(GameModeType mode)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
            TeamSide hostSide = NetworkSessionService.Instance != null && NetworkSessionService.Instance.OnlinePreferredSide == TeamSide.Hostile
                ? TeamSide.Hostile
                : TeamSide.Swat;

            if (mode == GameModeType.ZombieSurvival)
            {
                for (int i = 0; i < AllAvatars.Count; i++)
                {
                    if (AllAvatars[i] == null) continue;
                    AllAvatars[i].NetTeam.Value = (int)TeamSide.Swat;
                    AllAvatars[i].ApplyAssignedTeamOwnerRpc((int)TeamSide.Swat);
                }
                return;
            }

            // PvP: Host keeps preferred side, remote clients strictly balance into opposing teams (1v1 = Swat vs Hostile!)
            int swatCount = 0;
            int hostileCount = 0;
            for (int i = 0; i < AllAvatars.Count; i++)
            {
                NetworkPlayerAvatar av = AllAvatars[i];
                if (av == null) continue;
                TeamSide t;
                if (av.OwnerClientId == NetworkManager.ServerClientId)
                {
                    t = hostSide;
                }
                else
                {
                    t = swatCount <= hostileCount ? TeamSide.Swat : TeamSide.Hostile;
                }
                if (t == TeamSide.Hostile) hostileCount++;
                else swatCount++;
                av.NetTeam.Value = (int)t;
                av.ApplyAssignedTeamOwnerRpc((int)t);
            }
        }

        [Rpc(SendTo.Owner)]
        private void ApplyAssignedTeamOwnerRpc(int teamInt)
        {
            TeamSide assigned = (TeamSide)teamInt;
            if (NetworkSessionService.Instance != null)
                NetworkSessionService.Instance.OnlinePreferredSide = assigned;
            if (GameLoop.Instance != null)
                GameLoop.Instance.ApplyOnlineAssignedTeam(assigned);
        }

        private void Update()
        {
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

            if (IsServer && _hostPendingRespawn && Time.time >= _hostRespawnAt)
            {
                _hostPendingRespawn = false;
                NetIsDead.Value = false;
                NetHealth.Value = 100;
                NetArmor.Value = 25;
                TriggerOwnerRespawnRpc();
            }
        }

        private void LateUpdate()
        {
            if (!IsSpawned || !IsOwner) return;
            PlayerFPSController player = GameLoop.Instance != null ? GameLoop.Instance.Player : null;
            if (player != null)
            {
                float jump = Vector3.SqrMagnitude(transform.position - player.transform.position);
                if (jump > 16f && _netTransform != null && _netTransform.CanCommitToTransform)
                    _netTransform.Teleport(player.transform.position, player.transform.rotation, Vector3.one);
                else
                    transform.SetPositionAndRotation(player.transform.position, player.transform.rotation);

                string wId = player.Arsenal?.ActiveWeapon?.id ?? "m1911";
                if (wId != _lastSentWeaponId)
                {
                    _lastSentWeaponId = wId;
                    UpdateWeaponServerRpc(new FixedString32Bytes(wId));
                }
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void UpdateWeaponServerRpc(FixedString32Bytes weaponId)
        {
            NetWeaponId.Value = weaponId;
        }

        [Rpc(SendTo.Owner)]
        private void TriggerOwnerRespawnRpc()
        {
            GameLoop.Instance?.Player?.Respawn();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void FireVisualServerRpc(Vector3 muzzlePos, Vector3 endPoint, FixedString32Bytes weaponId)
        {
            FireVisualNotOwnerRpc(muzzlePos, endPoint, weaponId);
        }

        [Rpc(SendTo.NotOwner)]
        private void FireVisualNotOwnerRpc(Vector3 muzzlePos, Vector3 endPoint, FixedString32Bytes weaponId)
        {
            Vector3 dir = (endPoint - muzzlePos).sqrMagnitude > 0.001f ? (endPoint - muzzlePos).normalized : transform.forward;
            VfxPool.Instance?.SpawnMuzzleBurst(muzzlePos, dir);
            VfxPool.Instance?.SpawnTracer(muzzlePos, endPoint, false, weaponId.ToString());
            AudioManager.Instance?.PlayWeaponFire(WeaponKind.Rifle, transform.position, false, 1f, 0.85f, weaponId.ToString());
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void RequestHitPlayerServerRpc(ulong targetClientId, int damage, bool headshot, Vector3 hitPoint, Vector3 hitNormal, FixedString32Bytes weaponName)
        {
            if (NetworkMatchSync.Instance == null || NetworkMatchSync.Instance.NetMatchPhase.Value != 1) return;
            if (NetIsDead.Value) return;
            if (!TryGetByClientId(targetClientId, out NetworkPlayerAvatar target) || target == null || target.NetIsDead.Value) return;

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

            target.NotifyDamagedOwnerRpc(nextHp, target.NetArmor.Value, nextHp <= 0, NetPlayerName.Value, hitPoint, hitNormal);

            if (nextHp <= 0)
            {
                target.NetIsDead.Value = true;
                target._hostPendingRespawn = true;
                target._hostRespawnAt = Time.time + 2.6f;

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
        private void NotifyDamagedOwnerRpc(int nextHp, int nextArmor, bool killed, FixedString32Bytes attackerName, Vector3 hitPoint, Vector3 hitNormal)
        {
            VfxPool.Instance?.SpawnImpact(hitPoint, hitNormal, true);
            GameLoop.Instance?.Player?.ApplyNetworkVitals(nextHp, nextArmor, killed, attackerName.ToString());
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void RequestHitBotServerRpc(int botIndex, int damage, bool headshot, Vector3 hitPoint, Vector3 hitNormal, Vector3 hitDir, FixedString32Bytes weaponName)
        {
            if (NetIsDead.Value || NetworkMatchSync.Instance == null) return;
            SoldierBot bot = NetworkMatchSync.Instance.GetBotByNetworkIndex(botIndex);
            if (bot == null || bot.IsDead) return;

            int clamped = Mathf.Clamp(damage, 1, 350);
            bot.TakeDamage(clamped, headshot, NetPlayerName.Value.ToString(), (TeamSide)NetTeam.Value, hitPoint, hitNormal, hitDir, false, weaponName.ToString(), OwnerClientId);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void ThrowGrenadeServerRpc(Vector3 origin, Vector3 velocity)
        {
            FragGrenade.SpawnAndThrow(origin, velocity, (TeamSide)NetTeam.Value, NetPlayerName.Value.ToString(), false);
            SpawnGrenadeVisualClientRpc(origin, velocity, NetTeam.Value);
        }

        [Rpc(SendTo.NotServer)]
        private void SpawnGrenadeVisualClientRpc(Vector3 origin, Vector3 velocity, int teamInt)
        {
            FragGrenade.SpawnVisualOnly(origin, velocity, (TeamSide)teamInt);
        }

        public void ApplyExternalDamageOnServer(int amount, string attackerName, TeamSide attackerTeam, Vector3 hitPoint, Vector3 hitNormal, string weaponName)
        {
            if (!IsServer || NetworkMatchSync.Instance == null || NetworkMatchSync.Instance.NetMatchPhase.Value != 1) return;
            if (NetIsDead.Value || SoldierBot.AreAllied(attackerTeam, (TeamSide)NetTeam.Value)) return;
            int curArmor = NetArmor.Value;
            int absorb = Mathf.Min(curArmor, Mathf.RoundToInt(amount * 0.35f));
            NetArmor.Value = curArmor - absorb;
            int hpLoss = Mathf.Max(2, amount - absorb);
            int nextHp = Mathf.Max(0, NetHealth.Value - hpLoss);
            NetHealth.Value = nextHp;

            NotifyDamagedOwnerRpc(nextHp, NetArmor.Value, nextHp <= 0, new FixedString32Bytes(attackerName ?? "BOT"), hitPoint, hitNormal);

            if (nextHp <= 0)
            {
                NetIsDead.Value = true;
                _hostPendingRespawn = true;
                _hostRespawnAt = Time.time + 2.6f;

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
                GameLoop.Instance?.ApplyOnlineAssignedTeam((TeamSide)nextTeam);
            }
            else
            {
                RefreshTeamColor();
                overheadHealthBar?.SetTeamColor((TeamSide)nextTeam);
                RefreshRemoteHealthBar();
            }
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

        private void RefreshTeamColor()
        {
            if (teamTintRenderers == null) return;
            Color tint = (TeamSide)NetTeam.Value == TeamSide.Swat ? Palette.ArmorBlue : Palette.DangerRed;
            for (int i = 0; i < teamTintRenderers.Length; i++)
            {
                Renderer r = teamTintRenderers[i];
                if (r == null || r.sharedMaterial == null) continue;
                Material m = new Material(r.sharedMaterial);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.Lerp(m.GetColor("_BaseColor"), tint, 0.35f));
                r.sharedMaterial = m;
            }
        }

        private void RefreshRemoteHealthBar()
        {
            if (overheadHealthBar != null)
                overheadHealthBar.SetHealthRatio(Mathf.Clamp01(NetHealth.Value / 100f), !NetIsDead.Value && NetHealth.Value > 0);
        }
    }
}
