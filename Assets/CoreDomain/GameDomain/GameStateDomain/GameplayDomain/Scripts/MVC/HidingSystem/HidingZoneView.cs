using System;
using System.Collections.Generic;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.HidingSystem.ScriptableObjects;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.HidingSystem.Services;
using UnityEngine;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.HidingSystem.Views
{
    public static class HidingZoneRegistry
    {
        private static readonly List<IHidingZone> Zones = new();

        public static IReadOnlyList<IHidingZone> All => Zones;
        public static event Action<IHidingZone> Registered;
        public static event Action<IHidingZone> Unregistered;

        public static void Register(IHidingZone zone)
        {
            if (zone == null || Zones.Contains(zone)) return;
            Zones.Add(zone);
            Registered?.Invoke(zone);
        }

        public static void Unregister(IHidingZone zone)
        {
            if (zone == null || !Zones.Remove(zone)) return;
            Unregistered?.Invoke(zone);
        }
    }

    [RequireComponent(typeof(Collider))]
    public class HidingZoneView : MonoBehaviour, IHidingZone
    {
        [SerializeField] private string zoneId;
        [SerializeField] private HidingZoneConfigurationSo configuration;
        [SerializeField] private LayerMask targetMask;

        private sealed class OccupantState
        {
            public Transform Root;
            public Rigidbody Rigidbody;
            public Vector3 LastPosition;
            public float TimeInside;
        }

        private readonly Dictionary<Transform, OccupantState> _occupants = new();
        private readonly List<Transform> _tempKeys = new();

        public string ZoneId => string.IsNullOrWhiteSpace(zoneId) ? name : zoneId;
        public bool BlocksVision => configuration != null && configuration.BlocksVision;
        public bool BlocksKillRange => configuration != null && configuration.BlocksKillRange;

        private void Awake()
        {
            var col = GetComponent<Collider>();
            col.isTrigger = true;
        }

        private void OnEnable() => HidingZoneRegistry.Register(this);

        private void OnDisable()
        {
            HidingZoneRegistry.Unregister(this);
            _occupants.Clear();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (((1 << other.gameObject.layer) & targetMask) == 0) return;

            var root = other.transform;
            if (_occupants.ContainsKey(root)) return;

            _occupants[root] = new OccupantState
            {
                Root = root,
                Rigidbody = other.attachedRigidbody,
                LastPosition = root.position,
                TimeInside = 0f
            };
        }

        private void OnTriggerExit(Collider other)
        {
            _occupants.Remove(other.transform);
        }

        public void TickZone(float deltaTime)
        {
            if (_occupants.Count == 0) return;

            _tempKeys.Clear();
            _tempKeys.AddRange(_occupants.Keys);

            for (var i = 0; i < _tempKeys.Count; i++)
            {
                var key = _tempKeys[i];
                if (key == null)
                {
                    _occupants.Remove(key);
                    continue;
                }

                var state = _occupants[key];
                state.TimeInside += deltaTime;
                state.LastPosition = key.position;
            }
        }

        public bool IsTargetUndetectable(Transform target)
        {
            if (configuration == null || target == null) return false;
            if (!_occupants.TryGetValue(target, out var state)) return false;

            if (configuration.MaxHideDuration > 0f && state.TimeInside > configuration.MaxHideDuration)
                return false;

            if (configuration.RequiresLowSpeed)
            {
                var speed = state.Rigidbody != null
                    ? state.Rigidbody.linearVelocity.magnitude
                    : (target.position - state.LastPosition).magnitude / Mathf.Max(0.0001f, Time.fixedDeltaTime);

                if (speed > configuration.MaxAllowedSpeed)
                    return false;
            }

            return true;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            var col = GetComponent<Collider>();
            if (col == null) return;

            Gizmos.color = new Color(0.1f, 0.85f, 0.45f, 0.25f);
            Gizmos.matrix = transform.localToWorldMatrix;

            if (col is BoxCollider box)
                Gizmos.DrawCube(box.center, box.size);
            else if (col is SphereCollider sphere)
                Gizmos.DrawSphere(sphere.center, sphere.radius);
        }
#endif
    }
}