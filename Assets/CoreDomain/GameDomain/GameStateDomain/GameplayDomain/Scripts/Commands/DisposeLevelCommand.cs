using CoreDomain.GameDomain.GameStateDomain.GamePlayDomain.Scripts.Services.LevelCancellationToken;
using CoreDomain.GameDomain.Scripts.Inputs;
using CoreDomain.Scripts.Services.CommandFactory;

namespace CoreDomain.GameDomain.GameStateDomain.GamePlayDomain.Scripts.Commands {
    public class DisposeLevelCommand : BaseCommand, ICommandVoid {
        private ILevelCancellationTokenService _levelCancellationTokenService;
        private IInputManager _inputManager;

        private bool _shouldReleaseFromMemory;

        public DisposeLevelCommand SetShouldReleaseAssetsFromMemory(bool shouldReleaseFromMemory) {
            _shouldReleaseFromMemory = shouldReleaseFromMemory;
            return this;
        }

        public override void ResolveDependencies() {
            _levelCancellationTokenService = _diContainer.Resolve<ILevelCancellationTokenService>();
            _inputManager = _diContainer.Resolve<IInputManager>();
        }

        public void Execute() {
            _levelCancellationTokenService.CancelCancellationToken();
            _inputManager.DisablePLayerInput();
        }
    }
}
