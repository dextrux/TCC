using Mirror;

namespace Netcode.EOS_Scripts.Messages
{
    public struct OfferingCountsMessage : NetworkMessage
    {
        public int[] ItemIds;
        public int[] Counts;
    }
}