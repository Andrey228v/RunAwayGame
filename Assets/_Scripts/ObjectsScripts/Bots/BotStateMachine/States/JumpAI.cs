using Assets._Scripts.ObjectsScripts.StateMachines;
using ECM2;
using UnityEngine;

namespace Assets._Scripts.ObjectsScripts.Bots.BotStateMachine.States
{
    public sealed class JumpAI : IState
    {
        private enum Phase { Pause, Gather, Flight, Land }
        private static readonly int Leap = Animator.StringToHash("Base Layer.Leap");
        private static readonly int JumpPhase = Animator.StringToHash("JumpPhase");

        // Normalized poses in BotJump. The clip drives the rig, ECM2 moves the capsule.
        private const float PushOff = 0.25f;
        private const float Apex = 0.42f;
        private const float Contact = 0.57f;
        private readonly float _reaction;
        private readonly float _pauseChance;
        private readonly System.Random _random;
        private float _nextPause, _pauseDuration, _gatherTime;
        private readonly NavMeshCharacter _agent;
        private readonly BotAISM _states;
        private readonly Character _character;
        private Vector3 _landing;
        private Phase _phase;
        private float _started, _flight, _horizontalTime, _apexTime, _recovery;
        private float _originalImpulse, _secondImpulse;
        private bool _airborne;

        public JumpAI(BotAISM states, NavMeshCharacter agent, float confidence)
        {
            _states = states;
            _agent = agent;
            _character = agent.character;
            _reaction = Mathf.Lerp(0.19f, 0.08f, confidence);
            _pauseChance = Mathf.Lerp(0.55f, 0.22f, confidence);
            _random = new System.Random(agent.GetEntityId().GetHashCode());
        }

        public void Enter()
        {
            var nav = _agent.agent;
            bool onLink = nav.isOnOffMeshLink;
            if (onLink)
            {
                var end = nav.currentOffMeshLinkData.endPos;
                _landing = BotJumpArc.Landing(end, nav.destination);
            }
            else
            {
                var position = _character.GetPosition();
                _landing = Vector3.MoveTowards(position, nav.steeringTarget, MoveAI.TrapRange(nav.steeringTarget - position));
            }

            _originalImpulse = _character.jumpImpulse;
            _agent.StopMovement();
            _airborne = false;
            _gatherTime = _reaction * Mathf.Lerp(0.88f, 1.12f, (float)_random.NextDouble());
            var delta = _landing - _character.GetPosition();
            bool difficult = Mathf.Abs(delta.y) >= 6f || delta.x * delta.x + delta.z * delta.z >= 14f * 14f;
            // Keep the takeoff clear of active traps. Only wait at a grounded link entrance.
            if (onLink && difficult && Time.fixedTime >= _nextPause && _random.NextDouble() < _pauseChance)
            {
                _phase = Phase.Pause;
                _started = Time.fixedTime;
                _pauseDuration = Mathf.Lerp(0.22f, 0.52f, (float)_random.NextDouble());
                _nextPause = _started + 7f;
                _character.SetVelocity(Vector3.zero);
                _character.animator.CrossFadeInFixedTime(MoveAI.Idle, 0.1f);
                return;
            }

            _character.SetVelocity(_character.GetVelocity() * 0.35f);
            Gather();
        }

        private void Gather()
        {
            _phase = Phase.Gather;
            _started = Time.fixedTime;
            Pose(0.10f);
            _character.animator.CrossFadeInFixedTime(Leap, 0.075f);
        }

        private void Pose(float normalized) => _character.animator.SetFloat(JumpPhase, normalized);

        private void Launch()
        {
            Vector3 delta = _landing - _character.GetPosition();
            float gravity = Mathf.Max(0.01f, _character.GetGravityMagnitude());
            float speed = Mathf.Max(0.1f, _character.GetMaxSpeed());
            var arc = new BotJumpArc(delta, gravity, speed, _originalImpulse, _character.jumpMaxCount, _character.maxFallSpeed);
            _horizontalTime = arc.HorizontalTime;
            _flight = arc.Flight;
            _secondImpulse = arc.Second;
            _apexTime = arc.ApexTime;
            _phase = Phase.Flight;
            _started = Time.fixedTime;
            _character.jumpImpulse = arc.Impulse;
            _character.SetVelocity(Steer(0));
            _character.Jump();
        }

        private Vector3 Steer(float elapsed)
        {
            var delta = _landing - _character.GetPosition();
            delta.y = 0;
            float speed = Mathf.Max(0.1f, _character.GetMaxSpeed());
            // On long falls, brake over the landing without altering ECM2 vertical physics.
            bool descending = _horizontalTime < _flight && elapsed > _apexTime;
            float remaining = Mathf.Max(descending ? 0.4f : 0.1f, _horizontalTime - elapsed);
            var velocity = Vector3.ClampMagnitude(delta / remaining, speed);
            if (descending)
            {
                var current = _character.GetVelocity();
                velocity.y = current.y;
                _character.SetVelocity(Vector3.MoveTowards(current, velocity, speed * 3f * Time.fixedDeltaTime));
                velocity.y = 0;
            }
            _character.SetMovementDirection(velocity / speed);
            return velocity;
        }

        public void FixedUpdate()
        {
            float elapsed = Time.fixedTime - _started;
            if (_phase == Phase.Pause)
            {
                if (elapsed >= _pauseDuration || !_character.IsGrounded()) Gather();
                return;
            }

            if (_phase == Phase.Gather)
            {
                Pose(Mathf.Lerp(0.10f, PushOff, elapsed / _gatherTime));
                if (elapsed >= _gatherTime) Launch();
                return;
            }

            if (_phase == Phase.Land)
            {
                Pose(Mathf.Lerp(Contact, 0.79f, elapsed / _recovery));
                return;
            }

            if (!_character.IsGrounded()) _airborne = true;
            if (_airborne && _character.IsGrounded())
            {
                _phase = Phase.Land;
                _started = Time.fixedTime;
                _recovery = Mathf.Clamp(_flight * 0.15f, 0.10f, 0.18f);
                _character.SetMovementDirection(Vector3.zero);
                _character.SetVelocity(_character.GetVelocity() * 0.35f);
                Pose(Contact);
                return;
            }

            Steer(elapsed);
            if (_secondImpulse > 0 && elapsed >= _apexTime)
            {
                _character.StopJumping();
                _character.jumpImpulse = _secondImpulse;
                _character.Jump();
                _secondImpulse = 0;
                _apexTime = elapsed + _character.jumpImpulse / _character.GetGravityMagnitude();
            }
            Pose(elapsed < _apexTime
                ? Mathf.Lerp(PushOff, Apex, elapsed / _apexTime)
                : Mathf.Lerp(Apex, Contact, (elapsed - _apexTime) / Mathf.Max(0.1f, _flight - _apexTime)));
        }

        public void CheckChangeState()
        {
            if (_phase == Phase.Land && Time.fixedTime - _started >= _recovery)
                _states.ChangeState<MoveAI>();
        }

        public void Exit()
        {
            _character.StopJumping();
            _character.jumpImpulse = _originalImpulse;
            _character.SetMovementDirection(Vector3.zero);
        }
    }
}
