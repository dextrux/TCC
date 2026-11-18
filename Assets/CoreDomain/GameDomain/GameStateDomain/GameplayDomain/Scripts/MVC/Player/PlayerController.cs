using CoreDomain.Scripts.Services.UpdateService;
using UnityEngine;

public class PlayerController : IPlayerController, IFixedUpdatable {
    private IMirrorPlayerView _playerView;
    private EOSMirrorNetworkManager _mirrorNetworkManager;
    private Vector2 _movementInput;

    public PlayerController(EOSMirrorNetworkManager mirrorNetworkManager) {
        _mirrorNetworkManager = mirrorNetworkManager;
        _movementInput = Vector2.zero;
    }

    public void BindPLayerView(IMirrorPlayerView playerView) {
        _playerView = playerView;
    }

    public void ReleasePLayerView(IMirrorPlayerView playerView) {
        _playerView = playerView;
    }

    public void SetMovementInput(Vector2 newInput) {
        _movementInput = newInput;
    }

    public void ManagedFixedUpdate() {
        if (_playerView == null) return;
        _playerView.ClientApplyMovementInput(_movementInput);
    }
}
