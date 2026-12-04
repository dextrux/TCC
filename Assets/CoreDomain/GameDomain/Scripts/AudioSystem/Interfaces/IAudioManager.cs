using CoreDomain.GameDomain.Scripts.AudioSystem.Datas;
using UnityEngine;

namespace CoreDomain.GameDomain.Scripts.AudioSystem.Interfaces
{
    public interface IAudioManager
    {
        void PlayAtPosition(AudioEvent audioEvent, Vector3 position, float volumeMultiplier = 1f);
        void PlayUI(AudioEvent audioEvent);
        void ReportSignal(AudioSignal audioSignal);

        // Regras de rede do som (volume maximo e se o cliente pode pedir). False se o som nao esta no registro.
        bool TryGetNetworkSettings(AudioEventId id, out float maxLoudness, out bool allowedFromClient);
        void SetCategoryVolume(AudioCategory category, float volume);
        void StopAll(AudioCategory category);
    }
}