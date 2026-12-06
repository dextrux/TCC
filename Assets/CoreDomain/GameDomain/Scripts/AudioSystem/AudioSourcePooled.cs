using System;
using CoreDomain.GameDomain.Scripts.AudioSystem.Datas;
using UnityEngine;

namespace CoreDomain.GameDomain.Scripts.AudioSystem
{
    [RequireComponent(typeof(AudioSource))]
    public class AudioSourcePooled : MonoBehaviour
    {
        public class Factory : Zenject.PlaceholderFactory<AudioSourcePooled> { }

        [SerializeField] private AudioSource source;

        private Action<AudioSourcePooled> _onFinished;   // devolve ao pool
        private Action _onPlayFinished;                  // aviso de quem pediu o som

        public bool IsPlaying => source != null && source.isPlaying;
        public bool IsFree { get; private set; } = true;
        public AudioCategory Category { get; private set; }

        private void Reset() => source = GetComponent<AudioSource>();

        private void Awake()
        {
            if (source == null) source = GetComponent<AudioSource>();
        }

        private void Update()
        {
            if (!IsFree && !source.loop && !source.isPlaying)
                ReturnToPool();
        }

        public void Play(AudioEvent audioEvent, Vector3 position, float volumeMultiplier = 1f, Action onFinished = null)
        {
            if (audioEvent == null) return;

            IsFree = false;
            Category = audioEvent.Category;
            _onPlayFinished = onFinished;
            transform.position = position;

            ConfigureFor3D(audioEvent);
            ApplyCommonSettings(audioEvent, volumeMultiplier);
            source.Play();
        }

        public void Play2D(AudioEvent audioEvent, float volumeMultiplier = 1f, Action onFinished = null)
        {
            if (audioEvent == null) return;

            IsFree = false;
            Category = audioEvent.Category;
            _onPlayFinished = onFinished;

            source.spatialBlend = 0f;
            ApplyCommonSettings(audioEvent, volumeMultiplier);
            source.Play();
        }

        public void Stop()
        {
            if (source.isPlaying) source.Stop();
            ReturnToPool();
        }

        public void SetReturnCallback(Action<AudioSourcePooled> onFinished) => _onFinished = onFinished;

        public void ReturnToPool()
        {
            if (IsFree) return;

            IsFree = true;
            source.clip = null;

            // Limpa antes de avisar: o aviso pode disparar um novo som que reutilize esta mesma fonte
            var playFinished = _onPlayFinished;
            _onPlayFinished = null;

            _onFinished?.Invoke(this);
            playFinished?.Invoke();
        }

        private void ConfigureFor3D(AudioEvent audioEvent)
        {
            source.spatialBlend = audioEvent.Is3D ? 1f : 0f;
            source.spread = Mathf.Approximately(source.spatialBlend, 1f) ? audioEvent.Spread : 0f;
            source.minDistance = audioEvent.MinDistance;
            source.maxDistance = audioEvent.MaxDistance;
            source.rolloffMode = AudioRolloffMode.Custom;
            source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, audioEvent.RolloffCurve);
        }

        private void ApplyCommonSettings(AudioEvent audioEvent, float volumeMultiplier)
        {
            source.clip = audioEvent.GetClip();
            source.volume = audioEvent.Volume * Mathf.Clamp01(volumeMultiplier);
            source.pitch = audioEvent.GetRandomPitch();
            source.loop = audioEvent.Loop;
        }
    }
}