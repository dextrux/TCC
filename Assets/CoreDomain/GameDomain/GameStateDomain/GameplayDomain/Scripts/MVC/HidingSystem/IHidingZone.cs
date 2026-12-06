using System;
using System.Collections.Generic;
using CoreDomain.Scripts.Services.UpdateService;
using UnityEngine;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.HidingSystem.Interfaces
{
    public interface IHidingZone
    {
        string ZoneId { get; }
        bool BlocksVision { get; }
        bool BlocksKillRange { get; }
        bool IsTargetUndetectable(Transform target);
        void TickZone(float deltaTime);
    }

    public interface IHidingService : IDisposable
    {
        void Setup();
        void RegisterZone(IHidingZone zone);
        void UnregisterZone(IHidingZone zone);
        bool IsTargetUndetectable(Transform target, out IHidingZone activeZone);
        bool CanKillTarget(Transform target);
    }
}