using System;
using System.Collections.Generic;
using CoreDomain.GameDomain.Scripts.AudioSystem.Datas;
using CoreDomain.GameDomain.Scripts.AudioSystem.Interfaces;
using UnityEngine;
using UnityEngine.Audio;

namespace CoreDomain.GameDomain.Scripts.AudioSystem.Services
{
    [System.Serializable]
    public class AudioManager : IAudioManager
    {
        private readonly IAudioSourcePool _pool;
        private readonly AudioEventRegistry _registry;
        private readonly AudioMixer _mixer;
        private readonly List<AudioSourcePooled> _activeSources = new();

        private const string ParamMaster = "MasterVolume";
        private const string ParamSfx = "SfxVolume";
        private const string ParamVoice = "VoiceVolume";
        private const string ParamAmbient = "EnvironmentVolume";
        private const string ParamMusic = "MusicVolume";

        public AudioManager(IAudioSourcePool pool, AudioEventRegistry registry, AudioMixer mixer)
        {
            _pool = pool;
            _registry = registry;
            _mixer = mixer;
        }

        public void PlayAtPosition(AudioEvent audioEvent, Vector3 position, float volumeMultiplier = 1f, Action onFinished = null)
        {
            if (audioEvent == null) return;

            var source = _pool.GetSource();
            _activeSources.Add(source);
            source.Play(audioEvent, position, volumeMultiplier, () => OnSourceFinished(source, onFinished));
        }

        public void PlayUI(AudioEvent audioEvent, Action onFinished = null)
        {
            if (audioEvent == null) return;

            var source = _pool.GetSource();
            _activeSources.Add(source);
            source.Play2D(audioEvent, 1f, () => OnSourceFinished(source, onFinished));
        }

        public void ReportSignal(AudioSignal audioSignal)
        {
           //Debug.Log($"Sinal de audio reportado do game object {audioSignal.Source} na posicao {audioSignal.Position} | volume x{audioSignal.VolumeMultiplier:0.00}");

            var audioEvent = _registry.GetById(audioSignal.Id);
            if (audioEvent == null)
            {
                Debug.Log($"AudioEvent {audioSignal.Id} nao encontrado");
                return;
            }

            PlayAtPosition(audioEvent, audioSignal.Position, audioSignal.VolumeMultiplier);
        }

        public bool TryGetNetworkSettings(AudioEventId id, out float maxLoudness, out bool allowedFromClient)
        {
            maxLoudness = 0f;
            allowedFromClient = false;

            var audioEvent = _registry.GetById(id);
            if (audioEvent == null) return false;

            maxLoudness = audioEvent.MaxLoudness;
            allowedFromClient = audioEvent.AllowedFromClient;
            return true;
        }

        public void SetCategoryVolume(AudioCategory category, float volume)
        {
            var param = GetMixerParam(category);
            if (string.IsNullOrEmpty(param)) return;

            _mixer.SetFloat(param, LinearToDecibel(volume));
        }

        // Para so os sons da categoria pedida (antes parava todos, de qualquer categoria)
        public void StopAll(AudioCategory category)
        {
            var toStop = new List<AudioSourcePooled>();

            foreach (var src in _activeSources)
            {
                if (src != null && src.Category == category)
                    toStop.Add(src);
            }

            // Stop() devolve a fonte ao pool e dispara OnSourceFinished, que a remove de _activeSources
            foreach (var src in toStop)
                src.Stop();

            _activeSources.RemoveAll(src => src == null);
        }

        // Tira a fonte da lista de ativas (antes ela ficava la para sempre) e avisa quem pediu o som
        private void OnSourceFinished(AudioSourcePooled source, Action onFinished)
        {
            _activeSources.Remove(source);
            onFinished?.Invoke();
        }

        private string GetMixerParam(AudioCategory category) => category switch
        {
            AudioCategory.Master => ParamMaster,
            AudioCategory.Sfx => ParamSfx,
            AudioCategory.Voice => ParamVoice,
            AudioCategory.Ambient => ParamAmbient,
            AudioCategory.Music => ParamMusic,
            _ => null
        };

        private float LinearToDecibel(float linear) =>
            linear <= 0.0001f ? -80f : Mathf.Log10(linear) * 20f;
    }
}