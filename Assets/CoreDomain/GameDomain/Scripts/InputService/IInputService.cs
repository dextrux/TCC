using System;
using UnityEngine.InputSystem;

public interface IInputService : IDisposable {
    GameInputActions InputActions { get; }

    IDisposable Subscribe(InputAction action, Action<InputAction.CallbackContext> callback);
    void Unsubscribe(InputAction action, Action<InputAction.CallbackContext> callback);
    void ClearAction(InputAction action);
    void ClearAll();

    void EnablePlayerInput();
    void EnableUIInput();
}