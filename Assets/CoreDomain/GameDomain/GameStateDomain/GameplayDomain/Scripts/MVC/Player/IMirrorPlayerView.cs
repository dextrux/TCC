using UnityEngine;

public interface IMirrorPlayerView {
    bool IsLocalPlayer { get; }
    void ClientApplyMovementInput(Vector2 movementInput, float deltaTime);
    void ClientApplyCameraInput(Vector2 cameraInput);
}