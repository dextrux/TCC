using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class MedallionPickup : MonoBehaviour
{
    [Header("Coleta")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool requireInteractKey = true;
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private bool destroyOnPickup = false;

    [Header("Eventos Opcionais")]
    [SerializeField] private UnityEvent onPickedUp;

    private bool playerInside;
    private bool collected;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag) || collected) return;

        playerInside = true;
        if (!requireInteractKey)
        {
            CollectItem();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(playerTag))
        {
            playerInside = false;
        }
    }

    private void Update()
    {
        if (!playerInside || collected || !requireInteractKey) return;

        if (Input.GetKeyDown(interactKey))
        {
            CollectItem();
        }
    }

    public void CollectItem()
    {
        if (collected) return;
        collected = true;

        MedallionState.Collect();
        onPickedUp?.Invoke();

        if (destroyOnPickup)
        {
            Destroy(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}