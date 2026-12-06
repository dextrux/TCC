using System.Threading;
using UnityEngine;

public interface ILevelPlayable {
    string Id { get; }
    Awaitable PlayAsync(CancellationToken token);
    void Stop();
}