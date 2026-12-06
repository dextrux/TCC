using System;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.ShaderSystem;
using CoreDomain.Scripts.Services.NetworkServices;
using UnityEngine;
using Zenject;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.GameplayNetwork
{
    public class DeathScreenEffectBridge : IInitializable, IDisposable
    {
        private readonly INetworkDeathService _deathService;

        public DeathScreenEffectBridge(INetworkDeathService deathService)
        {
            _deathService = deathService;
        }

        public void Initialize()
        {
            _deathService.GameOver += OnGameOver;
        }

        public void Dispose()
        {
            _deathService.GameOver -= OnGameOver;
        }

        private void OnGameOver(int killedConnectionId)
        {
            var fx = PlayerScreenEffects.Local;
            
            if (fx == null)
            {
                Debug.LogWarning("[Death] GameOver recebido, mas não há PlayerScreenEffects local ativo.");
                return;
            }
            
            fx.Die();
        }
    }
}