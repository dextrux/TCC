using UnityEngine;
using UnityEngine.UI;

public class StartTutorial : MonoBehaviour, IStartTutorial {
    [SerializeField] private GameObject _tutorialContainer;
    [SerializeField] private GameObject[] _tutorialsContainer;
    [SerializeField] private Button _nextBtn;
    [SerializeField] private Button _previousBtn;

    private IInputService _inputService;
    private int _index = 0;

    public void HideTutorial() {
        _tutorialContainer.SetActive(false);
        _inputService.EnablePlayerInput();
    }

    public void ShowTutorial(IInputService inputService) {
        _inputService = inputService;
        _inputService.EnableUIInput();
        for (int i = 0; i < _tutorialsContainer.Length; i++) {
            _tutorialsContainer[i].SetActive(false);
        }
        _tutorialsContainer[0].SetActive(true);
        _tutorialContainer.SetActive(true);
        _nextBtn.onClick.AddListener(NextPage);
        _previousBtn.onClick.AddListener(PreviousPage);
    }

    public void NextPage() {
        _tutorialsContainer[_index].SetActive(false);
        _index++;
        if (_tutorialsContainer.Length <= _index) HideTutorial();
        else _tutorialsContainer[_index].SetActive(true);
    }

    public void PreviousPage() {
        if (_index <= 0) return;
        _tutorialsContainer[_index].SetActive(false);
        _index--;
        _tutorialsContainer[_index].SetActive(true);
    }
}
