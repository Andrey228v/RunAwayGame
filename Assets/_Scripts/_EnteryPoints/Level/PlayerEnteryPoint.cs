using Assets._Scripts.GameControllers;
using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.GameMVP;
using Assets._Scripts.GameMVP.LevelLoop.Participants;
using Assets._Scripts.ObjectsScripts.Camera;
using Assets._Scripts.ObjectsScripts.Player;
using Assets._Scripts.ObjectsScripts.Player.Factorys;
using Assets._Scripts.SaveLoad.Service;
using Assets._Scripts.UI;
using Assets.Scripts.SaveLoad.Data;
using ECM2;
using System;
using VContainer.Unity;

namespace Assets._Scripts.EnteryPoints
{
    public class PlayerEnteryPoint : IInitializable, IStartable, IDisposable
    {
        private readonly PlayerController _playerController;
        private readonly PlayerStateMachineFactory _playerStateMachineFactory;
        private readonly CameraView _cameraController;
        private readonly Func<Character> _characterFactory;
        private readonly BillboardManager _billboardManager;
        private readonly Func<UnitInfoUIView> _unitInfoUIFactory;
        private readonly LevelData _levelData;
        private readonly ILevelParticipantRegistry _registry;
        private readonly WalletController _walletController;
        private readonly GameSaveLoadService _gameSaveLoadService;
        private readonly LevelLoopService _levelLoopService;
        private IDisposable _playerRegistration;
        private IDisposable _billboardRegistration;
        private UnitInfoUIView _unitInfoUI;
        private PlayerMB _playerMB;

        public PlayerEnteryPoint(PlayerController playerController,
            PlayerStateMachineFactory playerStateMachineFactory,
            Func<Character> characterFactory, CameraView cameraController,
            BillboardManager billboardManager, Func<UnitInfoUIView> unitInfoUIFactory,
            WalletController walletController,
            GameSaveLoadService gameSaveLoadService,
            LevelLoopService levelLoopService,
            LevelData levelData,
            ILevelParticipantRegistry registry)
        {
            _playerController = playerController;
            _playerStateMachineFactory = playerStateMachineFactory;
            _cameraController = cameraController;
            _characterFactory = characterFactory;
            _billboardManager = billboardManager;
            _unitInfoUIFactory = unitInfoUIFactory;
            _walletController = walletController;
            _levelData = levelData;
            _registry = registry;
            _gameSaveLoadService = gameSaveLoadService;
            _levelLoopService = levelLoopService;
        }

        public void Initialize()
        {
            var gameSaveData = _gameSaveLoadService.GameSaveData;

            _unitInfoUI = _unitInfoUIFactory();
            _walletController.AddView(_unitInfoUI, gameSaveData);
        }

        public void Start()
        {
            Character character = _characterFactory();
            _cameraController.SetTarget(character.transform);
            _playerController.SetCharacter(character);
            _playerController.SetPlayerStateMachine(_playerStateMachineFactory.Create(character));

            _unitInfoUI.transform.SetParent(character.transform);
            _billboardRegistration = _billboardManager.Register(_unitInfoUI, _cameraController);

            _playerMB = character.GetComponent<PlayerMB>();
            _playerMB.OnDie += OnPlayerDied;
            _playerController.SetPlayerMB(_playerMB);
            _playerController.Load(_levelData);

            _playerRegistration = _registry.Register(_playerController);
        }

        public void Dispose()
        {
            _playerRegistration?.Dispose();
            _playerRegistration = null;
            _billboardRegistration?.Dispose();
            _billboardRegistration = null;

            if (_unitInfoUI is not null)
            {
                _walletController.RemoveView(_unitInfoUI);
                _unitInfoUI = null;
            }

            if (_playerMB is not null)
            {
                _playerMB.OnDie -= OnPlayerDied;
                _playerMB = null;
            }
        }

        private void OnPlayerDied()
        {
            _levelLoopService.DieRestart();
        }
    }
}
