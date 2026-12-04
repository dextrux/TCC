namespace CoreDomain.Scripts.Services.NetworkServices
{
    public delegate bool SoundSettingsProvider(int soundId, out float maxLoudness, out bool clientAllowed);
}