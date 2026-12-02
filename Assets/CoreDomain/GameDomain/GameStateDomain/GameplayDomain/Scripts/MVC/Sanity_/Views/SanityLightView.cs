
using System.Collections.Generic;
using UnityEngine;

public class SanityLightView : MonoBehaviour
{
    private static readonly List<SanityLightView> _activeLights = new();

    [Header("Configuração da luz")]
    [SerializeField] private float innerRadius = 4f;
    [SerializeField] private float outerRadius = 10f;

    [Header("Recuperação de sanidade")]
    [SerializeField] private float centerRegeneration = 10f;
    [SerializeField] private float edgeRegeneration = 5f;

    public static IReadOnlyList<SanityLightView> ActiveLights => _activeLights;

    public Vector3 Position => transform.position;

    public float InnerRadius => innerRadius;
    public float OuterRadius => outerRadius;
    public float CenterRegeneration => centerRegeneration;
    public float EdgeRegeneration => edgeRegeneration;

    private void OnEnable()
    {
        if (!_activeLights.Contains(this))
            _activeLights.Add(this);
    }

    private void OnDisable()
    {
        _activeLights.Remove(this);
    }

    public float GetDistance(Vector3 position)
    {
        return Vector3.Distance(Position, position);
    }

    private void OnDrawGizmosSelected()
    {
        // Área interna: recuperação forte
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, innerRadius);

        // Área externa: recuperação fraca
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, outerRadius);
    }
}
