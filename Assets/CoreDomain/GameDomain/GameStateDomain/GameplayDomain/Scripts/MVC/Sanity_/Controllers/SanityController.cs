using System;
using CoreDomain.Scripts.Services.UpdateService;
using UnityEngine;

public class SanityController : IUpdatable, IDisposable
{
    private readonly SanityModel _model;
    private readonly SanityPlayerView _view;
    private readonly SanitySettings _settings;
    private readonly IUpdateSubscriptionService _updateService;

    private bool _wasCrazy;

    public SanityController(
        SanityModel model,
        SanityPlayerView view,
        SanitySettings settings,
        IUpdateSubscriptionService updateService)
    {
        _model = model ?? throw new ArgumentNullException(nameof(model));
        _view = view ?? throw new ArgumentNullException(nameof(view));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _updateService = updateService ?? throw new ArgumentNullException(nameof(updateService));
    }

    public void Setup()
    {
        _view.ServerSetMaxSanity(_model.MaxSanity);

        _view.ServerUpdateSanity(
            _model.CurrentSanity,
            _model.IsCrazy
        );

        _updateService.RegisterUpdatable(this);
    }

    public void ManagedUpdate()
    {
        float change = CalculateSanityChange();

        if (change != 0f)
        {
            _model.ChangeSanity(change * Time.deltaTime);
        }

        bool isCrazy = _model.IsCrazy;

        if (isCrazy && !_wasCrazy)
        {
            Debug.Log("[SANITY] Jogador enlouqueceu!");
        }

        if (!isCrazy && _wasCrazy)
        {
            Debug.Log("[SANITY] Jogador recuperou a sanidade!");
        }

        _wasCrazy = isCrazy;

        _view.ServerUpdateSanity(
            _model.CurrentSanity,
            isCrazy
        );
    }

    private float CalculateSanityChange()
    {
        float strongestRegeneration = 0f;
        Vector3 playerPosition = _view.transform.position;

        foreach (SanityLightView light in SanityLightView.ActiveLights)
        {
            if (light == null)
                continue;

            float distance = light.GetDistance(playerPosition);

            if (distance <= light.InnerRadius)
            {
                strongestRegeneration = Mathf.Max(
                    strongestRegeneration,
                    light.CenterRegeneration
                );
            }
            else if (distance <= light.OuterRadius)
            {
                strongestRegeneration = Mathf.Max(
                    strongestRegeneration,
                    light.EdgeRegeneration
                );
            }
        }

        if (strongestRegeneration > 0f)
            return strongestRegeneration;

        return -_settings.DecreaseRate;
    }

    public void Dispose()
    {
        _updateService.UnregisterUpdatable(this);
    }
}