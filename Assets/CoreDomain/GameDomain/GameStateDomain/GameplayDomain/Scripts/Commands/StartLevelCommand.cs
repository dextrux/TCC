
using System.Threading;
using CoreDomain.GameDomain.GameStateDomain.GamePlayDomain.Scripts.Services.LevelCancellationToken;
using CoreDomain.GameDomain.Scripts.States.GamePlayState;
using CoreDomain.Scripts.Services.CommandFactory;
using UnityEngine;

namespace CoreDomain.GameDomain.GameStateDomain.GamePlayDomain.Scripts.Commands {
    public class StartLevelCommand : BaseCommand, ICommandAsync {
        private LoadLevelCommandData _commandData;
        private ILevelCancellationTokenService _levelCancellationTokenService;
        private ILevelScenarioController _levelScenarioController;
        private IStartTutorial _startTutorial;
        private IInputService _inputService;

        private GamePlayInitatorEnterData _enterData;

        public StartLevelCommand SetEnterData(GamePlayInitatorEnterData enterData) {
            _enterData = enterData;
            return this;
        }

        public override void ResolveDependencies() {
            _levelCancellationTokenService = _diContainer.Resolve<ILevelCancellationTokenService>();
            _levelScenarioController = _diContainer.Resolve<ILevelScenarioController>();
            _startTutorial = _diContainer.Resolve<IStartTutorial>();
            _inputService = _diContainer.Resolve<IInputService>();
        }

        public async Awaitable Execute(CancellationTokenSource cancellationTokenSource) {
            _startTutorial.ShowTutorial(_inputService);
            //Inserir await para iniciar a fase com algum comando
            //Os NoiseListeners serao registrados pelo GamePlayInitiator apos iniciar a sessao.
        }
    }
}
