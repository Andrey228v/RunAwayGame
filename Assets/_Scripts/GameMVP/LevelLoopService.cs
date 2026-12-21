using Assets._Scripts.GameControllers;
using Assets._Scripts.GameMVP.LevelLoop.Participants;
using Assets.Scripts.SaveLoad.Data;
using System;
using Assets._Scripts.SceneLoading;

namespace Assets._Scripts.GameMVP
{
    public sealed class LevelLoopService : IDisposable
    {
        private readonly IGameLoopService _gameLoopService;
        private readonly ILevelParticipantOperations _operations;
        private readonly LevelData _levelData;
        private readonly bool _startsInHub;
        private bool _finishSavePending;
        public event Action AttemptStarted;
        public LevelState State { get; private set; } = LevelState.Initializing;
        public event Action LevelFinished;

        public LevelLoopService(
            IGameLoopService gameLoopService,
            ILevelParticipantOperations operations,
            LevelData levelData,
            SceneRouteCatalog routes, LevelConfig config)
        {
            _gameLoopService = gameLoopService;
            _operations = operations;
            _levelData = levelData;
            _startsInHub = routes.HubLevel == config;
        }

        public void LoadLevel()
        {
            if (State != LevelState.Initializing)
            {
                return;
            }

            _operations.LoadAll(_levelData);
            State = _startsInHub ? LevelState.Hub : LevelState.Playing;
        }

        public void EnterCourse()
        {
            if (State != LevelState.Hub) return;
            State = LevelState.Playing;
            if (_levelData.HasActiveCheckpoint()) _operations.LoadAll(_levelData);
            AttemptStarted?.Invoke();
        }

        public void SaveProgress()
        {
            if (State == LevelState.Hub || State == LevelState.Playing || (State == LevelState.Finished && _finishSavePending))
            {
                SaveSnapshot();
            }
        }

        public void DieRestart()
        {
            if (State != LevelState.Playing)
            {
                return;
            }

            State = LevelState.Respawning;
            try
            {
                _operations.DieRestartAll(_levelData);
                _gameLoopService.NotifyPlayerDied();
                _operations.SaveAll(_levelData);
                _gameLoopService.CollectProfileData();
            }
            finally
            {
                if (State == LevelState.Respawning)
                {
                    State = LevelState.Playing;
                }
            }
        }

        public bool TryFinish()
        {
            if (State != LevelState.Playing)
            {
                return false;
            }

            State = LevelState.Finishing;
            _operations.FinishAll(_levelData);
            _gameLoopService.NotifyLevelFinished();
            // A failed write must not replay finish handlers or leave the player paused without a HUD.
            _finishSavePending = true;
            try
            {
                SaveSnapshot();
            }
            finally
            {
                if (State == LevelState.Finishing)
                {
                    State = LevelState.Finished;
                    LevelFinished?.Invoke();
                }
            }

            return true;
        }

        public void ResetLevel(LevelConfig levelConfig)
        {
            if (State == LevelState.Playing)
            {
                _operations.ResetAll(levelConfig);
            }
        }

        public void Dispose()
        {
            State = LevelState.Disposing;
            LevelFinished = null;
            AttemptStarted = null;
        }

        private void SaveSnapshot()
        {
            _operations.SaveAll(_levelData);
            _gameLoopService.SaveNow();
            _finishSavePending = false;
        }
    }
}
