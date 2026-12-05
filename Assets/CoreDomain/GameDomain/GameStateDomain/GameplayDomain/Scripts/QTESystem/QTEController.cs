
using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.QTESystem.Models;
using CoreDomain.Scripts.Services.UpdateService;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.QTESystem.Services
{
    public class QTEController : IFixedUpdatable, IDisposable
    {
        private readonly IUpdateSubscriptionService _updateService;
        private readonly Dictionary<int, QTEPlayerModel> _participants =
            new Dictionary<int, QTEPlayerModel>();

        private readonly Action<NetworkConnectionToClient, string, float> _showPrompt;
        private readonly Action<NetworkConnectionToClient> _hideQTE;
        private readonly Action<NetworkConnectionToClient, string> _showResult;
        private readonly Action<string, bool> _finishEvent;
        private readonly Func<KeyCode> _getRandomKey;

        private float _timePerKey;
        private int _sequenceLength;
        private bool _isActive;
        private bool _isDisposed;

        public bool IsActive => _isActive;

        public QTEController(
            IUpdateSubscriptionService updateService,
            Action<NetworkConnectionToClient, string, float> showPrompt,
            Action<NetworkConnectionToClient> hideQTE,
            Action<NetworkConnectionToClient, string> showResult,
            Action<string, bool> finishEvent,
            Func<KeyCode> getRandomKey)
        {
            _updateService = updateService;
            _showPrompt = showPrompt;
            _hideQTE = hideQTE;
            _showResult = showResult;
            _finishEvent = finishEvent;
            _getRandomKey = getRandomKey;
        }

        public void Configure(int sequenceLength, float timePerKey)
        {
            _sequenceLength = Mathf.Max(1, sequenceLength);
            _timePerKey = Mathf.Max(0.01f, timePerKey);
        }

        public void StartQTE(
            string areaId,
            List<NetworkConnectionToClient> connections)
        {
            if (_isActive || connections == null || connections.Count == 0)
                return;

            _participants.Clear();
            _isActive = true;

            foreach (NetworkConnectionToClient connection in connections)
            {
                if (connection == null)
                    continue;

                QTEPlayerModel player = new QTEPlayerModel(
                    connection,
                    Time.time + _timePerKey
                );

                for (int i = 0; i < _sequenceLength; i++)
                    player.AddKey(_getRandomKey());

                _participants[connection.connectionId] = player;
                SendNextPrompt(player);
            }

            if (_participants.Count == 0)
            {
                _isActive = false;
                return;
            }

            _updateService.RegisterFixedUpdatable(this);
        }

        public void SubmitKey(int connectionId, KeyCode key)
        {
            if (!_isActive)
                return;

            if (!_participants.TryGetValue(connectionId, out QTEPlayerModel player))
                return;

            if (player.Completed || player.IsFinished())
                return;

            if (!player.SubmitKey(key))
            {
                Finish(false);
                return;
            }

            if (player.Completed)
            {
                _hideQTE?.Invoke(player.Connection);
                CheckAllCompleted();
                return;
            }

            SendNextPrompt(player);
        }

        public void ManagedFixedUpdate()
        {
            if (!_isActive)
                return;

            foreach (QTEPlayerModel player in _participants.Values)
            {
                if (player.Completed)
                    continue;

                if (Time.time >= player.Deadline)
                {
                    Finish(false);
                    return;
                }
            }
        }

        private void SendNextPrompt(QTEPlayerModel player)
        {
            if (player == null || player.Connection == null)
                return;

            if (player.IsFinished())
            {
                _hideQTE?.Invoke(player.Connection);
                return;
            }

            player.Deadline = Time.time + _timePerKey;

            _showPrompt?.Invoke(
                player.Connection,
                player.Sequence[player.CurrentStep].ToString(),
                _timePerKey
            );
        }

        private void CheckAllCompleted()
        {
            foreach (QTEPlayerModel player in _participants.Values)
            {
                if (!player.Completed)
                    return;
            }

            Finish(true);
        }

        public void RemoveParticipant(int connectionId)
        {
            if (!_isActive || !_participants.ContainsKey(connectionId))
                return;

            Finish(false);
        }

        private void Finish(bool success)
        {
            if (!_isActive)
                return;

            _isActive = false;
            _updateService.UnregisterFixedUpdatable(this);

            foreach (QTEPlayerModel player in _participants.Values)
            {
                if (player.Connection == null)
                    continue;

                _showResult?.Invoke(
                    player.Connection,
                    success ? "SUCESSO!" : "FALHA!"
                );
            }

            _finishEvent?.Invoke(GetCurrentAreaId(), success);
            _participants.Clear();
        }

        private string GetCurrentAreaId()
        {
            return _currentAreaId;
        }

        private string _currentAreaId;

        public void SetCurrentArea(string areaId)
        {
            _currentAreaId = areaId;
        }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;
            _isActive = false;
            _updateService.UnregisterFixedUpdatable(this);
            _participants.Clear();
        }
    }
}
