using System;
using System.Collections.Generic;
using UnityEngine;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.InventorySystem.Data
{
    public class PlayerOfferings
    {
        private readonly Dictionary<int, int> _counts = new();

        public event Action Changed;
        
        public IReadOnlyDictionary<int, int> Counts => _counts;

        public int GetCount(int itemId) => _counts.TryGetValue(itemId, out var count) ? count : 0;

        public int GetTotal()
        {
            var total = 0;
            foreach (var count in _counts.Values) total += count;
            return total;
        }

        public void Add(int itemId, int amount = 1)
        {
            if (amount <= 0) return;
            
            Debug.Log($"[PlayerOfferings Add] {itemId} {amount}");
            _counts[itemId] = GetCount(itemId) + amount;
            Changed?.Invoke();
        }

        public bool TryRemove(int itemId, int amount = 1)
        {
            if (amount <= 0 || GetCount(itemId) < amount) return false;

            var remaining = _counts[itemId] - amount;
            if (remaining > 0) _counts[itemId] = remaining;
            else _counts.Remove(itemId);

            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Retira uma oferenda aleatoria entre os tipos que o jogador tem.
        /// </summary>
        public bool TryTakeRandom(bool randomAmount, out ItemStack taken)
        {
            taken = default;
            if (_counts.Count == 0) return false;

            var itemIds = new List<int>(_counts.Keys);
            var itemId = itemIds[UnityEngine.Random.Range(0, itemIds.Count)];
            var amount = randomAmount ? UnityEngine.Random.Range(1, _counts[itemId] + 1) : 1;

            if (!TryRemove(itemId, amount)) return false;

            taken = new ItemStack(itemId, amount);
            return true;
        }
    }
}
