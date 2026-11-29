using System;
using UnityEngine.InputSystem;
using Zenject;

public interface IInputService : IInitializable, IDisposable {
    GameInputActions InputActions { get; }

    IDisposable Subscribe(InputAction action, Action<InputAction.CallbackContext> callback);
    void Unsubscribe(InputAction action, Action<InputAction.CallbackContext> callback);
    void ClearAction(InputAction action);
    void ClearAll();

    void EnablePlayerInput();
    void EnableUIInput();
}