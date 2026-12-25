using Assets._Scripts.ObjectsScripts.Bots.BotStateMachine.States;
using Assets._Scripts.ObjectsScripts.StateMachines;
using ECM2;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Assets._Scripts.ObjectsScripts.Bots.BotStateMachine
{
    public class BotAISM : IStateSwitcher, IDisposable
    {
        private readonly List<IState> _states;
        private IState _currentState;
        public bool Jumping => _currentState is JumpAI;

        public BotAISM(NavMeshCharacter agent, float confidence)
        {
            _states = new List<IState>
            {
                new MoveAI(this, agent, confidence),
                new JumpAI(this, agent, confidence),
                new StayAI()
            };
            _currentState = _states[0];
            _currentState.Enter();
        }

        public void Dispose() => _states.Clear();

        public void FixedTick()
        {
            _currentState.FixedUpdate();
            _currentState.CheckChangeState();
        }

        public void ChangeState<T>() where T : IState
        {
            var state = _states.FirstOrDefault(state => state is T);
            _currentState.Exit();
            _currentState = state;
            _currentState?.Enter();
        }
    }
}
