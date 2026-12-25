using Assets.Scripts.SaveLoad;
using Assets._Scripts.GameControllers;
using Assets._Scripts.GameMVP.LevelLoop.Participants;
using Assets.Scripts.SaveLoad.Data;
using System;

namespace Assets._Scripts.GameMVP
{
    public sealed class LevelLoopService : IDisposable
    {
        private readonly IGameLoopService _gameLoopService;
        private readonly ILevelParticipantOperations _operations;
        private readonly LevelData _levelData;
        private readonly LevelConfig _config;
        private bool _finishSavePending;

        public bool IsNewPersonalBest { get; private set; }

        public LevelState State { get; private set; } = LevelState.Initializing;
        public event Action LevelFinished;
        public event Action<LevelData> PlayerPlaced;

        public LevelLoopService(
            IGameLoopService gameLoopService,
            ILevelParticipantOperations operations,
            LevelData levelData,
            LevelConfig config)
        {
            _gameLoopService = gameLoopService;
            _operations = operations;
            _levelData = levelData;
            _config = config;
            _gameLoopService.ProfileResetting += ResetProfileLevel;
        }

        public void LoadLevel()
        {
            if (State != LevelState.Initializing)
            {
                return;
            }

            _operations.LoadAll(_levelData);
            PlayerPlaced?.Invoke(_levelData);
            bool resumed = _levelData.HasActiveCheckpoint();
            State = LevelState.Playing;
        }

        public void SaveProgress()
        {
            if (State == LevelState.Playing || (State == LevelState.Finished && _finishSavePending))
            {
                SaveSnapshot();
            }
        }

        public event Action Died;

        public void PlaceAtCheckpoint()
        {
            _operations.DieRestartAll(_levelData);
            PlayerPlaced?.Invoke(_levelData);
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
                PlaceAtCheckpoint();
                Died?.Invoke();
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
            int previous = _levelData.BestRunMs;
            _operations.FinishAll(_levelData);
            IsNewPersonalBest = _levelData.BestRunMs > 0 && (previous == 0 || _levelData.BestRunMs < previous);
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

        public bool TryStartNextAttempt()
        {
            if (State != LevelState.Finished)
            {
                return false;
            }

            if (_finishSavePending)
            {
                SaveSnapshot();
            }

            // FinishAll already reset the level. Reload that snapshot without awarding another finish.
            _operations.LoadAll(_levelData);
            PlayerPlaced?.Invoke(_levelData);
            IsNewPersonalBest = false;
            State = LevelState.Playing;
            return true;
        }

        public void ResetLevel(LevelConfig levelConfig)
        {
            if (State == LevelState.Playing)
            {
                _operations.ResetAll(levelConfig);
            }
        }

        private void ResetProfileLevel(GameSaveData profile)
        {
            // Controllers hold this LevelData for the lifetime of the loaded scene.
            ResetLevel(_config);
            _levelData.BestRunMs = _levelData.ActiveRunMs = 0;
            _levelData.CheckPoints.Clear();
            _levelData.Coins.Clear();
            _levelData.PlayerData = new PlayerData();
            _levelData.CurrentProgress = _levelData.ProgressMax = 0;
            _levelData.IsLevelStart = false;
            _finishSavePending = false;
            IsNewPersonalBest = false;
            _operations.SaveAll(_levelData);
            _operations.LoadAll(_levelData);
            PlayerPlaced?.Invoke(_levelData);
            _operations.SaveAll(_levelData);
            profile.LevelsData[_levelData.Id] = _levelData;
        }

        public void Dispose()
        {
            _gameLoopService.ProfileResetting -= ResetProfileLevel;
            State = LevelState.Disposing;
            LevelFinished = null;
            PlayerPlaced = null;
        }

        private void SaveSnapshot()
        {
            _operations.SaveAll(_levelData);
            _gameLoopService.SaveNow();
            _finishSavePending = false;
        }
    }
}