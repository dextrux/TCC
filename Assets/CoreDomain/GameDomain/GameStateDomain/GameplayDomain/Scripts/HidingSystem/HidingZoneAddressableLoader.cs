using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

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
}