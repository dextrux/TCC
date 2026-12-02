using System;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.InventorySystem.Data;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.InventorySystem.Interface
{
    public interface IInventoryManager
    {
        /// <summary>
        /// Disparado no servidor quando o inventario de alguem muda. O int eh o connectionId do Mirror.
        /// </summary>
        event Action<int, PlayerInventory> InventoryChanged;

        /// <summary>
        /// Disparado no servidor quando as oferendas de alguem mudam (coletou ou retirou).
        /// </summary>
        event Action<int, PlayerOfferings> OfferingsChanged;
        PlayerInventory GetOrCreateInventory(int connectionId);
        void GiveStartingItems(int connectionId);

        // Oferenda: soma na contagem do jogador (sem slot, sem limite).
        bool TryAddItem(int connectionId, int itemId, int amount, int maxStacks);
        bool Remove(int connectionId);
        bool HasItem(int connectionId, int itemId, int amount = 1);
        bool IsHolding(int connectionId, int itemId);

        /// <summary>
        /// Retira uma oferenda aleatoria do jogador.
        /// randomAmount: sorteia tambem a quantidade (1 ate o que ele tem);
        /// false retira so 1 unidade.
        /// Retorna false se ele nao tem nenhuma.
        /// </summary>
        bool TryTakeRandomOffering(int connectionId, out ItemStack taken, bool randomAmount = true);

        int GetOfferingCount(int connectionId, int itemId);
        int GetTotalOfferings(int connectionId);
    }
}