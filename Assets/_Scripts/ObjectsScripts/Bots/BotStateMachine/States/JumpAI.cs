using Assets._Scripts.ObjectsScripts.Bots.BotStateMachine;
using Assets._Scripts.ObjectsScripts.Player;
using Assets._Scripts.ObjectsScripts.Points;
using Assets._Scripts.ObjectsScripts.StateMachines;
using ECM2;
using UnityEngine;
using UnityEngine.AI;


namespace Assets._Scripts.ObjectsScripts.Bots.BotStateMachine.States
{
    public class JumpAI : IState
    {
        private const float DoubleJumpDelay = 0.5f;
        private const float DoubleJumpDistance = 14f;
        private float _secondJumpTime;

        private NavMeshCharacter _agent;
        private AnimatorController _animatorController;
        private BotAISM _botAISM;
        private RoadPointAIController _roadPointAIController;

        public JumpAI(BotAISM botAISM, NavMeshCharacter agent, 
            AnimatorController animatorController, RoadPointAIController roadPointAIController)
        {
            _agent = agent;
            _animatorController = animatorController;
            _botAISM = botAISM;
            _roadPointAIController = roadPointAIController;
        }

        public void Enter()
        {
            _secondJumpTime = CalculateDistanceJump() > DoubleJumpDistance
                ? Time.fixedTime + DoubleJumpDelay
                : float.PositiveInfinity;
            _agent.character.Jump();
        }

        public void Exit()
        {
            _secondJumpTime = float.PositiveInfinity;
            _agent.character.StopJumping();
        }

        public void FixedUpdate()
        {
            if (Time.fixedTime >= _secondJumpTime)
            {
                _secondJumpTime = float.PositiveInfinity;
                _agent.character.StopJumping();
                _agent.character.Jump();
            }

            if (_roadPointAIController != null) // надо подумать как сделать по другому...
                _agent.MoveToDestination(_roadPointAIController.GetCurrentPoint());
        }

        public void CheckChangeState()
        {
            if (_agent.character.IsOnGround())
            {
                _botAISM.ChangeState<MoveAI>();
            }
        }
        
        private float CalculateDistanceJump()
        {
            var data = TryGetCurrentNavMeshLink();
            var distance = Vector3.Distance(data.startPos, data.endPos);

            return distance;
        }

        private OffMeshLinkData TryGetCurrentNavMeshLink()
        {
            OffMeshLinkData linkData = _agent.agent.currentOffMeshLinkData;

            return linkData;
        }
    }
}
