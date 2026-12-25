using Assets._Scripts.ObjectsScripts.Player;
using Assets._Scripts.ObjectsScripts.StateMachines.Player.States;
using Assets.Input;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Assets._Scripts.ObjectsScripts.StateMachines.Player
{
    public class UnitStateMachine : IStateSwitcher, IDisposable
    {
        private List<IState> _states = new List<IState>();
        private IState _currentState;
        private IState _prevState;
        private PlayerMovement _playerMovement;
        private PlayerRotator _playerRotator;
        private InputReader _inputReader;
        private PlayerGroundChecker _playerGroundChecker;
        private PlayerJumper _playerJumper;
        private AnimatorController _animatorController;
        private FallController _fallController;

        public UnitStateMachine(PlayerMovement playerMovement, PlayerRotator playerRotator, InputReader inputReader,
            PlayerGroundChecker playerGroundChecker,
            PlayerJumper playerJumper, AnimatorController animatorController, FallController fallController)
        {
            _playerMovement = playerMovement;
            _playerRotator = playerRotator;
            _inputReader = inputReader;
            _playerGroundChecker = playerGroundChecker;
            _playerJumper = playerJumper;
            _animatorController = animatorController;
            _fallController = fallController;

            Start();
        }

        public void Dispose()
        {
            if (_playerMovement == null)
            {
                return;
            }

            _playerMovement.Dispose();
            _inputReader = null;
            _playerGroundChecker.Dispose();
            _playerJumper.Dispose();
            _animatorController.Dispose();
            _fallController.Dispose();

            _states.Clear();
            _currentState = null;
            _prevState = null;
            _playerMovement = null;
            _playerRotator = null;
            _playerGroundChecker = null;
            _playerJumper = null;
            _animatorController = null;
            _fallController = null;
        }

        public void Start()
        {
            _states = new List<IState>()
            {
                new StayState(this, _animatorController, _fallController, _playerGroundChecker, _playerMovement),
                new MoveState(this, _playerMovement, _playerRotator, _inputReader, _animatorController, _fallController, _playerGroundChecker),
                new JumpState(this, _playerMovement, _playerRotator, _playerGroundChecker, _animatorController, _fallController, _playerJumper),
                new FallState(this, _playerMovement, _playerRotator, _animatorController, _playerGroundChecker, _fallController),
            };

            _currentState = _states[0];
            _prevState = _states[0];
            _currentState.Enter();
        }

        internal bool HasRunInput => _playerMovement.IsMove || _inputReader.IsJumpPress;

        public void FixedTick()
        {
            if(_inputReader.IsJumpPress == true)
            {
                _playerJumper.Jump();
                _inputReader.ResetJump();
            }

            _currentState.FixedUpdate();
            _currentState.CheckChangeState();
        }

        public void ChangeState<T>() where T : IState
        {
            var state = _states.FirstOrDefault(state => state is T);
            _prevState = _currentState;
            _currentState.Exit();
            _currentState = state;
            _currentState?.Enter();
        }

        public void Restart()
        {
            _inputReader.ResetJump();
            _animatorController.Restart();
        }
    }
}
