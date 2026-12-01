using System;
using CoreDomain.Scripts.Services.NetworkServices;
using Mirror;
using Netcode.EOS_Scripts.Messages;

namespace Netcode.EOS_Scripts.Services
{
    public class EOSMirrorOfferingService : INetworkOfferingService
    {
        private const int OfflineConnectionId = 0;

        private bool _offline;
        private bool _clientHandlerRegistered;

        public event Action<int[], int[]> OfferingsUpdated;

        public void Configure(bool offline) => _offline = offline;

        public void SetUp()
        {
            if (!NetworkClient.active || _clientHandlerRegistered) return;

            NetworkClient.RegisterHandler<OfferingCountsMessage>(OnOfferingCountsMessage);
            _clientHandlerRegistered = true;
        }

        public void StopServer()
        {
            // Nada a fazer no servidor: ele so envia
        }

        public void StopClient()
        {
            if (!_clientHandlerRegistered) return;

            NetworkClient.UnregisterHandler<OfferingCountsMessage>();
            _clientHandlerRegistered = false;
        }

        public void SendOfferings(int connectionId, int[] itemIds, int[] counts)
        {
            if (_offline)
            {
                if (connectionId == OfflineConnectionId) OfferingsUpdated?.Invoke(itemIds, counts);
                return;
            }

            if (!NetworkServer.active) return;
            if (!NetworkServer.connections.TryGetValue(connectionId, out var connection)) return;

            // Send na conexao do jogador: so ele recebe. No host, a conexao local entrega ao proprio host.
            connection.Send(new OfferingCountsMessage { ItemIds = itemIds, Counts = counts });
        }

        private void OnOfferingCountsMessage(OfferingCountsMessage message)
            => OfferingsUpdated?.Invoke(message.ItemIds, message.Counts);
    }
}