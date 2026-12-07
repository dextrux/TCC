using System.Collections.Generic;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.NoiseSystem.Datas;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.NoiseSystem.Interfaces;
using UnityEngine;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.NoiseSystem.Services
{
    [System.Serializable]
    public class NoiseManager : INoiseManager
    {
        private readonly List<INoiseListener> _noiseListeners = new();
        private readonly NoiseDecaySettings _noiseDecaySettings;
        private readonly IInGameUIController _inGameUIController;
        
        //Buffer para evitar alocacao de GC
        private readonly RaycastHit[] _hit = new RaycastHit[16];

        public NoiseManager(NoiseDecaySettings noiseDecaySettings, IInGameUIController inGameUIController)
        {
            _noiseDecaySettings = noiseDecaySettings;
            _inGameUIController = inGameUIController;
        }
        
        public void RegisterListener(INoiseListener noiseListener)
        {
            if(!_noiseListeners.Contains(noiseListener))
                _noiseListeners.Add(noiseListener);
        }

        public void UnregisterListener(INoiseListener noiseListener)
        {
            if(_noiseListeners.Contains(noiseListener))
                _noiseListeners.Remove(noiseListener);
        }

        public void ReportSignal(NoiseSignal noiseSignal)
        {
            _inGameUIController.UpdateNoiseUI((int)noiseSignal.Loudness);

            ICompetingNoiseListener bestListener = null;
            var bestResponseCost = float.PositiveInfinity;
            var bestPerceivedIntensity = 0f;

            foreach (var noiseListener in _noiseListeners)
            {
                if (noiseListener.Transform == null)
                    continue;

                var distance = Vector3.Distance(noiseListener.Transform.position, noiseSignal.Position);

                var maxPossibleRange = Mathf.Max(noiseSignal.Loudness, noiseListener.HearingRadius);

                if (distance > maxPossibleRange || maxPossibleRange <= 0f)
                    continue;

                var obstacleMultiplier = CalculateObstacleAttenuation(
                    noiseSignal.Position,
                    noiseListener.Transform.position,
                    distance);

                if (obstacleMultiplier <= 0f)
                    continue;

                var normalizedDistance = Mathf.Clamp01(distance / maxPossibleRange);

                var curve = _noiseDecaySettings.curve.Evaluate(normalizedDistance);

                var perceivedIntensity = Mathf.Clamp01(curve * obstacleMultiplier);

                if (perceivedIntensity < noiseListener.MinPerceivedIntensity)
                    continue;

                // Verifica se este ouvinte participa da competicao
                if (noiseListener is ICompetingNoiseListener competingListener
                    && competingListener.CompetesForNoise)
                {
                    var responseCost = competingListener.GetResponseCost(
                        noiseSignal.Position
                    );

                    if (float.IsNaN(responseCost) ||
                        float.IsInfinity(responseCost) ||
                        responseCost < 0f)
                        continue;

                    if (responseCost < bestResponseCost)
                    {
                        bestResponseCost = responseCost;
                        bestListener = competingListener;
                        bestPerceivedIntensity = perceivedIntensity;
                    }
                }
                else
                {
                    // Ouvintes que nao competem recebem o sinal
                    noiseListener.OnNoiseHeard(
                        noiseSignal,
                        perceivedIntensity
                    );
                }
            }

            // Apenas o melhor candidato da competicao reage
            bestListener?.OnNoiseHeard(noiseSignal, bestPerceivedIntensity);
        }

        private float CalculateObstacleAttenuation(Vector3 origin, Vector3 target, float distance)
        {
            if (distance < 0.001f) return 1f;

            var direction = (target - origin) / distance;

            var hitCount = Physics.RaycastNonAlloc(
                origin,
                direction,
                _hit,
                distance,
                _noiseDecaySettings.obstacleMask
            );
            
            #if UNITY_EDITOR
                Debug.DrawLine(origin, target, hitCount > 0 ? Color.yellow : Color.green, 1f);
            #endif

            if (hitCount <= 0f)
            {
                #if UNITY_EDITOR
                    Debug.Log("Nenhum obstaculo na frente.");
                #endif
                return 1f;
            }

            if (hitCount > _noiseDecaySettings.maxObstaclesPenetrated)
            {
                #if UNITY_EDITOR
                    Debug.Log($"Muitos obstaculos na frente.\nBarulho não emitido para o inimigo");
                #endif
                return 0f;
            }

            var multiplier = 1f;
            for (var i = 0; i < hitCount; i++)
            {
                multiplier *= _noiseDecaySettings.attenuationPerObstacle;
            }

            return multiplier;
        }
    }
}