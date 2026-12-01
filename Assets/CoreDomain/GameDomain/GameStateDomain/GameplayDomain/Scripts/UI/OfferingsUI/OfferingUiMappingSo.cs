using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.MVC.Object.ScriptableObject;
using UnityEngine;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.OfferingsUI
{
    [CreateAssetMenu(fileName = "OfferingUiMapping", menuName = "UI/Offering Ui Mapping")]
    public class OfferingUiMappingSo : ScriptableObject
    {
        [SerializeField] private ObjectConfigurationSo coffee;
        [SerializeField] private ObjectConfigurationSo mint;
        [SerializeField] private ObjectConfigurationSo fish;
        [SerializeField] private ObjectConfigurationSo gourd;

        public ObjectConfigurationSo Coffee => coffee;
        public ObjectConfigurationSo Mint => mint;
        public ObjectConfigurationSo Fish => fish;
        public ObjectConfigurationSo Gourd => gourd;
    }
}
