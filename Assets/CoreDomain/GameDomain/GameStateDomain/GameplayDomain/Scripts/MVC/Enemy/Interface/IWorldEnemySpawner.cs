using System;
using UnityEngine;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.MVC.Enemy.Interface
{
    public interface IWorldEnemySpawner : IDisposable
    {
        event Action<IEnemyController, Transform> PlayerKilled;
        // So o servidor/host cria inimigos
        void StartSpawning();
    }
}
