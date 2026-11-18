
using CoreDomain.GameDomain.GameStateDomain.GamePlayDomain.Scripts.Commands;
using CoreDomain.Scripts.Services.CommandFactory;
using Mirror;
using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;
using NetworkBehaviour = Mirror.NetworkBehaviour;
using NetworkClient = Mirror.NetworkClient;

namespace CoreDomain.GameDomain.Scripts.Inputs {
    public class InputManager : NetworkBehaviour, IInputManager {
        [SerializeField] private GameInputActions _playerInputActions;
        private ICommandFactory _commandFactory;

        [Inject]
        public void Construct(ICommandFactory commandFactory) {
            _commandFactory = commandFactory;
        }

        public void EnablePLayerInput() {
            _playerInputActions.Player.Enable();
            _playerInputActions.Player.Look.started += OnLook;
            _playerInputActions.Player.Look.performed += OnLook;
            _playerInputActions.Player.Look.canceled += OnLook;
            _playerInputActions.Player.Move.started += OnMove;
            _playerInputActions.Player.Move.performed += OnMove;
            _playerInputActions.Player.Move.canceled += OnMove;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void DisablePLayerInput() {
            _playerInputActions.Player.Look.started -= OnLook;
            _playerInputActions.Player.Look.performed -= OnLook;
            _playerInputActions.Player.Look.canceled -= OnLook;
            _playerInputActions.Player.Move.started -= OnMove;
            _playerInputActions.Player.Move.performed -= OnMove;
            _playerInputActions.Player.Move.canceled -= OnMove;
            _playerInputActions.Player.Disable();
        }

        public void EnableUIInput() {
            _playerInputActions.UI.Enable();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void DisableUIInput() {
            _playerInputActions.UI.Disable();
        }

        private void OnLook(InputAction.CallbackContext obj) {
            if (!NetworkClient.isConnected || !NetworkClient.ready || NetworkClient.localPlayer == null) {
                return;
            }
            PlayerCameraInputMessage cameraMessage = new PlayerCameraInputMessage();
            cameraMessage.CameraInput = obj.ReadValue<Vector2>();
            NetworkClient.Send(cameraMessage, Channels.Unreliable);
        }

        private void OnMove(InputAction.CallbackContext obj) {
            MovePlayerCommandData enterData = new MovePlayerCommandData(obj.ReadValue<Vector2>());
            _commandFactory.CreateCommandVoid<MovePlayerCommand>().SetEnterData(enterData).Execute();
            //Debug.LogWarning("Input Move: " + obj.ReadValue<Vector2>());
        }

        public void Setup() {
            _playerInputActions = new GameInputActions();
        }
    }
}
