using Assets._Scripts.GameControllers;
using Assets._Scripts.GameMVP.LevelLoop.Participants;
using Assets.Scripts.SaveLoad.Data;
using System;
using UnityEngine;

namespace Assets._Scripts.GameMVP
{
    public sealed class LevelLoopService
    {
        private readonly IGameLoopService _gameLoopService;
        private LevelData _levelData;
        private ILevelParticipantOperations _operations;
        private ILevelParticipantRegistry _registry;
        private int _lastFinishFrame = -1;

        public LevelLoopService(IGameLoopService gameLoopService)
        {
            _gameLoopService = gameLoopService;
        }

        // Пока сервис живёт в RootScope, LevelEnteryPoint подключает реестр своего уровня.
        internal void Attach(LevelData levelData, ILevelParticipantOperations operations, ILevelParticipantRegistry registry)
        {
            if (operations == null)
            {
                throw new ArgumentNullException(nameof(operations));
            }

            _levelData = levelData ?? throw new ArgumentNullException(nameof(levelData));
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _operations = operations;
            _lastFinishFrame = -1;
        }

        internal bool Detach(ILevelParticipantOperations operations)
        {
            if (_operations == null || !ReferenceEquals(_operations, operations))
            {
                return false;
            }

            _levelData = null;
            _operations = null;
            _registry = null;
            return true;
        }

        internal IDisposable Register(ILevelParticipant participant)
        {
            if (_registry == null)
            {
                throw new InvalidOperationException("Cannot register a participant without an active level.");
            }

            return _registry.Register(participant);
        }

        public void LoadLevel()
        {
            GetOperations().LoadAll(_levelData);
        }

        public void SaveProgress()
        {
            GetOperations().SaveAll(_levelData);
            _gameLoopService.SaveNow();
        }

        public void DieRestart()
        {
            GetOperations().DieRestartAll(_levelData);
            _gameLoopService.NotifyPlayerDied();
            GetOperations().SaveAll(_levelData);
            _gameLoopService.CollectProfileData();
        }

        public bool TryFinish()
        {
            // До перехода к отдельным попыткам финиш сразу возвращает игрока на старт.
            int frame = Time.frameCount;
            if (_lastFinishFrame == frame)
            {
                return false;
            }

            var operations = GetOperations();
            _lastFinishFrame = frame;
            operations.FinishAll(_levelData);
            _gameLoopService.NotifyLevelFinished();
            SaveProgress();
            return true;
        }

        public void ResetLevel(LevelConfig levelConfig)
        {
            GetOperations().ResetAll(levelConfig);
            _lastFinishFrame = -1;
        }

        private ILevelParticipantOperations GetOperations()
        {
            return _operations ?? throw new InvalidOperationException("No level is attached.");
        }
    }
}
