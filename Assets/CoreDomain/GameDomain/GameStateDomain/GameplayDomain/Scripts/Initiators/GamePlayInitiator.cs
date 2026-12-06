using CoreDomain.GameDomain.GameStateDomain.GamePlayDomain.Scripts.Commands.EntryPoint;
using System.Threading;
using CoreDomain.GameDomain.GameStateDomain.GamePlayDomain.Scripts.Commands;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.GameplayNetwork;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.Initiator;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.MVC.Enemy.Interface;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.MVC.Object.Interface;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.NoiseSystem.Interfaces;
using CoreDomain.GameDomain.Scripts.States.GamePlayState;
using CoreDomain.Scripts.CoreInitiator.Base;
using CoreDomain.Scripts.Services.CommandFactory;
using CoreDomain.Scripts.Services.InitiatorInvokerService;
using CoreDomain.Scripts.Services.SceneService;
using CoreDomain.Scripts.Utils;
using UnityEngine;
using CoreDomain.Scripts.Services.NetworkServices;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.InventorySystem.Interface;
using CoreDomain.GameDomain.Scripts.AudioSystem.Interfaces;
using UnityEngine.SceneManagement;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.Initiators
{
    public class GamePlayInitiator : ISceneInitiator, IGamePlayInitiator
    {
        private readonly ICommandFactory _commandFactory;
        private readonly ISceneInitiatorsService _sceneInitiatorsService;
        private readonly INetworkSoundService _networkSoundService;
        private readonly INetworkInventoryService _networkInventoryService;
        private readonly IInventoryManager _inventoryManager;
        private readonly IInventoryActionManager _inventoryActionManager;
        private readonly IAudioManager _audioManager;
        private readonly IGameplayNetworkBridge _gameplayNetworkBridge;
        private readonly INetworkService _networkService;
        private readonly INoiseManager _noiseManager;
        private readonly ILevelScenarioController _levelScenarioController;
        private readonly IWorldObjectSpawner _worldObjectSpawner;
        private readonly IWorldEnemySpawner _worldEnemySpawner;
        private readonly IInputService _inputService;

        public ScenesType SceneType => ScenesType.GamePlayScene;

        public GamePlayInitiator(
            ICommandFactory commandFactory,
            ISceneInitiatorsService sceneInitiatorsService,
            INetworkSoundService networkSoundService,
            IAudioManager audioManager,
            INoiseManager noiseManager,
            ILevelScenarioController levelScenarioController,
            IGameplayNetworkBridge gameplayNetworkBridge,
            INetworkService networkService,
            INetworkInventoryService networkInventoryService,
            IInventoryManager inventoryManager,
            IWorldObjectSpawner worldObjectSpawner,
            IInventoryActionManager inventoryActionManager,
            IWorldEnemySpawner worldEnemySpawner,
            IInputService inputService)
        {
            _commandFactory = commandFactory;
            _sceneInitiatorsService = sceneInitiatorsService;
            _networkSoundService = networkSoundService;
            _audioManager = audioManager;
            _gameplayNetworkBridge = gameplayNetworkBridge;
            _networkService = networkService;
            _noiseManager = noiseManager;
            _levelScenarioController = levelScenarioController;
            _worldObjectSpawner = worldObjectSpawner;
            _worldEnemySpawner = worldEnemySpawner;
            _sceneInitiatorsService.RegisterInitiator(this);
            _inputService = inputService;
        }

        public async Awaitable LoadEntryPoint(
            IInitiatorEnterData enterDataObject,
            CancellationTokenSource cancellationTokenSource)
        {
            GamePlayInitatorEnterData enterData =
                (GamePlayInitatorEnterData)enterDataObject;

            Scene gameplayScene = SceneManager.GetSceneByName(
                ScenesType.GamePlayScene.ToString()
            );

            Debug.Log(
                $"[NETCODE][SCENE] GamePlayScene | isLoaded={gameplayScene.isLoaded} | frame={Time.frameCount}"
            );

            Debug.Log(
                $"[NETCODE][SCENE] LEVEL LOAD INICIADO | address={enterData.LevelToEnter} | frame={Time.frameCount}"
            );

            await _commandFactory
                .CreateCommandAsync<LoadGamePlayStateCommand>()
                .SetEnterData(enterData)
                .Execute(cancellationTokenSource);

            LevelScenarioView loadedLevel =
                _levelScenarioController.CurrentLevelView;

            if (loadedLevel != null &&
                loadedLevel.gameObject.scene.IsValid() &&
                loadedLevel.gameObject.scene.isLoaded)
            {
                Debug.Log(
                    $"[NETCODE][SCENE] LEVEL LOAD CONCLUIDO | scene={loadedLevel.gameObject.scene.name} | isLoaded={loadedLevel.gameObject.scene.isLoaded} | frame={Time.frameCount}"
                );
            }
            else
            {
                Debug.LogError(
                    $"[NETCODE][SCENE] LEVEL LOAD INCOMPLETO | address={enterData.LevelToEnter} | frame={Time.frameCount}"
                );
            }
        }

        public async Awaitable StartEntryPoint(
            IInitiatorEnterData enterDataObject,
            CancellationTokenSource cancellationTokenSource)
        {
            var enterData = (GamePlayInitatorEnterData)enterDataObject;

            bool offline =
                enterData.SessionMode == NetworkSessionMode.Offline;

            bool host =
                enterData.SessionMode == NetworkSessionMode.Host;

            _gameplayNetworkBridge.Configure(offline);

            await _commandFactory
                .CreateCommandAsync<StartGamePlayStateCommand>()
                .SetEnterData(enterData)
                .Execute(cancellationTokenSource);

            LevelScenarioView levelView =
                _levelScenarioController.CurrentLevelView;

            if (levelView == null ||
                !levelView.gameObject.scene.IsValid() ||
                !levelView.gameObject.scene.isLoaded)
            {
                Debug.LogError(
                    $"[NETCODE][SCENE] GAMEPLAY NAO PRONTA | spawn bloqueado | mode={enterData.SessionMode} | frame={Time.frameCount}"
                );

                return;
            }

            Debug.Log(
                $"[NETCODE][SCENE] GAMEPLAY SCENE VALIDADA | scene={levelView.gameObject.scene.name} | mode={enterData.SessionMode} | frame={Time.frameCount}"
            );

            // Somente Offline e Host processam a percepção de ruído pela IA.
            if (offline || host)
            {
                levelView.Setup(_noiseManager);
            }

            // Somente o Host cria objetos e inimigos.
            if (host)
            {
                _worldObjectSpawner.StartSpawning();
                _worldEnemySpawner.StartSpawning();
            }

            if (!offline)
            {
                Debug.Log(
                    $"[NETCODE][SCENE] GAMEPLAY PREPARADA | autorizando Mirror | mode={enterData.SessionMode} | frame={Time.frameCount}"
                );

                _networkService.NotifyGameplayReady();
            }

            _inputService.EnablePlayerInput();
        }

        public async Awaitable InitExitPoint(
            CancellationTokenSource cancellationTokenSource)
        {
            Debug.Log("[NETCODE][EXIT] Iniciando saida da gameplay.");

            LevelScenarioView levelView =
                _levelScenarioController.CurrentLevelView;

            if (levelView != null)
            {
                levelView.Release();

                Debug.Log(
                    "[NETCODE][EXIT] Solicitando liberacao do nivel."
                );

                _levelScenarioController.DestroyTrack(true);
            }

            _gameplayNetworkBridge.Release();

            Debug.Log(
                "[NETCODE][EXIT] Encerrando a sessao de rede."
            );

            _commandFactory
                .CreateCommandVoid<ExitGamePlayStateCommand>()
                .Execute();

            _sceneInitiatorsService.UnregisterInitiator(this);

            Debug.Log(
                "[NETCODE][EXIT] Finalizada a rotina de saida da gameplay."
            );

            await AwaitableUtils.CompletedTask;
        }
    }
}
