using System;
using UnityEngine;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.MVC.Enemy.Interface
{
    public interface IEnemyController
    {
        event Action<Transform> PlayerKilled;
        
        void Setup();
        void Dispose();
    }
}