using System;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.MVC.InGameUI;
using CoreDomain.GameDomain.Scripts.States.LobbyState;
using CoreDomain.Scripts.Services.StateMachineService;
using UnityEngine;
using UnityEngine.InputSystem;

public class IngameUIController : IInGameUIController, IDisposable
{
    public IInGameUIView _inGameUIView;
    private readonly LobbyState.Factory _lobbyStateFactory;
    private readonly IStateMachineService _stateMachineService;
    private readonly IInputService _inputService;
    private readonly EOSMirrorNetworkManager _networkManager;
    private readonly IGameplayController _gameplayController;

    private bool _disconnectMenuOpen;
    private bool _returningToMenu;

    public IngameUIController(IInGameUIView inGameUIView, LobbyState.Factory lobbyStateFactory, IStateMachineService stateMachineService, IInputService inputService, EOSMirrorNetworkManager networkManager,
        IGameplayController gameplayController) {
        _inGameUIView = inGameUIView;
        _lobbyStateFactory = lobbyStateFactory;
        _stateMachineService = stateMachineService;
        _inputService = inputService;
        _networkManager = networkManager;
        _gameplayController = gameplayController;
        _inputService = inputService;
        _stateMachineService = stateMachineService;

        _networkManager.GameplayDisconnected += OnGameplayDisconnected;

        _inGameUIView.SetUp(OnUnpauseClick, OnConfigClick, OnKickPlayerClick, OnHelpClick, OnBackToMenuClick, OnExitClick);
        _inputService.Subscribe(_inputService.InputActions.Player.Pause, OnPausePress);
    }

    private void OnPausePress(InputAction.CallbackContext context) {
        if (context.started) {
            _inputService.EnableUIInput();
            _inGameUIView.ShowPauseMenu();
        }
    }

    private void OnUnpauseClick() {
        _inputService.EnablePlayerInput();
        _inGameUIView.HidePauseMenu();
        Debug.LogError("UnPauseClick");

    }

    private void OnConfigClick() {
        Debug.LogError("ConfigClick");

    }

    private void OnKickPlayerClick() {
        if (!Mirror.NetworkServer.activeHost) {
            return;
        }

        _networkManager.KickPlayer();
    }

    private void OnHelpClick() {
        Debug.LogError("HelpClick");

    }

    private void OnBackToMenuClick() {
        Debug.LogError("BackToMenuClick");
        LobbyInitiatorEnterData enterData = new LobbyInitiatorEnterData();

        _stateMachineService.SwitchState(_lobbyStateFactory.Create(enterData));
    }

    private void OnExitClick() {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
    }

    private void OnGameplayDisconnected(string message)
    {
        if (_disconnectMenuOpen ||
            _returningToMenu ||
            _stateMachineService.CurrentState()?.GameStateType != GameStateType.GamePlay)
        {
            return;
        }

        _inputService.EnableUIInput();

        if (!_inGameUIView.ShowDisconnectMenu(message, ReturnToMenu))
        {
            _inputService.EnablePlayerInput();
            return;
        }

        _disconnectMenuOpen = true;
        _gameplayController.PauseGame();

        Debug.Log("[NETCODE][DISCONNECT] Partida pausada.");
    }

    private void ReturnToMenu()
    {
        if (!_disconnectMenuOpen || _returningToMenu)
        {
            return;
        }

        try
        {
            _returningToMenu = true;

            _networkManager.SuppressDisconnectMenu();

            _gameplayController.UnpauseGame();
            Time.timeScale = 1f;

            _inputService.EnableUIInput();

            Debug.Log(
                $"[NETCODE][DISCONNECT] Tempo restaurado: {Time.timeScale}"
            );

            _inGameUIView.HideDisconnectMenu();

            Debug.Log("[NETCODE][DISCONNECT] Iniciando retorno ao LobbyState.");

            _stateMachineService.SwitchState(
                _lobbyStateFactory.Create(new LobbyInitiatorEnterData())
            );
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);

            _returningToMenu = false;
            _disconnectMenuOpen = true;

            _gameplayController.PauseGame();
            _inputService.EnableUIInput();

            _inGameUIView.ShowDisconnectMenu(
                "Não foi possível iniciar o retorno ao menu.",
                ReturnToMenu
            );
        }
    }

    public void Dispose()
    {
        _networkManager.GameplayDisconnected -= OnGameplayDisconnected;

        if (_disconnectMenuOpen)
        {
            _gameplayController.UnpauseGame();
            Time.timeScale = 1f;
        }
    }

    public void SetItem1(bool hasItem)
    {
        _inGameUIView.SetImageItem1(hasItem);
    }

    public void SetItem2(bool hasItem)
    {
        _inGameUIView.SetImageItem2(hasItem);
    }

    public void SetItem3(bool hasItem)
    {
        _inGameUIView.SetImageItem3(hasItem);
    }

    public void UpdateCoffeUI(int newQuantity)
    {
        _inGameUIView.UpdateCoffeText(newQuantity);
    }

    public void UpdateFishUI(int newQuantity)
    {
        _inGameUIView.UpdateFishText(newQuantity);
    }

    public void UpdateGourdUI(int newQuantity)
    {
        _inGameUIView.UpdateGourdText(newQuantity);
    }

    public void UpdateMintyUI(int newQuantity)
    {
        _inGameUIView.UpdateMintyText(newQuantity);
    }

    public void UpdateNoiseUI(int newQuantity)
    {
        _inGameUIView.UpdateNoiseText(newQuantity);
    }

    public void UpdateSanityUI(int newQuantity)
    {
        _inGameUIView.UpdateSanityText(newQuantity);
    }
}
