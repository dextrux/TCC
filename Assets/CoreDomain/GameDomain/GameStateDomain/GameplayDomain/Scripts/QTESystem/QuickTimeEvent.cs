using System;
using System.Collections;
using System.Collections.Generic;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.MVC.InGameUI;
using Mirror;
using UnityEngine;
using Zenject;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.QTESystem
{
    public enum QteType
    {
        Individual,
        Road
    }

    public class QuickTimeEvent : NetworkBehaviour
    {
        [Header("Configuração do QTE")]
        [SerializeField] private QteType qteMode = QteType.Individual;
        [SerializeField] private int sequenceLength = 5;
        [SerializeField] private float timePerKey = 1f;
        [SerializeField] private int minimumRoadParticipants = 2;
        [SerializeField] private float resultDisplayTime = 2.1f;

        [SyncVar(hook = nameof(OnAreaCompletedHook))]
        private bool _areaCompleted;

        public bool IsAreaCompleted => _areaCompleted;
        public event Action<bool> AreaCompletedChanged;

        // Model interno do participante no servidor
        private class PlayerProgress
        {
            public NetworkConnectionToClient Connection;
            public List<KeyCode> Sequence = new List<KeyCode>();
            public int CurrentStep;
            public float Deadline;
            public bool Completed;
        }

        // Model interno do timer local na View/Cliente
        private struct LocalTimerModel
        {
            public bool Running;
            private float _startTime;
            private float _duration;

            public void Start(float duration)
            {
                _duration = Mathf.Max(0.01f, duration);
                _startTime = Time.time;
                Running = true;
            }

            public void Stop()
            {
                Running = false;
            }

            public float GetNormalizedRemaining()
            {
                if (!Running)
                    return 0f;

                float elapsed = Time.time - _startTime;
                float normalized = Mathf.Clamp01(1f - (elapsed / _duration));
                if (normalized <= 0f)
                    Running = false;

                return normalized;
            }
        }

        private readonly Dictionary<string, Dictionary<int, NetworkConnectionToClient>> _playersInAreas =
            new Dictionary<string, Dictionary<int, NetworkConnectionToClient>>();
        private readonly Dictionary<int, PlayerProgress> _participants =
            new Dictionary<int, PlayerProgress>();

        private bool _serverQteActive;
        private bool _localQteActive;
        private bool _localRoadReady;
        private bool _localInputEnabled;
        private bool _uiInputLockedByQte;
        private string _currentAreaId;
        private Coroutine _refreshCoroutine;
        private LocalTimerModel _localTimer;

        public bool IsQteActive => _localQteActive;
        public bool IsIndividualMode => qteMode == QteType.Individual;
        public bool IsRoadMode => qteMode == QteType.Road;
        public bool CanStartQte => IsIndividualMode || _localRoadReady;

        public event Action<string> QteSucceeded;
        public event Action<string> QteSucceededOnClients;
        public event Action<string, bool> QteFinished;

        private IInGameUIView _uiView;
        private IInputService _inputService;

        [Inject]
        public void Construct(IInGameUIView uiView, IInputService inputService)
        {
            _uiView = uiView;
            _inputService = inputService;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            if (_areaCompleted)
            {
                AreaCompletedChanged?.Invoke(true);
            }
        }

        private void OnAreaCompletedHook(bool oldValue, bool newValue)
        {
            if (newValue)
            {
                AreaCompletedChanged?.Invoke(true);
            }
        }

        private void Update()
        {
            if (isServer && _serverQteActive)
            {
                CheckPlayerDeadlines();
            }

            if (!isLocalPlayer && !isClient)
                return;

            TickLocalUI();

            if (!_localQteActive || !_localInputEnabled)
                return;

            if (Input.GetKeyDown(KeyCode.W))
                SubmitLocalKey(KeyCode.W);
            else if (Input.GetKeyDown(KeyCode.A))
                SubmitLocalKey(KeyCode.A);
            else if (Input.GetKeyDown(KeyCode.S))
                SubmitLocalKey(KeyCode.S);
            else if (Input.GetKeyDown(KeyCode.D))
                SubmitLocalKey(KeyCode.D);
        }

        public void TickLocalUI()
        {
            if (!_localQteActive || !_localTimer.Running)
                return;

            ResolveUIView();
            _uiView?.UpdateTimer(_localTimer.GetNormalizedRemaining());
        }

        public void RegisterPlayerInArea(string areaId)
        {
            if (!isClient || string.IsNullOrEmpty(areaId))
                return;

            _currentAreaId = areaId;
            CmdRegisterPlayerInArea(areaId);
        }

        public void UnregisterPlayerFromArea(string areaId)
        {
            if (!isClient || string.IsNullOrEmpty(areaId))
                return;

            _localRoadReady = false;
            RestorePlayerInputIfNeeded();
            CmdUnregisterPlayerFromArea(areaId);
        }

        public void StartQte(string areaId)
        {
            if (!isClient || string.IsNullOrEmpty(areaId))
                return;

            CmdStartQte(areaId);
        }

        private void EnterQteInputMode()
        {
            if (_uiInputLockedByQte || _inputService == null)
                return;

            _uiInputLockedByQte = true;
            _inputService.EnableUIInput();
        }

        private void RestorePlayerInputIfNeeded()
        {
            if (!_uiInputLockedByQte)
                return;

            _uiInputLockedByQte = false;
            _inputService?.EnablePlayerInput();
        }

        private void ResolveUIView()
        {
            if (_uiView != null)
                return;

            _uiView = FindAnyObjectByType<InGameUIView>(FindObjectsInactive.Exclude);
        }

        public void ShowInteractionPrompt()
        {
            ResolveUIView();
            _uiView?.ShowInteractionPrompt();
        }

        public void HideInteractionPrompt()
        {
            ResolveUIView();
            _uiView?.HideInteractionPrompt();
        }

        [Command(requiresAuthority = false)]
        private void CmdRegisterPlayerInArea(string areaId, NetworkConnectionToClient sender = null)
        {
            if (sender == null || qteMode != QteType.Road)
                return;

            if (!_playersInAreas.ContainsKey(areaId))
                _playersInAreas.Add(areaId, new Dictionary<int, NetworkConnectionToClient>());

            _playersInAreas[areaId][sender.connectionId] = sender;
            UpdateAreaReadyState(areaId);
        }

        [Command(requiresAuthority = false)]
        private void CmdUnregisterPlayerFromArea(string areaId, NetworkConnectionToClient sender = null)
        {
            if (sender == null || !_playersInAreas.ContainsKey(areaId))
                return;

            _playersInAreas[areaId].Remove(sender.connectionId);

            if (_serverQteActive && _participants.ContainsKey(sender.connectionId))
            {
                FinishServerQte(false);
                return;
            }

            UpdateAreaReadyState(areaId);
        }

        [Command(requiresAuthority = false)]
        private void CmdStartQte(string areaId, NetworkConnectionToClient sender = null)
        {
            if (sender == null || _serverQteActive)
                return;

            List<NetworkConnectionToClient> selectedPlayers = new List<NetworkConnectionToClient>();

            if (qteMode == QteType.Individual)
            {
                selectedPlayers.Add(sender);
            }
            else
            {
                if (!_playersInAreas.TryGetValue(areaId, out Dictionary<int, NetworkConnectionToClient> areaPlayers))
                {
                    TargetResetInteraction(sender);
                    return;
                }

                CleanupDisconnectedPlayers(areaPlayers);

                if (areaPlayers.Count < minimumRoadParticipants)
                {
                    TargetResetInteraction(sender);
                    UpdateAreaReadyState(areaId);
                    return;
                }

                if (!areaPlayers.ContainsKey(sender.connectionId))
                {
                    TargetResetInteraction(sender);
                    return;
                }

                selectedPlayers.AddRange(areaPlayers.Values);
            }

            StartServerQte(areaId, selectedPlayers);
        }

        [Server]
        private void CleanupDisconnectedPlayers(Dictionary<int, NetworkConnectionToClient> areaPlayers)
        {
            List<int> toRemove = new List<int>();
            foreach (KeyValuePair<int, NetworkConnectionToClient> kvp in areaPlayers)
            {
                if (kvp.Value == null || !kvp.Value.isReady)
                    toRemove.Add(kvp.Key);
            }

            foreach (int id in toRemove)
                areaPlayers.Remove(id);
        }

        [Server]
        private void StartServerQte(string areaId, List<NetworkConnectionToClient> selectedPlayers)
        {
            if (selectedPlayers.Count == 0)
                return;

            _serverQteActive = true;
            _currentAreaId = areaId;
            _participants.Clear();

            foreach (NetworkConnectionToClient connection in selectedPlayers)
            {
                if (connection == null)
                    continue;

                PlayerProgress progress = new PlayerProgress
                {
                    Connection = connection,
                    Deadline = Time.time + timePerKey
                };

                for (int i = 0; i < sequenceLength; i++)
                {
                    progress.Sequence.Add(GetRandomKey());
                }

                _participants[connection.connectionId] = progress;
                TargetStartQte(connection, areaId);
                SendNextPrompt(progress);
            }
        }

        [Server]
        private void SendNextPrompt(PlayerProgress progress)
        {
            if (progress == null || progress.Connection == null)
                return;

            if (progress.CurrentStep >= progress.Sequence.Count)
            {
                progress.Completed = true;
                TargetHideQte(progress.Connection);
                return;
            }

            progress.Deadline = Time.time + timePerKey;

            TargetShowPrompt(
                progress.Connection,
                progress.Sequence[progress.CurrentStep].ToString(),
                timePerKey
            );
        }

        [Command(requiresAuthority = false)]
        private void CmdSubmitKey(string pressedKey, NetworkConnectionToClient sender = null)
        {
            if (sender == null || !_serverQteActive)
                return;

            if (!_participants.TryGetValue(sender.connectionId, out PlayerProgress progress))
                return;

            if (progress.Completed || progress.CurrentStep >= progress.Sequence.Count)
                return;

            string expectedKey = progress.Sequence[progress.CurrentStep].ToString();

            if (!string.Equals(pressedKey, expectedKey, StringComparison.OrdinalIgnoreCase))
            {
                FinishServerQte(false);
                return;
            }

            progress.CurrentStep++;

            if (progress.CurrentStep >= progress.Sequence.Count)
            {
                progress.Completed = true;
                TargetHideQte(progress.Connection);
                CheckAllPlayersCompleted();
                return;
            }

            SendNextPrompt(progress);
        }

        [Server]
        private void CheckPlayerDeadlines()
        {
            foreach (PlayerProgress progress in _participants.Values)
            {
                if (progress.Completed)
                    continue;

                if (Time.time > progress.Deadline)
                {
                    FinishServerQte(false);
                    return;
                }
            }
        }

        [Server]
        private void CheckAllPlayersCompleted()
        {
            foreach (PlayerProgress progress in _participants.Values)
            {
                if (!progress.Completed)
                    return;
            }

            FinishServerQte(true);
        }

        [Server]
        private void FinishServerQte(bool success)
        {
            if (!_serverQteActive)
                return;

            _serverQteActive = false;

            foreach (PlayerProgress progress in _participants.Values)
            {
                if (progress.Connection == null)
                    continue;

                TargetShowResult(progress.Connection, success ? "SUCESSO!" : "FALHA!");
            }

            if (success)
            {
                _areaCompleted = true;

                foreach (PlayerProgress progress in _participants.Values)
                {
                    if (progress.Connection != null)
                        TargetNotifySuccess(progress.Connection, _currentAreaId);
                }

                RpcNotifyQteSucceededOnClients(_currentAreaId);
            }

            foreach (PlayerProgress progress in _participants.Values)
            {
                if (progress.Connection != null)
                    TargetNotifyFinished(progress.Connection, _currentAreaId, success);
            }

            _participants.Clear();

            if (_refreshCoroutine != null)
                StopCoroutine(_refreshCoroutine);

            if (qteMode == QteType.Road && !_areaCompleted)
                _refreshCoroutine = StartCoroutine(RefreshAreaStateAfterResult(_currentAreaId));
        }

        [Server]
        private IEnumerator RefreshAreaStateAfterResult(string areaId)
        {
            yield return new WaitForSeconds(resultDisplayTime);

            UpdateAreaReadyState(areaId);
            _refreshCoroutine = null;
        }

        [Server]
        private void UpdateAreaReadyState(string areaId)
        {
            if (!_playersInAreas.TryGetValue(areaId, out Dictionary<int, NetworkConnectionToClient> areaPlayers))
                return;

            CleanupDisconnectedPlayers(areaPlayers);

            List<NetworkConnectionToClient> connections = new List<NetworkConnectionToClient>(areaPlayers.Values);
            bool ready = connections.Count >= minimumRoadParticipants;

            foreach (NetworkConnectionToClient connection in connections)
            {
                if (connection == null)
                    continue;

                if (ready)
                    TargetShowReadyToStart(connection);
                else
                    TargetShowWaiting(connection);
            }
        }

        private KeyCode GetRandomKey()
        {
            KeyCode[] keys = { KeyCode.W, KeyCode.A, KeyCode.S, KeyCode.D };
            return keys[UnityEngine.Random.Range(0, keys.Length)];
        }

        private void SubmitLocalKey(KeyCode key)
        {
            _localInputEnabled = false;
            _localTimer.Stop();
            CmdSubmitKey(key.ToString());
        }

        [TargetRpc]
        private void TargetResetInteraction(NetworkConnectionToClient target)
        {
            RestorePlayerInputIfNeeded();
            QteFinished?.Invoke(_currentAreaId, false);
        }

        [TargetRpc]
        private void TargetStartQte(NetworkConnectionToClient target, string areaId)
        {
            _currentAreaId = areaId;
            _localQteActive = true;
            _localInputEnabled = false;
            _localTimer.Stop();

            EnterQteInputMode();
            ResolveUIView();
            _uiView?.HideInteractionPrompt();
        }

        [TargetRpc]
        private void TargetShowPrompt(NetworkConnectionToClient target, string letter, float duration)
        {
            _localQteActive = true;
            _localInputEnabled = true;
            _localTimer.Start(duration);

            ResolveUIView();
            if (_uiView != null)
            {
                _uiView.ShowLetter(letter);
                _uiView.UpdateTimer(1f);
            }
        }

        [TargetRpc]
        private void TargetHideQte(NetworkConnectionToClient target)
        {
            _localInputEnabled = false;
            _localTimer.Stop();

            ResolveUIView();
            _uiView?.HideQte();
        }

        [TargetRpc]
        private void TargetShowResult(NetworkConnectionToClient target, string message)
        {
            _localQteActive = false;
            _localInputEnabled = false;
            _localTimer.Stop();

            ResolveUIView();
            _uiView?.ShowResult(message);
        }

        [TargetRpc]
        private void TargetShowWaiting(NetworkConnectionToClient target)
        {
            _localRoadReady = false;

            ResolveUIView();
            if (_uiView != null)
            {
                _uiView.HideInteractionPrompt();
                _uiView.ShowWaiting();
            }
        }

        [TargetRpc]
        private void TargetShowReadyToStart(NetworkConnectionToClient target)
        {
            _localRoadReady = true;

            ResolveUIView();
            if (_uiView != null)
            {
                _uiView.ShowReadyToStart();
                _uiView.ShowInteractionPrompt();
            }
        }

        [TargetRpc]
        private void TargetNotifySuccess(NetworkConnectionToClient target, string areaId)
        {
            QteSucceeded?.Invoke(areaId);
        }

        [ClientRpc]
        private void RpcNotifyQteSucceededOnClients(string areaId)
        {
            QteSucceededOnClients?.Invoke(areaId);
        }

        [TargetRpc]
        private void TargetNotifyFinished(NetworkConnectionToClient target, string areaId, bool success)
        {
            RestorePlayerInputIfNeeded();
            QteFinished?.Invoke(areaId, success);
        }

        private void OnDisable()
        {
            RestorePlayerInputIfNeeded();
        }

        public override void OnStopServer()
        {
            base.OnStopServer();

            _playersInAreas.Clear();
            _participants.Clear();
            _serverQteActive = false;
            _areaCompleted = false;
            _localTimer.Stop();

            if (_refreshCoroutine != null)
            {
                StopCoroutine(_refreshCoroutine);
                _refreshCoroutine = null;
            }
        }
    }
}