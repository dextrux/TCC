using System.Threading;
using UnityEngine;
using UnityEngine.Playables;

[RequireComponent(typeof(PlayableDirector))]
public class LevelPlayableDirector : MonoBehaviour, ILevelPlayable {
    [SerializeField] private string _id;
    [SerializeField] private PlayableDirector _director;

    public string Id => _id;

    private void Reset() {
        _director = GetComponent<PlayableDirector>();
        _director.playOnAwake = false;
    }

    public async Awaitable PlayAsync(CancellationToken token) {
        var tcs = new AwaitableCompletionSource();

        void OnStopped(PlayableDirector _) => tcs.TrySetResult();
        _director.stopped += OnStopped;

        using var registration = token.Register(() => {
            _director.Stop();
            tcs.TrySetCanceled();
        });

        try {
            _director.time = 0;
            _director.Play();
            await tcs.Awaitable;
        }
        finally {
            _director.stopped -= OnStopped;
        }
    }

    public void Stop() => _director.Stop();
}