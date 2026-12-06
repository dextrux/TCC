using UnityEngine;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.InventorySystem.Interface
{
    public interface IInventoryActionManager
    {
        // Servidor: arremessa o item selecionado em direcao ao ponto mirado.
        bool TryThrowSelected(int connectionId, Vector3 origin, Vector3 aimPoint);

        // Tenta utilizar o item selecionado pelo jogador.
        bool TryUseSelected(int connectionId, out bool active);

        // Chamado quando o item segurado muda.
        void OnHeldItemChanged(int connectionId, int heldItemId);

        // Chamado quando um item com duracao de uso apaga.
        void OnHeldItemBurnedOut(int connectionId, int heldItemId);
    }
}