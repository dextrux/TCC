using System;
using UnityEngine;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.HidingSystem.Interfaces
{
    public interface IHidingService : IDisposable
    {
        void Setup();
        void RegisterZone(IHidingZone zone);
        void UnregisterZone(IHidingZone zone);
        bool IsTargetUndetectable(Transform target, out IHidingZone activeZone);
        bool CanKillTarget(Transform target);
    }
}