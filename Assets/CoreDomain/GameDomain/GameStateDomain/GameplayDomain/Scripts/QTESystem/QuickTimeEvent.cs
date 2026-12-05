using System;
using System.Collections;
using System.Collections.Generic;
using Mirror;
using UnityEngine;
using Zenject;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.QTESystem
{
    public enum QTEType
    {
        Individual,
        Road
    }

    public class QuickTimeEvent : NetworkBehaviour
    {
        [Header("Configuração do QTE")]
        [SerializeField] private QTEType qteMode = QTEType.Individual;
        [SerializeField] private int sequenceLength = 5;
        [SerializeField] private float timePerKey = 1f;
        [SerializeField] private int minimumRoadParticipants = 2;
        [SerializeField] private float resultDisplayTime = 2.1f;

        [SyncVar(hook = nameof(OnAreaCompletedHook))]
        private bool areaCompleted;

        public bool IsAreaCompleted => areaCompleted;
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
            public float StartTime;
            public float Duration;

            public void Start(float duration)
            {
                Duration = Mathf.Max(0.01f, duration);
                StartTime = Time.time;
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

                float elapsed = Time.time - StartTime;
                float normalized = Mathf.Clamp01(1f - (elapsed / Duration));
                if (normalized <= 0f)
                    Running = false;

                return normalized;
            }
        }

        private readonly Dictionary<string, Dictionary<int, NetworkConnectionToClient>> playersInAreas =
            new Dictionary<string, Dictionary<int, NetworkConnectionToClient>>();
        private readonly Dictionary<int, PlayerProgress> participants =
            new Dictionary<int, PlayerProgress>();

        private bool serverQTEActive;
        private bool localQTEActive;
        private bool localRoadReady;
        private bool localInputEnabled;
        private string currentAreaId;
        private Coroutine refreshCoroutine;
        private LocalTimerModel _localTimer;

        public bool IsQTEActive => localQTEActive;
        public bool IsIndividualMode => qteMode == QTEType.Individual;
        public bool IsRoadMode => qteMode == QTEType.Road;
        public bool CanStartQTE => IsIndividualMode || localRoadReady;

        public event Action<string> QteSucceeded;
        public event Action<string> QteSucceededOnClients;
        public event Action<string, bool> QteFinished;

        private IInGameUIView _uiView;

        [Inject]
        public void Construct(IInGameUIView uiView)
        {
            _uiView = uiView;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            if (areaCompleted)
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
            if (isServer && serverQTEActive)
            {
                CheckPlayerDeadlines();
            }

            if (!isLocalPlayer && !isClient)
                return;

            TickLocalUI();

            if (!localQTEActive || !localInputEnabled)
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
            if (!localQTEActive || !_localTimer.Running)
                return;

            ResolveUIView();
            _uiView?.UpdateTimer(_localTimer.GetNormalizedRemaining());
        }

        public void RegisterPlayerInArea(string areaId)
        {
            if (!isClient || string.IsNullOrEmpty(areaId))
                return;

            currentAreaId = areaId;
            CmdRegisterPlayerInArea(areaId);
        }

        public void UnregisterPlayerFromArea(string areaId)
        {
            if (!isClient || string.IsNullOrEmpty(areaId))
                return;

            localRoadReady = false;
            CmdUnregisterPlayerFromArea(areaId);
        }

        public void StartQTE(string areaId)
        {
            if (!isClient || string.IsNullOrEmpty(areaId))
                return;

            CmdStartQTE(areaId);
        }

        private void ResolveUIView()
        {
            if (_uiView != null)
                return;

            _uiView = FindAnyObjectByType<InGameUIView>();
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
            if (sender == null || qteMode != QTEType.Road)
                return;

            if (!playersInAreas.ContainsKey(areaId))
                playersInAreas.Add(areaId, new Dictionary<int, NetworkConnectionToClient>());

            playersInAreas[areaId][sender.connectionId] = sender;
            UpdateAreaReadyState(areaId);
        }

        [Command(requiresAuthority = false)]
        private void CmdUnregisterPlayerFromArea(string areaId, NetworkConnectionToClient sender = null)
        {
            if (sender == null || !playersInAreas.ContainsKey(areaId))
                return;

            playersInAreas[areaId].Remove(sender.connectionId);

            if (serverQTEActive && participants.ContainsKey(sender.connectionId))
            {
                FinishServerQTE(false);
                return;
            }

            UpdateAreaReadyState(areaId);
        }

        [Command(requiresAuthority = false)]
        private void CmdStartQTE(string areaId, NetworkConnectionToClient sender = null)
        {
            if (sender == null || serverQTEActive)
                return;

            List<NetworkConnectionToClient> selectedPlayers = new List<NetworkConnectionToClient>();

            if (qteMode == QTEType.Individual)
            {
                selectedPlayers.Add(sender);
            }
            else
            {
                if (!playersInAreas.TryGetValue(areaId, out Dictionary<int, NetworkConnectionToClient> areaPlayers))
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

            StartServerQTE(areaId, selectedPlayers);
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
        private void StartServerQTE(string areaId, List<NetworkConnectionToClient> selectedPlayers)
        {
            if (selectedPlayers.Count == 0)
                return;

            serverQTEActive = true;
            currentAreaId = areaId;
            participants.Clear();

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

                participants[connection.connectionId] = progress;
                TargetStartQTE(connection, areaId);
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
                TargetHideQTE(progress.Connection);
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
            if (sender == null || !serverQTEActive)
                return;

            if (!participants.TryGetValue(sender.connectionId, out PlayerProgress progress))
                return;

            if (progress.Completed || progress.CurrentStep >= progress.Sequence.Count)
                return;

            string expectedKey = progress.Sequence[progress.CurrentStep].ToString();

            if (!string.Equals(pressedKey, expectedKey, StringComparison.OrdinalIgnoreCase))
            {
                FinishServerQTE(false);
                return;
            }

            progress.CurrentStep++;

            if (progress.CurrentStep >= progress.Sequence.Count)
            {
                progress.Completed = true;
                TargetHideQTE(progress.Connection);
                CheckAllPlayersCompleted();
                return;
            }

            SendNextPrompt(progress);
        }

        [Server]
        private void CheckPlayerDeadlines()
        {
            foreach (PlayerProgress progress in participants.Values)
            {
                if (progress.Completed)
                    continue;

                if (Time.time > progress.Deadline)
                {
                    FinishServerQTE(false);
                    return;
                }
            }
        }

        [Server]
        private void CheckAllPlayersCompleted()
        {
            foreach (PlayerProgress progress in participants.Values)
            {
                if (!progress.Completed)
                    return;
            }

            FinishServerQTE(true);
        }

        [Server]
        private void FinishServerQTE(bool success)
        {
            if (!serverQTEActive)
                return;

            serverQTEActive = false;

            foreach (PlayerProgress progress in participants.Values)
            {
                if (progress.Connection == null)
                    continue;

                TargetShowResult(progress.Connection, success ? "SUCESSO!" : "FALHA!");
            }

            if (success)
            {
                areaCompleted = true;

                foreach (PlayerProgress progress in participants.Values)
                {
                    if (progress.Connection != null)
                        TargetNotifySuccess(progress.Connection, currentAreaId);
                }

                RpcNotifyQteSucceededOnClients(currentAreaId);
            }

            foreach (PlayerProgress progress in participants.Values)
            {
                if (progress.Connection != null)
                    TargetNotifyFinished(progress.Connection, currentAreaId, success);
            }

            participants.Clear();

            if (refreshCoroutine != null)
                StopCoroutine(refreshCoroutine);

            if (qteMode == QTEType.Road && !areaCompleted)
                refreshCoroutine = StartCoroutine(RefreshAreaStateAfterResult(currentAreaId));
        }

        [Server]
        private IEnumerator RefreshAreaStateAfterResult(string areaId)
        {
            yield return new WaitForSeconds(resultDisplayTime);

            UpdateAreaReadyState(areaId);
            refreshCoroutine = null;
        }

        [Server]
        private void UpdateAreaReadyState(string areaId)
        {
            if (!playersInAreas.TryGetValue(areaId, out Dictionary<int, NetworkConnectionToClient> areaPlayers))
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
            localInputEnabled = false;
            _localTimer.Stop();
            CmdSubmitKey(key.ToString());
        }

        [TargetRpc]
        private void TargetResetInteraction(NetworkConnectionToClient target)
        {
            QteFinished?.Invoke(currentAreaId, false);
        }

        [TargetRpc]
        private void TargetStartQTE(NetworkConnectionToClient target, string areaId)
        {
            currentAreaId = areaId;
            localQTEActive = true;
            localInputEnabled = false;
            _localTimer.Stop();

            ResolveUIView();
            _uiView?.HideInteractionPrompt();
        }

        [TargetRpc]
        private void TargetShowPrompt(NetworkConnectionToClient target, string letter, float duration)
        {
            localQTEActive = true;
            localInputEnabled = true;
            _localTimer.Start(duration);

            ResolveUIView();
            if (_uiView != null)
            {
                _uiView.ShowLetter(letter);
                _uiView.UpdateTimer(1f);
            }
        }

        [TargetRpc]
        private void TargetHideQTE(NetworkConnectionToClient target)
        {
            localInputEnabled = false;
            _localTimer.Stop();

            ResolveUIView();
            _uiView?.HideQTE();
        }

        [TargetRpc]
        private void TargetShowResult(NetworkConnectionToClient target, string message)
        {
            localQTEActive = false;
            localInputEnabled = false;
            _localTimer.Stop();

            ResolveUIView();
            _uiView?.ShowResult(message);
        }

        [TargetRpc]
        private void TargetShowWaiting(NetworkConnectionToClient target)
        {
            localRoadReady = false;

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
            localRoadReady = true;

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
            QteFinished?.Invoke(areaId, success);
        }

        public override void OnStopServer()
        {
            base.OnStopServer();

            playersInAreas.Clear();
            participants.Clear();
            serverQTEActive = false;
            areaCompleted = false;
            _localTimer.Stop();

            if (refreshCoroutine != null)
            {
                StopCoroutine(refreshCoroutine);
                refreshCoroutine = null;
            }
        }
    }
}