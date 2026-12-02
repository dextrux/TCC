using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbyView : MonoBehaviour
{
    [Header("Panels")]
    [field: SerializeField] public GameObject MainMenuPanel { get; private set; }
    [field: SerializeField] public GameObject PlayMenuPanel { get; private set; }
    [field: SerializeField] public GameObject LobbyPanel { get; private set; }
    [field: SerializeField] public GameObject ConfigPanel { get; private set; }
    [field: SerializeField] public GameObject HelpPanel { get; private set; }
    [field: SerializeField] public GameObject CreditPanel {  get; private set; }

    [Header("Existing Buttons")]
    [SerializeField] private Button _playButton;
    [SerializeField] private Button _configButton;
    [SerializeField] private Button _helpButton;
    [SerializeField] private Button _creditButton;
    [SerializeField] private Button _exitButton;
    [SerializeField] private Button _zooButton;
    [SerializeField] private Button _GYMClientButton;
    [SerializeField] private Button _GYMServerButton;

    [Header("Connection Mode")]
    [SerializeField] private Toggle _useLocalKcpToggle;

    [Header("Lobby Input")]
    [SerializeField] private TMP_InputField _hostProductUserIdInputField;

    [Header("Lobby Buttons")]
    [SerializeField] private Button _startGameButton;
    [SerializeField] private Button _leaveLobbyButton;
    [SerializeField] private Button _copyLobbyCodeButton;

    [Header("Lobby Information")]
    [SerializeField] private TMP_Text _statusText;
    [SerializeField] private TMP_Text _lobbyCodeText;
    [SerializeField] private TMP_Text _playersText;

    private Action _onPlayClick;
    private Action _onConfigClick;
    private Action _onHelpClick;
    private Action _onCreditClick;
    private Action _onExitClick;
    private Action _onZooClick;
    private Action _onGYMHostClick;
    private Action<string> _onGYMClientClick;
    private Action _onStartGameClick;
    private Action _onLeaveLobbyClick;
    private Action _onKcpHostClick;
    private Action<string> _onKcpClientClick;

    private string _currentLobbyCode = "";

    private bool _showLobbyPanel;
    private bool _wasConnected;

    private bool UseLocalKcp => _useLocalKcpToggle != null && _useLocalKcpToggle.isOn;

    public void SetUp(Action onZooClick, Action onGYMHostClick, Action<string> onGYMClientClick,
    Action onStartGameClick, Action onLeaveLobbyClick, Action onKcpHostClick,
    Action<string> onKcpClientClick, Action onPLayClick, Action onConfigClick, Action onHelpClick,
    Action onCreditClick, Action onExitClick)
    {
        _onZooClick = onZooClick;
        _onGYMHostClick = onGYMHostClick;
        _onGYMClientClick = onGYMClientClick;
        _onStartGameClick = onStartGameClick;
        _onLeaveLobbyClick = onLeaveLobbyClick;
        _onKcpHostClick = onKcpHostClick;
        _onKcpClientClick = onKcpClientClick;
        _onPlayClick = onPLayClick;
        _onConfigClick = onConfigClick;
        _onHelpClick = onHelpClick;
        _onCreditClick = onCreditClick;
        _onExitClick = onExitClick;

        _zooButton.onClick.AddListener(OnZooClick);
        _GYMServerButton.onClick.AddListener(OnGYMServerClick);
        _GYMClientButton.onClick.AddListener(OnGYMClientClick);
        _startGameButton.onClick.AddListener(OnStartGameClick);
        _leaveLobbyButton.onClick.AddListener(OnLeaveLobbyClick);
        _copyLobbyCodeButton.onClick.AddListener(OnCopyLobbyCodeClick);

        _playButton.onClick.AddListener(OnPlayClick);
        _configButton.onClick.AddListener(OnConfigClick);
        _helpButton.onClick.AddListener(OnHelpClick);
        _creditButton.onClick.AddListener(OnCreditClick);
        _exitButton.onClick.AddListener(OnExitClick);
    }

    private void OnPlayClick() {
        _onPlayClick.Invoke();
    }

    private void OnConfigClick() {
        _onConfigClick.Invoke();
    }

    private void OnHelpClick() {
        _onHelpClick.Invoke();
    }

    private void OnCreditClick() {
        _onCreditClick.Invoke();
    }

    private void OnExitClick() {
        _onExitClick.Invoke();
    }

    public void Refresh(bool isBusy, bool isConnected, bool isHost, int connectedPlayers, int maxPlayers, string lobbyCode, string status, bool isLocalSession)
    {
        _currentLobbyCode = lobbyCode;

        if (_showLobbyPanel && _wasConnected && !isConnected && !isBusy)
        {
            SetLobbyPanelVisible(false);
        }

        if (isConnected)
        {
            _wasConnected = true;
        }

        bool canSelectMode = !isBusy && !isConnected;

        _zooButton.interactable = canSelectMode;
        _GYMServerButton.interactable = canSelectMode;
        _GYMClientButton.interactable = canSelectMode;

        if (_useLocalKcpToggle != null)
        {
            _useLocalKcpToggle.interactable = canSelectMode;
        }

        if (_hostProductUserIdInputField != null)
        {
            _hostProductUserIdInputField.interactable = canSelectMode;
        }

        if (_startGameButton != null)
        {
            _startGameButton.gameObject.SetActive(isConnected && isHost);
            _startGameButton.interactable = !isBusy && isConnected && isHost && connectedPlayers >= 1;
        }

        if (_leaveLobbyButton != null)
        {
            _leaveLobbyButton.gameObject.SetActive(_showLobbyPanel);
            _leaveLobbyButton.interactable = !isBusy;
        }

        if (_copyLobbyCodeButton != null)
        {
            _copyLobbyCodeButton.gameObject.SetActive(isConnected && isHost);
        }

        if (_statusText != null)
        {
            _statusText.text = status;
        }

        if (_lobbyCodeText != null)
        {
            if (string.IsNullOrEmpty(lobbyCode))
            {
                _lobbyCodeText.text = "Aguardando sala...";
            }
            else if (isLocalSession)
            {
                _lobbyCodeText.text = "Endereço KCP: " + lobbyCode;
            }
            else
            {
                _lobbyCodeText.text = "Código: " + lobbyCode;
            }
        }

        if (_playersText != null)
        {
            _playersText.text = isConnected ? "Jogadores: " + connectedPlayers + "/" + maxPlayers : "Jogadores: 0/" + maxPlayers;
        }
    }

    public void SetLobbyPanelVisible(bool visible)
    {
        _showLobbyPanel = visible;

            PlayMenuPanel.SetActive(!visible);
            LobbyPanel.SetActive(visible);
    }

    private void OnZooClick()
    {
        _onZooClick?.Invoke();
    }

    private void OnGYMServerClick()
    {
        _wasConnected = false;

        SetLobbyPanelVisible(true);

        if (UseLocalKcp)
        {
            _onKcpHostClick?.Invoke();
        }
        else
        {
            _onGYMHostClick?.Invoke();
        }
    }

    private void OnGYMClientClick()
    {
        if (_hostProductUserIdInputField == null)
        {
            Debug.LogError("Connection input field is not assigned.");
            return;
        }

        string address = _hostProductUserIdInputField.text.Trim();

        if (string.IsNullOrWhiteSpace(address))
        {
            Debug.LogWarning("Connection address is empty.");
            return;
        }

        _wasConnected = false;

        SetLobbyPanelVisible(true);

        if (UseLocalKcp)
        {
            _onKcpClientClick?.Invoke(address);
        }
        else
        {
            _onGYMClientClick?.Invoke(address.ToUpperInvariant());
        }
    }

    private void OnStartGameClick()
    {
        _onStartGameClick?.Invoke();
    }

    private void OnLeaveLobbyClick()
    {
        SetLobbyPanelVisible(false);

        _wasConnected = false;

        _onLeaveLobbyClick?.Invoke();
    }

    private void OnCopyLobbyCodeClick()
    {
        if (string.IsNullOrEmpty(_currentLobbyCode))
        {
            return;
        }

        GUIUtility.systemCopyBuffer = _currentLobbyCode;
    }
}