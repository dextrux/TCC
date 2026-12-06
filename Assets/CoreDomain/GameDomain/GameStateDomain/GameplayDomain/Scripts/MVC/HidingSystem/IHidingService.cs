using System;
using System.Collections.Generic;
using CoreDomain.Scripts.Services.UpdateService;
using UnityEngine;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.HidingSystem.Services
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

    public class HidingService : IHidingService, IFixedUpdatable
    {
        private readonly IUpdateSubscriptionService _updateSubscriptionService;
        private readonly List<IHidingZone> _zones = new();
        private bool _isSetup;

        public HidingService(IUpdateSubscriptionService updateSubscriptionService)
        {
            _updateSubscriptionService = updateSubscriptionService;
        }

        public void Setup()
        {
            if (_isSetup) return;
            _isSetup = true;
            _updateSubscriptionService.RegisterFixedUpdatable(this);
        }

        public void RegisterZone(IHidingZone zone)
        {
            if (zone != null && !_zones.Contains(zone))
                _zones.Add(zone);
        }

        public void UnregisterZone(IHidingZone zone)
        {
            if (zone != null)
                _zones.Remove(zone);
        }

        public bool IsTargetUndetectable(Transform target, out IHidingZone activeZone)
        {
            activeZone = null;
            if (target == null) return false;

            for (var i = 0; i < _zones.Count; i++)
            {
                var zone = _zones[i];
                if (zone != null && zone.BlocksVision && zone.IsTargetUndetectable(target))
                {
                    activeZone = zone;
                    return true;
                }
            }

            return false;
        }

        public bool CanKillTarget(Transform target)
        {
            if (target == null) return false;

            for (var i = 0; i < _zones.Count; i++)
            {
                var zone = _zones[i];
                if (zone != null && zone.BlocksKillRange && zone.IsTargetUndetectable(target))
                    return false;
            }

            return true;
        }

        public void ManagedFixedUpdate()
        {
            if (!_isSetup || _zones.Count == 0) return;

            var deltaTime = Time.fixedDeltaTime;
            for (var i = 0; i < _zones.Count; i++)
                _zones[i]?.TickZone(deltaTime);
        }

        public void Dispose()
        {
            if (!_isSetup) return;
            _isSetup = false;
            _updateSubscriptionService.UnregisterFixedUpdatable(this);
            _zones.Clear();
        }
    }
}