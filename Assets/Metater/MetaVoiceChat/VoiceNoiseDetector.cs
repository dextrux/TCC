
using System.Threading;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.NoiseSystem;
using Metater.MetaVoiceChat.Input;
using UnityEngine;

namespace Metater.MetaVoiceChat
{
    public class VoiceNoiseDetector : VcInputFilter
    {
        [Header("References")]
        [SerializeField] private MetaVc metaVc;
        [SerializeField] private NoiseEmitter noiseEmitter;

        [Header("Voice Detection")]
        [SerializeField] private float silenceThreshold = 0.015f;
        [SerializeField] private float maxVoiceRms = 0.25f;

        [Header("Noise Loudness")]
        [SerializeField] private float minLoudness = 6f;
        [SerializeField] private float maxLoudness = 15f;

        [Header("Emission")]
        [SerializeField] private float emissionInterval = 0.2f;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = true;

        private float _currentRms;
        private float _nextEmissionTime;
        private float _nextDebugTime;

        private bool _filterReceivedAudio;
        private bool _wasSpeaking;

        private int _metaVcInstanceId;
        private bool _metaVcWasValid;

        private void Start()
        {
            Debug.Log($"[VoiceNoiseDetector] Hierarquia do detector: {GetHierarchyPath(transform)}", this);
            
            var allMetaVc = FindObjectsByType<MetaVc>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            Debug.Log($"[VoiceNoiseDetector] MetaVc encontrados na cena: {allMetaVc.Length}", this);

            foreach (var vc in allMetaVc)
            {
                Debug.Log($"[VoiceNoiseDetector] MetaVc encontrado: {vc.name} | Hierarquia: {GetHierarchyPath(vc.transform)}", vc);
            }

            noiseEmitter = GetComponentInChildren<NoiseEmitter>(true);
        }

        private string GetHierarchyPath(Transform target)
        {
            var path = target.name;

            while (target.parent != null)
            {
                target = target.parent;
                path = target.name + "/" + path;
            }

            return path;
        }

        protected override void Filter(int index, ref float[] samples)
        {
            if (samples == null || samples.Length == 0)
            {
                if (debugLogs)
                {
                    Debug.LogWarning("[VoiceNoiseDetector] Filter recebeu samples vazios.", this);
                }

                return;
            }

            var sum = 0f;

            for (var i = 0; i < samples.Length; i++)
            {
                sum += samples[i] * samples[i];
            }

            var rms = Mathf.Sqrt(sum / samples.Length);

            Volatile.Write(ref _currentRms, rms);

            if (_filterReceivedAudio) return;
            
            _filterReceivedAudio = true;

            if (debugLogs)
            {
                Debug.Log($"[VoiceNoiseDetector] PRIMEIRO ÁUDIO RECEBIDO! Index: {index} | Samples: {samples.Length} | " +
                          $"RMS: {rms:F5}", this);
            }
        }

        private void Update()
        {
            // Verifica se a referencia do MetaVc foi perdida
            if (metaVc == null)
            {
                if (_metaVcWasValid)
                {
                    Debug.LogError($"[VoiceNoiseDetector] META VC FOI DESTRUÍDO OU REMOVIDO! ID anterior: {_metaVcInstanceId} | Detector: {name} | " +
                                   $"Root: {transform.root.name}", this);

                    _metaVcWasValid = false;
                }
                else if (debugLogs && Time.time >= _nextDebugTime)
                {
                    Debug.LogError("[VoiceNoiseDetector] MetaVc está NULL.", this);

                    _nextDebugTime = Time.time + 2f;
                }

                return;
            }

            if (noiseEmitter == null)
            {
                if (!debugLogs || !(Time.time >= _nextDebugTime)) return;
                Debug.LogError("[VoiceNoiseDetector] NoiseEmitter está NULL.", this);

                _nextDebugTime = Time.time + 2f;

                return;
            }

            var isSpeaking = metaVc.isSpeaking.Value;

            if (isSpeaking != _wasSpeaking)
            {
                if (debugLogs)
                {
                    Debug.Log($"[VoiceNoiseDetector] isSpeaking mudou: {isSpeaking}", this);
                }

                _wasSpeaking = isSpeaking;
            }

            if (!isSpeaking)
            {
                Volatile.Write(ref _currentRms, 0f);
                return;
            }

            var rms = Volatile.Read(ref _currentRms);

            if (Time.time >= _nextDebugTime)
            {
                if (debugLogs)
                {
                    Debug.Log($"[VoiceNoiseDetector] Speaking: {isSpeaking} | " + $"RMS: {rms:F5} | " + $"Threshold: {silenceThreshold:F5}",
                        this);
                }

                _nextDebugTime = Time.time + 1f;
            }

            if (rms < silenceThreshold)
                return;

            if (Time.time < _nextEmissionTime)
                return;

            var normalized = Mathf.InverseLerp(
                silenceThreshold,
                maxVoiceRms,
                rms
            );

            var loudness = Mathf.Lerp(minLoudness, maxLoudness, normalized);

            if (debugLogs)
            {
                Debug.Log($"[VoiceNoiseDetector] EMITINDO RUÍDO! " + $"RMS: {rms:F5} | " + $"Normalized: {normalized:F3} | " + $"Loudness: {loudness:F2}",
                    this);
            }

            noiseEmitter.EmitNoise(loudness);

            _nextEmissionTime = Time.time + emissionInterval;
        }

        private void OnDisable()
        {
            Volatile.Write(ref _currentRms, 0f);

            if (debugLogs)
            {
                Debug.Log("[VoiceNoiseDetector] Desativado.", this);
            }
        }
    }
}
