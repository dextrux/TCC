using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InGameUIView : MonoBehaviour, IInGameUIView {
    [SerializeField] private TextMeshProUGUI _sanityLevel;
    [SerializeField] private TextMeshProUGUI _noiseLevel;
    [SerializeField] private TextMeshProUGUI _offerCoffeQuantity;
    [SerializeField] private TextMeshProUGUI _offerMintQuantity;
    [SerializeField] private TextMeshProUGUI _offerFishQuantity;
    [SerializeField] private TextMeshProUGUI _offerGourdQuantity;

    [SerializeField] private Image _item1;
    [SerializeField] private Image _item2;
    [SerializeField] private Image _item3;

    public void SetImageItem1(bool hasItem) {
        _item1.color = Color.black;
    }

    public void SetImageItem2(bool hasItem) {
        _item2.color = Color.black;
    }

    public void SetImageItem3(bool hasItem) {
        _item3.color = Color.black;
    }

    public void UpdateCoffeText(int newQuantity) {
        _offerCoffeQuantity.text = "Café: " + newQuantity.ToString("00");
    }

    public void UpdateFishText(int newQuantity) {
        _offerFishQuantity.text = "Peixe: " + newQuantity.ToString("00");
    }

    public void UpdateGourdText(int newQuantity) {
        _offerGourdQuantity.text = "Cabaça: " + newQuantity.ToString("00");
    }

    public void UpdateMintyText(int newQuantity) {
        _offerMintQuantity.text = "Hortelã: " + newQuantity.ToString("00");
    }

    public void UpdateNoiseText(int newQuantity) {
        _noiseLevel.text = "Nível de barulho: " + newQuantity.ToString("000");
    }

    public void UpdateSanityText(int newQuantity) {
        _noiseLevel.text = "Sanidade atual: " + newQuantity.ToString("000");
    }
}
