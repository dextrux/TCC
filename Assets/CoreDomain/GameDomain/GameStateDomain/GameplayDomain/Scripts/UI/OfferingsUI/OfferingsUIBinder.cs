using System;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.MVC.Object.ScriptableObject;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.OfferingsUI;
using CoreDomain.Scripts.Services.NetworkServices;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.UI.OfferingsUI
{
    public class OfferingsUIBinder : IDisposable
    {
        private readonly INetworkOfferingService _networkOfferingService;
        private readonly IInGameUIController _uiController;
        private readonly OfferingUiMappingSo _mapping;

        public OfferingsUIBinder(INetworkOfferingService networkOfferingService, IInGameUIController uiController,
            OfferingUiMappingSo mapping)
        {
            _networkOfferingService = networkOfferingService;
            _uiController = uiController;
            _mapping = mapping;

            _networkOfferingService.OfferingsUpdated += OnOfferingsUpdated;

            // Comeca zerado
            OnOfferingsUpdated(Array.Empty<int>(), Array.Empty<int>());
        }

        private void OnOfferingsUpdated(int[] itemIds, int[] counts)
        {
            _uiController.UpdateCoffeUI(CountOf(_mapping.Coffee, itemIds, counts));
            _uiController.UpdateMintyUI(CountOf(_mapping.Mint, itemIds, counts));
            _uiController.UpdateFishUI(CountOf(_mapping.Fish, itemIds, counts));
            _uiController.UpdateGourdUI(CountOf(_mapping.Gourd, itemIds, counts));
        }

        // O que nao esta na lista eh zero
        private static int CountOf(ObjectConfigurationSo offering, int[] itemIds, int[] counts)
        {
            if (offering == null || itemIds == null || counts == null) return 0;

            for (var i = 0; i < itemIds.Length && i < counts.Length; i++)
                if (itemIds[i] == offering.ItemId) return counts[i];

            return 0;
        }

        public void Dispose() => _networkOfferingService.OfferingsUpdated -= OnOfferingsUpdated;
    }
}
