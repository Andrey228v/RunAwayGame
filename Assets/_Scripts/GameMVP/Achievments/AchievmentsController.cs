using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.GameMVP.Achievments;
using Assets._Scripts.SaveLoad.Data;
using Assets._Scripts.SaveLoad.Data.Interfaces.Game;
using Assets._Scripts.UI._1MenuWindow.Achievements;
using Assets.Scripts.SaveLoad.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Assets._Scripts.GameControllers.Achievments
{
    public class AchievmentsController : IInitGame, ISaveGame, ILoadGame, IResetGame, IDisposable
    {
        private readonly AchievmentDictinaryModel _dictinaryModel;
        private readonly Dictionary<string, AchievementView> _dictionaryView;
        private readonly List<AchievmentsReward> _listRewards;

        public AchievmentsController(AchievmentDictinaryModel dictinaryModel, WalletController walletController)
        {
            _listRewards = new();

            _dictionaryView = new Dictionary<string, AchievementView>();
            _dictinaryModel = dictinaryModel;

            CreateDictionaryRewards(walletController);
        }

        public void Dispose()
        {
            RemoveMenuView();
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

        public void RemoveMenuView()
        {
            foreach (var pair in _dictionaryView)
            {
                if (_dictinaryModel.TryGetModel(pair.Key, out var model))
                {
                    pair.Value.OnTakeRewardButtonClick -= model.TakeReward;
                    model.OnAchievementDataChanged -= OnModelStatusChanged;
                }
            }

            _dictionaryView.Clear();
        }

        public void AddMenuView(Transform parent)
        {
            RemoveMenuView();
            for (int i = 0; i < parent.childCount; i++)
            {
                if (!parent.GetChild(i).TryGetComponent<AchievementView>(out var view)
                    || !_dictinaryModel.TryGetModel(view.Id, out var model))
                {
                    continue;
                }

                _dictionaryView.Add(view.Id, view);
                view.OnTakeRewardButtonClick += model.TakeReward;
                model.OnAchievementDataChanged += OnModelStatusChanged;
                view.SetDataView(model.Data);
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
