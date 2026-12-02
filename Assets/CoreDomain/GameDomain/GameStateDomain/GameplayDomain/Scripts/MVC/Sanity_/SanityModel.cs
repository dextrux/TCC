
using System;

public class SanityModel
{
    public float MaxSanity { get; private set; }
    public float CurrentSanity { get; private set; }

    public bool IsCrazy => CurrentSanity <= 0f;

    public SanityModel(float maxSanity)
    {
        MaxSanity = Math.Max(1f, maxSanity);
        CurrentSanity = MaxSanity;
    }

    public void ChangeSanity(float amount)
    {
        CurrentSanity = Math.Clamp(
            CurrentSanity + amount,
            0f,
            MaxSanity
        );
    }
}
