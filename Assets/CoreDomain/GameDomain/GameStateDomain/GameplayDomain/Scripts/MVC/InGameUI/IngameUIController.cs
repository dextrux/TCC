using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.MVC.InGameUI;

public class IngameUIController: IInGameUIController {
    public IInGameUIView _inGameUIView;

    public IngameUIController(IInGameUIView inGameUIView) {
        _inGameUIView = inGameUIView;
    }

    public void SetItem1(bool hasItem) {
        _inGameUIView.SetImageItem1(hasItem);
    }

    public void SetItem2(bool hasItem) {
        _inGameUIView.SetImageItem2(hasItem);
    }

    public void SetItem3(bool hasItem) {
        _inGameUIView.SetImageItem3(hasItem);
    }

    public void UpdateCoffeUI(int newQuantity) {
        _inGameUIView.UpdateCoffeText(newQuantity);
    }

    public void UpdateFishUI(int newQuantity) {
        _inGameUIView.UpdateFishText(newQuantity);
    }

    public void UpdateGourdUI(int newQuantity) {
        _inGameUIView.UpdateGourdText(newQuantity);
    }

    public void UpdateMintyUI(int newQuantity) {
        _inGameUIView.UpdateMintyText(newQuantity);
    }

    public void UpdateNoiseUI(int newQuantity) {
        _inGameUIView.UpdateNoiseText(newQuantity);
    }

    public void UpdateSanityUI(int newQuantity) {
        _inGameUIView.UpdateSanityText(newQuantity);
    }
}
