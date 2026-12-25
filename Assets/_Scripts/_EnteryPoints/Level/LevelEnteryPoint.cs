using Assets._Scripts.ObjectsScripts.UI.GamePanel;
using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.GameMVP;
using Assets._Scripts.ObjectsScripts.Coins;
using Assets._Scripts.ObjectsScripts.Points.CheckPoint;
using Assets._Scripts.ObjectsScripts.Points.Finish;
using Assets.Scripts.SaveLoad.Data;
using System;
using UnityEngine;
using VContainer.Unity;

namespace Assets._Scripts.EnteryPoints
{
    public sealed class LevelEnteryPoint : IInitializable, IDisposable
    {
        private readonly CheckPointsController _checkPointsController;
        private readonly CoinController _coinController;
        private readonly LevelData _levelData;
        private readonly WalletController _walletController;
        private readonly LevelConfig _levelConfig;
        private readonly FinishModel _finishModel;
        private readonly LastCheckPointController _lastCheckPointController;
        private readonly GamePanelModel _windows;
        private readonly LevelLoopService _levelLoopService;

        public LevelEnteryPoint(LevelData levelData,
            CheckPointsController checkPointsController,
            CoinController coinController,
            WalletController walletController,
            LevelConfig levelConfig,
            FinishModel finishModel,
            LastCheckPointController lastCheckPointController,
            GamePanelModel windows,
            LevelLoopService levelLoopService)
        {
            _checkPointsController = checkPointsController;
            _coinController = coinController;
            _levelData = levelData;
            _levelConfig = levelConfig;
            _walletController = walletController;
            _finishModel = finishModel;
            _lastCheckPointController = lastCheckPointController;
            _levelLoopService = levelLoopService;
            _windows = windows;
        }

        private PickupBurst _burst;

        public void Initialize()
        {
            _windows.Skip = Skip;
            _levelLoopService.Died += OnDeath;
            _burst = new PickupBurst();
            _coinController.PickedAt += _burst.Coin;
            _checkPointsController.CheckPointReached += _burst.Flag;
            _coinController.CoinCollected += OnCoinCollected;
            _checkPointsController.ProgressChanged += _windows.SetProgress;
            _checkPointsController.CheckPointReached += OnCheckPointReached;

            _coinController.Initialization(_levelData, _levelConfig);
            _checkPointsController.Initialization(_levelData, _levelConfig);

            _finishModel.OnFinish += FinishLevel;

            _levelLoopService.LoadLevel();
        }

        public void Dispose()
        {
            _windows.Skip = null;
            _levelLoopService.Died -= OnDeath;
            _finishModel.OnFinish -= FinishLevel;
            _coinController.PickedAt -= _burst.Coin;
            _checkPointsController.CheckPointReached -= _burst.Flag;
            _burst.Dispose();
            _coinController.CoinCollected -= OnCoinCollected;
            _checkPointsController.ProgressChanged -= _windows.SetProgress;
            _checkPointsController.CheckPointReached -= OnCheckPointReached;
        }

        private void OnDeath()
        {
            _windows.Attempts++;
            _checkPointsController.RecordDeath();
        }

        private bool Skip()
        {
            if (!_windows.CanSkip || _levelLoopService.State != LevelState.Playing ||
                !_checkPointsController.SkipNext()) return false;
            _levelLoopService.PlaceAtCheckpoint();
            _levelLoopService.SaveProgress();
            return true;
        }

        private void OnCoinCollected(int amount)
        {
            _walletController.AddConis(_windows.GoldSeconds > 0 ? amount * 2 : amount);
            _levelLoopService.SaveProgress();
        }

        private void OnCheckPointReached(Vector3 position)
        {
            _lastCheckPointController.SetData(position);
            _levelLoopService.SaveProgress();
        }

        private void FinishLevel()
        {
            if (_levelLoopService.State != LevelState.Playing) return;
            _windows.CaptureFinish(_coinController.Collected, _coinController.Total,
                _levelData.PlayerData.NextBoost);
            _levelLoopService.TryFinish();
        }
    }
}