using Assets._Scripts.GameControllers;
using Assets._Scripts.GameControllers.Achievments;
using Assets._Scripts.GameControllers.Levels;
using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.GameMVP;
using Assets._Scripts.GameMVP.Achievments;
using Assets._Scripts.ObjectsScripts.Coins;
using Assets._Scripts.ObjectsScripts.Points.CheckPoint;
using Assets._Scripts.ObjectsScripts.Points.Finish;
using Assets._Scripts.SaveLoad.Service;
using Assets._Scripts.GameMVP.LevelLoop.Participants;
using System;
using VContainer.Unity;

namespace Assets._Scripts.EnteryPoints
{
    //Основная цель сделать так, чтобы уровень не зависил от частей его наполнения и они могли быть разной конфигурации.
    // для этого всё делает интерфейсами, выделяя в них только общее и вынося уже для каждого в своё.
    // Разные типы уровней будут обладать разными LevelEntryPoin. Благодаря этому их можно наполнять по разному.
    public class LevelEnteryPoint : IStartable, IDisposable
    {
        private CheckPointsController _checkPointsController;
        private CoinController _coinController;
        private LevelsController _levelsController;
        private GameSaveLoadService _gameSaveLoadService;
        private WalletController _walletController;
        private LevelConfig _levelConfig;
        private FinishController _finishController;
        private GameLoopService _gameLoopController;
        private FinishModel _finishModel;
        private LastCheckPointController _lastCheckPointController;
        private LevelLoopService _levelLoopService;
        private readonly ILevelParticipantRegistry _registry;
        private readonly ILevelParticipantOperations _operations;
        private AchievmentModel _coinAchievement;
        private AchievmentDictinaryModel _achievmentDictinaryModel;

        public LevelEnteryPoint(ILevelParticipantRegistry registry,
            ILevelParticipantOperations operations,
            CheckPointsController checkPointsController,
            CoinController coinController,
            GameSaveLoadService gameSaveLoadService,
            WalletController walletController,
            LevelConfig levelConfig,
            FinishController finishController,
            GameLoopService gameLoopController,
            FinishModel finishModel,
            LastCheckPointController lastCheckPointController,
            LevelLoopService levelLoopService,
            LevelsController levelsController,
            AchievmentDictinaryModel achievmentDictinaryModel)
        {
            _checkPointsController = checkPointsController;
            _coinController = coinController;
            _levelsController = levelsController;
            _gameSaveLoadService = gameSaveLoadService;
            _levelConfig = levelConfig;
            _walletController = walletController;
            _finishController = finishController;
            _gameLoopController = gameLoopController;
            _finishModel = finishModel;
            _lastCheckPointController = lastCheckPointController;
            _levelLoopService = levelLoopService;
            _registry = registry;
            _operations = operations;
            _achievmentDictinaryModel = achievmentDictinaryModel;
        }

        public void Start()
        {
            _levelLoopService.Attach(_operations, _registry);

            _levelsController.SetLevelConfig(_levelConfig); // шаг №1 задание конфига.
            _levelsController.InitializationLevelData(_gameSaveLoadService.GameSaveData); // создаём lvldata если его нет для данного уровня.

            var levelData = _gameSaveLoadService.GameSaveData.LevelsData[_levelConfig.LevelName];

            _coinController.OnModelAdd += CoinAddInDictinary;
            _checkPointsController.OnModelAdd += CheckPointAddInDictinary;

            _coinController.Initialization(levelData, _levelConfig);
            _checkPointsController.Initialization(levelData, _levelConfig);
            _lastCheckPointController.Initialization(levelData, _levelConfig);

            _finishModel.OnFinish += FinishLevel;

            _levelLoopService.LoadAllServices(levelData);

            //Под большим вопросом....
            if(_levelConfig.LevelName == "Lvl0")
            {
                if (_achievmentDictinaryModel.TryGetModel("ACh_0", out AchievmentModel model0))
                {
                    if (model0.Data.IsUnlock == false)
                    {
                        model0.ChangeCurrentProgress(1);
                    }
                }
            }
            else if( _levelConfig.LevelName == "Lvl1")
            {
                if (_achievmentDictinaryModel.TryGetModel("ACh_1", out AchievmentModel model1))
                {
                    if (model1.Data.IsUnlock == false)
                    {
                        model1.ChangeCurrentProgress(1);
                    }
                }
            }
            else if (_levelConfig.LevelName == "Lvl2")
            {
                if (_achievmentDictinaryModel.TryGetModel("ACh_2", out AchievmentModel model2))
                {
                    if (model2.Data.IsUnlock == false)
                    {
                        model2.ChangeCurrentProgress(1);
                    }
                }
            }

            //Под вопросом....
            if (_achievmentDictinaryModel.TryGetModel("ACh_3", out AchievmentModel model3))
            {
                if(model3.Data.IsUnlock == false)
                {
                    _finishController.OnFinishLvl0 += model3.ChangeCurrentProgress;
                }
            }

            if (_achievmentDictinaryModel.TryGetModel("ACh_4", out AchievmentModel model4))
            {
                if(model4.Data.IsUnlock == false)
                {
                    _finishController.OnFinishLvl1 += model4.ChangeCurrentProgress;
                }
            }

            if (_achievmentDictinaryModel.TryGetModel("ACh_5", out AchievmentModel model5))
            {
                if (model5.Data.IsUnlock == false)
                {
                    _finishController.OnFinishLvl2 += model5.ChangeCurrentProgress;
                }
            }

            if(_achievmentDictinaryModel.TryGetModel("ACh_6", out AchievmentModel model6))
            {
                if (model6.Data.IsUnlock == false)
                {
                    _coinAchievement = model6;
                    _walletController.OnAddCoin += _coinAchievement.ChangeCurrentProgress;
                }
            }
        }

        public void Dispose()
        {
            if (_levelLoopService.Detach(_operations))
            {
                _levelsController.SetLevelConfig(null);
            }

            if (_coinAchievement != null)
            {
                _walletController.OnAddCoin -= _coinAchievement.ChangeCurrentProgress;
            }

            _finishModel.OnFinish -= FinishLevel;
            _coinController.OnModelAdd -= CoinAddInDictinary;
            _checkPointsController.OnModelAdd -= CheckPointAddInDictinary;

            _checkPointsController.Dispose();
            _coinController.Dispose();
            _finishController.Dispose();
            _lastCheckPointController.Dispose();
        }

        private void CoinAddInDictinary(CoinModel model)
        {
            model.OnTakeValue += _walletController.AddConis;
            model.OnTake += SaveLevel;
        }

        private void CheckPointAddInDictinary(CheckPointModel model)
        {
            model.OnTakePosition += _lastCheckPointController.SetData;
            model.OnTake += SaveLevel;
        }

        private void FinishLevel()
        {
            _gameLoopController.FinishLevel(_gameSaveLoadService.GameSaveData);
        }


        //Сохранаяем при взятии чекпоинта, монетки, завершении уровня.
        private void SaveLevel()
        {
            _gameLoopController.SaveAllServices(_gameSaveLoadService.GameSaveData);
        }
    }
}
