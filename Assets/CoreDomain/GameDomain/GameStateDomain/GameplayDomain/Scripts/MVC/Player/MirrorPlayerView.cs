using Mirror;
using UnityEngine;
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
        playerCamera.transform.SetParent(cameraPivot);
        playerCamera.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        ActivateLocalCamera();
        HideOwnerVisuals();
        InitializeRotationFromTransform();

        _playerController?.BindPLayerView(this);
    }

    public override void OnStopLocalPlayer() {
        base.OnStopLocalPlayer();
        _isLocal = false;
        playerCamera.transform.SetParent(null);
        _playerController?.ReleasePLayerView(this);
    }

    private void OnDestroy() {
        if (_isLocal) {
            _playerController?.ReleasePLayerView(this);
        }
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
