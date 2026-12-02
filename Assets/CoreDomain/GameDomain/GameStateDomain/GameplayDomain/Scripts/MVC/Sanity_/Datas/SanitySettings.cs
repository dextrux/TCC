
using UnityEngine;

[CreateAssetMenu(
    fileName = "SanitySettings",
    menuName = "Gameplay/Sanity/Sanity Settings"
)]
public class SanitySettings : ScriptableObject
{
    [Header("Sanidade")]
    [SerializeField] private float maxSanity = 100f;
    [SerializeField] private float decreaseRate = 5f;

    [Header("Recuperação de luz")]
    [SerializeField] private float centerRegeneration = 10f;
    [SerializeField] private float edgeRegeneration = 5f;

    [Header("Distância da luz")]
    [SerializeField] private float innerRadius = 4f;
    [SerializeField] private float outerRadius = 10f;

    public float MaxSanity => maxSanity;
    public float DecreaseRate => decreaseRate;
    public float CenterRegeneration => centerRegeneration;
    public float EdgeRegeneration => edgeRegeneration;
    public float InnerRadius => innerRadius;
    public float OuterRadius => outerRadius;
}
