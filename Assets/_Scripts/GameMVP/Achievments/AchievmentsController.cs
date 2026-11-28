using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.GameMVP.Achievments;
using Assets._Scripts.SaveLoad.Data;
using Assets._Scripts.SaveLoad.Data.Interfaces.Game;
using Assets._Scripts.UI._1MenuWindow.Achievements;
using Assets._Scripts.Utilites.Loger;
using Assets.Scripts.SaveLoad.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Assets._Scripts.GameControllers.Achievments
{
    public class AchievmentsController : ISaveGame, ILoadGame, IResetGame, IDisposable
    {
        private IGameLogger _gameLogger;
        private Transform _objectParent;
        private readonly AchievmentDictinaryModel _dictinaryModel;
        private readonly Dictionary<string, AchievementView> _dictionaryView;
        private readonly List<AchievmentsReward> _listRewards;

        public AchievmentsController(IGameLogger gameLogger, AchievmentDictinaryModel dictinaryModel, WalletController walletController) 
        {
            _listRewards = new();

            _gameLogger = gameLogger;
            _dictionaryView = new Dictionary<string, AchievementView>();
            _dictinaryModel = dictinaryModel;

            _dictinaryModel.OnObjectAdd += ObjectInit;


            CreateDictionaryRewards(walletController);



        }

        //Надо проверить работает ли...
        public void Dispose()
        {
            _dictinaryModel.Dispose();
        }

        public void Initialization(GameSaveData gameSaveData)
        {
            var dictData = gameSaveData.AchievmentsData;

            if(dictData == null)
            {
                // под вопросом...
                dictData = new Dictionary<string, AchievmentData>();
                gameSaveData.AchievmentsData = dictData;
            }

            int counter = 0;

            foreach (var key in dictData.Keys)
            {
                var id = dictData[key].Id;
                var data = dictData[key];
                var reward = _listRewards[counter];
                _dictinaryModel.TryAddObject(id, data, reward); // под вопросом... почему тут Трай, а это никак не используется.
                counter++;
            }
        }

        private void ObjectInit(AchievmentModel model)
        {
            model.OnAchievementDataChanged += OnModelStatusChanged;
        }

        public void DisposeMenuView()
        {
            foreach(var key in _dictionaryView.Keys)
            {
                var view = _dictionaryView[key];

                if(_dictinaryModel.TryGetModel(key, out var model))
                {
                    view.OnTakeRewardButtonClick -= model.TakeReward;
                }
            }
            _dictionaryView.Clear();
        }

        public void AddMenuView(Transform parent)
        {
            _objectParent = parent;

            for (int i = 0; i < _objectParent.childCount; i++)
            {
                if (_objectParent.GetChild(i).TryGetComponent<AchievementView>(out var view))
                {
                    var id = view.Id;

                    _dictionaryView.Add(id, view);

                    //var data = new AchievmentData();
                    //var reward = new AchievmentsReward();

                    //_dictinaryModel.TryAddObject(id, data, reward); // под вопросом... почему тут Трай, а это никак не используется.
                    _dictinaryModel.TryGetModel(id, out var model); // под вопросом. Тут тоже трай не понятно зачем.
                    view.OnTakeRewardButtonClick += model.TakeReward;
                }
            }
        }

        private void OnModelStatusChanged(string id, AchievmentData data)
        {
            if (_dictionaryView.TryGetValue(id, out var view))
            {
                view.SetDataView(data);
            }
        }

        public void Save(GameSaveData gameSaveData)
        {
            var keys = gameSaveData.AchievmentsData.Keys.ToList();

            foreach (var key in keys)
            {
                if (_dictinaryModel.TryGetModel(key, out var model))
                {
                    gameSaveData.AchievmentsData[key] = model.Data;
                }
            }
        }

        public void Load(GameSaveData gameSaveData)
        {
            var achievmentData = gameSaveData.AchievmentsData;

            foreach(var key in achievmentData.Keys)
            {
                if(_dictinaryModel.TryGetModel(key, out var model))
                {
                    model.SetData(achievmentData[key]);
                }
            }
        }

        public void Reset(GameSaveData gameSaveData)
        {
            _dictinaryModel.Reset();
        }
    
        private void CreateDictionaryRewards(WalletController walletController) 
        {
            var rewardType1 = new AchievmentsReward();
            rewardType1.AddRevard(new CoinReward(10, walletController));

            var rewardType2 = new AchievmentsReward();
            rewardType2.AddRevard(new GobeletReward(1, walletController));

            var rewardType3 = new AchievmentsReward();
            rewardType3.AddRevard(new CoinReward(5, walletController));
            rewardType3.AddRevard(new GobeletReward(2, walletController));

            //Тут переделать надо... 
            _listRewards.Add(rewardType1);
            _listRewards.Add(rewardType2);
            _listRewards.Add(rewardType3);
            _listRewards.Add(rewardType1);
            _listRewards.Add(rewardType1);
            _listRewards.Add(rewardType2);
            _listRewards.Add(rewardType1);
            _listRewards.Add(rewardType1);
        }
    
    }
}
