
using Mirror;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

public class MirrorPlayerView : NetworkBehaviour, IMirrorPlayerView {
    [Header("Camera")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private AudioListener playerAudioListener;
    [SerializeField] private Transform cameraPivot;

    [Header("Camera Movement")]
    [SerializeField] private float cameraSensitivity = 0.1f;
    [SerializeField] private float minPitch = -80f;
    [SerializeField] private float maxPitch = 80f;
    [SerializeField] private float maxCameraInputPerMessage = 100f;

    [Header("Owner Visual")]
    [SerializeField] private Renderer[] ownerHiddenRenderers;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float gravity = -9.81f;
    [SerializeField] private CharacterController characterController;

    private IPlayerController _playerController;
    private Vector3 _velocity;
    private float _yaw;
    private float _pitch;
    private bool _isLocal;

    private Scene _originalCameraScene;
    private Vector3 _originalCameraPosition;
    private Quaternion _originalCameraRotation;
    private Transform _originalCameraParent;
    private bool _cameraAttached;

    public bool IsLocalPlayer => _isLocal;

    [Inject]
    private void Construct(IPlayerController playerController) {
        _playerController = playerController;
    }

    public override void OnStartClient() {
        base.OnStartClient();

        SetCameraActive(false);
        InitializeRotationFromTransform();
    }

    public override void OnStartLocalPlayer() {
        base.OnStartLocalPlayer();

        _isLocal = true;
        playerCamera = Camera.main;

        if (playerCamera != null) {
            _originalCameraScene = playerCamera.gameObject.scene;
            _originalCameraPosition = playerCamera.transform.position;
            _originalCameraRotation = playerCamera.transform.rotation;
            _originalCameraParent = playerCamera.transform.parent;
            _cameraAttached = true;

            playerCamera.transform.SetParent(cameraPivot);
            playerCamera.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

            Debug.Log($"[NETCODE][CAMERA] Camera vinculada ao jogador. Cena original: {_originalCameraScene.name}");
        }
        else {
            Debug.LogError("[NETCODE][CAMERA] Camera.main nao encontrada ao iniciar o jogador local.");
        }

        ActivateLocalCamera();
        HideOwnerVisuals();
        InitializeRotationFromTransform();

        _playerController?.BindPLayerView(this);
    }

    public override void OnStopLocalPlayer() {
        base.OnStopLocalPlayer();

        RestoreLocalCamera();

        _isLocal = false;
        _playerController?.ReleasePLayerView(this);
    }

    private void OnDestroy() {
        RestoreLocalCamera();

        if (_isLocal) {
            _playerController?.ReleasePLayerView(this);
        }
    }

    private void RestoreLocalCamera() {
        if (!_cameraAttached || playerCamera == null) {
            return;
        }

        _cameraAttached = false;

        playerCamera.transform.SetParent(null);

        if (_originalCameraScene.IsValid() && _originalCameraScene.isLoaded) {
            if (playerCamera.gameObject.scene != _originalCameraScene) {
                SceneManager.MoveGameObjectToScene(playerCamera.gameObject, _originalCameraScene);
            }

            if (_originalCameraParent != null) {
                playerCamera.transform.SetParent(_originalCameraParent);
            }
        }
        else {
            Debug.LogWarning("[NETCODE][CAMERA] Cena original da camera nao esta carregada.");
        }

        playerCamera.transform.SetPositionAndRotation(_originalCameraPosition, _originalCameraRotation);

        playerCamera.enabled = true;
        playerCamera.tag = "MainCamera";

        if (playerAudioListener != null) {
            playerAudioListener.enabled = false;
        }

        AudioListener cameraAudioListener = playerCamera.GetComponent<AudioListener>();

        if (cameraAudioListener != null) {
            cameraAudioListener.enabled = true;
        }

        Debug.Log($"[NETCODE][CAMERA] Camera restaurada. Cena atual: {playerCamera.gameObject.scene.name}");
    }

    private void InitializeRotationFromTransform() {
        _yaw = transform.eulerAngles.y;

        if (cameraPivot != null) {
            float initialPitch = cameraPivot.localEulerAngles.x;
            if (initialPitch > 180f) {
                initialPitch -= 360f;
            }

            _pitch = Mathf.Clamp(initialPitch, minPitch, maxPitch);
        }
    }

    [Client]
    public void ClientApplyCameraInput(Vector2 cameraInput) {
        if (!_isLocal) return;
        if (float.IsNaN(cameraInput.x) || float.IsNaN(cameraInput.y)) return;
        if (float.IsInfinity(cameraInput.x) || float.IsInfinity(cameraInput.y)) return;

        float inputX = Mathf.Clamp(cameraInput.x, -maxCameraInputPerMessage, maxCameraInputPerMessage);
        float inputY = Mathf.Clamp(cameraInput.y, -maxCameraInputPerMessage, maxCameraInputPerMessage);

        _yaw = Mathf.Repeat(_yaw + inputX * cameraSensitivity, 360f);
        _pitch = Mathf.Clamp(_pitch - inputY * cameraSensitivity, minPitch, maxPitch);

        transform.rotation = Quaternion.Euler(0f, _yaw, 0f);

        if (cameraPivot != null) {
            cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }
    }

    [Client]
    public void ClientApplyMovementInput(Vector2 movementInput, float deltaTime) {
        if (!_isLocal || characterController == null) return;
        if (float.IsNaN(movementInput.x) || float.IsNaN(movementInput.y)) return;
        if (float.IsInfinity(movementInput.x) || float.IsInfinity(movementInput.y)) return;

        Vector3 inputDir = new Vector3(movementInput.x, 0f, movementInput.y).normalized;
        Vector3 moveDir = transform.TransformDirection(inputDir);
        Vector3 horizontalMovement = moveDir * moveSpeed;

        if (characterController.isGrounded && _velocity.y < 0f) {
            _velocity.y = -2f;
        }
        else {
            _velocity.y += gravity * deltaTime;
        }

        Vector3 totalMovement = new Vector3(horizontalMovement.x, _velocity.y, horizontalMovement.z);
        characterController.Move(totalMovement * deltaTime);
    }

    private void ActivateLocalCamera() {
        Camera currentMainCamera = Camera.main;

        if (currentMainCamera != null && currentMainCamera != playerCamera) {
            currentMainCamera.enabled = false;

            if (currentMainCamera.CompareTag("MainCamera")) {
                currentMainCamera.tag = "Untagged";
            }
        }

        AudioListener[] audioListeners = FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (AudioListener currentListener in audioListeners) {
            currentListener.enabled = currentListener == playerAudioListener;
        }

        SetCameraActive(true);

        if (playerCamera != null) {
            playerCamera.tag = "MainCamera";
        }
    }

    private void SetCameraActive(bool active) {
        if (playerCamera != null) {
            playerCamera.enabled = active;

            if (!active && playerCamera.CompareTag("MainCamera")) {
                playerCamera.tag = "Untagged";
            }
        }

        if (playerAudioListener != null) {
            playerAudioListener.enabled = active;
        }
    }

    private void HideOwnerVisuals() {
        if (ownerHiddenRenderers == null) {
            return;
        }

        foreach (Renderer currentRenderer in ownerHiddenRenderers) {
            if (currentRenderer != null) {
                currentRenderer.enabled = false;
            }
        }
    }
}
