using System;
using System.Collections.Generic;
using System.Linq;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.HidingSystem.Services;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.MVC.Enemy.Datas;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.MVC.Enemy.Interface;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.MVC.Enemy.ScriptableObject;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.NoiseSystem.Datas;
using CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.NoiseSystem.Interfaces;
using CoreDomain.Scripts.Services.Logger.Base;
using CoreDomain.Scripts.Services.UpdateService;
using Mirror;
using UnityEngine;

namespace CoreDomain.GameDomain.GameStateDomain.GameplayDomain.Scripts.MVC.Enemy.Services
{
    public class EnemyController : IEnemyController, IFixedUpdatable
    {
        private const float RepathInterval = 0.2f;
        private const float MinSearchStep = 1.5f;
        private const int MaxSearchAttempts = 12;

        private readonly EnemyConfigurationSo _configuration;
        private readonly EnemyView _view;
        private readonly EnemyModel _model;
        private readonly Vector3[] _waypoints;
        private readonly bool _pingPongPatrol;
        private readonly IUpdateSubscriptionService _updateSubscriptionService;
        private readonly INoiseManager _noiseManager;
        private readonly IHidingService _hidingService;

        private readonly List<Transform> _closeTargets = new();
        private readonly HashSet<Transform> _inKillRange = new();

        private Transform _target;
        private float _killScanTimer;
        private float _scanTimer;
        private float _repathTimer;
        private bool _isSetup;

        // Um jogador ENTROU no raio de morte (uma vez por entrada, nao a cada scan)
        public event Action<Transform> PlayerKilled;

        public EnemyController(EnemyConfigurationSo configuration, EnemyView view, Vector3[] waypoints, bool pingPongPatrol,
            IUpdateSubscriptionService updateSubscriptionService, INoiseManager noiseManager, IHidingService hidingService)
        {
            _configuration = configuration;
            _view = view;
            _waypoints = waypoints ?? Array.Empty<Vector3>();
            _pingPongPatrol = pingPongPatrol;
            _model = new EnemyModel();
            _updateSubscriptionService = updateSubscriptionService;
            _noiseManager = noiseManager;
            _hidingService = hidingService;
        }

        public void Setup()
        {
            if (_isSetup) return;
            _isSetup = true;

            var listener = _view.NoiseListener;
            if (listener != null)
            {
                // "Mais proximo" = menor caminho pela NavMesh ate o ruido
                listener.SetResponseCostProvider(_view.GetPathDistance);
                listener.NoiseHeard += OnNoiseHeard;
                listener.ConstructEnemy(_noiseManager);
            }

            _updateSubscriptionService.RegisterFixedUpdatable(this);
            EnterPatrol();
        }

        public void ManagedFixedUpdate()
        {
            if (!_isSetup) return;

            var deltaTime = Time.fixedDeltaTime;

            ScanForTarget(deltaTime);
            CheckKillRange(deltaTime);

            switch (_model.State)
            {
                case EnemyState.Patrol:
                    UpdatePatrol(deltaTime);
                    break;
                case EnemyState.Investigate:
                    UpdateInvestigate(deltaTime);
                    break;
                case EnemyState.Chase:
                    UpdateChase(deltaTime);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }

            _view.SetAnimation(_view.IsMoving ? EnemyAnimState.Walk : EnemyAnimState.Idle);
        }

#region Perception
        private void ScanForTarget(float deltaTime)
        {
            _scanTimer -= deltaTime;
            if (_scanTimer > 0f) return;
            _scanTimer = _configuration.VisionScanInterval;

            if (_view.TryGetVisibleTarget(out var seen) && !_hidingService.IsTargetUndetectable(seen, out _))
            {
                _target = seen;
                _model.SeeTarget(seen.position);

                if (_model.State != EnemyState.Chase) EnterChase();
                return;
            }

            if (_model.State != EnemyState.Chase) return;

            _model.AddLoseTime(_configuration.VisionScanInterval);
            if (_model.LoseTargetTimer < _configuration.LoseTargetTime) return;

            // Perdeu o jogador: vai ate onde o viu pela ultima vez
            _target = null;
            EnterInvestigate(_model.LastKnownTargetPosition);
        }

        // Raio de morte: vale em qualquer estado (patrulha, investigacao ou perseguicao)
        private void CheckKillRange(float deltaTime)
        {
            _killScanTimer -= deltaTime;
            if (_killScanTimer > 0f) return;
            _killScanTimer = _configuration.VisionScanInterval;

            _view.GetTargetsInKillRadius(_closeTargets);

            // Quem saiu do raio (ou foi destruido) pode "entrar" de novo depois
            _inKillRange.RemoveWhere(target => target == null || !_closeTargets.Contains(target));

            foreach (var target in _closeTargets.Where(target => _inKillRange.Add(target)))
            {
                if (!_hidingService.CanKillTarget(target)) continue;

                LogService.Log($"[EnemyController] {_configuration.EnemyName} pegou {target.name}.");
                PlayerKilled?.Invoke(target);
            }
        }

        // So chega aqui se este inimigo foi o mais proximo do ruido (ver NoiseManager)
        private void OnNoiseHeard(NoiseSignal signal, float perceivedIntensity)
        {
            if (_model.State == EnemyState.Chase) return;

            LogService.Log($"[EnemyController] {_configuration.EnemyName} vai investigar ruido em {signal.Position}");
            EnterInvestigate(signal.Position);
        }
#endregion Perception

#region States
        private void EnterPatrol()
        {
            _model.SetState(EnemyState.Patrol);
            _view.SetSpeed(_configuration.PatrolSpeed);

            if (_waypoints.Length == 0)
            {
                _view.StopMoving();
                return;
            }

            GoToWaypoint(_model.WaypointIndex);
        }

        private void EnterInvestigate(Vector3 point)
        {
            _model.SetState(EnemyState.Investigate);
            _model.BeginSearch(point, _configuration.SearchPointCount);
            _view.SetSpeed(_configuration.InvestigateSpeed);

            if (!_view.SetDestination(point))
                EnterPatrol();
        }

        private void EnterChase()
        {
            _model.SetState(EnemyState.Chase);
            _view.SetSpeed(_configuration.ChaseSpeed);
            _repathTimer = 0f;
        }

        private void UpdatePatrol(float deltaTime)
        {
            if (_waypoints.Length == 0) return;

            if (_model.IsWaiting)
            {
                if (_model.TickWait(deltaTime))
                    GoToWaypoint(_model.NextWaypoint(_waypoints.Length, _pingPongPatrol));
                return;
            }

            if (!_view.HasReachedDestination()) return;

            _view.StopMoving();
            _model.StartWaiting(_configuration.WaypointWaitTime);
        }

        private void UpdateInvestigate(float deltaTime)
        {
            if (_model.IsWaiting)
            {
                if (!_model.TickWait(deltaTime)) return;

                // Terminou de olhar aqui: vai para outro ponto por perto ou volta a patrulhar
                if (!GoToNextSearchPoint()) EnterPatrol();
                return;
            }

            if (!_view.HasReachedDestination()) return;

            _view.StopMoving();
            _model.StartWaiting(_configuration.InvestigateWaitTime);
        }

        private bool GoToNextSearchPoint()
        {
            while (_model.TryUseSearchPoint())
            {
                if (!TryPickSearchPoint(_model.SearchCenter, _configuration.SearchRadius, MinSearchStep, out var point))
                    continue;

                if (_view.SetDestination(point)) return true;
            }

            return false;
        }

        private bool TryPickSearchPoint(Vector3 center, float radius, float minStep, out Vector3 result)
        {
            var minDist = Mathf.Max(0.1f, minStep);
            var sampleRange = Mathf.Max(_view.SampleDistance, radius * 0.5f);

            for (var i = 0; i < MaxSearchAttempts; i++)
            {
                var randomDirection = UnityEngine.Random.insideUnitSphere * radius;
                randomDirection.y = 0f;

                if (randomDirection.sqrMagnitude < minDist * minDist)
                    randomDirection = randomDirection.normalized * minDist;

                var candidate = center + randomDirection;

                if (_view.TrySampleNavMeshPosition(candidate, sampleRange, out result))
                    return true;
            }

            result = Vector3.zero;
            return false;
        }

        private void UpdateChase(float deltaTime)
        {
            // Jogador sumiu (desconectou ou foi destruido)
            if (_target == null)
            {
                EnterInvestigate(_model.LastKnownTargetPosition);
                return;
            }

            _repathTimer -= deltaTime;
            if (_repathTimer > 0f) return;
            _repathTimer = RepathInterval;

            var destination = _model.IsTargetVisible ? _target.position : _model.LastKnownTargetPosition;
            _view.SetDestination(destination);

            _target.TryGetComponent<PlayerSanity>(out var targetSanity);
            targetSanity?.DecreaseSanity();
        }

        private void GoToWaypoint(int index)
        {
            if (_view.SetDestination(_waypoints[index])) return;

            // Waypoint fora da NavMesh: espera um pouco e tenta o proximo
            LogService.Log($"[EnemyController] {_configuration.EnemyName}: waypoint {index} fora da NavMesh.");
            _model.StartWaiting(1f);
        }
#endregion States

        public void Dispose()
        {
            if (!_isSetup) return;
            _isSetup = false;

            _updateSubscriptionService.UnregisterFixedUpdatable(this);

            var listener = _view != null ? _view.NoiseListener : null;
            if (listener != null)
            {
                listener.NoiseHeard -= OnNoiseHeard;
                listener.Release();
            }

            if (_view != null && NetworkServer.active)
                NetworkServer.Destroy(_view.gameObject);
        }
    }
}