using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.HidingSystem.Services;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.HidingSystem.Views;
using Zenject;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.HidingSystem
{
    public class HidingZoneAddressableLoader
    {
        private readonly List<AsyncOperationHandle<GameObject>> _handles = new();

        public async Task<GameObject> InstantiateAsync(string addressKey, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            if (string.IsNullOrWhiteSpace(addressKey)) return null;

            var handle = Addressables.InstantiateAsync(addressKey, position, rotation, parent);
            var instance = await handle.Task;

            if (handle.Status != AsyncOperationStatus.Succeeded)
            {
                Addressables.Release(handle);
                return null;
            }

            _handles.Add(handle);
            return instance;
        }

        public void ReleaseAll()
        {
            for (var i = 0; i < _handles.Count; i++)
            {
                if (_handles[i].IsValid())
                    Addressables.Release(_handles[i]);
            }
            _handles.Clear();
        }
    }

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