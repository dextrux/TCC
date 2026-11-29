using System.Collections;
using TMPro;
using UnityEngine;

public class ConnectionNotificationUI : MonoBehaviour
{
    [SerializeField] private GameObject notificationPanel;
    [SerializeField] private TMP_Text notificationText;
    [SerializeField] private float duration = 10f;

    private Coroutine _hideCoroutine;
    private bool _hasActiveNotification;

    private void Awake()
    {
        if (!_hasActiveNotification && notificationPanel != null)
        {
            notificationPanel.SetActive(false);
        }
    }

    public void ShowNotification(string message)
    {
        _hasActiveNotification = true;

        if (notificationText != null)
        {
            notificationText.text = message;
        }

        if (notificationPanel != null)
        {
            notificationPanel.SetActive(true);
        }

        if (_hideCoroutine != null)
        {
            StopCoroutine(_hideCoroutine);
        }

        _hideCoroutine = StartCoroutine(HideAfterDelay());
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(duration);

        _hasActiveNotification = false;

        if (notificationPanel != null)
        {
            notificationPanel.SetActive(false);
        }

        _hideCoroutine = null;
    }
}