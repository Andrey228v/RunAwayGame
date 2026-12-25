using Assets._Scripts.ObjectsScripts.Bots.BotStateMachine;
using Assets._Scripts.ObjectsScripts.Bots.BotStateMachine.States;
using Assets._Scripts.ObjectsScripts.Points;
using ECM2;
using System;
using UnityEngine;
using UnityEngine.AI;

namespace Assets._Scripts.ObjectsScripts.Bots
{
    public sealed class Bot : IDisposable
    {
        private const float ArrivalRadius = 1.65f;
        private const float StallSeconds = 3f;
        private const int MaxRetries = 3;
        private readonly NavMeshCharacter _agent;
        private readonly BotAISM _botAISM;
        private readonly RoadPointAIController _roadPointAIController;
        private readonly BotMB _botMB;
        private float _bestDistance;
        private float _lastProgress;
        private float _nextRequest;
        private int _failures;
        private bool _respawn;
        private bool _disposed;
        private readonly GameObject _wings, _trail;

        public Bot(NavMeshCharacter agent, BotAISM states, RoadPointAIController route)
        {
            _agent = agent;
            _botAISM = states;
            _roadPointAIController = route;
            _botMB = agent.GetComponent<BotMB>();
            _botMB.OnDie += OnDeath;
            _wings = agent.GetComponentInChildren<GameControllers.GameShop.WingMotion>()?.gameObject;
            _trail = agent.GetComponentInChildren<GameControllers.GameShop.RunnerTrail>()?.gameObject;
            _respawn = true;
        }

        public Vector3 Position => _agent.character.GetPosition();
        public bool ReturningToStart => _respawn && Marker == 0;
        public int Marker => _roadPointAIController.Marker;

        public void UpdateCosmetics(Vector3 player)
        {
            if (!_wings && !_trail) return;
            bool show = (Position - player).sqrMagnitude < 220f * 220f;
            if (_wings && _wings.activeSelf != show) _wings.SetActive(show);
            if (_trail && _trail.activeSelf != show) _trail.SetActive(show);
        }

        public void Relocate(int marker)
        {
            _roadPointAIController.SetMarker(marker);
            _failures = 0;
            _nextRequest = 0;
            _respawn = true;
        }

        // Defer physics changes until the next tick and coalesce overlapping death volumes.
        private void OnDeath()
        {
            if (!_respawn) Retry();
        }

        private void Retry()
        {
            if (++_failures > MaxRetries)
            {
                _roadPointAIController.Restart();
                _failures = 0;
            }
            _nextRequest = 0;
            _respawn = true;
        }

        private void Respawn()
        {
            var nav = _agent.agent;
            var character = _agent.character;
            var point = _roadPointAIController.SafePoint;
            _botAISM.ChangeState<MoveAI>();
            if (nav.isOnNavMesh) nav.ResetPath();
            character.StopJumping();
            character.SetMovementDirection(Vector3.zero);
            character.SetVelocity(Vector3.zero);
            if (!nav.Warp(point))
            {
                _roadPointAIController.Restart();
                _nextRequest = Time.fixedTime + 0.5f;
                return;
            }
            nav.velocity = Vector3.zero;
            nav.isStopped = false;
            character.TeleportPosition(point + Vector3.up * 0.7f, updateGround: true);
            character.SetMovementMode(Character.MovementMode.Falling);
            _respawn = false;
            BeginLeg();
        }

        private void BeginLeg()
        {
            _lastProgress = Time.fixedTime;
            _bestDistance = float.PositiveInfinity;
            _nextRequest = 0;
        }

        public void FixedUpdateSM()
        {
            var nav = _agent.agent;
            if (!nav.isActiveAndEnabled) return;
            if (_respawn)
            {
                if (Time.fixedTime >= _nextRequest) Respawn();
                return;
            }

            var character = _agent.character;
            var offset = _roadPointAIController.Target - character.GetPosition();
            float distance = offset.magnitude;
            float now = Time.fixedTime;
            if (distance + 0.3f < _bestDistance)
            {
                _bestDistance = distance;
                _lastProgress = now;
            }

            if (!nav.isOnNavMesh || now - _lastProgress > StallSeconds ||
                character.GetPosition().y < Mathf.Min(_roadPointAIController.SafePoint.y, _roadPointAIController.Target.y) - 8f)
            {
                Retry();
                return;
            }

            // ECM2 can report arrival at the end of a partial path or while still airborne.
            if (character.IsGrounded() && distance <= ArrivalRadius && Mathf.Abs(offset.y) < 1.1f)
            {
                _failures = 0;
                if (!_roadPointAIController.Advance())
                {
                    _roadPointAIController.Restart();
                    _respawn = true;
                    return;
                }
                nav.ResetPath();
                BeginLeg();
            }

            _botAISM.FixedTick();
            // ECM2 clears the path when switching movement modes. Only request a replacement when needed.
            if (nav.isStopped) nav.isStopped = false;
            if (_botAISM.Jumping || nav.pathPending || nav.isOnOffMeshLink || now < _nextRequest) return;
            if (nav.hasPath && !nav.isPathStale && nav.pathStatus == NavMeshPathStatus.PathComplete) return;
            if (nav.hasPath) _agent.StopMovement();
            _nextRequest = now + (nav.SetDestination(_roadPointAIController.Target) ? 0.15f : 0.5f);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _botMB.OnDie -= OnDeath;
            _botAISM.Dispose();
            if (_agent) UnityEngine.Object.Destroy(_agent.gameObject);
        }
    }
}
