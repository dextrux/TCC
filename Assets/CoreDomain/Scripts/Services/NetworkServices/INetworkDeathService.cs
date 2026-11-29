using System;

namespace CoreDomain.Scripts.Services.NetworkServices
{
    public interface INetworkDeathService
    {
        /// <summary>
        /// O int eh o id de quem foi pego (-1 se desconhecido). Eventos devem pegar esse evento.
        /// </summary>
        event Action<int> GameOver;

        // Reinicia o estado a cada gameplay (o fim de jogo so dispara uma vez por partida)
        void Configure(bool offline);
        
        void SetUp();
        void StopServer();
        void StopClient();

        /// <summary>
        /// Servidor/offline: dispara o fim de jogo para todos.
        /// </summary>
        void TriggerGameOver(int killedConnectionId);
    }
}
