using Mirror;

namespace Netcode.EOS_Scripts.Messages
{
    public struct GameOverMessage : NetworkMessage
    {
        public int KilledConnectionId;
    }
}
