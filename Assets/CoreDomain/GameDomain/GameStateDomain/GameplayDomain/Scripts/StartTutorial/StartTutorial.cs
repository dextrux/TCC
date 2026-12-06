using UnityEngine;
using UnityEngine.UI;

public class StartTutorial : MonoBehaviour, IStartTutorial {
    [SerializeField] private GameObject _tutorialContainer;
    [SerializeField] private GameObject[] _tutorialsContainer;
    [SerializeField] private Button _nextBtn;
    [SerializeField] private Button _previousBtn;

    private int _index = 0;

    public void HideTutorial() {
        _tutorialContainer.SetActive(false);
    }

    public void ShowTutorial() {
        _tutorialContainer.SetActive(true);
    }

    public void NextPage() {
        _tutorialsContainer[_index].SetActive(false);
        _index++;
        if (_tutorialsContainer.Length >= _index) _index = 0;
        _tutorialsContainer[_index].SetActive(true);
    }

    public void PreviousPage() {
        _tutorialsContainer[_index].SetActive(false);
        _index--;
        if (_tutorialsContainer.Length < 0) _index = _tutorialsContainer.Length - 1;
        _tutorialsContainer[_index].SetActive(true);
    }

    private void Awake() {
        _tutorialsContainer[_index].SetActive(true);
        _tutorialContainer.SetActive(false);
    }
}
