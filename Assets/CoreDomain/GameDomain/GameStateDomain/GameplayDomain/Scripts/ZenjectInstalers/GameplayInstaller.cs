using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.GameplayNetwork;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.Initiator;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.Initiators;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.InventorySystem.Interface;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.InventorySystem.ScriptableObject;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.InventorySystem.Services;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.MVC.Enemy.Services;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.MVC.Object.Services;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.NoiseSystem.Datas;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.NoiseSystem.Interfaces;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.NoiseSystem.Services;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.OfferingsUI;
using CoreDomain.GameDomain.GameStateDomain.GamePlayDomain.Scripts.Services.LevelCancellationToken;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.UI.OfferingsUI;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.HidingSystem;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.HidingSystem.Interfaces;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.MVC.InGameUI;
using UnityEngine;
using Zenject;

public class GameplayInstaller : MonoInstaller
{
    [Header("Configurações")]
    [SerializeField] private NoiseDecaySettings noiseDecaySettings;
    [SerializeField] private InventoryConfigurationSo _inventoryConfiguration;
    [SerializeField] private ItemCatalogSo _itemCatalogSo;
    [SerializeField] private OfferingUiMappingSo _offeringUiMapping;
    [SerializeField] private InGameUIView _inGameUIView;
    [SerializeField] private StartTutorial _startTutorial;

    [Header("Sanidade")]
    [SerializeField] private SanitySettings _sanitySettings;

    public override void InstallBindings()
    {
        BindServices();
        BindControllers();
    }

    private void BindServices()
    {
        Container.BindInterfacesTo<LevelCancellationTokenService>()
            .AsSingle().NonLazy();

        Container.Bind<IGamePlayInitiator>()
            .To<GamePlayInitiator>().AsSingle().NonLazy();

        Container.Bind<NoiseDecaySettings>()
            .FromInstance(noiseDecaySettings).AsSingle();

        Container.Bind<INoiseManager>()
            .To<NoiseManager>().AsSingle();

        Container.BindInstance(_inventoryConfiguration).AsSingle();
        Container.BindInstance(_itemCatalogSo).AsSingle();
        Container.BindInstance(_offeringUiMapping).AsSingle();
        Container.Bind<IInventoryManager>().To<InventoryManager>().AsSingle();
        Container.Bind<ObjectFactory>().AsSingle();
        Container.Bind<EnemyFactory>().AsSingle();

        Container.Bind<IGameplayNetworkBridge>()
            .To<GameplayNetworkBridge>().AsSingle();

        // Sistema de sanidade
        Container.Bind<SanitySettings>()
            .FromInstance(_sanitySettings).AsSingle();

        Container.Bind<SanityControllerFactory>()
            .AsSingle();

        //Hinding system
        Container.Bind<HidingZoneAddressableLoader>()
        .AsSingle();

        Container.Bind<IHidingService>()
        .To<HidingService>()
        .AsSingle();
        
        Container.Bind<IInGameUIView>().FromInstance(_inGameUIView).AsSingle();
        Container.Bind<IStartTutorial>().FromInstance(_startTutorial).AsSingle();
    }

    private void BindControllers()
    {
        Container.BindInterfacesTo<HidingSystemEntryPoint>().AsSingle().NonLazy();
        Container.BindInterfacesTo<LevelScenarioController>().AsSingle().NonLazy();
        Container.BindInterfacesTo<WorldObjectSpawner>().AsSingle();
        Container.BindInterfacesTo<WorldEnemySpawner>().AsSingle();
        Container.BindInterfacesTo<InventoryActionManager>().AsSingle();
        Container.Bind<IPlayerController>().To<PlayerController>().AsSingle();
        Container.Bind<IGameplayController>().To<GameplayController>().AsSingle();
        Container.BindInterfacesTo<IngameUIController>().AsSingle().WithArguments<IInGameUIView>(_inGameUIView).NonLazy();
        Container.BindInterfacesAndSelfTo<OfferingsUIBinder>().AsSingle().NonLazy();
        Container.BindInterfacesTo<DeathScreenEffectBridge>().AsSingle().NonLazy();
    }
}
