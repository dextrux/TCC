using UnityEngine;

public class GameplayController : IGameplayController {
    public void EndGame() {
        throw new System.NotImplementedException();
    }

    public void PauseGame() {
        Time.timeScale = 0;
    }

    public void UnpauseGame() {
        Time.timeScale = 1;
    }

    public void ResetGame() {
        throw new System.NotImplementedException();
    }

    public void WinGame() {
        throw new System.NotImplementedException();
    }
}
