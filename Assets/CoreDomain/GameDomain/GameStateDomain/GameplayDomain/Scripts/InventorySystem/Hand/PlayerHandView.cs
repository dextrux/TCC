
using System.Collections;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.InventorySystem.Interface;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.InventorySystem.ScriptableObject;
using CoreDomain.Scripts.Services.Logger.Base;
using CoreDomain.Scripts.Services.NetworkServices;
using Mirror;
using UnityEngine;
using Zenject;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.InventorySystem.Hand
{
    public class PlayerHandView : NetworkBehaviour, INetworkHeldItemTarget
    {
        [SerializeField] private Transform handSocket;
        [SerializeField] private ItemCatalogSo itemCatalogSo;

        [SyncVar(hook = nameof(OnHeldItemChanged))]
        private int _heldItemId;

        public int HeldItemId { get; private set; }

        [SyncVar(hook = nameof(OnHeldActiveChanged))]
        private bool _heldItemActive;

        private INetworkInventoryService _networkInventoryService;
        private IInventoryActionManager _inventoryActionManager;

        private GameObject _heldInstance;
        private Coroutine _burnCoroutine;

        private bool _offlineHeldItemActive;

        [Inject]
        public void Construct(
            INetworkInventoryService networkInventoryService, IInventoryActionManager inventoryActionManager)
        {
            _networkInventoryService = networkInventoryService;
            _inventoryActionManager = inventoryActionManager;
        }

        private void Start()
        {
            if (_networkInventoryService == null) return;

            _networkInventoryService.OfflineHeldItemChanged += OnOfflineHeldItemChanged;
            _networkInventoryService.OfflineHeldItemActiveChanged += OnOfflineHeldItemActiveChanged;
        }

        private void OnDestroy()
        {
            StopBurnTimer();

            if (_networkInventoryService == null) return;

            _networkInventoryService.OfflineHeldItemChanged -= OnOfflineHeldItemChanged;
            _networkInventoryService.OfflineHeldItemActiveChanged -= OnOfflineHeldItemActiveChanged;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            ApplyVisual(_heldItemId);
        }

        public override void OnStopClient()
        {
            ClearVisual();
            base.OnStopClient();
        }

        // Chamado pelo servico no servidor.
        [Server]
        public void ServerSetHeldItem(int itemId)
        {
            if (itemId != _heldItemId)
            {
                StopBurnTimer();
                _heldItemActive = false;
            }

            _heldItemId = itemId;
        }

        [Server]
        public void ServerSetHeldItemActive(bool active)
        {
            if (_heldItemActive == active) return;

            _heldItemActive = active;

            if (active)
                StartServerBurnTimer();
            else
                StopBurnTimer();
        }

        private void OnHeldItemChanged(int previous, int current)
        {
            ApplyVisual(current);
        }

        private void OnHeldActiveChanged(bool previous, bool current)
        {
            ApplyActive(current);
        }

        private void OnOfflineHeldItemChanged(int itemId)
        {
            StopBurnTimer();
            _offlineHeldItemActive = false;

            ApplyVisual(itemId);
        }

        private void OnOfflineHeldItemActiveChanged(bool active)
        {
            _offlineHeldItemActive = active;

            ApplyActive(active);

            if (active)
                StartOfflineBurnTimer();
            else
                StopBurnTimer();
        }

        private void ApplyVisual(int itemId)
        {
            HeldItemId = itemId;

            ClearVisual();

            if (itemId == 0 || itemCatalogSo == null || handSocket == null)
                return;

            if (!itemCatalogSo.TryGet(itemId, out var configuration) ||
                configuration.HeldPrefab == null)
            {
                LogService.LogError(
                    $"{nameof(PlayerHandView)}: Could not find configuration for {itemId}");

                return;
            }

            _heldInstance = Instantiate(configuration.HeldPrefab, handSocket);
            _heldInstance.transform.localPosition = Vector3.zero;
            _heldInstance.transform.localRotation = Quaternion.identity;

            ApplyActive(netId != 0 && _heldItemActive);
        }

        private void ApplyActive(bool active)
        {
            if (_heldInstance == null) return;

            if (_heldInstance.TryGetComponent<IHeldItemActivatable>(out var item))
                item.SetActive(active);
        }

        private void ClearVisual()
        {
            if (_heldInstance == null) return;

            Destroy(_heldInstance);
            _heldInstance = null;
        }

        private float GetBurnDuration(int itemId)
        {
            if (itemId == 0 || itemCatalogSo == null)
                return 0f;

            if (!itemCatalogSo.TryGet(itemId, out var configuration))
                return 0f;

            return configuration.BurnDuration;
        }

        private void StartServerBurnTimer()
        {
            StopBurnTimer();

            float duration = GetBurnDuration(_heldItemId);

            if (duration <= 0f)
                return;

            _burnCoroutine = StartCoroutine(ServerBurnTimer(duration));
        }

        private IEnumerator ServerBurnTimer(float duration)
        {
            yield return new WaitForSeconds(duration);

            _burnCoroutine = null;

            if (!isServer || !_heldItemActive)
                yield break;

            int itemId = _heldItemId;
            int connectionId = GetConnectionId();

            _inventoryActionManager?.OnHeldItemBurnedOut(connectionId, itemId);

            // O SyncVar atualiza a representacao visual em todos os clientes.
            _heldItemActive = false;
        }

        private void StartOfflineBurnTimer()
        {
            StopBurnTimer();

            float duration = GetBurnDuration(HeldItemId);

            if (duration <= 0f)
                return;

            _burnCoroutine = StartCoroutine(OfflineBurnTimer(duration));
        }

        private IEnumerator OfflineBurnTimer(float duration)
        {
            yield return new WaitForSeconds(duration);

            _burnCoroutine = null;

            if (!_offlineHeldItemActive)
                yield break;

            _offlineHeldItemActive = false;

            _inventoryActionManager?.OnHeldItemBurnedOut(0, HeldItemId);

            ApplyActive(false);
        }

        private void StopBurnTimer()
        {
            if (_burnCoroutine == null) return;

            StopCoroutine(_burnCoroutine);
            _burnCoroutine = null;
        }

        private int GetConnectionId()
        {
            if (netIdentity != null && netIdentity.connectionToClient != null)
                return netIdentity.connectionToClient.connectionId;

            return 0;
        }
    }
}
