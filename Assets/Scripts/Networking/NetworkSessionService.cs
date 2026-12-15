using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Multiplayer;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StrikeZone
{
    /// <summary>
    /// Coordinates Unity Multiplayer Services (Create/Join room via 6-char Join Code + Relay)
    /// and Netcode for GameObjects (NetworkManager lifecycle, synced scene loads, and NetworkMatchSync).
    /// Keeps all single-player/offline modes 100% independent when not in an online session.
    /// </summary>
    public class NetworkSessionService : MonoBehaviour
    {
        public static NetworkSessionService Instance { get; private set; }

        [Header("Serialized Network Prefabs")]
        [SerializeField] private GameObject networkMatchSyncPrefab;

        public static bool IsOnlineActive =>
            NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;

        public static bool IsHostOrServer =>
            NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && NetworkManager.Singleton.IsServer;

        public static bool IsPureClient =>
            NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && !NetworkManager.Singleton.IsServer;

        public ISession ActiveSession { get; private set; }
        public IHostSession HostSession => ActiveSession != null && ActiveSession.IsHost ? ActiveSession as IHostSession : null;
        public string JoinCode { get; private set; } = "";
        public string StatusMessage { get; private set; } = "READY FOR ONLINE ROOMS";
        public bool IsBusy { get; private set; }
        public bool IsInRoom => ActiveSession != null || IsOnlineActive;

        public GameModeType OnlineMode { get; set; } = GameModeType.TeamDeathmatch;
        public int OnlineMapIndex { get; set; } = 0;
        public TeamSide OnlinePreferredSide { get; set; } = TeamSide.Swat;
        public int OnlineMaxPlayers { get; set; } = 2;
        public int OnlineBotCount { get; set; } = 0;
        public int OnlineZombieAllies { get; set; } = 0;
        public float OnlineDurationSeconds { get; set; } = 180f;

        public int ConnectedPlayerCount => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening
            ? (NetworkManager.Singleton.IsServer
                ? NetworkManager.Singleton.ConnectedClientsIds.Count
                : Mathf.Max(ActiveSession != null ? ActiveSession.Players.Count : 1, 1))
            : (ActiveSession != null ? ActiveSession.Players.Count : 0);

        public event Action RoomStateChanged;

        private bool _hookedNetworkEvents;
        private bool _pendingMatchStartOnSceneLoad;
        private bool _isLeavingRoom;
        private readonly Dictionary<ulong, string> _clientToPlayerId = new Dictionary<ulong, string>();
        private readonly HashSet<string> _disconnectedPlayerIds = new HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureBootstrapped()
        {
            if (Instance != null && NetworkManager.Singleton != null) return;
            GameObject prefab = Resources.Load<GameObject>("Network/StrikeZoneNetworkRoot");
            if (prefab != null)
            {
                GameObject go = Instantiate(prefab);
                go.name = "StrikeZoneNetworkRoot";
                DontDestroyOnLoad(go);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            TryHookNetworkEvents();
        }

        private void Update()
        {
            if (!_hookedNetworkEvents)
                TryHookNetworkEvents();
        }

        private void OnDestroy()
        {
            UnhookNetworkEvents();
            if (Instance == this) Instance = null;
        }

        private void OnApplicationQuit()
        {
            BeginLeaveCleanupImmediate(out ISession sess);
            if (sess != null)
            {
                try
                {
                    if (sess.IsHost && sess is IHostSession hostSess)
                        _ = hostSess.DeleteAsync();
                    else
                        _ = sess.LeaveAsync();
                }
                catch { }
            }
        }

        private void TryHookNetworkEvents()
        {
            if (_hookedNetworkEvents || NetworkManager.Singleton == null) return;
            NetworkManager.Singleton.OnServerStarted += HandleServerStarted;
            NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;
            NetworkManager.Singleton.OnServerStopped += HandleServerStopped;
            NetworkManager.Singleton.OnTransportFailure += HandleTransportFailure;
            _hookedNetworkEvents = true;
        }

        private void UnhookNetworkEvents()
        {
            if (!_hookedNetworkEvents || NetworkManager.Singleton == null) return;
            NetworkManager.Singleton.OnServerStarted -= HandleServerStarted;
            NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnected;
            NetworkManager.Singleton.OnServerStopped -= HandleServerStopped;
            NetworkManager.Singleton.OnTransportFailure -= HandleTransportFailure;
            if (NetworkManager.Singleton.SceneManager != null)
                NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= HandleSceneLoadCompleted;
            _hookedNetworkEvents = false;
        }

        public async Task<bool> HostRoomAsync(GameModeType mode, int mapIndex, TeamSide hostSide, int maxPlayers, float durationSeconds = 180f, int botCount = 0, int zombieAllies = 0)
        {
            if (IsBusy) return false;
            IsBusy = true;
            OnlineMode = (mode == GameModeType.ZombieSurvival || mode == GameModeType.BombDefusal) ? mode : GameModeType.TeamDeathmatch;
            OnlineMapIndex = Mathf.Clamp(mapIndex, 0, GameLoop.MapSceneNames.Length - 1);
            OnlinePreferredSide = OnlineMode == GameModeType.ZombieSurvival ? TeamSide.Swat : hostSide;
            OnlineMaxPlayers = Mathf.Clamp(maxPlayers, 2, 6);
            OnlineBotCount = Mathf.Clamp(botCount, 0, 12);
            OnlineZombieAllies = Mathf.Clamp(zombieAllies, 0, 3);
            OnlineDurationSeconds = Mathf.Clamp(durationSeconds, 120f, 480f);
            SetStatus("SIGNING IN & CREATING ONLINE ROOM...");

            try
            {
                await LeaveRoomAsync();

                bool signedIn = await PlayerAuthentication.SignedIn;
                if (!signedIn)
                {
                    SetStatus("ONLINE SIGN-IN FAILED — CHECK INTERNET");
                    return false;
                }

                ConfigureRelayTransport(useWebSockets: true);
                SessionOptions opts = new SessionOptions
                {
                    Name = $"StrikeZone_{OnlineMode}_{UnityEngine.Random.Range(100, 999)}",
                    MaxPlayers = OnlineMaxPlayers,
                    IsPrivate = false,
                    IsLocked = false
                }.WithRelayNetwork()
                 .WithNetworkOptions(new NetworkOptions { RelayProtocol = RelayProtocol.WSS });

                IHostSession hostSession = await MultiplayerService.Instance.CreateSessionAsync(opts);
                ActiveSession = hostSession;
                JoinCode = hostSession.Code ?? "";
                SubscribeSessionEvents(ActiveSession);

                if (NetworkMatchSync.Instance != null)
                {
                    NetworkMatchSync.Instance.ConfigureRoomOnServer((int)OnlineMode, OnlineMapIndex, OnlineDurationSeconds, OnlineBotCount, OnlineZombieAllies);
                }

                SetStatus($"ROOM READY! SHARE CODE: {JoinCode}");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[NetworkSessionService] HostRoomAsync failed: {e.Message}");
                SetStatus($"HOST FAILED: {e.Message}");
                return false;
            }
            finally
            {
                IsBusy = false;
                RoomStateChanged?.Invoke();
            }
        }

        public async Task<bool> JoinRoomByCodeAsync(string joinCode, TeamSide preferredSide)
        {
            if (IsBusy) return false;
            string cleanCode = string.IsNullOrEmpty(joinCode) ? "" : joinCode.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(cleanCode))
            {
                SetStatus("ENTER A VALID ROOM CODE FIRST!");
                return false;
            }

            IsBusy = true;
            OnlinePreferredSide = preferredSide;
            SetStatus($"JOINING ROOM {cleanCode}...");

            try
            {
                await LeaveRoomAsync();

                bool signedIn = await PlayerAuthentication.SignedIn;
                if (!signedIn)
                {
                    SetStatus("ONLINE SIGN-IN FAILED — CHECK INTERNET");
                    return false;
                }

                ConfigureRelayTransport(useWebSockets: true);
                JoinSessionOptions joinOpts = new JoinSessionOptions()
                    .WithNetworkOptions(new NetworkOptions { RelayProtocol = RelayProtocol.WSS });
                ISession joined = await MultiplayerService.Instance.JoinSessionByCodeAsync(cleanCode, joinOpts);
                ActiveSession = joined;
                JoinCode = joined.Code ?? cleanCode;
                SubscribeSessionEvents(ActiveSession);

                SetStatus($"JOINED ROOM {JoinCode} — WAITING FOR HOST TO START");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[NetworkSessionService] JoinRoomByCodeAsync failed: {e.Message}");
                SetStatus($"JOIN FAILED: {e.Message}");
                return false;
            }
            finally
            {
                IsBusy = false;
                RoomStateChanged?.Invoke();
            }
        }

        public async Task LeaveRoomAsync()
        {
            if (_isLeavingRoom)
            {
                ShutdownNetworkImmediate();
                return;
            }
            _isLeavingRoom = true;
            try
            {
                // Synchronously shut down Netcode FIRST (before any await or scene reload)
                // so peers receive an immediate disconnect and no ghost avatars linger.
                BeginLeaveCleanupImmediate(out ISession sess);

                if (sess != null)
                {
                    try
                    {
                        if (sess.IsHost && sess is IHostSession hostSess)
                            await hostSess.DeleteAsync();
                        else
                            await sess.LeaveAsync();
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning($"[NetworkSessionService] Leave/Delete session note: {e.Message}");
                    }
                }

                SetStatus("READY FOR ONLINE ROOMS");
                RoomStateChanged?.Invoke();
            }
            finally
            {
                _isLeavingRoom = false;
            }
        }

        private void BeginLeaveCleanupImmediate(out ISession capturedSession)
        {
            JoinCode = "";
            _pendingMatchStartOnSceneLoad = false;
            _clientToPlayerId.Clear();
            _disconnectedPlayerIds.Clear();

            capturedSession = ActiveSession;
            ActiveSession = null;
            if (capturedSession != null)
                UnsubscribeSessionEvents(capturedSession);

            ShutdownNetworkImmediate();
        }

        private static void ShutdownNetworkImmediate()
        {
            if (NetworkManager.Singleton != null && (NetworkManager.Singleton.IsListening || NetworkManager.Singleton.ShutdownInProgress))
            {
                if (NetworkManager.Singleton.IsListening)
                    NetworkManager.Singleton.Shutdown();
            }
            NetworkPlayerAvatar.CleanupAllOnLocalShutdown();
        }

        public void RegisterClientPlayerIdOnServer(ulong clientId, string playerId)
        {
            if (!IsHostOrServer || string.IsNullOrEmpty(playerId)) return;
            _clientToPlayerId[clientId] = playerId;
            _disconnectedPlayerIds.Remove(playerId);
            RoomStateChanged?.Invoke();
        }

        public void LaunchOnlineMatch()
        {
            if (!IsHostOrServer)
            {
                SetStatus("ONLY HOST CAN START THE MATCH");
                return;
            }

            string targetScene = GameLoop.MapSceneNames[Mathf.Clamp(OnlineMapIndex, 0, GameLoop.MapSceneNames.Length - 1)];
            if (NetworkMatchSync.Instance != null)
            {
                NetworkMatchSync.Instance.ConfigureRoomOnServer((int)OnlineMode, OnlineMapIndex, OnlineDurationSeconds, OnlineBotCount, OnlineZombieAllies);
                NetworkMatchSync.Instance.NetMatchPhase.Value = 0;
            }

            if (NetworkManager.Singleton.SceneManager != null)
            {
                NetworkManager.Singleton.NetworkConfig.LoadSceneTimeOut = 60;
                NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= HandleSceneLoadCompleted;
                NetworkManager.Singleton.SceneManager.OnLoadEventCompleted += HandleSceneLoadCompleted;
                _pendingMatchStartOnSceneLoad = true;
                SetStatus($"LOADING {targetScene.ToUpperInvariant()} FOR ALL PLAYERS...");
                NetworkManager.Singleton.SceneManager.LoadScene(targetScene, LoadSceneMode.Single);
            }
        }

        private void HandleServerStarted()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
            {
                NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= HandleSceneLoadCompleted;
                NetworkManager.Singleton.SceneManager.OnLoadEventCompleted += HandleSceneLoadCompleted;
            }

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && NetworkMatchSync.Instance == null && networkMatchSyncPrefab != null)
            {
                GameObject syncObj = Instantiate(networkMatchSyncPrefab);
                NetworkObject no = syncObj.GetComponent<NetworkObject>();
                if (no != null)
                {
                    no.Spawn(destroyWithScene: false);
                    var sync = syncObj.GetComponent<NetworkMatchSync>();
                    sync?.ConfigureRoomOnServer((int)OnlineMode, OnlineMapIndex, OnlineDurationSeconds, OnlineBotCount, OnlineZombieAllies);
                }
            }
            RoomStateChanged?.Invoke();
        }

        private void HandleSceneLoadCompleted(string sceneName, LoadSceneMode mode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
        {
            if (!IsHostOrServer || !_pendingMatchStartOnSceneLoad) return;
            _pendingMatchStartOnSceneLoad = false;

            if (NetworkMatchSync.Instance != null)
                NetworkMatchSync.Instance.BeginOnlineMatchOnServer((int)OnlineMode, OnlineMapIndex, OnlineDurationSeconds, OnlineBotCount, OnlineZombieAllies);
        }

        private void HandleClientConnected(ulong clientId)
        {
            if (IsHostOrServer && _pendingMatchStartOnSceneLoad == false && NetworkMatchSync.Instance != null && NetworkMatchSync.Instance.NetMatchPhase.Value == 1)
            {
                // Late joiner already in-game: sync assignments and match state cleanly
                NetworkMatchSync.Instance.SyncLateJoinerFromServer();
            }
            RoomStateChanged?.Invoke();
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            if (NetworkManager.Singleton != null && !NetworkManager.Singleton.IsServer &&
                (clientId == NetworkManager.Singleton.LocalClientId || clientId == NetworkManager.ServerClientId))
            {
                string reason = NetworkManager.Singleton.DisconnectReason;
                HandleClientRemoteDrop(string.IsNullOrEmpty(reason) ? "DISCONNECTED FROM HOST" : $"DISCONNECTED: {reason}");
                return;
            }

            if (IsHostOrServer && clientId != NetworkManager.ServerClientId)
            {
                NetworkPlayerAvatar.ForceDespawnClientOnServer(clientId, out string leftPlayerName);
                if (NetworkMatchSync.Instance != null && NetworkMatchSync.Instance.NetMatchPhase.Value == 1)
                    NetworkMatchSync.Instance.ReportPlayerLeftOnServer(leftPlayerName);

                if (_clientToPlayerId.TryGetValue(clientId, out string playerId))
                {
                    _clientToPlayerId.Remove(clientId);
                    if (!string.IsNullOrEmpty(playerId))
                    {
                        _disconnectedPlayerIds.Add(playerId);
                        if (HostSession != null)
                            _ = RemoveSessionPlayerSafeAsync(HostSession, playerId);
                    }
                }
            }
            RoomStateChanged?.Invoke();
        }

        private async Task RemoveSessionPlayerSafeAsync(IHostSession hostSess, string playerId)
        {
            if (hostSess == null || string.IsNullOrEmpty(playerId)) return;
            try
            {
                await hostSess.RemovePlayerAsync(playerId);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[NetworkSessionService] RemovePlayerAsync({playerId}) note: {e.Message}");
            }
        }

        private void HandleTransportFailure()
        {
            Debug.LogWarning("[NetworkSessionService] Transport failure detected.");
            if (NetworkManager.Singleton != null && !NetworkManager.Singleton.IsServer)
                HandleClientRemoteDrop("CONNECTION LOST TO HOST");
        }

        private void HandleClientRemoteDrop(string statusMsg)
        {
            BeginLeaveCleanupImmediate(out ISession oldSess);
            if (oldSess != null)
            {
                try { _ = oldSess.LeaveAsync(); } catch { }
            }
            SetStatus(statusMsg);
            if (GameLoop.Instance != null && GameLoop.Instance.State != GameState.Title)
                GameLoop.Instance.ReturnToTitle();
        }

        private void HandleServerStopped(bool _)
        {
            JoinCode = "";
            _clientToPlayerId.Clear();
            _disconnectedPlayerIds.Clear();
            NetworkPlayerAvatar.CleanupAllOnLocalShutdown();
            RoomStateChanged?.Invoke();
        }

        private void SubscribeSessionEvents(ISession session)
        {
            if (session == null) return;
            session.PlayerJoined += OnSessionPlayerJoined;
            session.PlayerHasLeft += OnSessionPlayerLeft;
            session.Deleted += OnSessionDeleted;
        }

        private void UnsubscribeSessionEvents(ISession session)
        {
            if (session == null) return;
            session.PlayerJoined -= OnSessionPlayerJoined;
            session.PlayerHasLeft -= OnSessionPlayerLeft;
            session.Deleted -= OnSessionDeleted;
        }

        private void OnSessionPlayerJoined(string _) => RoomStateChanged?.Invoke();

        private void OnSessionPlayerLeft(string playerId)
        {
            if (!string.IsNullOrEmpty(playerId))
                _disconnectedPlayerIds.Add(playerId);

            if (IsHostOrServer && !string.IsNullOrEmpty(playerId) && NetworkManager.Singleton != null)
            {
                ulong disconnectCid = ulong.MaxValue;
                foreach (var kv in _clientToPlayerId)
                {
                    if (kv.Value == playerId && kv.Key != NetworkManager.ServerClientId)
                    {
                        disconnectCid = kv.Key;
                        break;
                    }
                }
                if (disconnectCid != ulong.MaxValue)
                {
                    _clientToPlayerId.Remove(disconnectCid);
                    NetworkManager.Singleton.DisconnectClient(disconnectCid, "Player left room");
                }
            }
            RoomStateChanged?.Invoke();
        }

        private void OnSessionDeleted()
        {
            bool wasPureClient = NetworkManager.Singleton != null && !NetworkManager.Singleton.IsServer && NetworkManager.Singleton.IsListening;
            BeginLeaveCleanupImmediate(out _);
            SetStatus("ROOM CLOSED BY HOST");
            if (wasPureClient && GameLoop.Instance != null && GameLoop.Instance.State != GameState.Title)
                GameLoop.Instance.ReturnToTitle();
        }

        private void SetStatus(string msg)
        {
            StatusMessage = msg;
            RoomStateChanged?.Invoke();
        }

        private static void ConfigureRelayTransport(bool useWebSockets)
        {
            if (NetworkManager.Singleton == null) return;
            var utp = NetworkManager.Singleton.GetComponent<UnityTransport>();
            if (utp != null)
            {
                utp.UseWebSockets = useWebSockets;
                utp.UseEncryption = true;
                utp.HeartbeatTimeoutMS = 1000;
                utp.ConnectTimeoutMS = 2000;
                utp.MaxConnectAttempts = 30;
                utp.DisconnectTimeoutMS = 5000;
            }
        }

        public List<string> GetRoomPlayerLabels()
        {
            var list = new List<string>();
            if (ActiveSession != null)
            {
                foreach (var p in ActiveSession.Players)
                {
                    if (string.IsNullOrEmpty(p.Id) || _disconnectedPlayerIds.Contains(p.Id)) continue;
                    string shortId = p.Id.Length > 5 ? p.Id.Substring(0, 5) : p.Id;
                    string role = p.Id == ActiveSession.Host ? "HOST" : "PLAYER";
                    list.Add($"{role} ({shortId})");
                }
            }
            else if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                if (NetworkManager.Singleton.IsServer)
                {
                    foreach (ulong cid in NetworkManager.Singleton.ConnectedClientsIds)
                        list.Add(cid == NetworkManager.ServerClientId ? "HOST (ID 0)" : $"CLIENT (ID {cid})");
                }
                else
                {
                    list.Add($"CONNECTED CLIENT (ID {NetworkManager.Singleton.LocalClientId})");
                }
            }
            return list;
        }
    }
}
