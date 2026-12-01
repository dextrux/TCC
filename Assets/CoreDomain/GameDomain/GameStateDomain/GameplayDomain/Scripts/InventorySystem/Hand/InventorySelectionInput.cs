using System;
using CoreDomain.Scripts.Services.Logger.Base;
using CoreDomain.Scripts.Services.NetworkService;
using CoreDomain.Scripts.Services.NetworkServices;
using CoreDomain.Scripts.Services.UpdateService;
using Mirror;
using UnityEngine;
using Zenject;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.InventorySystem.Hand
{
    /// <summary>
    /// Colocar no prefab do player. So o jogador local (ou o offline) manda input.
    /// </summary>
    public class InventorySelectionInput : MonoBehaviour, IUpdatable
    {
        [SerializeField] private PlayerHandView playerHandView;
        [SerializeField] private int hotKeyCount = 3;
        [SerializeField] private KeyCode useKey = KeyCode.E;

        private IUpdateSubscriptionService _updateSubscriptionService;
        private INetworkInventoryService _networkInventoryService;
        
        [Inject]
        public void Construct(INetworkInventoryService networkInventoryService, IUpdateSubscriptionService updateSubscriptionService)
        {
            _updateSubscriptionService = updateSubscriptionService;
            _networkInventoryService = networkInventoryService;
        }

        private void Start()
        {
            Setup();
        }

        public void Setup()
        {
            _updateSubscriptionService.RegisterUpdatable(this);
        }
        
        public void ManagedUpdate()
        {
            if (playerHandView == null)
                return;

            if (_networkInventoryService == null)
                return;

            if (NetworkClient.active && !playerHandView.isLocalPlayer)
            {
                return;
            }

            if (Input.GetKeyDown(useKey))
            {
                Debug.Log("[INVENTORY INPUT] Use solicitado");
                _networkInventoryService.RequestUseSelected();
                return;
            }

            for (var i = 0; i < hotKeyCount; i++)
            {
                if (!Input.GetKeyDown(KeyCode.Alpha1 + i))
                    continue;

                Debug.Log($"[INVENTORY INPUT] Slot solicitado: {i}");

                _networkInventoryService.RequestSelectSlot(i);
                return;
            }

            var scroll = Input.mouseScrollDelta.y;

            if (scroll > 0f)
            {
                Debug.Log("[INVENTORY INPUT] Scroll anterior");
                _networkInventoryService.RequestScroll(-1);
            }
            else if (scroll < 0f)
            {
                Debug.Log("[INVENTORY INPUT] Scroll próximo");
                _networkInventoryService.RequestScroll(1);
            }
        }

        private void OnDestroy()
        {
            _updateSubscriptionService?.UnregisterUpdatable(this);
        }
    }
}
