using System;
using System.Collections;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.MVC.InGameUI;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InGameUIView : MonoBehaviour, IInGameUIView
{
    [Header("HUD")]
    [SerializeField] private TextMeshProUGUI _sanityLevel;
    [SerializeField] private TextMeshProUGUI _noiseLevel;
    [SerializeField] private TextMeshProUGUI _offerCoffeQuantity;
    [SerializeField] private TextMeshProUGUI _offerMintQuantity;
    [SerializeField] private TextMeshProUGUI _offerFishQuantity;
    [SerializeField] private TextMeshProUGUI _offerGourdQuantity;
    [Header("Panels")]
    [SerializeField] private GameObject _pauseContainer;

    [SerializeField] private Image _item1;
    [SerializeField] private Image _item2;
    [SerializeField] private Image _item3;

    [Header("QTE - Interface")]
    [SerializeField] private GameObject _qtePanel;
    [SerializeField] private TMP_Text _qteText;
    [SerializeField] private Slider _qteTimerSlider;

    [Header("QTE - Configuração")]
    [SerializeField] private float _resultDisplayTime = 2f;

    [Header("Botões")]
    [SerializeField] private Button _unpauseBtn;
    [SerializeField] private Button _configBtn;
    [SerializeField] private Button _kickPlayerBtn;
    [SerializeField] private Button _helpBtn;
    [SerializeField] private Button _backToMenuBtn;
    [SerializeField] private Button _exitBtn;

    private Action _onUnpauseClick;
    private Action _onConfigClick;
    private Action _onKickPlayerClick;
    private Action _onHelpClick;
    private Action _onBackToMenuClick;
    private Action _onExitClick;

    [Header("Desconexão")]
    [SerializeField] private GameObject _disconnectPanel;
    [SerializeField] private TMP_Text _disconnectMessageText;
    [SerializeField] private Button _disconnectReturnButton;

    private Action _onDisconnectReturn;
    private Coroutine _hideQteCoroutine;

    public void SetUp(Action onUnpauseClick, Action onConfigClick, Action onKickPLayerClick, Action onHelpClick, Action onBackToMenuClick, Action onExitClick) {
        _onUnpauseClick = onUnpauseClick;
        _onConfigClick = onConfigClick;
        _onKickPlayerClick = onKickPLayerClick;
        _onHelpClick = onHelpClick;
        _onBackToMenuClick = onBackToMenuClick;
        _onExitClick = onExitClick;

        _unpauseBtn.onClick.AddListener(OnUnpauseClick);
        _configBtn.onClick.AddListener(OnConfigClick);
        _kickPlayerBtn.onClick.AddListener(OnKickPlayerClick);
        _kickPlayerBtn.gameObject.SetActive(Mirror.NetworkServer.activeHost);
        _helpBtn.onClick.AddListener(OnHelpClick);
        _backToMenuBtn.onClick.AddListener(OnBackToMenuClick);
        _exitBtn.onClick.AddListener(OnExitClick);

        if (_disconnectPanel != null) {
            _disconnectPanel.SetActive(false);
        }

        if (_disconnectReturnButton != null) {
            _disconnectReturnButton.onClick.AddListener(OnDisconnectReturnClicked);
        }

        if (_qtePanel != null)
            _qtePanel.SetActive(false);

        if (_qteTimerSlider != null) {
            _qteTimerSlider.minValue = 0f;
            _qteTimerSlider.maxValue = 1f;
            _qteTimerSlider.value = 1f;
            _qteTimerSlider.gameObject.SetActive(false);
        }
    }

    private void OnUnpauseClick() {
        _onUnpauseClick.Invoke();
    }

    private void OnConfigClick() {
        _onConfigClick.Invoke();
    }

    private void OnKickPlayerClick() {
        _onKickPlayerClick.Invoke();
    }

    private void OnHelpClick() {
        _onHelpClick.Invoke();
    }

    private void OnBackToMenuClick() {
        _onBackToMenuClick.Invoke();
    }

    private void OnExitClick() {
        _onExitClick.Invoke();
    }

    public void ShowPauseMenu() {
        _kickPlayerBtn.gameObject.SetActive(Mirror.NetworkServer.activeHost);
        _pauseContainer.SetActive(true);
    }

    public void HidePauseMenu() {
        _pauseContainer.SetActive(false);
    }

    public void SetImageItem1(bool hasItem)
    {
        _item1.color = Color.black;
    }

    public void SetImageItem2(bool hasItem)
    {
        _item2.color = Color.black;
    }

    public void SetImageItem3(bool hasItem)
    {
        _item3.color = Color.black;
    }

    public void UpdateCoffeText(int newQuantity)
    {
        _offerCoffeQuantity.text =
            "Café: " + newQuantity.ToString("00");
    }

    public void UpdateFishText(int newQuantity)
    {
        _offerFishQuantity.text =
            "Peixe: " + newQuantity.ToString("00");
    }

    public void UpdateGourdText(int newQuantity)
    {
        _offerGourdQuantity.text =
            "Cabaça: " + newQuantity.ToString("00");
    }

    public void UpdateMintyText(int newQuantity)
    {
        _offerMintQuantity.text =
            "Hortelã: " + newQuantity.ToString("00");
    }

    public void UpdateNoiseText(int newQuantity)
    {
        _noiseLevel.text =
            "Nível de barulho: " + newQuantity.ToString("000");
    }

    public void UpdateSanityText(int newQuantity)
    {
        _sanityLevel.text =
            "Sanidade atual: " + newQuantity.ToString("000");
    }

    // =========================================
    // QTE - AVISO DE INTERAÇÃO
    // =========================================

    public void ShowInteractionPrompt()
    {
        StopHideQteCoroutine();

        if (_qtePanel == null || _qteText == null)
        {
            Debug.LogError(
                "[UI QTE] Qte Panel ou Qte Text não configurado!"
            );

            return;
        }

        _qtePanel.SetActive(true);

        _qteText.text = "PRESSIONE F PARA INTERAGIR";

        if (_qteTimerSlider != null)
            _qteTimerSlider.gameObject.SetActive(false);
    }

    public void HideInteractionPrompt()
    {
        if (_qtePanel != null)
            _qtePanel.SetActive(false);
    }

    // =========================================
    // QTE - AGUARDANDO SEGUNDO JOGADOR
    // =========================================

    public void ShowWaiting()
    {
        StopHideQteCoroutine();

        if (_qtePanel != null)
            _qtePanel.SetActive(true);

        if (_qteText != null)
        {
            _qteText.text =
                "ATIVIDADE PARA 2 JOGADORES\n" +
                "AGUARDANDO OUTRO JOGADOR...";
        }

        if (_qteTimerSlider != null)
            _qteTimerSlider.gameObject.SetActive(false);
    }

    // =========================================
    // QTE - DOIS JOGADORES PRESENTES
    // =========================================

    public void ShowReadyToStart()
    {
        StopHideQteCoroutine();

        if (_qtePanel != null)
            _qtePanel.SetActive(true);

        if (_qteText != null)
        {
            _qteText.text =
                "OS DOIS JOGADORES ESTÃO PRESENTES!\n" +
                "PRESSIONE F PARA INICIAR";
        }

        if (_qteTimerSlider != null)
            _qteTimerSlider.gameObject.SetActive(false);
    }

    // =========================================
    // QTE - LETRAS E TEMPORIZADOR
    // =========================================

    public void ShowLetter(string letter)
    {
        StopHideQteCoroutine();

        if (_qtePanel != null)
            _qtePanel.SetActive(true);

        if (_qteText != null)
            _qteText.text = letter;

        if (_qteTimerSlider != null)
        {
            _qteTimerSlider.gameObject.SetActive(true);
            _qteTimerSlider.value = 1f;
        }
    }

    public void UpdateTimer(float normalizedTime)
    {
        if (_qteTimerSlider != null)
        {
            _qteTimerSlider.value =
                Mathf.Clamp01(normalizedTime);
        }
    }

    // =========================================
    // QTE - RESULTADO
    // =========================================

    public void ShowResult(string message)
    {
        StopHideQteCoroutine();

        if (_qtePanel != null)
            _qtePanel.SetActive(true);

        if (_qteText != null)
            _qteText.text = message;

        if (_qteTimerSlider != null)
            _qteTimerSlider.gameObject.SetActive(false);

        _hideQteCoroutine =
            StartCoroutine(HideQteAfterDelay());
    }

    private IEnumerator HideQteAfterDelay()
    {
        yield return new WaitForSeconds(_resultDisplayTime);

        if (_qtePanel != null)
            _qtePanel.SetActive(false);

        _hideQteCoroutine = null;
    }

    private void StopHideQteCoroutine()
    {
        if (_hideQteCoroutine != null)
        {
            StopCoroutine(_hideQteCoroutine);
            _hideQteCoroutine = null;
        }
    }

    public void HideQte()
    {
        StopHideQteCoroutine();

        if (_qtePanel != null)
            _qtePanel.SetActive(false);
    }

    public bool ShowDisconnectMenu(string message, Action onReturnToMenu)
    {
        if (_disconnectPanel == null || _disconnectMessageText == null || _disconnectReturnButton == null)
        {
            Debug.LogError("[NETCODE] Configure as referencias de desconexao no InGameUIView.");
            return false;
        }

        _onDisconnectReturn = onReturnToMenu;
        _disconnectMessageText.text = message;
        _disconnectPanel.SetActive(true);

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(_disconnectReturnButton.gameObject);
        }

        _disconnectReturnButton.Select();
        return true;
    }

    public void HideDisconnectMenu()
    {
        _onDisconnectReturn = null;

        if (_disconnectPanel != null)
        {
            _disconnectPanel.SetActive(false);
        }
    }

    private void OnDisconnectReturnClicked()
    {
        _onDisconnectReturn?.Invoke();
    }

    private void OnDestroy()
    {
        if (_disconnectReturnButton != null)
        {
            _disconnectReturnButton.onClick.RemoveListener(OnDisconnectReturnClicked);
        }
    }
}
