using CoreDomain.GameDomain.Scripts.States.GamePlayState;
using CoreDomain.Scripts.Services.NetworkServices;
using CoreDomain.Scripts.Services.StateMachineService;
using UnityEngine;

public class LobbyController : ILobbyController {
    private readonly LobbyView _lobbyView;
    private readonly IStateMachineService _stateMachineService;
    private readonly GamePlayState.Factory _gamePlayStateFactory;
    private readonly INetworkLobbyService _networkLobbyService;

    private bool _transitioning;

    public LobbyController(LobbyView lobbyView, Transform viewParent, IStateMachineService stateMachineService,
        GamePlayState.Factory gamePlayStateFactory, INetworkLobbyService networkLobbyService) {
        _stateMachineService = stateMachineService;
        _gamePlayStateFactory = gamePlayStateFactory;
        _networkLobbyService = networkLobbyService;

        _lobbyView = GameObject.Instantiate(lobbyView, viewParent);

        _lobbyView.SetUp(LoadZooScene, CreateLobby, JoinLobby, StartGame, LeaveLobby, CreateLocalHost, JoinLocalHost, OnPlayClick, OnConfigClick, OnHelpClick, OnCreditClick, OnExitClick);

        _networkLobbyService.LobbyChanged += RefreshLobbyView;
        _networkLobbyService.GameStarted += HandleGameStarted;

        OnPlayClick();
        RefreshLobbyView();
    }

    private void SetAllPanelOff() {
        _lobbyView.ConfigPanel.SetActive(false);
        _lobbyView.CreditPanel.SetActive(false);
        _lobbyView.HelpPanel.SetActive(false);
        _lobbyView.LobbyPanel.SetActive(false);
        _lobbyView.PlayMenuPanel.SetActive(false);
    }

    private void OnPlayClick() {
        SetAllPanelOff();
        RefreshLobbyView();
        _lobbyView.SetLobbyPanelVisible(false);
        _lobbyView.PlayMenuPanel.SetActive(true);
    }

    private void OnConfigClick() {
        SetAllPanelOff();
        _lobbyView.ConfigPanel.SetActive(true);
    }

    private void OnHelpClick() {
        SetAllPanelOff();
        _lobbyView.HelpPanel.SetActive(true);
    }

    private void OnCreditClick() {
        SetAllPanelOff();
        _lobbyView.CreditPanel.SetActive(true);
    }

    private void OnExitClick() {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
    }

    private void LoadZooScene() {
        if (_transitioning || _networkLobbyService.IsBusy || _networkLobbyService.IsConnected) {
            return;
        }

        SwitchToGameplay("ZooScene", NetworkSessionMode.Offline, string.Empty);
    }

    private void CreateLobby() {
        if (_transitioning) {
            return;
        }

        _networkLobbyService.CreateLobby();
    }

    private void JoinLobby(string code) {
        if (_transitioning) {
            return;
        }

        _networkLobbyService.JoinLobby(code);
    }

    private void CreateLocalHost() {
        if (_transitioning) {
            return;
        }

        _networkLobbyService.CreateLocalHost();
    }

    private void JoinLocalHost(string address) {
        if (_transitioning) {
            return;
        }

        _networkLobbyService.JoinLocalHost(address);
    }

    private void StartGame() {
        if (_transitioning) {
            return;
        }

        _networkLobbyService.StartGame();
    }

    private void LeaveLobby() {
        if (_transitioning) {
            return;
        }

        _networkLobbyService.LeaveLobby();
    }

    private void HandleGameStarted() {
        if (_transitioning) {
            return;
        }

        NetworkSessionMode mode = _networkLobbyService.IsHost ? NetworkSessionMode.Host : NetworkSessionMode.Client;

        SwitchToGameplay("Level2Scene", mode, _networkLobbyService.HostProductUserId);
    }

    private void RefreshLobbyView() {
        if (_lobbyView == null) {
            return;
        }

        _lobbyView.Refresh(_networkLobbyService.IsBusy, _networkLobbyService.IsConnected, _networkLobbyService.IsHost, _networkLobbyService.ConnectedPlayers, _networkLobbyService.MaxPlayers, _networkLobbyService.LobbyCode, _networkLobbyService.Status, _networkLobbyService.IsLocalSession);
    }

    private void SwitchToGameplay(string sceneToLoad, NetworkSessionMode sessionMode, string hostProductUserId) {
        if (_transitioning) {
            return;
        }

        _transitioning = true;

        _lobbyView.gameObject.SetActive(false);

        GamePlayInitatorEnterData enterData = new GamePlayInitatorEnterData(sceneToLoad, sessionMode, hostProductUserId);

        _stateMachineService.SwitchState(_gamePlayStateFactory.Create(enterData));
    }

    public void Dispose() {
        _networkLobbyService.LobbyChanged -= RefreshLobbyView;
        _networkLobbyService.GameStarted -= HandleGameStarted;

        if (_lobbyView != null) {
            GameObject.Destroy(_lobbyView.gameObject);
        }
    }
}
