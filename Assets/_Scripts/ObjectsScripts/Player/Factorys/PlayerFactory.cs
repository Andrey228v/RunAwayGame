using Assets._Scripts.GameControllers;
using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.ObjectsScripts.Camera;
using Assets._Scripts.SaveLoad.Service;
using Assets._Scripts.UI;
using ECM2;
using System;
using UnityEngine;

namespace Assets._Scripts.ObjectsScripts.Player.Factorys
{
    public sealed class PlayerFactory
    {
        private readonly Func<Character> _createCharacter;
        private readonly Func<UnitInfoUIView> _createInfo;
        private readonly PlayerStateMachineFactory _stateMachines;
        private readonly CameraView _camera;
        private readonly BillboardManager _billboards;
        private readonly WalletController _wallet;
        private readonly GameSaveLoadService _storage;
        private readonly PlayerController _controller;

        public PlayerFactory(
            Func<Character> createCharacter,
            Func<UnitInfoUIView> createInfo,
            PlayerStateMachineFactory stateMachines,
            CameraView camera,
            BillboardManager billboards,
            WalletController wallet,
            GameSaveLoadService storage,
            PlayerController controller)
        {
            _createCharacter = createCharacter;
            _createInfo = createInfo;
            _stateMachines = stateMachines;
            _camera = camera;
            _billboards = billboards;
            _wallet = wallet;
            _storage = storage;
            _controller = controller;
        }

        public PlayerInstance Create()
        {
            if (_controller.PlayerMB != null)
            {
                throw new InvalidOperationException("This PlayerScope already has a character.");
            }

            var character = _createCharacter();
            UnitInfoUIView info = null;
            IDisposable billboard = null;
            try
            {
                if (!character.TryGetComponent<PlayerMB>(out var player))
                {
                    throw new MissingComponentException($"{character.name} requires PlayerMB.");
                }

                _camera.SetTarget(character.transform);
                info = _createInfo();
                info.transform.SetParent(character.transform);
                _wallet.AddView(info, _storage.GameSaveData);
                billboard = _billboards.Register(info, _camera);

                _controller.Bind(character, player, _stateMachines.Create(character));
                return new PlayerInstance(_controller, player, _camera, _wallet, info, billboard);
            }
            catch
            {
                billboard?.Dispose();
                if (info != null)
                {
                    _wallet.RemoveView(info);
                    UnityEngine.Object.Destroy(info.gameObject);
                }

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
