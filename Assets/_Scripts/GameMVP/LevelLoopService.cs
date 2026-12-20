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
        private readonly LevelAttemptTimer _timer;
        private bool _finishSavePending;
        private bool _hasCompleteTime;

        public int BestTimeCentiseconds => _levelData.BestTimeCentiseconds;
        public bool IsNewPersonalBest { get; private set; }

        public LevelState State { get; private set; } = LevelState.Initializing;
        public event Action LevelFinished;

        public LevelLoopService(
            IGameLoopService gameLoopService,
            ILevelParticipantOperations operations,
            LevelData levelData,
            LevelAttemptTimer timer)
        {
            _gameLoopService = gameLoopService;
            _operations = operations;
            _levelData = levelData;
            _timer = timer;
        }

        public void LoadLevel()
        {
            if (State != LevelState.Initializing)
            {
                return;
            }

            _operations.LoadAll(_levelData);
            bool resumed = _levelData.HasActiveCheckpoint();
            // An old checkpoint without elapsed time cannot establish a full-course record.
            _hasCompleteTime = !resumed || _levelData.AttemptSeconds > 0d;
            _timer.Start(resumed ? _levelData.AttemptSeconds : 0d);
            State = LevelState.Playing;
        }

        public void SaveProgress()
        {
            if (State == LevelState.Playing || (State == LevelState.Finished && _finishSavePending))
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
            _timer.Stop();
            IsNewPersonalBest = _hasCompleteTime && _levelData.TrySetPersonalBest(_timer.ElapsedCentiseconds);
            _levelData.AttemptSeconds = 0d;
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
            IsNewPersonalBest = false;
            _hasCompleteTime = true;
            _timer.Start();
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

        public void Dispose()
        {
            _timer.Stop();
            State = LevelState.Disposing;
            LevelFinished = null;
        }

        private void SaveSnapshot()
        {
            if (State == LevelState.Playing)
            {
                _levelData.AttemptSeconds = _hasCompleteTime && _levelData.HasActiveCheckpoint()
                    ? _timer.ElapsedSeconds
                    : 0d;
            }

            _operations.SaveAll(_levelData);
            _gameLoopService.SaveNow();
            _finishSavePending = false;
        }
    }
}
