using System;
using System.Collections.Generic;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.InventorySystem.Data;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.InventorySystem.Interface;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.InventorySystem.ScriptableObject;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.MVC.Object.ScriptableObject;
using CoreDomain.Scripts.Services.Logger.Base;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.InventorySystem.Services
{
    public class InventoryManager : IInventoryManager
    {
        private readonly InventoryConfigurationSo _configurationSo;
        private readonly ItemCatalogSo _itemCatalog;
        private readonly Dictionary<int, PlayerInventory> _playersInventories = new();

        public event Action<int, PlayerInventory> InventoryChanged;
        public event Action<int, PlayerOfferings> OfferingsChanged;

        public InventoryManager(InventoryConfigurationSo configurationSo, ItemCatalogSo itemCatalog)
        {
            _configurationSo = configurationSo;
            _itemCatalog = itemCatalog;
        }

        public PlayerInventory GetOrCreateInventory(int connectionId)
        {
            if (_playersInventories.TryGetValue(connectionId, out var inventory)) return inventory;

            inventory = new PlayerInventory(_configurationSo.slotCount);
            inventory.OnInventoryChanged += () => InventoryChanged?.Invoke(connectionId, inventory);
            inventory.Offerings.Changed += () => OfferingsChanged?.Invoke(connectionId, inventory.Offerings);
            _playersInventories.Add(connectionId, inventory);
            return inventory;
        }

        public void GiveStartingItems(int connectionId)
        {
            foreach (var starting in _configurationSo.StartingItems)
            {
                if (starting.item == null) continue;

                // Passa por TryAddItem: oferenda inicial vai para a contagem, o resto para os slots
                if (!TryAddItem(connectionId, starting.item.ItemId, starting.amount, starting.item.MaxStackSize))
                    LogService.LogWarning($"[InventoryManager] Sem espaco para o item inicial {starting.item.ObjectName}.");
            }
        }

        public bool TryAddItem(int connectionId, int itemId, int amount, int maxStacks)
        {
            // Oferenda nao ocupa slot: so soma na contagem do jogador (sem limite de espaco)
            if (IsOffering(itemId))
            {
                if (amount <= 0) return false;

                GetOrCreateInventory(connectionId).Offerings.Add(itemId, amount);
                return true;
            }

            return GetOrCreateInventory(connectionId).TryAdd(itemId, amount, maxStacks);
        }

        public bool Remove(int connectionId) => _playersInventories.Remove(connectionId);

        public bool HasItem(int connectionId, int itemId, int amount = 1)
        {
            var inventory = GetOrCreateInventory(connectionId);

            // Oferenda nao esta nos slots: confere a contagem
            return IsOffering(itemId)
                ? amount > 0 && inventory.Offerings.GetCount(itemId) >= amount
                : inventory.HasItem(itemId, amount);
        }

        public bool IsHolding(int connectionId, int itemId)
            => GetOrCreateInventory(connectionId).IsHolding(itemId);

        // Uso: _inventoryManager.TryTakeRandomOffering(idDoJogador, out var taken);
        public bool TryTakeRandomOffering(int connectionId, out ItemStack taken, bool randomAmount = true)
            => GetOrCreateInventory(connectionId).Offerings.TryTakeRandom(randomAmount, out taken);

        public int GetOfferingCount(int connectionId, int itemId)
            => GetOrCreateInventory(connectionId).Offerings.GetCount(itemId);

        public int GetTotalOfferings(int connectionId)
            => GetOrCreateInventory(connectionId).Offerings.GetTotal();

        private bool IsOffering(int itemId)
            => _itemCatalog.TryGet(itemId, out var item) && item.ObjectType == ObjectType.OfferingObject;
    }
}
