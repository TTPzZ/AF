using System;
using System.Collections;
using System.Threading.Tasks;
using AF.Client.Combat;
using AF.Client.Core;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AF.Client.Network
{
    public class ConnectionApprovalDecision
    {
        public bool Approved { get; set; }
        public bool CreatePlayerObject { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public interface INetworkTransportAdapter
    {
        string ModeName { get; }
        Task<string> ConfigureHostAsync(UnityTransport transport, string hostAddress, ushort port, int maxConnections);
        Task<bool> ConfigureClientAsync(UnityTransport transport, string hostAddress, ushort port, string relayJoinCode);
    }

    public class DirectIpTransportAdapter : INetworkTransportAdapter
    {
        public string ModeName => "DirectIp";

        public Task<string> ConfigureHostAsync(UnityTransport transport, string hostAddress, ushort port, int maxConnections)
        {
            if (transport != null)
            {
                string bindAddr = string.IsNullOrWhiteSpace(hostAddress) ? "127.0.0.1" : hostAddress;
                transport.SetConnectionData(bindAddr, port > 0 ? port : (ushort)7777, "0.0.0.0");
            }
            return Task.FromResult(string.Empty);
        }

        public Task<bool> ConfigureClientAsync(UnityTransport transport, string hostAddress, ushort port, string relayJoinCode)
        {
            if (transport != null)
            {
                string addr = string.IsNullOrWhiteSpace(hostAddress) ? "127.0.0.1" : hostAddress;
                transport.SetConnectionData(addr, port > 0 ? port : (ushort)7777);
            }
            return Task.FromResult(true);
        }
    }

    public class UnityRelayTransportAdapter : INetworkTransportAdapter
    {
        public string ModeName => "UnityRelay";

        private static async Task EnsureServicesSignedInAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                await UnityServices.InitializeAsync();
            }

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
        }

        public async Task<string> ConfigureHostAsync(UnityTransport transport, string hostAddress, ushort port, int maxConnections)
        {
            await EnsureServicesSignedInAsync();
            int nonHostSlots = Math.Max(1, maxConnections - 1);
            var allocation = await RelayService.Instance.CreateAllocationAsync(nonHostSlots);
            string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

            if (transport != null)
            {
                transport.SetRelayServerData(
                    allocation.RelayServer.IpV4,
                    (ushort)allocation.RelayServer.Port,
                    allocation.AllocationIdBytes,
                    allocation.Key,
                    allocation.ConnectionData);
            }

            return joinCode;
        }

        public async Task<bool> ConfigureClientAsync(UnityTransport transport, string hostAddress, ushort port, string relayJoinCode)
        {
            if (string.IsNullOrWhiteSpace(relayJoinCode))
            {
                return false;
            }

            await EnsureServicesSignedInAsync();
            var allocation = await RelayService.Instance.JoinAllocationAsync(relayJoinCode.Trim());

            if (transport != null)
            {
                transport.SetRelayServerData(
                    allocation.RelayServer.IpV4,
                    (ushort)allocation.RelayServer.Port,
                    allocation.AllocationIdBytes,
                    allocation.Key,
                    allocation.ConnectionData,
                    allocation.HostConnectionData);
            }

            return true;
        }
    }

    public class CoopSessionManager : MonoBehaviour
    {
        public const int MaxCoopPlayers = 4;

        [SerializeField] private NetworkManager networkManager;
        [SerializeField] private UnityTransport unityTransport;
        [SerializeField] private string defaultHostAddress = "127.0.0.1";
        [SerializeField] private ushort defaultPort = 7777;
        [SerializeField] private GameObject soloPlayerPrefab;
        [SerializeField] private Vector3 soloSpawnPosition = new Vector3(0f, 1f, -5.5f);

        private GameObject _spawnedSoloPlayer;
        private bool _sceneHooked;
        private NetworkManager _hookedNm;
        private bool _localInitiatedShutdown;
        private Coroutine _respawnCoroutine;

        public static Vector3? LastLocalPlayerPosition { get; private set; }
        public string ActiveJoinCode { get; private set; } = string.Empty;
        public string ActiveTransportMode { get; private set; } = "DirectIp";

        public static void RecordLastLocalPlayerPosition(Vector3 pos) => LastLocalPlayerPosition = pos;
        public static void ClearLastLocalPlayerPosition() => LastLocalPlayerPosition = null;

        private void Awake()
        {
            EnsureReferences();
            HookLifecycleCallbacks();
        }

        private void Start()
        {
            SpawnSoloAvatarIfOffline();
        }

        private void OnDestroy()
        {
            if (_sceneHooked)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                _sceneHooked = false;
            }
            if (_hookedNm != null)
            {
                _hookedNm.OnServerStopped -= OnServerStoppedCallback;
                _hookedNm.OnClientStopped -= OnClientStoppedCallback;
                _hookedNm = null;
            }
        }

        private void HookLifecycleCallbacks()
        {
            if (!_sceneHooked)
            {
                SceneManager.sceneLoaded += OnSceneLoaded;
                _sceneHooked = true;
            }
            if (networkManager != null && _hookedNm != networkManager)
            {
                if (_hookedNm != null)
                {
                    _hookedNm.OnServerStopped -= OnServerStoppedCallback;
                    _hookedNm.OnClientStopped -= OnClientStoppedCallback;
                }
                _hookedNm = networkManager;
                _hookedNm.OnServerStopped += OnServerStoppedCallback;
                _hookedNm.OnClientStopped += OnClientStoppedCallback;
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            var spawnPoint = GameObject.Find("PlayerSpawnPoint");
            if (spawnPoint != null)
            {
                soloSpawnPosition = spawnPoint.transform.position;
            }
            if (networkManager == null || !networkManager.IsListening)
            {
                SpawnSoloAvatarIfOffline();
            }
        }

        public void ConfigureSoloSpawn(GameObject prefab, Vector3 spawnPosition)
        {
            soloPlayerPrefab = prefab;
            soloSpawnPosition = spawnPosition;
        }

        public void SpawnSoloAvatarIfOffline()
        {
            SpawnSoloAvatarAt(null);
        }

        public GameObject SpawnSoloAvatarAt(Vector3? positionOverride = null)
        {
            if (soloPlayerPrefab == null) return null;
            if (networkManager != null && networkManager.IsListening) return null;
            if (_spawnedSoloPlayer != null) return _spawnedSoloPlayer;

            var existingPlayer = GameObject.FindWithTag("Player");
            if (existingPlayer != null)
            {
                _spawnedSoloPlayer = existingPlayer;
                return existingPlayer;
            }

            Vector3 spawnPos = positionOverride ?? soloSpawnPosition;
            spawnPos.y = Mathf.Max(1f, spawnPos.y);
            _spawnedSoloPlayer = Instantiate(soloPlayerPrefab, spawnPos, Quaternion.identity);
            _spawnedSoloPlayer.name = "LocalSoloPlayer";

            var cam = Camera.main != null ? Camera.main.GetComponent<TopDownCameraFollow>() : TopDownCameraFollow.Instance;
            if (cam != null)
            {
                cam.Target = _spawnedSoloPlayer.transform;
            }
            return _spawnedSoloPlayer;
        }

        public void DestroySoloAvatar()
        {
            if (_spawnedSoloPlayer != null)
            {
                Destroy(_spawnedSoloPlayer);
                _spawnedSoloPlayer = null;
            }
        }

        public void EnsureReferences()
        {
            if (networkManager == null)
            {
                networkManager = NetworkManager.Singleton != null
                    ? NetworkManager.Singleton
                    : GetComponent<NetworkManager>();
            }

            if (unityTransport == null && networkManager != null)
            {
                unityTransport = networkManager.GetComponent<UnityTransport>();
            }
        }

        public static bool IsRelayConfigured()
        {
            return !string.IsNullOrWhiteSpace(Application.cloudProjectId);
        }

        public static INetworkTransportAdapter CreateDefaultTransportAdapter()
        {
            return IsRelayConfigured()
                ? (INetworkTransportAdapter)new UnityRelayTransportAdapter()
                : new DirectIpTransportAdapter();
        }

        public static ConnectionApprovalDecision EvaluateConnectionApproval(int currentConnectedCount, int maxPlayers = MaxCoopPlayers)
        {
            int cap = Mathf.Clamp(maxPlayers, 1, MaxCoopPlayers);
            if (currentConnectedCount >= cap)
            {
                return new ConnectionApprovalDecision
                {
                    Approved = false,
                    CreatePlayerObject = false,
                    Reason = $"Lobby full (max {cap} players)."
                };
            }

            return new ConnectionApprovalDecision
            {
                Approved = true,
                CreatePlayerObject = true,
                Reason = string.Empty
            };
        }

        public async Task<bool> StartHostCoopAsync(
            int maxPlayers = MaxCoopPlayers,
            INetworkTransportAdapter adapter = null,
            string hostAddressOverride = null,
            ushort portOverride = 0)
        {
            EnsureReferences();
            HookLifecycleCallbacks();
            _localInitiatedShutdown = false;
            if (networkManager == null || unityTransport == null)
            {
                Debug.LogError("CoopSessionManager missing NetworkManager or UnityTransport.");
                return false;
            }

            adapter ??= CreateDefaultTransportAdapter();
            ActiveTransportMode = adapter.ModeName;

            string effectiveHost = string.IsNullOrWhiteSpace(hostAddressOverride) ? defaultHostAddress : hostAddressOverride.Trim();
            ushort effectivePort = portOverride > 0 ? portOverride : defaultPort;

            networkManager.NetworkConfig.ConnectionApproval = true;
            networkManager.ConnectionApprovalCallback = (req, res) =>
            {
                int currentCount = networkManager.ConnectedClientsIds != null ? networkManager.ConnectedClientsIds.Count : 0;
                var decision = EvaluateConnectionApproval(currentCount, maxPlayers);
                res.Approved = decision.Approved;
                res.CreatePlayerObject = decision.CreatePlayerObject;
                res.Reason = decision.Reason;
                float offsetX = currentCount == 0
                    ? 0f
                    : (currentCount % 2 == 1 ? -1f : 1f) * ((currentCount + 1) / 2) * 1.8f;
                res.Position = soloSpawnPosition + new Vector3(offsetX, 0f, 0f);
                res.Rotation = Quaternion.identity;
            };

            try
            {
                ActiveJoinCode = await adapter.ConfigureHostAsync(unityTransport, effectiveHost, effectivePort, maxPlayers);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Transport adapter '{adapter.ModeName}' failed ({ex.Message}); falling back to DirectIp.");
                var fallback = new DirectIpTransportAdapter();
                ActiveTransportMode = fallback.ModeName;
                ActiveJoinCode = await fallback.ConfigureHostAsync(unityTransport, effectiveHost, effectivePort, maxPlayers);
            }

            if (_spawnedSoloPlayer != null)
            {
                RecordLastLocalPlayerPosition(_spawnedSoloPlayer.transform.position);
            }
            DestroySoloAvatar();
            return networkManager.StartHost();
        }

        public async Task<bool> StartClientCoopAsync(string hostAddress = null, ushort port = 0, string relayJoinCode = null, INetworkTransportAdapter adapter = null)
        {
            EnsureReferences();
            HookLifecycleCallbacks();
            _localInitiatedShutdown = false;
            if (networkManager == null || unityTransport == null)
            {
                return false;
            }

            adapter ??= !string.IsNullOrWhiteSpace(relayJoinCode) && IsRelayConfigured()
                ? (INetworkTransportAdapter)new UnityRelayTransportAdapter()
                : new DirectIpTransportAdapter();

            ActiveTransportMode = adapter.ModeName;
            string addr = string.IsNullOrWhiteSpace(hostAddress) ? defaultHostAddress : hostAddress;
            ushort p = port > 0 ? port : defaultPort;

            bool configured = await adapter.ConfigureClientAsync(unityTransport, addr, p, relayJoinCode);
            if (!configured)
            {
                return false;
            }

            if (_spawnedSoloPlayer != null)
            {
                RecordLastLocalPlayerPosition(_spawnedSoloPlayer.transform.position);
            }
            DestroySoloAvatar();
            return networkManager.StartClient();
        }

        public void ShutdownCoop()
        {
            EnsureReferences();
            HookLifecycleCallbacks();
            if (TryGetLocalPlayerPosition(out var pos))
            {
                RecordLastLocalPlayerPosition(pos);
            }

            if (networkManager != null && networkManager.IsListening)
            {
                _localInitiatedShutdown = true;
                networkManager.Shutdown();
                ScheduleSoloRespawnAfterDisconnect(wasRemoteHostClose: false);
            }
            else
            {
                SpawnSoloAvatarAt(LastLocalPlayerPosition);
            }
        }

        private bool TryGetLocalPlayerPosition(out Vector3 pos)
        {
            var localPlayerObj = networkManager?.LocalClient?.PlayerObject;
            if (localPlayerObj != null)
            {
                pos = localPlayerObj.transform.position;
                return true;
            }

            var players = FindObjectsByType<PlayerCombatController>(FindObjectsSortMode.None);
            for (int i = 0; i < players.Length; i++)
            {
                if (players[i] != null && players[i].IsLocalControlActive)
                {
                    pos = players[i].transform.position;
                    return true;
                }
            }

            if (_spawnedSoloPlayer != null)
            {
                pos = _spawnedSoloPlayer.transform.position;
                return true;
            }

            pos = soloSpawnPosition;
            return false;
        }

        private void OnServerStoppedCallback(bool _) => HandleNetworkStopped(isServerStop: true);
        private void OnClientStoppedCallback(bool _) => HandleNetworkStopped(isServerStop: false);

        private void HandleNetworkStopped(bool isServerStop)
        {
            if (TryGetLocalPlayerPosition(out var pos))
            {
                RecordLastLocalPlayerPosition(pos);
            }
            bool wasRemoteHostClose = !isServerStop && !_localInitiatedShutdown;
            ScheduleSoloRespawnAfterDisconnect(wasRemoteHostClose);
        }

        private void ScheduleSoloRespawnAfterDisconnect(bool wasRemoteHostClose)
        {
            if (!gameObject.activeInHierarchy) return;
            if (_respawnCoroutine != null)
            {
                if (wasRemoteHostClose)
                {
                    StopCoroutine(_respawnCoroutine);
                    _respawnCoroutine = StartCoroutine(RespawnSoloAfterDisconnectCoroutine(true));
                }
                return;
            }
            _respawnCoroutine = StartCoroutine(RespawnSoloAfterDisconnectCoroutine(wasRemoteHostClose));
        }

        private IEnumerator RespawnSoloAfterDisconnectCoroutine(bool wasRemoteHostClose)
        {
            yield return null;
            int safety = 0;
            while (networkManager != null && networkManager.IsListening && safety < 60)
            {
                safety++;
                yield return null;
            }

            _localInitiatedShutdown = false;
            SpawnSoloAvatarAt(LastLocalPlayerPosition);

            if (wasRemoteHostClose)
            {
                var session = GameSessionState.Instance;
                if (session != null)
                {
                    var active = session.ActiveLobby;
                    session.ActiveLobby = null;
                    if (active != null && session.IsAuthenticated)
                    {
                        var client = new BackendRestClient(session.BackendBaseUrl);
                        client.SetAuthToken(session.JwtToken);
                        _ = client.LeaveLobbyAsync(active.Id);
                    }
                    string msg = LocalizationManager.Get("status.HOST_CLOSED_COOP");
                    session.SetStatus(msg);
                    session.PushToast(msg);
                }
            }

            _respawnCoroutine = null;
        }
    }
}
