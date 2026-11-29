
using CoreDomain.Scripts.Services.Logger.Base;
using CoreDomain.Scripts.Services.NetworkService;
using CoreDomain.Scripts.Services.NetworkServices;
using Mirror;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class EOSMirrorNetworkManager : NetworkManager
{
    private INetworkSoundService _networkSoundService;
    private INetworkInventoryService _networkInventoryService;
    private INetworkQuickTimeEventService _networkQuickTimeEventService;
    private LazyInject<EOSMirrorLobbyService> _lobbyService;
    private DiContainer _container;

    private bool _serverGameplayReady;
    private bool _serverLobbyGameStarted;
    private bool _clientGameplayReady;
    private bool _playerRequested;
    private bool _clientStartGamePending;

    private readonly HashSet<NetworkConnectionToClient> _pendingPlayers = new HashSet<NetworkConnectionToClient>();

    public override void Awake()
    {
        autoCreatePlayer = false;
        base.Awake();
    }

    [Inject]
    public void Construct(INetworkSoundService networkSoundService, INetworkInventoryService networkInventoryService, INetworkQuickTimeEventService networkQuickTimeEventService, LazyInject<EOSMirrorLobbyService> lobbyService, DiContainer container)
    {
        _networkSoundService = networkSoundService;
        _networkInventoryService = networkInventoryService;
        _networkQuickTimeEventService = networkQuickTimeEventService;
        _lobbyService = lobbyService;
        _container = container;
    }

    public override void OnStartServer()
    {
        base.OnStartServer();

        _serverGameplayReady = false;
        _serverLobbyGameStarted = false;
        _pendingPlayers.Clear();

        NetworkServer.RegisterHandler<PlayerCameraInputMessage>(OnPlayerCameraInputMessage);
        NetworkServer.RegisterHandler<PlayerMovementInputMessage>(OnPlayerMovementInputMessage);

        _networkQuickTimeEventService?.SetUp();

        _networkSoundService?.SetUp();
        _networkInventoryService?.SetUp();

        LogService.Log("Mirror server started.");
        Debug.Log($"[NETCODE][SERVER] SERVIDOR MIRROR INICIADO | active={NetworkServer.active} | transport={transport?.GetType().Name} | frame={Time.frameCount}");
    }

    public override void OnStopServer()
    {
        _serverGameplayReady = false;
        _serverLobbyGameStarted = false;
        _pendingPlayers.Clear();

        _networkSoundService?.StopServer();
        _networkInventoryService?.StopServer();

        _networkQuickTimeEventService?.StopServer();

        NetworkServer.UnregisterHandler<PlayerCameraInputMessage>();
        NetworkServer.UnregisterHandler<PlayerMovementInputMessage>();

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

        Debug.Log($"[NETCODE][CLIENT] CLIENTE MIRROR INICIADO | connected={NetworkClient.isConnected} | frame={Time.frameCount}");
    }

    public override void OnStopClient()
    {
        _clientGameplayReady = false;
        _playerRequested = false;
        _clientStartGamePending = false;

        NetworkClient.UnregisterHandler<LobbyPlayerCountMessage>();
        NetworkClient.UnregisterHandler<LobbyStartGameMessage>();

        _networkSoundService?.StopClient();
        _networkInventoryService?.StopClient();

        _networkQuickTimeEventService?.StopClient();

        _lobbyService?.Value.HandleMirrorDisconnected();

        base.OnStopClient();
    }

    /*public override void OnServerConnect(NetworkConnectionToClient connection)
    {
        base.OnServerConnect(connection);

        BroadcastLobbyPlayerCount();

        Z esteve aqui
    }
    */

    public override void OnServerConnect(NetworkConnectionToClient connection)
    {
        base.OnServerConnect(connection);

        /*LogService.LogTopic(
            "Jogador conectado. Connection ID: " + connection.connectionId,
            LogTopicType.GameState
        );*/

        LogService.LogTopic(
            "<color=#FF00FF>JOGADOR CONECTADO!</color> Connection ID: " + connection.connectionId,
            LogTopicType.GameState
        );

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
        /*LogService.LogTopic(
            "Cliente desconectado do servidor.",
            LogTopicType.GameState
        );*/

        LogService.LogTopic(
            "<color=#FF00FF>CLIENTE DESCONECTADO DO SERVIDOR!</color>",
            LogTopicType.GameState
        );

        _lobbyService?.Value.HandleMirrorDisconnected();

        base.OnClientDisconnect();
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

        if (_container == null)
        {
            LogService.LogError("[NM] DiContainer nao foi injetado.");
            return;
        }

        GameObject player = _container.InstantiatePrefab(playerPrefab, spawnPosition, spawnRotation, null);
        player.name = "NetworkPlayer_" + connection.connectionId;

        Debug.Log($"[NETCODE][PLAYER][SERVER] PREFAB INSTANCIADO E INJETADO | connectionId={connection.connectionId} | position={spawnPosition} | frame={Time.frameCount}");

        bool added = NetworkServer.AddPlayerForConnection(
            connection,
            player
        );

        if (!added)
        {
            LogService.LogError(
                $"[NM] Falha ao associar Player à conexão {connection.connectionId}");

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

        if (_container == null)
        {
            LogService.LogError("[NM] Container nulo ao criar Player no cliente.");
            return null;
        }

        Debug.Log($"[NETCODE][PLAYER][CLIENT] INICIALIZACAO INICIADA | netId={message.netId} | frame={Time.frameCount}");

        GameObject player = _container.InstantiatePrefab(playerPrefab, message.position, message.rotation, null);
        player.name = "NetworkPlayer_Client";

        Debug.Log($"[NETCODE][PLAYER][CLIENT] PREFAB INSTANCIADO E INJETADO | netId={message.netId} | frame={Time.frameCount}");

        LogService.Log("[NM] Player do cliente recebeu injecao Zenject.");

        return player;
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

    /*public override void OnServerDisconnect(NetworkConnectionToClient connection)
    {
        _pendingPlayers.Remove(connection);

        _networkInventoryService?.RemovePlayer(connection.connectionId);

        LogService.Log("Player disconnected. Connection ID: " + connection.connectionId);

        base.OnServerDisconnect(connection);

        BroadcastLobbyPlayerCount(connection);
    }
    */

    public override void OnServerDisconnect(NetworkConnectionToClient connection)
    {
        _pendingPlayers.Remove(connection);

        _networkInventoryService?.RemovePlayer(connection.connectionId);

        LogService.LogTopic(
            "<color=#FF00FF>JOGADOR DESCONECTADO!</color> Connection ID: " + connection.connectionId,
            LogTopicType.GameState
        );

        base.OnServerDisconnect(connection);

        BroadcastLobbyPlayerCount(connection);
    }

    private void OnPlayerCameraInputMessage(NetworkConnectionToClient connection, PlayerCameraInputMessage message)
    {
        if (connection.identity == null)
        {
            return;
        }

        MirrorPlayerCamera playerCamera = connection.identity.GetComponent<MirrorPlayerCamera>();

        if (playerCamera == null)
        {
            LogService.LogWarning("MirrorPlayerCamera was not found on the connected player.");
            return;
        }

        playerCamera.ServerApplyCameraInput(message.CameraInput);
    }

    private void OnPlayerMovementInputMessage(NetworkConnectionToClient connection, PlayerMovementInputMessage message)
    {
        if (connection.identity == null)
        {
            return;
        }

        MirrorPlayerCamera playerCamera = connection.identity.GetComponent<MirrorPlayerCamera>();

        if (playerCamera == null)
        {
            LogService.LogWarning("MirrorPlayerCamera was not found on the connected player.");
            return;
        }

        playerCamera.ServerApplyMovementInput(message.MovementInput);
    }
}
