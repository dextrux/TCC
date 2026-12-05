
using System.Threading;
using CoreDomain.GameDomain.GameStateDomain.LobbyDomain.Scripts.Commands.EntryPoint;
using CoreDomain.GameDomain.Scripts.States.LobbyState;
using CoreDomain.Scripts.CoreInitiator.Base;
using CoreDomain.Scripts.Mvc.LoadingScreen;
using CoreDomain.Scripts.Services.CommandFactory;
using CoreDomain.Scripts.Services.InitiatorInvokerService;
using CoreDomain.Scripts.Services.SceneService;
using CoreDomain.Scripts.Utils;
using UnityEngine;

namespace CoreDomain.GameDomain.GameStateDomain.LobbyDomain.Scripts.Initiator {
    public class LobbyInitiator : ISceneInitiator, ILobbyInitiator {
        private readonly ICommandFactory _commandFactory;
        private readonly ISceneInitiatorsService _sceneInitiatorsService;
        private readonly ILobbyController _lobbyController;
        private readonly IInputService _inputService;
        private readonly ILoadingScreenController _loadingScreenController;

        public ScenesType SceneType => ScenesType.LobbyScene;

        public LobbyInitiator(ICommandFactory commandFactory, ISceneInitiatorsService sceneInitiatorsService,
            ILobbyController lobbyController, IInputService inputService, ILoadingScreenController loadingScreenController) {
            _sceneInitiatorsService = sceneInitiatorsService;
            _commandFactory = commandFactory;
            _lobbyController = lobbyController;
            _inputService = inputService;
            _loadingScreenController = loadingScreenController;

            _sceneInitiatorsService.RegisterInitiator(this);
        }

        public async Awaitable LoadEntryPoint(IInitiatorEnterData enterDataObject, CancellationTokenSource cancellationTokenSource) {
            var enterData = (LobbyInitiatorEnterData)enterDataObject;
            await _commandFactory.CreateCommandAsync<EnterLobbyStateCommand>().SetEnterData().Execute(cancellationTokenSource);

            Time.timeScale = 1f;
            _loadingScreenController.Hide();

            Debug.Log("[LOBBY] Lobby carregado. Tela de loading desativada.");
        }

        public Awaitable StartEntryPoint(IInitiatorEnterData enterDataObject, CancellationTokenSource cancellationTokenSource) {
            _inputService.EnableUIInput();
            return AwaitableUtils.CompletedTask;
        }

        public Awaitable InitExitPoint(CancellationTokenSource cancellationTokenSource) {
            _lobbyController.Dispose();

            _sceneInitiatorsService.UnregisterInitiator(this);

            _commandFactory.CreateCommandVoid<ExitLobbyStateCommand>().Execute();

            return AwaitableUtils.CompletedTask;
        }
    }
}
