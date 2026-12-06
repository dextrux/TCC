using Mirror;
using System;
using UnityEngine;
using Zenject;

public class SanityPlayerView : NetworkBehaviour
{
    [SyncVar]
    private float _maxSanity = 100f;

    [SyncVar(hook = nameof(OnSanityChanged))]
    private float _currentSanity = 100f;

    [SyncVar(hook = nameof(OnCrazyStateChanged))]
    private bool _isCrazy;

    private SanityControllerFactory _factory;
    private SanityController _controller;

    public float CurrentSanity => _currentSanity;
    public float MaxSanity => _maxSanity;
    public bool IsCrazy => _isCrazy;

    /// <summary>Sanidade = 0 (sem sanidade) a 1 (cheia).</summary>
    public float NormalizedSanity => _maxSanity > 0f ? Mathf.Clamp01(_currentSanity / _maxSanity) : 0f;

    public event Action<float> SanityChanged;
    public event Action<bool> CrazyStateChanged;

    [Inject]
    public void Construct(SanityControllerFactory factory)
    {
        _factory = factory;
    }

    public override void OnStartServer()
    {
        base.OnStartServer();

        if (_factory == null)
        {
            Debug.LogError("[SANITY] SanityControllerFactory não foi injetada!");
            return;
        }

        _controller = _factory.Create(this);

        Debug.Log($"[SANITY] Jogador inicializado no servidor. NetId={netId}");
    }

    public override void OnStopServer()
    {
        _controller?.Dispose();
        _controller = null;

        Debug.Log("[SANITY] SanityController finalizado");

        base.OnStopServer();
    }

    [Server]
    public void ServerSetMaxSanity(float value)
    {
        _maxSanity = Mathf.Max(1f, value);
    }

    [Server]
    public void ServerUpdateSanity(float value, bool isCrazy)
    {
        _currentSanity = value;
        _isCrazy = isCrazy;
    }

    private void OnSanityChanged(float oldValue, float newValue)
    {
        SanityChanged?.Invoke(newValue);
    }

    private void OnCrazyStateChanged(bool oldValue, bool newValue)
    {
        CrazyStateChanged?.Invoke(newValue);
    }
    
    private void OnGUI()
    {
        if (!isLocalPlayer)
            return;

        float x = 20f;
        float y = Screen.height - 85f;

        GUI.Box(new Rect(x, y, 220, 65), "SANIDADE");

        GUI.Label(
            new Rect(x + 15f, y + 25f, 200f, 25f),
            $"Sanidade atual: {_currentSanity:0.0}"
        );
    }
}