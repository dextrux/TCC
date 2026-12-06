using System;

using System;

public interface IInGameUIView
{
    public void SetUp(Action onUnpauseClick, Action onConfigClick, Action onKickPLayerClick, Action onHelpClick, Action onBackToMenuClick, Action onExitClick);
    public void UpdateSanityText(int newQuantity);
    public void UpdateNoiseText(int newQuantity);
    public void UpdateCoffeText(int newQuantity);
    public void UpdateMintyText(int newQuantity);
    public void UpdateFishText(int newQuantity);
    public void UpdateGourdText(int newQuantity);

    public void SetImageItem1(bool hasItem);
    public void SetImageItem2(bool hasItem);
    public void SetImageItem3(bool hasItem);

    public void ShowPauseMenu();
    public void HidePauseMenu();

    // QTE
    public void ShowInteractionPrompt();
    public void HideInteractionPrompt();
    public void ShowLetter(string letter);
    public void UpdateTimer(float normalizedTime);
    public void ShowWaiting();
    public void ShowResult(string message);
    public void HideQTE();
    public void ShowReadyToStart();

    // Disconnect Menu
    bool ShowDisconnectMenu(string message, Action onReturnToMenu);
    void HideDisconnectMenu();
}
