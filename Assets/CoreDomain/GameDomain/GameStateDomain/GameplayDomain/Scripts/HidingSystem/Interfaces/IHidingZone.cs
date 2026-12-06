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
}