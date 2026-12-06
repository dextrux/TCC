using CoreDomain.Scripts.Services.Logger.Base;
using CoreDomain.Scripts.Services.NetworkServices;
using Mirror;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

public class EOSMirrorNetworkManager : NetworkManager
{
    private INetworkSoundService _networkSoundService;
    private INetworkInventoryService _networkInventoryService;
    private INetworkQuickTimeEventService _networkQuickTimeEventService;
    private INetworkDeathService _networkDeathService;
    private INetworkOfferingService _networkOfferingService;
    private LazyInject<EOSMirrorLobbyService> _lobbyService;

    private bool _serverGameplayReady;
    private bool _serverLobbyGameStarted;
    private bool _clientGameplayReady;
    private bool _playerRequested;
    private bool _clientStartGamePending;
    private bool _suppressDisconnectMenu;
    private NetworkConnectionToClient _kickedConnection;

    public event Action<string> GameplayDisconnected;

    private readonly HashSet<NetworkConnectionToClient> _pendingPlayers = new HashSet<NetworkConnectionToClient>();

    public override void Awake()
    {
        autoCreatePlayer = false;
        base.Awake();
    }

    [Inject]
    public void Construct(INetworkSoundService networkSoundService, INetworkInventoryService networkInventoryService, INetworkQuickTimeEventService networkQuickTimeEventService, INetworkDeathService deathService, INetworkOfferingService offeringService, LazyInject<EOSMirrorLobbyService> lobbyService)
    {
        _networkSoundService = networkSoundService;
        _networkInventoryService = networkInventoryService;
        _networkQuickTimeEventService = networkQuickTimeEventService;
        _networkDeathService  = deathService;
        _networkOfferingService = offeringService;
        _lobbyService = lobbyService;
    }

    public override void OnStartServer()
    {
        base.OnStartServer();

        _serverGameplayReady = false;
        _serverLobbyGameStarted = false;
        _suppressDisconnectMenu = false;
        _kickedConnection = null;
        _pendingPlayers.Clear();

        _networkQuickTimeEventService?.SetUp();
        _networkSoundService?.SetUp();
        _networkInventoryService?.SetUp();
        _networkDeathService?.SetUp();
        _networkOfferingService?.SetUp();

        LogService.Log("Mirror server started.");
        Debug.Log($"[NETCODE][SERVER] SERVIDOR MIRROR INICIADO | active={NetworkServer.active} | transport={transport?.GetType().Name} | frame={Time.frameCount}");
    }

    public override void OnStopServer()
    {
        _serverGameplayReady = false;
        _serverLobbyGameStarted = false;
        _kickedConnection = null;
        _pendingPlayers.Clear();

        _networkSoundService?.StopServer();
        _networkInventoryService?.StopServer();
        _networkDeathService?.StopServer();
        _networkOfferingService?.StopServer();
        _networkQuickTimeEventService?.StopServer();

        base.OnStopServer();
        Debug.Log($"[NETCODE][SERVER] SERVIDOR MIRROR PARADO | active={NetworkServer.active} | frame={Time.frameCount}");
    }

    public override void OnStartHost()
    {
        base.OnStartHost();

        LogService.Log("Mirror host started.");
        Debug.Log($"[NETCODE][SERVER] HOST INICIADO | active={NetworkServer.active} | frame={Time.frameCount}");
    }

    public override void OnStartClient()
    {
        base.OnStartClient();

        _clientGameplayReady = false;
        _playerRequested = false;
        _clientStartGamePending = false;
        _suppressDisconnectMenu = false;

        NetworkClient.RegisterHandler<PlayerConnectionNotificationMessage>(OnPlayerConnectionNotificationMessage);
        NetworkClient.RegisterHandler<LobbyPlayerCountMessage>(OnLobbyPlayerCountMessage);
        NetworkClient.RegisterHandler<LobbyStartGameMessage>(OnLobbyStartGameMessage);
        // Substitui o registro padrão pelo spawn personalizado.
        if (playerPrefab != null)
        {
            NetworkClient.UnregisterPrefab(playerPrefab);

            NetworkClient.RegisterPrefab(
                playerPrefab,
                SpawnClientPlayer,
                UnspawnClientPlayer
            );
        }

        NetworkClient.RegisterHandler<LobbyPlayerCountMessage>(
            OnLobbyPlayerCountMessage
        );

        NetworkClient.RegisterHandler<LobbyStartGameMessage>(
            OnLobbyStartGameMessage
        );

        _networkSoundService?.SetUp();
        _networkInventoryService?.SetUp();
        _networkDeathService?.SetUp();
        _networkQuickTimeEventService?.SetUp();
        _networkOfferingService?.SetUp();
    }

    public override void OnStopClient()
    {
        _clientGameplayReady = false;
        _playerRequested = false;
        _clientStartGamePending = false;

        NetworkClient.UnregisterHandler<PlayerConnectionNotificationMessage>();
        NetworkClient.UnregisterHandler<LobbyPlayerCountMessage>();
        NetworkClient.UnregisterHandler<LobbyStartGameMessage>();

        _networkSoundService?.StopClient();
        _networkInventoryService?.StopClient();
        _networkDeathService?.StopClient();
        _networkQuickTimeEventService?.StopClient();
        _networkOfferingService?.StopClient();

        _lobbyService?.Value.HandleMirrorDisconnected();

        base.OnStopClient();
    }

    public override void OnServerConnect(NetworkConnectionToClient connection)
    {
        base.OnServerConnect(connection);

        LogService.LogTopic(
            "<color=#FF00FF>JOGADOR CONECTADO!</color> Connection ID: " + connection.connectionId,
            LogTopicType.GameState
        );

        NetworkServer.SendToAll(new PlayerConnectionNotificationMessage
        {
            Message = $"Jogador {connection.connectionId} conectou na partida."
        });

        BroadcastLobbyPlayerCount();

        Debug.Log($"[NETCODE][SERVER] CONEXAO RECEBIDA | connectionId={connection.connectionId} | gameplayReady={_serverGameplayReady} | frame={Time.frameCount}");

        // Se a partida ja comecou, avisa o jogador que acabou de conectar.
        if (_serverLobbyGameStarted && connection != null)
        {
            connection.Send(new LobbyStartGameMessage());

            LogService.Log("Sending current game state to reconnected player: " + connection.connectionId);
        }
    }

    public void StartLobbyGame()
    {
        if (!NetworkServer.active || _serverLobbyGameStarted)
        {
            return;
        }

        // Registra o estado antes de enviar o comando.
        _serverLobbyGameStarted = true;

        NetworkServer.SendToAll(new LobbyStartGameMessage());

        LogService.Log("Lobby match started. Future connections will join the active game.");
    }

    public override void OnClientConnect()
    {
        // Nao chamar base.OnClientConnect().
        // O player sera criado somente depois do carregamento do gameplay.

        _networkSoundService?.SetUp();
        _networkInventoryService?.SetUp();
        _networkDeathService?.SetUp();
        _networkQuickTimeEventService?.SetUp();
        _networkOfferingService?.SetUp();
        _lobbyService?.Value.HandleMirrorConnected();

        // Trata o caso em que a mensagem de inicio chegou
        // antes da conclusao do callback de conexao.
        if (_clientStartGamePending && _lobbyService != null && _lobbyService.Value.IsConnected)
        {
            _clientStartGamePending = false;

            _lobbyService.Value.HandleGameStarted();
        }

        Debug.Log($"[NETCODE][CLIENT] CONECTADO AO SERVIDOR | sceneReady={_clientGameplayReady} | frame={Time.frameCount}");
        TryRequestLocalPlayer();

        LogService.Log("Mirror client connected.");
    }

    /*{
        _lobbyService?.Value.HandleMirrorDisconnected();

        base.OnClientDisconnect();
    }*/

    public override void OnClientSceneChanged()
    {
        Debug.Log($"[NETCODE][SCENE] MIRROR OnClientSceneChanged | aguardando NotifyGameplayReady | frame={Time.frameCount}");
    }

    public override void OnClientDisconnect()
    {
        bool hostDisconnected = !_suppressDisconnectMenu &&
                                !NetworkServer.active &&
                                _clientGameplayReady;

        LogService.LogTopic(
            "<color=#FF00FF>CLIENTE DESCONECTADO DO SERVIDOR!</color>",
            LogTopicType.GameState
        );

        _lobbyService?.Value.HandleMirrorDisconnected();

        if (hostDisconnected)
        {
            GameplayDisconnected?.Invoke("O host se desconectou da partida.");
        }

        base.OnClientDisconnect();
    }

    public void SuppressDisconnectMenu()
    {
        _suppressDisconnectMenu = true;
    }

    public void KickPlayer()
    {
        if (!NetworkServer.activeHost || _kickedConnection != null)
        {
            return;
        }

        foreach (NetworkConnectionToClient connection in NetworkServer.connections.Values)
        {
            if (connection == null || connection == NetworkServer.localConnection || !connection.isAuthenticated)
            {
                continue;
            }

            _kickedConnection = connection;

            connection.Send(new PlayerConnectionNotificationMessage
            {
                Message = "Você foi expulso da partida pelo host."
            });

            StartCoroutine(DisconnectKickedPlayer(connection));
            return;
        }
    }

    private System.Collections.IEnumerator DisconnectKickedPlayer(NetworkConnectionToClient connection)
    {
        yield return new WaitForSecondsRealtime(2f);

        if (NetworkServer.active &&
            NetworkServer.connections.TryGetValue(connection.connectionId, out NetworkConnectionToClient currentConnection) &&
            currentConnection == connection)
        {
            connection.Disconnect();
        }
    }

    public override void OnServerAddPlayer(NetworkConnectionToClient connection)
    {
        if (connection == null)
        {
            Debug.LogError("[NETCODE][PLAYER][SERVER] OnServerAddPlayer recebeu conexao nula.");
            return;
        }

        Debug.Log($"[NETCODE][PLAYER][SERVER] PEDIDO RECEBIDO | connectionId={connection.connectionId} | gameplayReady={_serverGameplayReady} | frame={Time.frameCount}");

        if (connection.identity != null)
        {
            LogService.LogWarning("Connection already has a player: " + connection.connectionId);
            return;
        }

        if (!_serverGameplayReady)
        {
            _pendingPlayers.Add(connection);

            LogService.Log("Player waiting for gameplay: " + connection.connectionId);
            Debug.Log($"[NETCODE][PLAYER][SERVER] SPAWN PENDENTE | connectionId={connection.connectionId} | cena do servidor ainda nao preparada | frame={Time.frameCount}");
            return;
        }

        SpawnPlayer(connection);
    }

    private void SpawnPlayer(NetworkConnectionToClient connection)
    {
        if (!_serverGameplayReady || connection == null || connection.identity != null)
        {
            return;
        }

        Debug.Log($"[NETCODE][PLAYER][SERVER] INICIALIZACAO INICIADA | connectionId={connection.connectionId} | frame={Time.frameCount}");

        if (!connection.isAuthenticated || !connection.isReady)
        {
            LogService.LogWarning(
                $"[NM] SpawnPlayer ignorado: conn={connection.connectionId} " +
                $"authenticated={connection.isAuthenticated} " +
                $"ready={connection.isReady}");

            return;
        }

        if (playerPrefab == null)
        {
            LogService.LogError("Player Prefab is not assigned.");
            connection.Disconnect();
            return;
        }

        Transform startPosition = GetStartPosition();

        Vector3 spawnPosition = Vector3.zero;
        Quaternion spawnRotation = Quaternion.identity;

        if (startPosition != null)
        {
            spawnPosition = startPosition.position;
            spawnRotation = startPosition.rotation;
        }

        DiContainer gameplayContainer = GetGameplayContainer();

        if (gameplayContainer == null)
        {
            return;
        }

        GameObject player = gameplayContainer.InstantiatePrefab(playerPrefab, spawnPosition, spawnRotation, null);
        player.name = "NetworkPlayer_" + connection.connectionId;

        Debug.Log($"[NETCODE][PLAYER][SERVER] PREFAB INSTANCIADO E INJETADO | connectionId={connection.connectionId} | position={spawnPosition} | frame={Time.frameCount}");

        bool added = NetworkServer.AddPlayerForConnection(
            connection,
            player
        );

        if (!added)
        {
            LogService.LogError(
                $"[NM] Falha ao associar Player a conexao {connection.connectionId}");

            Destroy(player);
            return;
        }

        Debug.Log($"[NETCODE][PLAYER][SERVER] PLAYER REGISTRADO NO MIRROR | connectionId={connection.connectionId} | netId={player.GetComponent<NetworkIdentity>().netId} | frame={Time.frameCount}");

        _networkInventoryService?.AddPlayer(connection.connectionId);

        LogService.Log(
            $"Player spawned. Connection ID: {connection.connectionId} " +
            $"| Position: {spawnPosition}");
    }

    private GameObject SpawnClientPlayer(SpawnMessage message)
    {
        Debug.Log($"[NETCODE][PLAYER][CLIENT] MENSAGEM DE SPAWN RECEBIDA | netId={message.netId} | sceneReady={_clientGameplayReady} | frame={Time.frameCount}");

        if (!_clientGameplayReady)
        {
            Debug.LogError("[NETCODE][PLAYER][CLIENT] SPAWN BLOQUEADO | cena do cliente ainda nao preparada.");
            return null;
        }

        DiContainer gameplayContainer = GetGameplayContainer();

        if (gameplayContainer == null)
        {
            return null;
        }

        Debug.Log($"[NETCODE][PLAYER][CLIENT] INICIALIZACAO INICIADA | netId={message.netId} | frame={Time.frameCount}");

        GameObject player = gameplayContainer.InstantiatePrefab(playerPrefab, message.position, message.rotation, null);
        player.name = "NetworkPlayer_Client";

        Debug.Log($"[NETCODE][PLAYER][CLIENT] PREFAB INSTANCIADO E INJETADO | netId={message.netId} | frame={Time.frameCount}");

        LogService.Log("[NM] Player do cliente recebeu injecao Zenject.");

        return player;
    }

    private DiContainer GetGameplayContainer()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);

            if (!scene.isLoaded || !string.Equals(scene.name, "GameplayScene", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (!root.TryGetComponent<SceneContext>(out SceneContext sceneContext) || sceneContext.Container == null)
                {
                    continue;
                }

                Debug.Log($"[NETCODE][ZENJECT] Container da gameplay encontrado | scene={scene.name} | frame={Time.frameCount}");

                return sceneContext.Container;
            }
        }

        Debug.LogError($"[NETCODE][ZENJECT] SceneContext da GameplayScene nao encontrado ou nao inicializado | frame={Time.frameCount}");

        return null;
    }

    private void UnspawnClientPlayer(GameObject player)
    {
        Destroy(player);
    }

    public void NotifyGameplayReady()
    {
        // DIAGNOSTICO: se este log nunca aparece, ninguem esta avisando que a gameplay carregou
        LogService.Log($"[NM] NotifyGameplayReady | serverActive={NetworkServer.active} pendentes={_pendingPlayers.Count}");

        if (NetworkServer.active)
        {
            _serverGameplayReady = true;
            Debug.Log($"[NETCODE][SERVER] GAMEPLAY PRONTA | serverActive={NetworkServer.active} | pendingPlayers={_pendingPlayers.Count} | frame={Time.frameCount}");
            ProcessPendingPlayers();
        }

        if (NetworkClient.active)
        {
            _clientGameplayReady = true;
            Debug.Log($"[NETCODE][CLIENT] GAMEPLAY PRONTA | clientConnected={NetworkClient.isConnected} | frame={Time.frameCount}");
            TryRequestLocalPlayer();
        }
    }

    private void TryRequestLocalPlayer()
    {
        if (!_clientGameplayReady)
        {
            Debug.Log($"[NETCODE][PLAYER][CLIENT] AGUARDANDO SCENE | frame={Time.frameCount}");
            return;
        }

        if (_playerRequested)
        {
            return;
        }

        if (!NetworkClient.isConnected || NetworkClient.connection == null || !NetworkClient.connection.isAuthenticated)
        {
            Debug.Log($"[NETCODE][PLAYER][CLIENT] AGUARDANDO CONEXAO AUTENTICADA | frame={Time.frameCount}");
            return;
        }

        if (NetworkClient.localPlayer != null)
        {
            _playerRequested = true;
            return;
        }

        if (!NetworkClient.ready && !NetworkClient.Ready())
        {
            Debug.LogError("[NETCODE][PLAYER][CLIENT] Falha em NetworkClient.Ready().");
            return;
        }

        Debug.Log($"[NETCODE][PLAYER][CLIENT] READY ENVIADO | frame={Time.frameCount}");

        if (NetworkClient.AddPlayer())
        {
            _playerRequested = true;
            Debug.Log($"[NETCODE][PLAYER][CLIENT] PEDIDO DE PLAYER ENVIADO | frame={Time.frameCount}");
        }
        else
        {
            Debug.LogError("[NETCODE][PLAYER][CLIENT] Falha em NetworkClient.AddPlayer().");
        }
    }

    private void ProcessPendingPlayers()
    {
        if (!_serverGameplayReady)
        {
            return;
        }

        Debug.Log($"[NETCODE][PLAYER][SERVER] PROCESSANDO SPAWNS PENDENTES | count={_pendingPlayers.Count} | frame={Time.frameCount}");

        NetworkConnectionToClient[] pending =
            new NetworkConnectionToClient[_pendingPlayers.Count];

        _pendingPlayers.CopyTo(pending);
        _pendingPlayers.Clear();

        foreach (NetworkConnectionToClient connection in pending)
        {
            if (connection != null &&
                connection.isAuthenticated &&
                connection.isReady &&
                connection.identity == null)
            {
                SpawnPlayer(connection);
            }
        }
    }

    public int GetConnectedPlayerCount()
    {
        return GetConnectedPlayerCount(null);
    }

    private int GetConnectedPlayerCount(NetworkConnectionToClient excludedConnection)
    {
        if (!NetworkServer.active)
        {
            return 0;
        }

        int count = 0;

        foreach (NetworkConnectionToClient connection in NetworkServer.connections.Values)
        {
            if (connection == null || connection == excludedConnection)
            {
                continue;
            }

            if (connection.isAuthenticated)
            {
                count++;
            }
        }

        return count;
    }

    public void BroadcastLobbyPlayerCount()
    {
        BroadcastLobbyPlayerCount(null);
    }

    private void BroadcastLobbyPlayerCount(NetworkConnectionToClient excludedConnection)
    {
        if (!NetworkServer.active)
        {
            return;
        }

        int count = GetConnectedPlayerCount(excludedConnection);

        NetworkServer.SendToAll(new LobbyPlayerCountMessage
        {
            PlayerCount = count
        });
    }

    private void OnLobbyPlayerCountMessage(LobbyPlayerCountMessage message)
    {
        _lobbyService?.Value.HandlePlayerCount(message.PlayerCount);
    }

    private void OnLobbyStartGameMessage(LobbyStartGameMessage message)
    {
        // Nao descartar a mensagem caso o lobby ainda nao
        // tenha terminado o processo de conexao.
        if (_lobbyService == null || !_lobbyService.Value.IsConnected)
        {
            _clientStartGamePending = true;
            return;
        }

        _clientStartGamePending = false;

        _lobbyService.Value.HandleGameStarted();
    }

    public override void OnServerDisconnect(NetworkConnectionToClient connection)
    {
        if (connection == null)
        {
            return;
        }

        bool wasKicked = connection == _kickedConnection;

        if (wasKicked)
        {
            _kickedConnection = null;
        }

        bool clientDisconnected = !_suppressDisconnectMenu &&
                                  !wasKicked &&
                                  _serverGameplayReady &&
                                  _serverLobbyGameStarted &&
                                  connection != NetworkServer.localConnection;

        int disconnectedId = connection.connectionId;

        _pendingPlayers.Remove(connection);
        _networkInventoryService?.RemovePlayer(disconnectedId);

        LogService.LogTopic(
            "<color=#FF00FF>CLIENTE DESCONECTADO!</color> Connection ID: " + disconnectedId,
            LogTopicType.GameState
        );

        NetworkServer.SendToAll(new PlayerConnectionNotificationMessage
        {
            Message = $"Cliente {disconnectedId} desconectou da partida."
        });

        base.OnServerDisconnect(connection);

        BroadcastLobbyPlayerCount(connection);

        if (clientDisconnected)
        {
            GameplayDisconnected?.Invoke("O cliente se desconectou da partida.");
        }
    }

    private void OnPlayerConnectionNotificationMessage(PlayerConnectionNotificationMessage message)
    {
        if (message.Message == "Você foi expulso da partida pelo host.")
        {
            _suppressDisconnectMenu = true;
            GameplayDisconnected?.Invoke(message.Message);
            NetworkClient.Disconnect();
            return;
        }

        ConnectionNotificationUI notificationUI = FindFirstObjectByType<ConnectionNotificationUI>();

        if (notificationUI != null)
        {
            notificationUI.ShowNotification(message.Message);
        }
    }
}
