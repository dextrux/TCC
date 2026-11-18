using CoreDomain.Scripts.Services.CommandFactory;
using CoreDomain.Scripts.Utils;
using System.Threading;
using UnityEngine;

public class MovePlayerCommand : BaseCommand, ICommandVoid {
    private MovePlayerCommandData _commandData;
    private IPlayerController _playerController;

    public MovePlayerCommand SetEnterData(MovePlayerCommandData commandData) {
        _commandData = commandData;
        return this;
    }
    public override void ResolveDependencies() {
        _playerController = _diContainer.Resolve<IPlayerController>();
    }

    public void Execute() {
        _playerController.SetMovementInput(_commandData.MovementInput);
    }
}
