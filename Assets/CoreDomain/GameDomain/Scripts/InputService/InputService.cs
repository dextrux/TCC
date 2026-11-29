using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputService : IInputService {
    private readonly Dictionary<InputAction, List<Action<InputAction.CallbackContext>>> _listeners = new();
    private readonly Dictionary<InputAction, Action<InputAction.CallbackContext>> _dispatchers = new();

    public GameInputActions InputActions { get; }

    public InputService() {
        InputActions = new GameInputActions();
        Initialize();
    }

    public void Initialize() {
        InputActions.Enable();
        EnablePlayerInput();
    }

    public IDisposable Subscribe(InputAction action, Action<InputAction.CallbackContext> callback) {
        if (action == null) throw new ArgumentNullException(nameof(action));
        if (callback == null) throw new ArgumentNullException(nameof(callback));

        if (!_listeners.TryGetValue(action, out var list)) {
            list = new List<Action<InputAction.CallbackContext>>();
            _listeners[action] = list;

            Action<InputAction.CallbackContext> dispatcher = ctx => Dispatch(action, ctx);
            _dispatchers[action] = dispatcher;

            action.started += dispatcher;
            action.performed += dispatcher;
            action.canceled += dispatcher;
        }

        if (!list.Contains(callback)) {
            list.Add(callback);
        }

        return new InputSubscription(() => Unsubscribe(action, callback));
    }

    public void Unsubscribe(InputAction action, Action<InputAction.CallbackContext> callback) {
        if (action == null || callback == null) return;
        if (!_listeners.TryGetValue(action, out var list)) return;

        list.Remove(callback);

        if (list.Count == 0) {
            DetachDispatcher(action);
            _listeners.Remove(action);
        }
    }

    public void ClearAction(InputAction action) {
        if (action == null) return;

        DetachDispatcher(action);
        _listeners.Remove(action);
    }

    public void ClearAll() {
        foreach (var action in new List<InputAction>(_listeners.Keys)) {
            DetachDispatcher(action);
        }

        _listeners.Clear();
    }

    public void EnablePlayerInput() {
        InputActions.UI.Disable();
        InputActions.Player.Enable();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void EnableUIInput() {
        InputActions.Player.Disable();
        InputActions.UI.Enable();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Dispatch(InputAction action, InputAction.CallbackContext context) {
        if (!_listeners.TryGetValue(action, out var list)) return;

        // Cópia temporária evita erro caso um listener dê Unsubscribe durante o callback
        var snapshot = list.ToArray();
        for (int i = 0; i < snapshot.Length; i++) {
            snapshot[i]?.Invoke(context);
        }
    }

    private void DetachDispatcher(InputAction action) {
        if (_dispatchers.TryGetValue(action, out var dispatcher)) {
            action.started -= dispatcher;
            action.performed -= dispatcher;
            action.canceled -= dispatcher;
            _dispatchers.Remove(action);
        }
    }

    public void Dispose() {
        ClearAll();
        InputActions.Disable();
        InputActions.Dispose();
    }

    private sealed class InputSubscription : IDisposable {
        private Action _onDispose;

        public InputSubscription(Action onDispose) => _onDispose = onDispose;

        public void Dispose() {
            _onDispose?.Invoke();
            _onDispose = null;
        }
    }
}