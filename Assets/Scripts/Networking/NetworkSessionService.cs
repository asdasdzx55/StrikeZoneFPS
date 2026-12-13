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
        public IHostSession HostSession => ActiveSession as IHostSession;
        public string JoinCode { get; private set; } = "";
        public string StatusMessage { get; private set; } = "READY FOR ONLINE ROOMS";
        public bool IsBusy { get; private set; }
        public bool IsInRoom => ActiveSession != null || IsOnlineActive;

        public GameModeType OnlineMode { get; set; } = GameModeType.TeamDeathmatch;
        public int OnlineMapIndex { get; set; } = 0;
        public TeamSide OnlinePreferredSide { get; set; } = TeamSide.Swat;
        public int OnlineMaxPlayers { get; set; } = 2;
        public int OnlineBotCount { get; set; } = 0;
        public float OnlineDurationSeconds { get; set; } = 180f;

        public int ConnectedPlayerCount => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening
            ? (NetworkManager.Singleton.IsServer
                ? NetworkManager.Singleton.ConnectedClientsIds.Count
                : Mathf.Max(ActiveSession != null ? ActiveSession.Players.Count : 1, 1))
            : (ActiveSession != null ? ActiveSession.Players.Count : 0);

        public event Action RoomStateChanged;

        private bool _hookedNetworkEvents;
        private bool _pendingMatchStartOnSceneLoad;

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

        private void TryHookNetworkEvents()
        {
            if (_hookedNetworkEvents || NetworkManager.Singleton == null) return;
            NetworkManager.Singleton.OnServerStarted += HandleServerStarted;
            NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;
            NetworkManager.Singleton.OnServerStopped += HandleServerStopped;
            _hookedNetworkEvents = true;
        }

        private void UnhookNetworkEvents()
        {
            if (!_hookedNetworkEvents || NetworkManager.Singleton == null) return;
            NetworkManager.Singleton.OnServerStarted -= HandleServerStarted;
            NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnected;
            NetworkManager.Singleton.OnServerStopped -= HandleServerStopped;
            if (NetworkManager.Singleton.SceneManager != null)
                NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= HandleSceneLoadCompleted;
            _hookedNetworkEvents = false;
        }

        public async Task<bool> HostRoomAsync(GameModeType mode, int mapIndex, TeamSide hostSide, int maxPlayers, float durationSeconds = 180f, int botCount = 0)
        {
            if (IsBusy) return false;
            IsBusy = true;
            OnlineMode = mode == GameModeType.ZombieSurvival ? GameModeType.ZombieSurvival : GameModeType.TeamDeathmatch;
            OnlineMapIndex = Mathf.Clamp(mapIndex, 0, GameLoop.MapSceneNames.Length - 1);
            OnlinePreferredSide = OnlineMode == GameModeType.ZombieSurvival ? TeamSide.Swat : hostSide;
            OnlineMaxPlayers = Mathf.Clamp(maxPlayers, 2, 6);
            OnlineBotCount = Mathf.Clamp(botCount, 0, 10);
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
                    NetworkMatchSync.Instance.ConfigureRoomOnServer((int)OnlineMode, OnlineMapIndex, OnlineDurationSeconds, OnlineBotCount);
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
            JoinCode = "";
            _pendingMatchStartOnSceneLoad = false;

            if (ActiveSession != null)
            {
                ISession sess = ActiveSession;
                ActiveSession = null;
                UnsubscribeSessionEvents(sess);
                try
                {
                    if (sess is IHostSession hostSess)
                        await hostSess.DeleteAsync();
                    else
                        await sess.LeaveAsync();
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[NetworkSessionService] Leave/Delete session note: {e.Message}");
                }
            }

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                NetworkManager.Singleton.Shutdown();

            SetStatus("READY FOR ONLINE ROOMS");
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
                NetworkMatchSync.Instance.ConfigureRoomOnServer((int)OnlineMode, OnlineMapIndex, OnlineDurationSeconds, OnlineBotCount);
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
                    sync?.ConfigureRoomOnServer((int)OnlineMode, OnlineMapIndex, OnlineDurationSeconds, OnlineBotCount);
                }
            }
            RoomStateChanged?.Invoke();
        }

        private void HandleSceneLoadCompleted(string sceneName, LoadSceneMode mode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
        {
            if (!IsHostOrServer || !_pendingMatchStartOnSceneLoad) return;
            _pendingMatchStartOnSceneLoad = false;

            if (NetworkMatchSync.Instance != null)
                NetworkMatchSync.Instance.BeginOnlineMatchOnServer((int)OnlineMode, OnlineMapIndex, OnlineDurationSeconds, OnlineBotCount);
        }

        private void HandleClientConnected(ulong clientId)
        {
            if (IsHostOrServer && _pendingMatchStartOnSceneLoad == false && NetworkMatchSync.Instance != null && NetworkMatchSync.Instance.NetMatchPhase.Value == 1)
            {
                // Late joiner already in-game: sync start immediately on that client once ready
                NetworkMatchSync.Instance.NotifyClientStartMatchRpc(NetworkMatchSync.Instance.NetMode.Value, NetworkMatchSync.Instance.NetMapIndex.Value, NetworkMatchSync.Instance.NetBotCount.Value);
            }
            RoomStateChanged?.Invoke();
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            if (NetworkManager.Singleton != null && !NetworkManager.Singleton.IsServer && clientId == NetworkManager.Singleton.LocalClientId)
            {
                string reason = NetworkManager.Singleton.DisconnectReason;
                JoinCode = "";
                SetStatus(string.IsNullOrEmpty(reason) ? "DISCONNECTED FROM HOST" : $"DISCONNECTED: {reason}");
                if (GameLoop.Instance != null && GameLoop.Instance.State != GameState.Title)
                    GameLoop.Instance.ReturnToTitle();
            }
            RoomStateChanged?.Invoke();
        }

        private void HandleServerStopped(bool _)
        {
            JoinCode = "";
            RoomStateChanged?.Invoke();
        }

        private void SubscribeSessionEvents(ISession session)
        {
            if (session == null) return;
            session.PlayerJoined += OnSessionPlayersChanged;
            session.PlayerHasLeft += OnSessionPlayersChanged;
            session.Deleted += OnSessionDeleted;
        }

        private void UnsubscribeSessionEvents(ISession session)
        {
            if (session == null) return;
            session.PlayerJoined -= OnSessionPlayersChanged;
            session.PlayerHasLeft -= OnSessionPlayersChanged;
            session.Deleted -= OnSessionDeleted;
        }

        private void OnSessionPlayersChanged(string _) => RoomStateChanged?.Invoke();

        private void OnSessionDeleted()
        {
            ActiveSession = null;
            JoinCode = "";
            SetStatus("ROOM CLOSED BY HOST");
            RoomStateChanged?.Invoke();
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
                utp.HeartbeatTimeoutMS = 1500;
                utp.ConnectTimeoutMS = 2000;
                utp.MaxConnectAttempts = 30;
                utp.DisconnectTimeoutMS = 45000;
            }
        }

        public List<string> GetRoomPlayerLabels()
        {
            var list = new List<string>();
            if (ActiveSession != null)
            {
                foreach (var p in ActiveSession.Players)
                {
                    string shortId = !string.IsNullOrEmpty(p.Id) && p.Id.Length > 5 ? p.Id.Substring(0, 5) : p.Id;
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
