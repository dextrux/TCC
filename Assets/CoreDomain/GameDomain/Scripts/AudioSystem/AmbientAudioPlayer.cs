using System;
using System.Collections.Generic;
using CoreDomain.GameDomain.Scripts.AudioSystem.Datas;
using CoreDomain.GameDomain.Scripts.AudioSystem.Interfaces;
using UnityEngine;
using Zenject;

namespace CoreDomain.GameDomain.Scripts.AudioSystem
{
    public class AmbientAudioPlayer : MonoBehaviour
    {
        [Serializable]
        public class AmbientEntry
        {
            public AudioEvent audioEvent;
            [Tooltip("Chance relativa de ser sorteado. 0 = nunca")]
            [Min(0f)] public float weight = 1f;
        }

        [Header("Sons")]
        [SerializeField] private AmbientEntry[] entries;

        [Header("Sorteio")]
        [Tooltip("Tempo (segundos) entre um sorteio e o proximo. Intervalos curtos fazem os sons se sobreporem")]
        [SerializeField] private Vector2 intervalRange = new(4f, 12f);
        [Tooltip("Quantos sons de ambiente podem estar tocando juntos")]
        [SerializeField, Min(1)] private int maxSimultaneous = 3;
        [SerializeField] private bool playOnStart = true;

        [Header("Posicao")]
        [Tooltip("Marcado: toca sem posicao (2D). Desmarcado: toca em um ponto aleatorio ao redor do jogador")]
        [SerializeField] private bool playAs2D = true;
        [SerializeField] private Vector2 distanceRange = new(8f, 25f);
        [Tooltip("Opcional. Se vazio, usa o AudioListener ativo")]
        [SerializeField] private Transform listenerOverride;

        private readonly HashSet<AudioEvent> _playing = new();
        private readonly List<AmbientEntry> _candidates = new();

        private IAudioManager _audioManager;
        private AudioListener _listener;
        private bool _running;
        private float _timer;

        public bool IsRunning => _running;

        [Inject]
        public void Construct([InjectOptional] IAudioManager audioManager)
        {
            _audioManager = audioManager;
        }
        
        private bool EnsureAudioManager()
        {
            if (_audioManager != null) return true;

            foreach (var context in FindObjectsByType<SceneContext>(FindObjectsSortMode.None))
            {
                var container = context.Container;
                if (container == null) continue;

                var manager = container.TryResolve<IAudioManager>();
                if (manager == null) continue;

                _audioManager = manager;
                return true;
            }

            return false;
        }

        private void Start()
        {
            if (playOnStart)
                StartAmbience();
        }

        private void OnDisable()
        {
            _running = false;
        }

        private void OnDestroy()
        {
            // A cena foi descarregada: corta o que ainda estiver tocando (as fontes vivem no pool, fora da cena)
            StopAmbience();
        }

        private void Update()
        {
            if (!_running) return;

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;

            _timer = RandomInterval();
            PlayRandom();
        }

        /// <summary>Comeca a sortear sons de ambiente.</summary>
        public void StartAmbience()
        {
            if (!EnsureAudioManager())
            {
                Debug.LogError("[AmbientAudioPlayer] IAudioManager nao encontrado em nenhum SceneContext carregado.");
                return;
            }

            _running = true;
            _timer = RandomInterval();
        }

        /// <summary>Para de sortear e interrompe os sons de ambiente que estao tocando.</summary>
        public void StopAmbience()
        {
            _running = false;
            _audioManager?.StopAll(AudioCategory.Ambient);
            _playing.Clear();
        }

        /// <summary>Para de sortear novos sons, mas deixa os atuais terminarem.</summary>
        public void PauseSchedule() => _running = false;

        /// <summary>Toca agora um som especifico. Retorna false se ele ja esta tocando.</summary>
        public bool PlayNow(AudioEvent audioEvent) => Play(audioEvent);

        /// <summary>Sorteia e toca um som agora. Retorna false se nao houve nenhum disponivel.</summary>
        public bool PlayRandom()
        {
            if (_playing.Count >= maxSimultaneous) return false;

            // So entra quem tem peso e nao esta tocando agora
            _candidates.Clear();
            float totalWeight = 0f;

            foreach (var entry in entries)
            {
                if (entry == null || entry.audioEvent == null || entry.weight <= 0f) continue;
                if (_playing.Contains(entry.audioEvent)) continue;

                _candidates.Add(entry);
                totalWeight += entry.weight;
            }

            if (_candidates.Count == 0) return false;

            var roll = UnityEngine.Random.value * totalWeight;
            foreach (var entry in _candidates)
            {
                roll -= entry.weight;
                if (roll <= 0f)
                    return Play(entry.audioEvent);
            }

            return Play(_candidates[_candidates.Count - 1].audioEvent);
        }

        private bool Play(AudioEvent audioEvent)
        {
            if (_audioManager == null || audioEvent == null) return false;
            if (!_playing.Add(audioEvent)) return false; // ja esta tocando

            void OnFinished() => _playing.Remove(audioEvent);

            if (playAs2D)
                _audioManager.PlayUI(audioEvent, OnFinished);
            else
                _audioManager.PlayAtPosition(audioEvent, RandomPosition(), 1f, OnFinished);

            return true;
        }

        private float RandomInterval() => UnityEngine.Random.Range(intervalRange.x, intervalRange.y);

        private Vector3 RandomPosition()
        {
            var direction = UnityEngine.Random.insideUnitCircle.normalized;
            var distance = UnityEngine.Random.Range(distanceRange.x, distanceRange.y);

            return ListenerPosition() + new Vector3(direction.x, 0f, direction.y) * distance;
        }

        private Vector3 ListenerPosition()
        {
            if (listenerOverride != null)
                return listenerOverride.position;

            if (_listener == null || !_listener.isActiveAndEnabled)
            {
                _listener = null;
                foreach (var candidate in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                {
                    if (!candidate.isActiveAndEnabled) continue;

                    _listener = candidate;
                    break;
                }
            }

            return _listener != null ? _listener.transform.position : transform.position;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (entries == null) return;

            foreach (var entry in entries)
            {
                if (entry?.audioEvent != null && entry.audioEvent.Loop)
                    Debug.LogWarning($"[AmbientAudioPlayer] '{entry.audioEvent.name}' esta com Loop ligado: nunca termina e nunca volta a ser sorteado.", this);
            }
        }
#endif
    }
}