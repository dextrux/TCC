using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Mirror;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.QTESystem
{
    public class QteTrigger : MonoBehaviour
    {
        [Header("Identificação")]
        [SerializeField, ReadOnly] private string areaId;

        [Header("Referência do QTE desta área")]
        [SerializeField] private QuickTimeEvent qteEvent;

        [Header("Configuração")]
        [SerializeField] private UnityEvent onSucess;
        [SerializeField] private bool runOnlyOnce = true;

        [Header("Temporizador de tentativa")]
        [SerializeField] private float resultDisplayTime = 2f;
        [SerializeField] private float retryPromptDelay = 1f;

        private QuickTimeEvent _event;

        private bool _completed;
        private bool _playerInside;
        private bool _interactionRequested;
        private bool _waitingToRetry;
        private bool _subscribed;
        private bool _registeredInArea;

        private readonly HashSet<Collider> _localPlayerColliders =
            new HashSet<Collider>();

        private Coroutine retryCoroutine;

        private void Awake()
        {
            ResolveEventReference();
        }

        private void Start()
        {
            TryFindQuickTimeEvent();
        }

        private void Update()
        {
            if (_event == null)
            {
                TryFindQuickTimeEvent();
                return;
            }

            if (!_playerInside)
                return;

            if (runOnlyOnce && (_completed || _event.IsAreaCompleted))
                return;

            if (_interactionRequested || _waitingToRetry)
                return;

            if (Input.GetKeyDown(KeyCode.F))
            {
                if (!_event.CanStartQTE)
                    return;

                _interactionRequested = true;
                _event.HideInteractionPrompt();
                _event.StartQTE(areaId);
            }
        }

        private QuickTimeEvent ResolveEventReference()
        {
            if (qteEvent != null)
                return qteEvent;

            QuickTimeEvent localEvent = GetComponent<QuickTimeEvent>();
            if (localEvent != null)
                return localEvent;

            localEvent = GetComponentInChildren<QuickTimeEvent>();
            if (localEvent != null)
                return localEvent;

            return FindAnyObjectByType<QuickTimeEvent>();
        }

        private void TryFindQuickTimeEvent()
        {
            if (_event != null)
                return;

            _event = ResolveEventReference();

            if (_event == null)
                return;

            if (!_subscribed)
            {
                _event.QteSucceededOnClients += OnQteSucceededOnAllClients;
                _event.QteFinished += OnQteFinished;
                _event.AreaCompletedChanged += OnAreaCompletedChanged;
                _subscribed = true;
            }

            if (_event.IsAreaCompleted)
            {
                InvokeSuccessOnce();
            }

            if (!_playerInside)
                return;

            if (_event.IsIndividualMode)
                ShowPromptIfAllowed();
            else
                RegisterPlayerInArea();
        }

        private void OnAreaCompletedChanged(bool completed)
        {
            if (completed)
            {
                InvokeSuccessOnce();
            }
        }

        private void InvokeSuccessOnce()
        {
            if (runOnlyOnce && _completed)
                return;

            _completed = true;
            onSucess?.Invoke();
        }

        private void ShowPromptIfAllowed()
        {
            if (_event == null ||
                _completed ||
                _event.IsAreaCompleted ||
                _interactionRequested ||
                _waitingToRetry)
                return;

            if (!_event.IsIndividualMode && !_event.CanStartQTE)
                return;

            _event.ShowInteractionPrompt();
        }

        private void RegisterPlayerInArea()
        {
            if (_registeredInArea)
                return;

            if (_event == null ||
                _event.IsIndividualMode ||
                !_event.isClient)
                return;

            _event.RegisterPlayerInArea(areaId);
            _registeredInArea = true;
        }

        private void UnregisterPlayerFromArea()
        {
            if (!_registeredInArea)
                return;

            if (_event != null && _event.isClient)
                _event.UnregisterPlayerFromArea(areaId);

            _registeredInArea = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            NetworkIdentity identity =
                other.GetComponentInParent<NetworkIdentity>();

            if (identity == null || !identity.isLocalPlayer)
                return;

            if (!_localPlayerColliders.Add(other))
                return;

            if (_localPlayerColliders.Count > 1)
                return;

            _playerInside = true;

            TryFindQuickTimeEvent();

            if (_event == null)
                return;

            if (_event.IsIndividualMode)
                ShowPromptIfAllowed();
            else
                RegisterPlayerInArea();
        }

        private void OnTriggerExit(Collider other)
        {
            if (!_localPlayerColliders.Remove(other))
                return;

            if (_localPlayerColliders.Count > 0)
                return;

            _playerInside = false;
            _interactionRequested = false;

            UnregisterPlayerFromArea();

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

            if (_playerInside)
                ShowPromptIfAllowed();
        }

        private IEnumerator ShowPromptAfterFailure()
        {
            yield return new WaitForSeconds(resultDisplayTime);
            yield return new WaitForSeconds(retryPromptDelay);

            _waitingToRetry = false;
            retryCoroutine = null;

            if (_playerInside)
                ShowPromptIfAllowed();
        }

        private void OnQteSucceededOnAllClients(string succeededAreaId)
        {
            if (string.IsNullOrEmpty(areaId) || succeededAreaId != areaId)
                return;

            InvokeSuccessOnce();
        }

        private void OnDisable()
        {
            UnregisterPlayerFromArea();

            _localPlayerColliders.Clear();
            _playerInside = false;
            _interactionRequested = false;

            if (_event != null)
                _event.HideInteractionPrompt();

            if (retryCoroutine != null)
            {
                StopCoroutine(retryCoroutine);
                retryCoroutine = null;
            }
        }

        private void OnDestroy()
        {
            if (_event == null || !_subscribed)
                return;

            _event.QteSucceededOnClients -= OnQteSucceededOnAllClients;
            _event.QteFinished -= OnQteFinished;
            _event.AreaCompletedChanged -= OnAreaCompletedChanged;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (string.IsNullOrEmpty(areaId))
            {
                areaId = Guid.NewGuid().ToString();
                UnityEditor.EditorUtility.SetDirty(this);
            }

            if (qteEvent == null)
            {
                QuickTimeEvent local = GetComponent<QuickTimeEvent>();
                if (local == null)
                    local = GetComponentInChildren<QuickTimeEvent>();

                if (local != null)
                {
                    qteEvent = local;
                    UnityEditor.EditorUtility.SetDirty(this);
                }
            }
        }

        [ContextMenu("Regenerar Area Id")]
        private void RegenerateAreaId()
        {
            areaId = Guid.NewGuid().ToString();
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}