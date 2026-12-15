using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace StrikeZone
{
    public struct NetBotSnapshot : INetworkSerializable
    {
        public int index;
        public Vector3 position;
        public float yaw;
        public int health;
        public int maxHealth;
        public byte flags; // bit0=dead, bit1=zombie, bit2=boss, bit3=titan, bit4=active, bit5=hostileTeam

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref index);
            serializer.SerializeValue(ref position);
            serializer.SerializeValue(ref yaw);
            serializer.SerializeValue(ref health);
            serializer.SerializeValue(ref maxHealth);
            serializer.SerializeValue(ref flags);
        }
    }

    /// <summary>
    /// Host-authoritative networked match state, scores, timer, kill feed, and 15Hz batched AI bot/zombie snapshots.
    /// Spawned on NetworkManager start with destroyWithScene=false so it spans arena scene loads seamlessly.
    /// </summary>
    public class NetworkMatchSync : NetworkBehaviour
    {
        public static NetworkMatchSync Instance { get; private set; }

        public readonly NetworkVariable<int> NetMode = new NetworkVariable<int>(0);          // 0=TDM, 1=Zombie
        public readonly NetworkVariable<int> NetMapIndex = new NetworkVariable<int>(0);
        public readonly NetworkVariable<int> NetSwatScore = new NetworkVariable<int>(0);
        public readonly NetworkVariable<int> NetHostileScore = new NetworkVariable<int>(0);
        public readonly NetworkVariable<int> NetZombieKills = new NetworkVariable<int>(0);
        public readonly NetworkVariable<int> NetZombieWave = new NetworkVariable<int>(1);
        public readonly NetworkVariable<int> NetMatchPhase = new NetworkVariable<int>(0);    // 0=Lobby, 1=Playing, 2=Ended
        public readonly NetworkVariable<int> NetWonFlag = new NetworkVariable<int>(-1);      // 0=SwatWin, 1=HostileWin, 2=CoopWin
        public readonly NetworkVariable<float> NetMatchTime = new NetworkVariable<float>(180f);
        public readonly NetworkVariable<int> NetBotCount = new NetworkVariable<int>(0);
        public readonly NetworkVariable<int> NetZombieAllies = new NetworkVariable<int>(0);
        public readonly NetworkVariable<int> NetBombState = new NetworkVariable<int>(0);
        public readonly NetworkVariable<float> NetBombTimer = new NetworkVariable<float>(40f);
        public readonly NetworkVariable<float> NetBombProgress = new NetworkVariable<float>(0f);
        public readonly NetworkVariable<int> NetBombActionType = new NetworkVariable<int>(0);
        public readonly NetworkVariable<int> NetProbeCounter = new NetworkVariable<int>(0);

        public IReadOnlyList<SoldierBot> SceneBots => _sceneBotsOrdered;

        private float _nextBotBroadcastTime;
        private readonly List<SoldierBot> _sceneBotsOrdered = new List<SoldierBot>();

        private void Awake()
        {
            Instance = this;
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            NetSwatScore.OnValueChanged += OnAnyScoreChanged;
            NetHostileScore.OnValueChanged += OnAnyScoreChanged;
            NetZombieKills.OnValueChanged += OnAnyScoreChanged;
            NetZombieWave.OnValueChanged += OnAnyScoreChanged;
            NetMatchTime.OnValueChanged += OnTimeChanged;
            NetMatchPhase.OnValueChanged += OnPhaseChanged;

            if (!IsServer && NetMatchPhase.Value == 1 && GameLoop.Instance != null && GameLoop.Instance.State == GameState.Title)
                GameLoop.Instance.BeginOnlineMatchFromNetwork((GameModeType)NetMode.Value, NetMapIndex.Value, NetMatchTime.Value, NetBotCount.Value, null, -1, NetZombieAllies.Value);
        }

        public override void OnNetworkDespawn()
        {
            NetSwatScore.OnValueChanged -= OnAnyScoreChanged;
            NetHostileScore.OnValueChanged -= OnAnyScoreChanged;
            NetZombieKills.OnValueChanged -= OnAnyScoreChanged;
            NetZombieWave.OnValueChanged -= OnAnyScoreChanged;
            NetMatchTime.OnValueChanged -= OnTimeChanged;
            NetMatchPhase.OnValueChanged -= OnPhaseChanged;
            if (Instance == this) Instance = null;
        }

        public void ConfigureRoomOnServer(int modeInt, int mapIdx, float durationSec, int botCount = 0, int zombieAllies = 0)
        {
            if (!IsServer) return;
            NetMode.Value = modeInt;
            NetMapIndex.Value = mapIdx;
            NetMatchTime.Value = durationSec;
            NetBotCount.Value = Mathf.Clamp(botCount, 0, 12);
            NetZombieAllies.Value = Mathf.Clamp(zombieAllies, 0, 3);
            NetMatchPhase.Value = 0;
        }

        public void BeginOnlineMatchOnServer(int modeInt, int mapIdx, float durationSec, int botCount = 0, int zombieAllies = 0)
        {
            if (!IsServer) return;
            int clampedBots = Mathf.Clamp(botCount, 0, 12);
            int clampedAllies = Mathf.Clamp(zombieAllies, 0, 3);
            NetMode.Value = modeInt;
            NetMapIndex.Value = mapIdx;
            NetSwatScore.Value = 0;
            NetHostileScore.Value = 0;
            NetZombieKills.Value = 0;
            NetZombieWave.Value = 1;
            NetWonFlag.Value = -1;
            NetBombState.Value = 0;
            NetBombTimer.Value = BombObjectiveController.FuseDuration;
            NetBombProgress.Value = 0f;
            NetBombActionType.Value = 0;
            NetMatchTime.Value = durationSec;
            NetBotCount.Value = clampedBots;
            NetZombieAllies.Value = clampedAllies;
            NetworkPlayerAvatar.RebalanceAllAvatarsForModeOnServer((GameModeType)modeInt);
            NetMatchPhase.Value = 1;

            BuildAvatarAssignmentArrays(out ulong[] clientIds, out int[] teams, out int[] slots);
            TeamSide hostTeam = ResolveAssignmentForClient(NetworkManager.ServerClientId, clientIds, teams, slots, out int hostSlot);

            int totalNeed = modeInt == (int)GameModeType.ZombieSurvival ? (clampedBots + clampedAllies) : clampedBots;
            EnsureDeterministicOnlineBotPool(totalNeed);
            GameLoop.Instance?.BeginOnlineMatchFromNetwork((GameModeType)modeInt, mapIdx, durationSec, clampedBots, hostTeam, hostSlot, clampedAllies);
            NotifyClientStartMatchRpc(modeInt, mapIdx, durationSec, clampedBots, clampedAllies, clientIds, teams, slots);
        }

        public void SyncLateJoinerFromServer()
        {
            if (!IsServer) return;
            BuildAvatarAssignmentArrays(out ulong[] clientIds, out int[] teams, out int[] slots);
            NotifyClientStartMatchRpc(NetMode.Value, NetMapIndex.Value, NetMatchTime.Value, NetBotCount.Value, NetZombieAllies.Value, clientIds, teams, slots);
        }

        [Rpc(SendTo.ClientsAndHost)]
        public void NotifyClientStartMatchRpc(int modeInt, int mapIdx, float durationSec, int botCount, int zombieAllies, ulong[] clientIds, int[] teams, int[] slots)
        {
            if (IsServer) return; // Host already started match locally
            int clampedBots = Mathf.Clamp(botCount, 0, 12);
            int clampedAllies = Mathf.Clamp(zombieAllies, 0, 3);
            ulong localId = NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClientId : ulong.MaxValue;
            TeamSide assignedTeam = ResolveAssignmentForClient(localId, clientIds, teams, slots, out int assignedSlot);
            int totalNeed = modeInt == (int)GameModeType.ZombieSurvival ? (clampedBots + clampedAllies) : clampedBots;
            EnsureDeterministicOnlineBotPool(totalNeed);
            GameLoop.Instance?.BeginOnlineMatchFromNetwork((GameModeType)modeInt, mapIdx, durationSec, clampedBots, assignedTeam, assignedSlot, clampedAllies);
        }

        private static void BuildAvatarAssignmentArrays(out ulong[] clientIds, out int[] teams, out int[] slots)
        {
            var avs = NetworkPlayerAvatar.ActiveAvatars;
            int n = avs.Count;
            clientIds = new ulong[n];
            teams = new int[n];
            slots = new int[n];
            for (int i = 0; i < n; i++)
            {
                if (avs[i] == null) continue;
                clientIds[i] = avs[i].OwnerClientId;
                teams[i] = avs[i].NetTeam.Value;
                slots[i] = avs[i].NetTeamSlot.Value;
            }
        }

        private static TeamSide ResolveAssignmentForClient(ulong clientId, ulong[] clientIds, int[] teams, int[] slots, out int slot)
        {
            if (clientIds != null && teams != null && slots != null)
            {
                for (int i = 0; i < clientIds.Length; i++)
                {
                    if (clientIds[i] == clientId)
                    {
                        slot = i < slots.Length ? slots[i] : 0;
                        return (TeamSide)(i < teams.Length ? teams[i] : (int)TeamSide.Swat);
                    }
                }
            }
            if (NetworkPlayerAvatar.TryGetByClientId(clientId, out var av) && av != null)
            {
                slot = av.NetTeamSlot.Value;
                return (TeamSide)av.NetTeam.Value;
            }
            slot = 0;
            return NetworkSessionService.Instance != null ? NetworkSessionService.Instance.OnlinePreferredSide : TeamSide.Swat;
        }

        public void EnsureDeterministicOnlineBotPool(int requiredCount)
        {
            RebuildDeterministicBotIndex();
            int target = Mathf.Clamp(requiredCount, 0, 16);
            int baseCount = _sceneBotsOrdered.Count;
            if (target <= baseCount || baseCount == 0) return;

            for (int i = baseCount; i < target; i++)
            {
                SoldierBot template = _sceneBotsOrdered[i % baseCount];
                if (template == null) continue;
                GameObject cloneGo = Instantiate(template.gameObject);
                cloneGo.name = $"ZZ_OnlineExtraBot_{i:D2}";
                cloneGo.SetActive(true);
                SoldierBot cloneBot = cloneGo.GetComponent<SoldierBot>();
                if (cloneBot != null)
                {
                    int tier = i - baseCount + 1;
                    Vector3 offset = template.transform.right * ((tier % 2 == 0 ? 1f : -1f) * (1.8f + tier * 0.55f));
                    Vector3 targetPos = template.SpawnPos + offset;
                    if (NavMesh.SamplePosition(targetPos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                        cloneBot.SetSpawnPoint(hit.position, template.SpawnRot);
                    else
                        cloneBot.SetSpawnPoint(template.SpawnPos, template.SpawnRot);
                }
            }
            RebuildDeterministicBotIndex();
        }

        public void RebuildDeterministicBotIndex()
        {
            _sceneBotsOrdered.Clear();
            foreach (SoldierBot b in SoldierBot.ActiveBots)
            {
                if (b != null) _sceneBotsOrdered.Add(b);
            }
            _sceneBotsOrdered.Sort((a, b) => string.CompareOrdinal(a.gameObject.name, b.gameObject.name));
            for (int i = 0; i < _sceneBotsOrdered.Count; i++)
                _sceneBotsOrdered[i].NetworkIndex = i;
        }

        public SoldierBot GetBotByNetworkIndex(int idx)
        {
            if (_sceneBotsOrdered.Count == 0) RebuildDeterministicBotIndex();
            if (idx < 0 || idx >= _sceneBotsOrdered.Count) return null;
            return _sceneBotsOrdered[idx];
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer || NetMatchPhase.Value != 1) return;

            if (GameLoop.Instance != null && GameLoop.Instance.State == GameState.Playing)
            {
                NetMatchTime.Value = GameLoop.Instance.MatchTimeRemaining;

                if (Time.time >= _nextBotBroadcastTime)
                {
                    _nextBotBroadcastTime = Time.time + 0.066f; // ~15 Hz
                    BroadcastActiveBotsSnapshot();
                }
            }
        }

        private void BroadcastActiveBotsSnapshot()
        {
            if (NetBotCount.Value <= 0 && NetZombieAllies.Value <= 0) return;
            if (_sceneBotsOrdered.Count == 0) RebuildDeterministicBotIndex();
            int count = Mathf.Min(_sceneBotsOrdered.Count, 16);
            if (count <= 0) return;

            var snaps = new NetBotSnapshot[count];
            for (int i = 0; i < count; i++)
            {
                SoldierBot b = _sceneBotsOrdered[i];
                if (b == null) continue;
                byte fl = 0;
                if (b.IsDead) fl |= 1;
                if (b.IsZombie) fl |= 2;
                if (b.IsBossZombie) fl |= 4;
                if (b.IsHorrorTitan) fl |= 8;
                if (b.gameObject.activeInHierarchy) fl |= 16;
                if (b.Team == TeamSide.Hostile) fl |= 32;
                snaps[i] = new NetBotSnapshot
                {
                    index = i,
                    position = b.transform.position,
                    yaw = b.transform.eulerAngles.y,
                    health = b.Health,
                    maxHealth = b.MaxHealth,
                    flags = fl
                };
            }
            BroadcastBotsRpc(snaps);
        }

        [Rpc(SendTo.NotServer, Delivery = RpcDelivery.Unreliable)]
        private void BroadcastBotsRpc(NetBotSnapshot[] snapshots)
        {
            if (_sceneBotsOrdered.Count == 0) RebuildDeterministicBotIndex();
            for (int i = 0; i < snapshots.Length; i++)
            {
                NetBotSnapshot s = snapshots[i];
                if (s.index >= 0 && s.index < _sceneBotsOrdered.Count && _sceneBotsOrdered[s.index] != null)
                {
                    _sceneBotsOrdered[s.index].ApplyRemoteSnapshot(
                        s.position,
                        s.yaw,
                        s.health,
                        s.maxHealth,
                        (s.flags & 1) != 0,
                        (s.flags & 2) != 0,
                        (s.flags & 4) != 0,
                        (s.flags & 8) != 0,
                        (s.flags & 16) != 0,
                        (s.flags & 32) != 0);
                }
            }
        }

        public void ReportKillOnServer(TeamSide killerTeam, string killerName, string victimName, string weaponName, bool headshot, ulong killerClientId = ulong.MaxValue)
        {
            if (!IsServer || NetMatchPhase.Value != 1) return;

            if (NetMode.Value == (int)GameModeType.ZombieSurvival)
            {
                if (killerTeam != TeamSide.Zombie) NetZombieKills.Value++;
                if (NetZombieKills.Value > 0 && NetZombieKills.Value % 8 == 0)
                    NetZombieWave.Value++;
            }
            else
            {
                if (killerTeam == TeamSide.Swat) NetSwatScore.Value++;
                else NetHostileScore.Value++;
            }

            if (killerClientId != ulong.MaxValue && NetworkPlayerAvatar.TryGetByClientId(killerClientId, out var kAvatar))
                kAvatar.NetKills.Value++;

            BroadcastKillFeedRpc(
                (int)killerTeam,
                new FixedString32Bytes(killerName ?? "PLAYER"),
                new FixedString32Bytes(victimName ?? "TARGET"),
                new FixedString32Bytes(weaponName ?? "RIFLE"),
                headshot,
                killerClientId);

            if (NetMode.Value == (int)GameModeType.TeamDeathmatch && GameLoop.Instance != null)
            {
                int target = GameLoop.Instance.TargetKills;
                if (NetSwatScore.Value >= target)
                    EndMatchOnServer(0);
                else if (NetHostileScore.Value >= target)
                    EndMatchOnServer(1);
            }
        }

        public void EndMatchOnServer(int wonFlag)
        {
            if (!IsServer || NetMatchPhase.Value == 2) return;
            NetWonFlag.Value = wonFlag;
            NetMatchPhase.Value = 2;
        }

        [Rpc(SendTo.NotServer)]
        private void BroadcastKillFeedRpc(int killerTeamInt, FixedString32Bytes killer, FixedString32Bytes victim, FixedString32Bytes weapon, bool headshot, ulong killerClientId)
        {
            bool isLocalKiller = NetworkManager.Singleton != null && killerClientId == NetworkManager.Singleton.LocalClientId;
            GameLoop.Instance?.ReceiveNetworkKillFeed((TeamSide)killerTeamInt, killer.ToString(), victim.ToString(), weapon.ToString(), headshot, isLocalKiller);
        }

        public void ReportPlayerLeftOnServer(string playerName)
        {
            if (!IsServer || NetMatchPhase.Value != 1) return;
            NotifyPlayerLeftRpc(new FixedString32Bytes(string.IsNullOrEmpty(playerName) ? "PLAYER" : playerName));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void NotifyPlayerLeftRpc(FixedString32Bytes playerName)
        {
            GameLoop.Instance?.ReceiveNetworkPlayerLeft(playerName.ToString());
        }

        public bool HasActiveOnlinePlanterInRange(Vector3 sitePos, float radius)
        {
            return HasOnlineAvatarHoldingObjective(TeamSide.Hostile, sitePos, radius);
        }

        public bool HasActiveOnlineDefuserInRange(Vector3 sitePos, float radius)
        {
            return HasOnlineAvatarHoldingObjective(TeamSide.Swat, sitePos, radius);
        }

        private static bool HasOnlineAvatarHoldingObjective(TeamSide reqTeam, Vector3 sitePos, float radius)
        {
            var avatars = NetworkPlayerAvatar.ActiveAvatars;
            for (int i = 0; i < avatars.Count; i++)
            {
                NetworkPlayerAvatar av = avatars[i];
                if (av == null || av.IsOwner || av.NetIsDead.Value) continue;
                if ((TeamSide)av.NetTeam.Value != reqTeam || !av.NetHoldingObjective.Value) continue;
                float d = Vector3.Distance(new Vector3(av.transform.position.x, 0f, av.transform.position.z), new Vector3(sitePos.x, 0f, sitePos.z));
                if (d <= radius) return true;
            }
            return false;
        }

        public void NotifyBombEventOnServer(int evtCode)
        {
            if (!IsServer) return;
            BroadcastBombEventRpc(evtCode);
        }

        [Rpc(SendTo.NotServer)]
        private void BroadcastBombEventRpc(int evtCode)
        {
            if (evtCode == 1)
                GameLoop.Instance?.NotifyPickup("BOMB HAS BEEN PLANTED! (40s TO DETONATION)", Palette.DangerRed);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void SendTeamAlertServerRpc(Vector3 worldPos, int senderTeamInt, FixedString32Bytes callerName)
        {
            ReceiveTeamAlertClientRpc(worldPos, senderTeamInt, callerName);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ReceiveTeamAlertClientRpc(Vector3 worldPos, int senderTeamInt, FixedString32Bytes callerName)
        {
            GameLoop.Instance?.ReceiveNetworkTeamAlert((TeamSide)senderTeamInt, worldPos, callerName.ToString());
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void IncrementProbeCounterRpc(int delta)
        {
            NetProbeCounter.Value += delta;
        }

        private void OnAnyScoreChanged(int _, int __)
        {
            GameLoop.Instance?.SyncOnlineScoresFromNetwork(NetSwatScore.Value, NetHostileScore.Value, NetZombieKills.Value, NetZombieWave.Value);
        }

        private void OnTimeChanged(float _, float nextTime)
        {
            GameLoop.Instance?.SyncOnlineTimeFromNetwork(nextTime);
        }

        private void OnPhaseChanged(int _, int nextPhase)
        {
            if (GameLoop.Instance == null) return;
            if (!IsServer && nextPhase == 1 && GameLoop.Instance.State == GameState.Title)
            {
                GameLoop.Instance.BeginOnlineMatchFromNetwork((GameModeType)NetMode.Value, NetMapIndex.Value, NetMatchTime.Value, NetBotCount.Value, null, -1, NetZombieAllies.Value);
            }
            else if (nextPhase == 2 && GameLoop.Instance.State == GameState.Playing)
            {
                GameLoop.Instance.FinishOnlineMatchOnClient(NetWonFlag.Value);
            }
        }
    }
}
