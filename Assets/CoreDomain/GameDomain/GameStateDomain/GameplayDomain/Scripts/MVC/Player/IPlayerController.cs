using System;

public interface IPlayerController : IDisposable {
    void BindPLayerView(IMirrorPlayerView playerView);
    void ReleasePLayerView(IMirrorPlayerView playerView);
}