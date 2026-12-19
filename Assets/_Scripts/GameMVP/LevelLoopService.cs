using Assets._Scripts.GameControllers;
using Assets._Scripts.GameMVP.LevelLoop.Participants;
using Assets.Scripts.SaveLoad.Data;
using UnityEngine;

namespace Assets._Scripts.GameMVP
{
    public sealed class LevelLoopService
    {
        private readonly IGameLoopService _gameLoopService;
        private readonly ILevelParticipantOperations _operations;
        private readonly LevelData _levelData;
        private int _lastFinishFrame = -1;

        public LevelLoopService(
            IGameLoopService gameLoopService,
            ILevelParticipantOperations operations,
            LevelData levelData)
        {
            _gameLoopService = gameLoopService;
            _operations = operations;
            _levelData = levelData;
        }

        public void LoadLevel()
        {
            _operations.LoadAll(_levelData);
        }

        public void SaveProgress()
        {
            _operations.SaveAll(_levelData);
            _gameLoopService.SaveNow();
        }

        public void DieRestart()
        {
            _operations.DieRestartAll(_levelData);
            _gameLoopService.NotifyPlayerDied();
            _operations.SaveAll(_levelData);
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

            _lastFinishFrame = frame;
            _operations.FinishAll(_levelData);
            _gameLoopService.NotifyLevelFinished();
            SaveProgress();
            return true;
        }

        public void ResetLevel(LevelConfig levelConfig)
        {
            _operations.ResetAll(levelConfig);
            _lastFinishFrame = -1;
        }
    }
}
