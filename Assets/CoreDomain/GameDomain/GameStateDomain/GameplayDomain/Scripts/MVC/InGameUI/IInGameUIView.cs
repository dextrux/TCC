
namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.MVC.InGameUI
{
    public interface IInGameUIView
    {
        public void UpdateSanityText(int newQuantity);
        public void UpdateNoiseText(int newQuantity);
        public void UpdateCoffeText(int newQuantity);
        public void UpdateMintyText(int newQuantity);
        public void UpdateFishText(int newQuantity);
        public void UpdateGourdText(int newQuantity);

        public void SetImageItem1(bool hasItem);
        public void SetImageItem2(bool hasItem);
        public void SetImageItem3(bool hasItem);

        // QTE
        public void ShowInteractionPrompt();
        public void HideInteractionPrompt();
        public void ShowLetter(string letter);
        public void UpdateTimer(float normalizedTime);
        public void ShowWaiting();
        public void ShowResult(string message);
        public void HideQte();
        public void ShowReadyToStart();
    }
}
