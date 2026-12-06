using System;
using System.Collections.Generic;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.HidingSystem.Interfaces;
using Zenject;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.HidingSystem
{
    public class HidingSystemEntryPoint : IInitializable, IDisposable
    {
        private readonly IHidingService _hidingService;
        private readonly HidingZoneAddressableLoader _addressableLoader;

        public HidingSystemEntryPoint(IHidingService hidingService, HidingZoneAddressableLoader addressableLoader)
        {
            _hidingService = hidingService;
            _addressableLoader = addressableLoader;
        }

        public void Initialize()
        {
            _hidingService.Setup();

            HidingZoneRegistry.Registered += _hidingService.RegisterZone;
            HidingZoneRegistry.Unregistered += _hidingService.UnregisterZone;

            foreach (var zone in new List<IHidingZone>(HidingZoneRegistry.All))
                _hidingService.RegisterZone(zone);
        }

        public void Dispose()
        {
            HidingZoneRegistry.Registered -= _hidingService.RegisterZone;
            HidingZoneRegistry.Unregistered -= _hidingService.UnregisterZone;

            _hidingService.Dispose();
            _addressableLoader.ReleaseAll();
        }
    }
}