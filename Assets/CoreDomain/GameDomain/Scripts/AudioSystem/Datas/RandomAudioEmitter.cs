using System;
using CoreDomain.GameDomain.Scripts.AudioSystem.Datas;
using CoreDomain.Scripts.Services.UpdateService;
using UnityEngine;
using Zenject;

namespace CoreDomain.GameDomain.Scripts.AudioSystem
{
    [RequireComponent(typeof(AudioEmitter))]
    public class RandomAudioEmitter : MonoBehaviour, IUpdatable
    {
        [Serializable]
        public class RandomSound
        {
            public AudioEventId id;
            [Min(0f)] public float weight = 1f;
            [Min(0f)] public float cooldown = 5f;
        }

        [Header("Sons")]
        [SerializeField] private RandomSound[] sounds;

        [Header("Sorteio")]
        [SerializeField] private Vector2 intervalRange = new(6f, 20f);
        [Tooltip("Nao sorteia o mesmo som duas vezes seguidas, se houver outro disponivel")]
        [SerializeField] private bool avoidImmediateRepeat = true;
        [SerializeField] private bool playOnEnable = true;

        private AudioEmitter _emitter;
        private float[] _nextAllowedTime;
        private int _lastIndex = -1;
        private float _timer;
        private bool _running;
        private bool _paused;
        
        private IUpdateSubscriptionService _updateSubscriptionService;

        private void Awake()
        {
            _emitter = GetComponent<AudioEmitter>();
        }

        [Inject]
        public void Construct(IUpdateSubscriptionService updateSubscriptionService)
        {
            _updateSubscriptionService = updateSubscriptionService;
        }

        private void OnEnable()
        {
            if (playOnEnable)
                StartRoutine();
            
            _updateSubscriptionService.RegisterUpdatable(this);
        }

        private void OnDisable()
        {
            _running = false;
            _updateSubscriptionService.UnregisterUpdatable(this);
        }

        public void ManagedUpdate()
        {
            if (!_running || _paused || !CanRunHere()) return;

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;

            // Se nenhum som estiver liberado, tenta de novo em 1 segundo
            _timer = TryPlayRandom() ? RandomInterval() : 1f;
        }
        
        public void StartRoutine()
        {
            _nextAllowedTime = new float[sounds?.Length ?? 0];
            _lastIndex = -1;
            _timer = RandomInterval();
            _running = true;
        }

        public void StopRoutine() => _running = false;
        
        public void SetPaused(bool paused) => _paused = paused;
        
        public bool TryPlayRandom()
        {
            if (sounds == null || sounds.Length == 0) return false;

            if (_nextAllowedTime == null || _nextAllowedTime.Length != sounds.Length)
                _nextAllowedTime = new float[sounds.Length];

            var index = PickIndex(allowRepeat: !avoidImmediateRepeat);

            // Se so sobrou o mesmo som da ultima vez, aceita repetir em vez de ficar em silencio
            if (index < 0 && avoidImmediateRepeat)
                index = PickIndex(allowRepeat: true);

            if (index < 0) return false;

            var sound = sounds[index];
            _nextAllowedTime[index] = Time.time + sound.cooldown;
            _lastIndex = index;
            
            _emitter.EmitAudio(sound.id);
            return true;
        }

        private int PickIndex(bool allowRepeat)
        {
            var totalWeight = 0f;

            for (var i = 0; i < sounds.Length; i++)
            {
                if (IsAvailable(i, allowRepeat))
                    totalWeight += sounds[i].weight;
            }

            if (totalWeight <= 0f) return -1;

            var roll = UnityEngine.Random.value * totalWeight;
            var last = -1;

            for (var i = 0; i < sounds.Length; i++)
            {
                if (!IsAvailable(i, allowRepeat)) continue;

                last = i;
                roll -= sounds[i].weight;
                if (roll <= 0f) return i;
            }

            return last;
        }

        private bool IsAvailable(int index, bool allowRepeat)
        {
            var sound = sounds[index];

            if (sound == null || sound.id == AudioEventId.None || sound.weight <= 0f) return false;
            if (Time.time < _nextAllowedTime[index]) return false;
            if (!allowRepeat && index == _lastIndex) return false;

            return true;
        }
        
        private bool CanRunHere() => _emitter.isServer || (!_emitter.isServer && !_emitter.isClient);

        private float RandomInterval() => UnityEngine.Random.Range(intervalRange.x, intervalRange.y);
    }
}