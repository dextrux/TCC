using UnityEngine;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.HidingSystem.ScriptableObjects
{
    [CreateAssetMenu(fileName = "SO_HidingZone_", menuName = "HidingSystem/New Hiding Zone Config", order = 1)]
    public class HidingZoneConfigurationSo : ScriptableObject
    {
        [Header("Detection Rules")]
        [Tooltip("Se verdadeiro, o inimigo nao consegue enxergar o jogador dentro desta area.")]
        [SerializeField] private bool blocksVision = true;

        [Tooltip("Se verdadeiro, o inimigo nao mata o jogador pelo raio de proximidade enquanto estiver aqui.")]
        [SerializeField] private bool blocksKillRange = true;

        [Header("Conditions")]
        [Tooltip("Exige que o jogador fique abaixo de uma velocidade maxima para permanecer indetectavel.")]
        [SerializeField] private bool requiresLowSpeed;
        [SerializeField] private float maxAllowedSpeed = 1.5f;

        [Tooltip("Tempo maximo continuo que o jogador pode ficar escondido (0 = infinito).")]
        [SerializeField] private float maxHideDuration;

        [Header("Addressables (Optional)")]
        [Tooltip("Chave Addressable de efeito visual/sonoro ao entrar na area (opcional).")]
        [SerializeField] private string enterFeedbackAddressKey;

        public bool BlocksVision => blocksVision;
        public bool BlocksKillRange => blocksKillRange;
        public bool RequiresLowSpeed => requiresLowSpeed;
        public float MaxAllowedSpeed => maxAllowedSpeed;
        public float MaxHideDuration => maxHideDuration;
        public string EnterFeedbackAddressKey => enterFeedbackAddressKey;
    }
}