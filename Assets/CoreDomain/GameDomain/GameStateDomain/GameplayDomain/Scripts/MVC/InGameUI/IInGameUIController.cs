public interface IInGameUIController {
    public void UpdateSanityUI(int newQuantity);
    public void UpdateNoiseUI(int newQuantity);
    public void UpdateCoffeUI(int newQuantity);
    public void UpdateMintyUI(int newQuantity);
    public void UpdateFishUI(int newQuantity);
    public void UpdateGourdUI(int newQuantity);

    public void SetItem1(bool hasItem);
    public void SetItem2(bool hasItem);
    public void SetItem3(bool hasItem);
}
