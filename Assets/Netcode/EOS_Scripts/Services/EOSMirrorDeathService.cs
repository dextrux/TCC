using System;
using CoreDomain.Scripts.Services.NetworkServices;
using Mirror;
using Netcode.EOS_Scripts.Messages;
using UnityEngine;

namespace Netcode.EOS_Scripts.Services
{
    public class EOSMirrorDeathService : INetworkDeathService
    {
        private bool _offline;
        private bool _clientHandlerRegistered;
        private bool _gameOverTriggered;

        public event Action<int> GameOver;

        public void Configure(bool offline)
        {
            _offline = offline;
            _gameOverTriggered = false;
        }

        public void SetUp()
        {
            if (!NetworkClient.active || _clientHandlerRegistered) return;

            NetworkClient.RegisterHandler<GameOverMessage>(OnGameOverMessage);
            Debug.Log($"[Death] TriggerGameOver triggered={_gameOverTriggered} offline={_offline} serverActive={NetworkServer.active}");
            _clientHandlerRegistered = true;
        }

        public void StopServer() => _gameOverTriggered = false;

        public void StopClient()
        {
            if (!_clientHandlerRegistered) return;

            NetworkClient.UnregisterHandler<GameOverMessage>();
            _clientHandlerRegistered = false;
        }

        public void TriggerGameOver(int killedConnectionId)
        {
            if (_gameOverTriggered) return;

            if (_offline)
            {
                _gameOverTriggered = true;
                GameOver?.Invoke(killedConnectionId);
                return;
            }

            if (!NetworkServer.active) return;

            _gameOverTriggered = true;
            
            NetworkServer.SendToAll(new GameOverMessage { KilledConnectionId = killedConnectionId });
        }

        private void OnGameOverMessage(GameOverMessage message) 
        {
            GameOver?.Invoke(message.KilledConnectionId);
        }
    }
}
