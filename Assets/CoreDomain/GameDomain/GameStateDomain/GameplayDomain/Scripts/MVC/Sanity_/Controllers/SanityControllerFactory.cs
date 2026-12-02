
using System;
using CoreDomain.Scripts.Services.UpdateService;

public class SanityControllerFactory
{
    private readonly SanitySettings _settings;
    private readonly IUpdateSubscriptionService _updateService;

    public SanityControllerFactory(
        SanitySettings settings,
        IUpdateSubscriptionService updateService)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _updateService = updateService ?? throw new ArgumentNullException(nameof(updateService));
    }

    public SanityController Create(SanityPlayerView view)
    {
        if (view == null)
            throw new ArgumentNullException(nameof(view));

        SanityModel model = new SanityModel(_settings.MaxSanity);

        SanityController controller = new SanityController(
            model,
            view,
            _settings,
            _updateService
        );

        controller.Setup();

        return controller;
    }
}
