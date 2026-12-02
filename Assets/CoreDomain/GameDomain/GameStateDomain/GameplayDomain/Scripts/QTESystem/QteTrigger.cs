
using UnityEngine;
using UnityEngine.Events;
using Mirror;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.QTESystem
{
    public class QteTrigger : MonoBehaviour
    {
        [Header("Identificação")]
        [SerializeField, ReadOnly] private string areaId;

        [Header("Configuração")]
        [SerializeField] private UnityEvent onSucess;
        [SerializeField] private bool runOnAllClients;
        [SerializeField] private bool runOnlyOnce = true;

        private QuickTimeEvent _event;

        private bool _completed;
        private bool _playerInside;

        private void Start()
        {
            _event = FindAnyObjectByType<QuickTimeEvent>();

            if (_event == null)
            {
                Debug.LogWarning(
                    "[QTE Trigger] QuickTimeEvent não encontrado na cena."
                );

                return;
            }

            if (runOnAllClients)
            {
                _event.QteSucceededOnClients += OnQteSucceeded;
            }
            else
            {
                _event.QteSucceeded += OnQteSucceeded;
            }
        }

        private void Update()
        {
            if (_event == null || !_playerInside)
                return;

            if (runOnlyOnce && _completed)
                return;

            if (Input.GetKeyDown(KeyCode.E))
            {
                _event.StartQTE(areaId);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            NetworkIdentity identity =
                other.GetComponentInParent<NetworkIdentity>();

            if (identity == null || !identity.isLocalPlayer)
                return;

            _playerInside = true;
        }

        private void OnTriggerExit(Collider other)
        {
            NetworkIdentity identity =
                other.GetComponentInParent<NetworkIdentity>();

            if (identity == null || !identity.isLocalPlayer)
                return;

            _playerInside = false;
        }

        private void OnQteSucceeded(string succeededAreaId)
        {
            if (string.IsNullOrEmpty(areaId))
                return;

            if (succeededAreaId != areaId)
                return;

            if (_completed)
                return;

            _completed = true;

            Debug.Log($"[QTE Trigger] Área concluída: {areaId}");

            onSucess?.Invoke();
        }

        private void OnDestroy()
        {
            if (_event == null)
                return;

            _event.QteSucceeded -= OnQteSucceeded;
            _event.QteSucceededOnClients -= OnQteSucceeded;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (!string.IsNullOrEmpty(areaId))
                return;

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
