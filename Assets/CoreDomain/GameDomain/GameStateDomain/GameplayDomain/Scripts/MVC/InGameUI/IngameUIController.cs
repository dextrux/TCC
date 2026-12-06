using CoreDomain.GameDomain.Scripts.States.LobbyState;
using CoreDomain.Scripts.Services.StateMachineService;
using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class IngameUIController : IInGameUIController {
    public IInGameUIView _inGameUIView;
    private readonly LobbyState.Factory _lobbyStateFactory;
    private readonly IStateMachineService _stateMachineService;
    private readonly IInputService _inputService;

    public IngameUIController(IInGameUIView inGameUIView, LobbyState.Factory lobbyStateFactory, IStateMachineService stateMachineService, IInputService inputService) {
        _inGameUIView = inGameUIView;
        _lobbyStateFactory = lobbyStateFactory;
        _stateMachineService = stateMachineService;
        _inputService = inputService;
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
        Debug.LogError("KickPlayerClick");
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

    public void SetItem1(bool hasItem) {
        _inGameUIView.SetImageItem1(hasItem);
    }

    public void SetItem2(bool hasItem) {
        _inGameUIView.SetImageItem2(hasItem);
    }

    public void SetItem3(bool hasItem) {
        _inGameUIView.SetImageItem3(hasItem);
    }

    public void UpdateCoffeUI(int newQuantity) {
        _inGameUIView.UpdateCoffeText(newQuantity);
    }

    public void UpdateFishUI(int newQuantity) {
        _inGameUIView.UpdateFishText(newQuantity);
    }

    public void UpdateGourdUI(int newQuantity) {
        _inGameUIView.UpdateGourdText(newQuantity);
    }

    public void UpdateMintyUI(int newQuantity) {
        _inGameUIView.UpdateMintyText(newQuantity);
    }

    public void UpdateNoiseUI(int newQuantity) {
        _inGameUIView.UpdateNoiseText(newQuantity);
    }

    public void UpdateSanityUI(int newQuantity) {
        _inGameUIView.UpdateSanityText(newQuantity);
    }
}
