using Assets._Scripts.ObjectsScripts.Camera;
using ECM2;
using System;
using UnityEngine;

namespace Assets._Scripts.ObjectsScripts.Player.Factorys
{
    public sealed class PlayerFactory
    {
        private readonly Func<Character> _createCharacter;
        private readonly PlayerStateMachineFactory _stateMachines;
        private readonly CameraView _camera;
        private readonly PlayerController _controller;

        public PlayerFactory(
            Func<Character> createCharacter,
            PlayerStateMachineFactory stateMachines,
            CameraView camera,
            PlayerController controller)
        {
            _createCharacter = createCharacter;
            _stateMachines = stateMachines;
            _camera = camera;
            _controller = controller;
        }

        public PlayerInstance Create()
        {
            if (_controller.PlayerMB != null)
            {
                throw new InvalidOperationException("This PlayerScope already has a character.");
            }

            var character = _createCharacter();

            try
            {
                if (!character.TryGetComponent<PlayerMB>(out var player))
                {
                    throw new MissingComponentException($"{character.name} requires PlayerMB.");
                }

                _camera.SetTarget(character.transform);

                _controller.Bind(character, player, _stateMachines.Create(character));
                return new PlayerInstance(_controller, player, _camera);
            }
            catch
            {
                if (_camera != null && _camera.CameraCinemachine != null)
                {
                    _camera.SetTarget(null);
                }

                UnityEngine.Object.Destroy(character.gameObject);
                throw;
            }
        }
    }
}
