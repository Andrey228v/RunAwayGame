using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.GameMVP;
using Assets._Scripts.ObjectsScripts.Coins;
using Assets._Scripts.ObjectsScripts.Points.CheckPoint;
using Assets._Scripts.ObjectsScripts.Points.Finish;
using Assets.Scripts.SaveLoad.Data;
using System;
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
        private readonly LevelLoopService _levelLoopService;

        public LevelEnteryPoint(LevelData levelData,
            CheckPointsController checkPointsController,
            CoinController coinController,
            WalletController walletController,
            LevelConfig levelConfig,
            FinishModel finishModel,
            LastCheckPointController lastCheckPointController,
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
        }

        public void Initialize()
        {
            _coinController.OnModelAdd += OnCoinAdded;
            _checkPointsController.OnModelAdd += OnCheckPointAdded;

            _coinController.Initialization(_levelData, _levelConfig);
            _checkPointsController.Initialization(_levelData, _levelConfig);
            _lastCheckPointController.Initialization(_levelData, _levelConfig);

            _finishModel.OnFinish += FinishLevel;

            _levelLoopService.LoadLevel();
        }

        public void Dispose()
        {
            _finishModel.OnFinish -= FinishLevel;
            _coinController.OnModelAdd -= OnCoinAdded;
            _checkPointsController.OnModelAdd -= OnCheckPointAdded;

            _checkPointsController.Dispose();
            _coinController.Dispose();
            _lastCheckPointController.Dispose();
        }

        private void OnCoinAdded(CoinModel model)
        {
            model.OnTakeValue += _walletController.AddConis;
            model.OnTake += _levelLoopService.SaveProgress;
        }

        private void OnCheckPointAdded(CheckPointModel model)
        {
            model.OnTakePosition += _lastCheckPointController.SetData;
            model.OnTake += _levelLoopService.SaveProgress;
        }

        private void FinishLevel()
        {
            _levelLoopService.TryFinish();
        }
    }
}
