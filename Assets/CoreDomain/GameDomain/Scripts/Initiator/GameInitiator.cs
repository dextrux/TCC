
using System.Threading;
using CoreDomain.GameDomain.Scripts.States.LobbyState;
using CoreDomain.Scripts.CoreInitiator;
using CoreDomain.Scripts.CoreInitiator.Base;
using CoreDomain.Scripts.Mvc.LoadingScreen;
using CoreDomain.Scripts.Services.InitiatorInvokerService;
using CoreDomain.Scripts.Services.SceneService;
using CoreDomain.Scripts.Services.StateMachineService;
using CoreDomain.Scripts.Utils;
using UnityEngine;

namespace CoreDomain.GameDomain.Scripts.GameInitiator
{
    public class GameInitiator : ISceneInitiator, IGameInitiator
    {
        private readonly IStateMachineService _stateMachine;
        private readonly ILoadingScreenController _loadingScreenController;
        private readonly LobbyState.Factory _lobbyStateFactory;
        private readonly ISceneInitiatorsService _sceneInitiatorsService;

        public ScenesType SceneType => ScenesType.GameScene;

<<<<<<< Updated upstream
        public GameInitiator(IStateMachineService stateMachine, LobbyState.Factory lobbyStateFactory,
            ILoadingScreenController loadingScreenController, ISceneInitiatorsService sceneInitiatorsService) {
=======
        public GameInitiator(IStateMachineService stateMachine, LobbyState.Factory lobbyStateFactory, ILoadingScreenController loadingScreenController, ISceneInitiatorsService sceneInitiatorsService)
        {
>>>>>>> Stashed changes
            _stateMachine = stateMachine;
            _lobbyStateFactory = lobbyStateFactory;
            _loadingScreenController = loadingScreenController;
            _sceneInitiatorsService = sceneInitiatorsService;
<<<<<<< Updated upstream
=======

>>>>>>> Stashed changes
            _sceneInitiatorsService.RegisterInitiator(this);
        }

        public async Awaitable LoadEntryPoint(IInitiatorEnterData enterDataObject, CancellationTokenSource cancellationTokenSource)
        {
            var enterData = (GameInitiatorEnterData)enterDataObject;

            _ = _loadingScreenController.SetLoadingSlider(0.5f, cancellationTokenSource);
<<<<<<< Updated upstream
            //To-Do colocar um load real assincono do level
            //await _levelsDataService.LoadLevelsData(cancellationTokenSource);
=======

>>>>>>> Stashed changes
            await _stateMachine.EnterInitialGameState(_lobbyStateFactory.Create(new LobbyInitiatorEnterData()), cancellationTokenSource);
        }

        public Awaitable StartEntryPoint(IInitiatorEnterData enterDataObject, CancellationTokenSource cancellationTokenSource)
        {
            return AwaitableUtils.CompletedTask;
        }

        public Awaitable InitExitPoint(CancellationTokenSource cancellationTokenSource)
        {
            _sceneInitiatorsService.UnregisterInitiator(this);

            return AwaitableUtils.CompletedTask;
        }
    }
}
