using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;

public class LevelPlayableSequence : MonoBehaviour {
    [SerializeField] private List<LevelPlayableDirector> _playables = new();

    public ILevelPlayable Get(string id) => _playables.FirstOrDefault(p => p.Id == id);

    public async Awaitable PlayAllAsync(CancellationToken token) {
        foreach (var playable in _playables) {
            token.ThrowIfCancellationRequested();
            await playable.PlayAsync(token);
        }
    }

    public async Awaitable PlayAsync(string id, CancellationToken token) {
        var playable = Get(id);
        if (playable == null) {
            Debug.LogWarning($"Playable '{id}' não encontrado.");
            return;
        }
        await playable.PlayAsync(token);
    }

    public void StopAll() {
        foreach (var p in _playables) p.Stop();
    }
}