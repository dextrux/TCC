
using System.Collections;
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

        [Header("Temporizador de tentativa")]
        [SerializeField] private float resultDisplayTime = 2f;
        [SerializeField] private float retryPromptDelay = 1f;

        private QuickTimeEvent _event;

        private bool _completed;
        private bool _playerInside;
        private bool _interactionRequested;
        private bool _waitingToRetry;

        private Coroutine retryCoroutine;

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
                _event.QteSucceededOnClients += OnQteSucceeded;
            else
                _event.QteSucceeded += OnQteSucceeded;

            _event.QteFinished += OnQteFinished;
        }

        private void Update()
        {
            if (_event == null || !_playerInside)
                return;

            if (runOnlyOnce && _completed)
                return;

            if (_interactionRequested || _waitingToRetry)
                return;

            // O jogador precisa apertar F para iniciar o QTE.
            if (Input.GetKeyDown(KeyCode.F))
            {
                _interactionRequested = true;

                _event.HideInteractionPrompt();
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

            if (!_completed &&
                !_interactionRequested &&
                !_waitingToRetry &&
                _event != null)
            {
                _event.ShowInteractionPrompt();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            NetworkIdentity identity =
                other.GetComponentInParent<NetworkIdentity>();

            if (identity == null || !identity.isLocalPlayer)
                return;

            _playerInside = false;

            if (_event != null)
                _event.HideInteractionPrompt();
        }

        private void OnQteFinished(string finishedAreaId, bool success)
        {
            if (finishedAreaId != areaId)
                return;

            _interactionRequested = false;

            if (success && runOnlyOnce)
                _completed = true;

          
            if (!success)
            {
                _waitingToRetry = true;

                if (retryCoroutine != null)
                    StopCoroutine(retryCoroutine);

                retryCoroutine = StartCoroutine(ShowPromptAfterFailure());

                return;
            }

            if (_playerInside && !_completed && _event != null)
                _event.ShowInteractionPrompt();
        }

        private IEnumerator ShowPromptAfterFailure()
        {
            
            yield return new WaitForSeconds(resultDisplayTime);

            
            yield return new WaitForSeconds(retryPromptDelay);

            _waitingToRetry = false;
            retryCoroutine = null;

           
            if (_playerInside && !_completed && _event != null)
                _event.ShowInteractionPrompt();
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
            if (retryCoroutine != null)
                StopCoroutine(retryCoroutine);

            if (_event == null)
                return;

            _event.QteSucceeded -= OnQteSucceeded;
            _event.QteSucceededOnClients -= OnQteSucceeded;
            _event.QteFinished -= OnQteFinished;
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
