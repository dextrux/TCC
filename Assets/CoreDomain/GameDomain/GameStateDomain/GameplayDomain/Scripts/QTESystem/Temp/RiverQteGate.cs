using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class RiverQteGate : MonoBehaviour
{
    [Header("Referências do QTE")]
    [SerializeField] private Behaviour qteTriggerComponent; // Ex: arraste seu QteTrigger aqui
    [SerializeField] private GameObject qtePromptOrZoneObject; // Opcional: indicador visual do QTE

    [Header("Detecção do Player")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool autoStartOnEnterWhenUnlocked = false;

    [Header("Eventos")]
    [SerializeField] private UnityEvent onRiverQteUnlocked;
    [SerializeField] private UnityEvent onTriedWithoutMedallion;

    private void OnEnable()
    {
        MedallionState.OnMedallionChanged += HandleMedallionChanged;
        RefreshState(MedallionState.HasMedallion);
    }

    private void OnDisable()
    {
        MedallionState.OnMedallionChanged -= HandleMedallionChanged;
    }

    private void HandleMedallionChanged(bool hasMedallion)
    {
        RefreshState(hasMedallion);
        if (hasMedallion)
        {
            onRiverQteUnlocked?.Invoke();
        }
    }

    private void RefreshState(bool canDoQte)
    {
        if (qteTriggerComponent != null)
        {
            qteTriggerComponent.enabled = canDoQte;
        }

        if (qtePromptOrZoneObject != null)
        {
            qtePromptOrZoneObject.SetActive(canDoQte);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        if (!MedallionState.HasMedallion)
        {
            onTriedWithoutMedallion?.Invoke();
            return;
        }

        if (autoStartOnEnterWhenUnlocked && qteTriggerComponent != null)
        {
            qteTriggerComponent.enabled = true;
        }
    }
}