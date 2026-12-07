using System;
using UnityEngine;

public static class MedallionState
{
    public static bool HasMedallion { get; private set; }
    public static event Action<bool> OnMedallionChanged;

    public static void Collect()
    {
        if (HasMedallion) return;
        HasMedallion = true;
        OnMedallionChanged?.Invoke(true);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        HasMedallion = false;
        OnMedallionChanged = null;
    }
}