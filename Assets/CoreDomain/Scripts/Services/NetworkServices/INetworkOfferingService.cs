using System;

namespace CoreDomain.Scripts.Services.NetworkServices
{
    public interface INetworkOfferingService
    {
        event Action<int[], int[]> OfferingsUpdated;

        void Configure(bool offline);
        
        void SetUp();
        void StopServer();
        void StopClient();

        /// <summary>
        /// SERVIDOR/offline: manda as oferendas de um jogador SO para ele (nao para os outros).
        /// </summary>
        void SendOfferings(int connectionId, int[] itemIds, int[] counts);
    }
}