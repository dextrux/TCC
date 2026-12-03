
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class QuickTimeEventUI : MonoBehaviour
{
    [Header("Referências da interface")]
    [SerializeField] private GameObject qtePanel;
    [SerializeField] private TMP_Text qteText;
    [SerializeField] private Slider timerSlider;

    [Header("Configuração")]
    [SerializeField] private float resultDisplayTime = 2f;

    private Coroutine hideCoroutine;

    private void Awake()
    {
        if (qtePanel != null)
            qtePanel.SetActive(false);

        if (timerSlider != null)
            timerSlider.gameObject.SetActive(false);
    }

    public void ShowInteractionPrompt()
    {
        StopHideCoroutine();

        if (qtePanel != null)
            qtePanel.SetActive(true);

        if (qteText != null)
            qteText.text = "PRESSIONE F PARA INTERAGIR";

        if (timerSlider != null)
            timerSlider.gameObject.SetActive(false);
    }

    public void HideInteractionPrompt()
    {
        if (qtePanel != null)
            qtePanel.SetActive(false);
    }

    public void ShowLetter(string letter)
    {
        StopHideCoroutine();

        if (qtePanel != null)
            qtePanel.SetActive(true);

        if (qteText != null)
            qteText.text = letter;

    
        if (timerSlider != null)
        {
            timerSlider.gameObject.SetActive(true);
            timerSlider.value = 1f;
        }
    }

    public void UpdateTimer(float normalizedTime)
    {
        if (timerSlider != null)
            timerSlider.value = Mathf.Clamp01(normalizedTime);
    }

    public void ShowWaiting()
    {
        StopHideCoroutine();

        if (qtePanel != null)
            qtePanel.SetActive(true);

        if (qteText != null)
            qteText.text = "AGUARDANDO OUTRO JOGADOR...";

        if (timerSlider != null)
            timerSlider.gameObject.SetActive(false);
    }

    public void ShowResult(string message)
    {
        StopHideCoroutine();

        if (qtePanel != null)
            qtePanel.SetActive(true);

        if (qteText != null)
            qteText.text = message;

        if (timerSlider != null)
            timerSlider.gameObject.SetActive(false);

        hideCoroutine = StartCoroutine(HideAfterDelay());
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(resultDisplayTime);

        if (qtePanel != null)
            qtePanel.SetActive(false);

        hideCoroutine = null;
    }

    private void StopHideCoroutine()
    {
        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
            hideCoroutine = null;
        }
    }

    public void HideQTE()
    {
        StopHideCoroutine();

        if (qtePanel != null)
            qtePanel.SetActive(false);
    }
}
