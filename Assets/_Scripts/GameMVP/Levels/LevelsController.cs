using Assets._Scripts.GameMVP.Levels;
using Assets._Scripts.SaveLoad.Data;
using Assets._Scripts.SaveLoad.Data.Interfaces.Game;
using Assets._Scripts.Utilites.Loger;
using Assets.Scripts.SaveLoad;
using Assets.Scripts.SaveLoad.Data;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Scripts.GameControllers.Levels
{
    public class LevelsController : ISaveGame, ILoadGame, IDieRestartGame, IFinishGame, IResetGame
    {
        private IGameLogger _gameLogger;
        private Transform _objectParent;
        private readonly LevelsDictinaryModel _dictinaryModel;
        private readonly Dictionary<string, LevelUIView> _dictinaryView;

        public LevelsController(IGameLogger gameLogger)
        {
            _gameLogger = gameLogger;
            _dictinaryModel = new LevelsDictinaryModel();
            _dictinaryView = new Dictionary<string, LevelUIView>();
        }

        //Шаг №1. Добавляются вьюшки и добавляется информация в модель.
        public void AddMenuView(Transform parent)
        {
            _objectParent = parent;

            for (int i = 0; i < _objectParent.childCount; i++)
            {
                if (_objectParent.GetChild(i).TryGetComponent<LevelUIView>(out var view))
                {
                    var id = view.Id;

                    _dictinaryView.Add(id, view);

                    string testId = i.ToString();

                    //Так ли, пускай пока так будет... Нет не так. тут надо делать через фабрику, чтобы не дублировалось это в нескольких местах.
                    var data = new LevelData(
                        testId,
                        false,
                        new LastCheckPointData(),
                        new PlayerData(),
                        new Dictionary<string, CheckPointData>(),
                        new Dictionary<string, CoinData>()
                        );

                    AddModel(data);
                }
            }
        }

        public void Initialization(GameSaveData gameSaveData)
        {

        }

        public void AddModel(LevelData data)
        {
            var model = _dictinaryModel.AddObject(data);
            //model.OnObjectStatusChange += OnModelStatusChanged;

            //OnModelAdd?.Invoke(model);
        }

        public LevelData GetOrCreateLevelData(GameSaveData profile, string levelName)
        {
            if (!profile.LevelsData.TryGetValue(levelName, out var levelData))
            {
                levelData = new LevelData("test", false, null, null, null, null);
                profile.LevelsData.Add(levelName, levelData);
            }

            return levelData;
        }

        //Шаг №3
        //Загрукза в модель данных.
        public void Load(GameSaveData gameSaveData)
        {
            var levelData = gameSaveData.LevelsData;

            foreach (var key in _dictinaryView.Keys)
            {
                if (_dictinaryModel.TryGetModel(key, out var model))
                {
                    if (levelData.TryGetValue(key, out LevelData data))
                    {
                        model.SetData(levelData[key]);
                    }
                }
            }
        }


        public void DisposeMenuView()
        {
            foreach (var key in _dictinaryView.Keys)
            {
                var view = _dictinaryView[key];
                _dictinaryModel.TryGetModel(key, out var model);
                //view.OnTakeRewardButtonClick -= model.TakeReward;
            }

            _dictinaryView.Clear();
            _dictinaryModel.Dispose();

        }

        public void Save(GameSaveData gameSaveData)
        {
            foreach (var key in gameSaveData.LevelsData.Keys)
            {
                if (_dictinaryModel.TryGetModel(key, out var model))
                {
                    //gameSaveData.LevelsData[key] = model.Data;
                }
            }
        }



        public void DieRestart(GameSaveData gameSaveData)
        {

        }

        public void Finish(GameSaveData gameSaveData) 
        {

        }

        public void Reset(GameSaveData gameSaveData)
        {

        }


    }
}
