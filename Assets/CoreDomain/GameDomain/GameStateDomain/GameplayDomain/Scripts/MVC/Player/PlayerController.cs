using System;
using CoreDomain.Scripts.Services.UpdateService;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

public class PlayerController : IPlayerController, IFixedUpdatable {
    private readonly IInputService _inputService;
    private readonly EOSMirrorNetworkManager _mirrorNetworkManager;

    private readonly IDisposable _moveSubscription;
    private readonly IDisposable _lookSubscription;

    private IMirrorPlayerView _playerView;
    private Vector2 _movementInput;
    private Vector2 _lookInput;

    public PlayerController(
        IInputService inputService,
        EOSMirrorNetworkManager mirrorNetworkManager, IUpdateSubscriptionService updateSubscriptionService) {
        _inputService = inputService ?? throw new ArgumentNullException(nameof(inputService));
        _mirrorNetworkManager = mirrorNetworkManager;

        _moveSubscription = _inputService.Subscribe(_inputService.InputActions.Player.Move, OnMove);
        _lookSubscription = _inputService.Subscribe(_inputService.InputActions.Player.Look, OnLook);
        updateSubscriptionService.RegisterFixedUpdatable(this);
    }

    public void BindPLayerView(IMirrorPlayerView playerView) {
        _playerView = playerView;
    }

    public void ReleasePLayerView(IMirrorPlayerView playerView) {
        if (_playerView == playerView) {
            _playerView = null;
            _movementInput = Vector2.zero;
            _lookInput = Vector2.zero;
        }
    }

    private void OnMove(InputAction.CallbackContext context) {
        if (context.canceled) {
            _movementInput = Vector2.zero;
            return;
        }

        _movementInput = context.ReadValue<Vector2>();
    }

    private void OnLook(InputAction.CallbackContext context) {
        if (context.canceled) {
            _lookInput = Vector2.zero;
            return;
        }

        _lookInput = context.ReadValue<Vector2>();
    }

    public void ManagedFixedUpdate() {
        if (_playerView == null || !_playerView.IsLocalPlayer) return;

        _playerView.ClientApplyCameraInput(_lookInput);
        _playerView.ClientApplyMovementInput(_movementInput, Time.fixedDeltaTime);
        _lookInput = Vector2.zero;
    }

    public void Dispose() {
        _moveSubscription?.Dispose();
        _lookSubscription?.Dispose();
    }
}