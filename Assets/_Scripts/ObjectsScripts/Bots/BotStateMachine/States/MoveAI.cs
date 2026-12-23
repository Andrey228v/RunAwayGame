using Assets._Scripts.ObjectsScripts.DiePlatform;
using UnityEngine;
using Assets._Scripts.ObjectsScripts.Bots.BotStateMachine;
using Assets._Scripts.ObjectsScripts.StateMachines;
using ECM2;

namespace Assets._Scripts.ObjectsScripts.Bots.BotStateMachine.States
{
    public class MoveAI : IState
    {
        private readonly RaycastHit[] _hits = new RaycastHit[12];
        private float _nextScan;
        private static readonly int StrideRate = Animator.StringToHash("StrideRate");
        internal static readonly int Idle = Animator.StringToHash("Base Layer.Idle");
        private static readonly int Run = Animator.StringToHash("Base Layer.Run");
        private bool _running;
        private readonly NavMeshCharacter _agent;
        private readonly BotAISM _botAISM;

        private readonly float _fullSpeed;
        private readonly float _runSpeed;

        public MoveAI(BotAISM botAISM, NavMeshCharacter agent, float confidence)
        {
            _agent = agent;
            _botAISM = botAISM;
            _fullSpeed = agent.character.maxWalkSpeed;
            _runSpeed = _fullSpeed * Mathf.Lerp(0.8f, 1f, confidence);
        }

        public void Enter()
        {
            _agent.character.maxWalkSpeed = _runSpeed;
            _running = false;
            _agent.character.animator.CrossFadeInFixedTime(Idle, 0.1f);
        }

        // JumpAI and the editor arc preview use the same unmodified prefab speed.
        public void Exit() => _agent.character.maxWalkSpeed = _fullSpeed;

        public void FixedUpdate()
        {
            var character = _agent.character;
            var velocity = character.GetVelocity();
            velocity.y = 0;
            float speed = velocity.magnitude;
            // Keep the full Fast Run pose. Only cadence changes with ground speed.
            var animator = character.animator;
            bool moving = speed > (_running ? 0.55f : 1.6f);
            if (moving != _running)
            {
                _running = moving;
                animator.CrossFadeInFixedTime(moving ? Run : Idle, 0.12f);
            }
            if (_running)
            {
                float rate = Mathf.Clamp(speed / _fullSpeed, 0.68f, 1.1f);
                animator.SetFloat(StrideRate, rate, 0.075f, Time.fixedDeltaTime);
            }
        }

        public void CheckChangeState()
        {
            var nav = _agent.agent;
            if (!_agent.character.IsGrounded()) return;
            if (nav.isOnOffMeshLink || (nav.hasPath && !nav.pathPending && TrapAhead()))
                _botAISM.ChangeState<JumpAI>();
        }

        // Elevated bars need a full double jump on steep ramps.
        public static bool Uphill(Vector3 direction) => direction.normalized.y > 0.3f;
        public static float TrapLookahead(Vector3 direction) => Uphill(direction) ? 12f : 6.5f;
        public static float TrapRange(Vector3 direction) => Uphill(direction) ? 22.5f : 12f;

        private bool TrapAhead()
        {
            if (Time.fixedTime < _nextScan) return false;
            _nextScan = Time.fixedTime + 0.08f;
            Vector3 position = _agent.character.GetPosition();
            Vector3 direction = _agent.agent.steeringTarget - position;
            float distance = Mathf.Min(TrapLookahead(direction), direction.magnitude);
            int count;
            if (Uphill(direction))
            {
                var normal = _agent.character.characterMovement.groundNormal;
                if (normal.y > 0.1f)
                    direction.y = -(normal.x * direction.x + normal.z * direction.z) / normal.y;
                count = Physics.CapsuleCastNonAlloc(position + Vector3.up * 0.25f, position + Vector3.up * 5f,
                    0.24f, direction.normalized, _hits, distance, Physics.AllLayers, QueryTriggerInteraction.Collide);
            }
            else
            {
                direction.y = 0;
                count = Physics.RaycastNonAlloc(position + Vector3.up * 0.45f, direction, _hits,
                    Mathf.Min(distance, direction.magnitude), Physics.AllLayers, QueryTriggerInteraction.Collide);
            }
            for (int i = 0; i < count; i++)
            {
                var hit = _hits[i].collider;
                if (hit.isTrigger && hit.GetComponentInParent<DiePlatformMB>()) return true;
            }
            return false;
        }
    }
}
