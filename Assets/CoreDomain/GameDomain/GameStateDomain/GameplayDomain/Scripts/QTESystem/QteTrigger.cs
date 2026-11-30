using System;
using Mirror;
using UnityEngine;
using UnityEngine.Events;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.QTESystem
{
    public class QteTrigger : MonoBehaviour
    {
        [SerializeField, ReadOnly] private string areaId;
        
        [SerializeField] private UnityEvent onSucess;
        
        [SerializeField] private bool runOnAllClients;
        [SerializeField] private bool runOnlyOnce = true;
        
        private QuickTimeEvent _event;
        private bool _completed;
        
        private void Start()
        {
            _event = FindAnyObjectByType(typeof(QuickTimeEvent)) as QuickTimeEvent;

            if (_event == null) return;

            if (runOnAllClients) _event.QteSucceededOnClients += OnQteSucceeded;
            else _event.QteSucceeded += OnQteSucceeded;
        }

        private void OnDestroy()
        {
            if (_event == null) return;
            
            _event.QteSucceededOnClients -= OnQteSucceeded;
            _event.QteSucceeded -= OnQteSucceeded;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_event == null || (runOnlyOnce && _completed)) return;
            
            var identity = other.GetComponentInParent<NetworkIdentity>();
            if (identity == null || !identity.isLocalPlayer) return;
            
            _event.StartQTE(areaId);
        }

        private void OnQteSucceeded(string areaId)
        {
            if (string.IsNullOrEmpty(this.areaId) || areaId != this.areaId) return;
            
            _completed = true;
            onSucess?.Invoke();
        }
        
#if UNITY_EDITOR
        private void OnValidate()
        {
            if (!string.IsNullOrEmpty(areaId)) return;

            areaId = System.Guid.NewGuid().ToString();
            UnityEditor.EditorUtility.SetDirty(this);
        }

        [ContextMenu("Regenerar Area Id")]
        private void RegenerateAreaId()
        {
            areaId = System.Guid.NewGuid().ToString();
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}
