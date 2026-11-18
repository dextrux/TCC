using UnityEngine;

public interface IPlayerController {
    public void BindPLayerView(IMirrorPlayerView playerView);
    public void ReleasePLayerView(IMirrorPlayerView playerView);
    public void SetMovementInput(Vector2 newInput);
}