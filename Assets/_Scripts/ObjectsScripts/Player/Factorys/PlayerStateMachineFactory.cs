using Assets._Scripts.ObjectsScripts.StateMachines.Player;
using Assets.Input;
using ECM2;

namespace Assets._Scripts.ObjectsScripts.Player.Factorys
{
    public sealed class PlayerStateMachineFactory
    {
        private readonly InputReader _inputReader;
        private readonly PlayerMoveDirectionCalculator _directionCalculator;

        public PlayerStateMachineFactory(InputReader inputReader, PlayerMoveDirectionCalculator directionCalculator)
        {
            _inputReader = inputReader;
            _directionCalculator = directionCalculator;
        }

        public UnitStateMachine Create(Character character)
        {
            return new UnitStateMachine(
                new PlayerMovement(character, _inputReader, _directionCalculator),
                new PlayerRotator(character, _directionCalculator),
                _inputReader,
                new PlayerGroundChecker(character),
                new PlayerJumper(character),
                new AnimatorController(character.animator),
                new FallController(character));
        }
    }
}
