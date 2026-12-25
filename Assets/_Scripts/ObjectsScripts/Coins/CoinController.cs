using Assets._Scripts.SaveLoad.Data;
using Assets._Scripts.SaveLoad.Data.Interfaces;
using Assets._Scripts.Utilites.Loger;
using Assets.Scripts.SaveLoad.Data;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Scripts.ObjectsScripts.Coins
{
    public class CoinController : ISave, ILoad, IDieRestart, IFinish, IReset, IDisposable
    {
        private readonly IGameLogger _gameLogger;
        private readonly CoinDictinaryModel _dictinaryModel;
        private readonly Dictionary<string, CoinView> _dictinaryView;

        public event Action<int> CoinCollected;
        public event Action PickupRegistered;
        public event Action<Vector3> PickedAt;
        public int Total => _dictinaryView.Count;
        public int Collected
        {
            get
            {
                int count = 0;
                foreach (var coin in _dictinaryModel.ObjectModelds.Values)
                    if (coin.IsActivate) count++;
                return count;
            }
        }

        public CoinController(
            CoinDictinaryModel dictinaryModel,
            Dictionary<string, CoinView> dictinaryView,
            IGameLogger gameLogger)
        {
            _dictinaryModel = dictinaryModel;
            _dictinaryView = dictinaryView;
            _gameLogger = gameLogger;
        }

        public void Dispose()
        {
            foreach (var view in _dictinaryView.Values)
            {
                view.OnActivateObject -= ObjectActivateView;
            }

            foreach (var model in _dictinaryModel.ObjectModelds.Values)
            {
                model.OnObjectStatusChange -= OnModelStatusChanged;
                model.OnTakeValue -= OnCoinCollected;
            }
        }

        public void Initialization(LevelData levelData, LevelConfig levelConfig)
        {
            if (levelData == null)
            {
                throw new ArgumentNullException(nameof(levelData), "gameSaveData cannot be null");
            }

            if(levelData.Coins == null)
            {
                levelData.Coins = new Dictionary<string, CoinData>();
            }

            foreach (var pair in _dictinaryView)
            {
                string id = pair.Key;
                if (!levelData.Coins.TryGetValue(id, out var data) || data == null)
                {
                    data = new CoinData();
                    levelData.Coins[id] = data;
                }

                data.Id = id;
                pair.Value.OnActivateObject += ObjectActivateView;

                AddModel(data);
            }
        }

        public void AddModel(CoinData data)
        {
            var model = _dictinaryModel.AddObject(data);
            model.OnObjectStatusChange += OnModelStatusChanged;
            model.OnTakeValue += OnCoinCollected;
        }

        private void OnCoinCollected(int amount)
        {
            PickupRegistered?.Invoke();
            CoinCollected?.Invoke(amount);
        }

        //event from view to model
        public void ObjectActivateView(string id, bool status, Vector3 coords)
        {
            if (_dictinaryModel.ObjectModelds.TryGetValue(id, out var model))
            {
                if (!status || model.IsActivate) return;
                model.SetActivateStatus(true);
                model.Take();
                PickedAt?.Invoke(coords);
            }
            else
            {
                _gameLogger.LogWarning($"Coin with ID {id} not found in models", "Service");
            }
        }

        //event from model to view
        private void OnModelStatusChanged(string id, bool isActivated)
        {
            if (_dictinaryView.TryGetValue(id, out var view))
            {
                view.UpdateView(isActivated);
            }
        }

        public void Finish(LevelData levelData)
        {
            Reset();
        }

        public void DieRestart(LevelData levelData)
        {
            //Тут пусто... а нужен ли этот метод пока не понятно...
        }

        public void ResetAllObjects(LevelConfig levelConfig)
        {
            Reset();
        }

        private void Reset()
        {
            foreach (var model in _dictinaryModel.ObjectModelds.Values)
            {
                model.Reset();
            }
        }

        public void Save(LevelData levelData)
        {
            if (levelData == null) return;

            // Keep records belonging to objects absent from this version of the scene.
            foreach (var pair in _dictinaryModel.ObjectModelds)
            {
                levelData.Coins[pair.Key] = pair.Value.Data;
            }

            _gameLogger.Log($"Saved {levelData.Coins.Count} coins", "Service");
        }

        public void Load(LevelData levelData)
        {
            if (levelData?.Coins == null || levelData.Coins.Count == 0)
            {
                _gameLogger.Log("No check point data to load, using defaults");
                return;
            }

            //под вопосом...
            foreach (var objectData in levelData.Coins)
            {
                if (_dictinaryModel.ObjectModelds.TryGetValue(objectData.Key, out var model))
                {
                    model.SetActivateStatus(objectData.Value.IsActivated);
                }
                else
                {
                    _gameLogger.LogWarning($"Check point with ID {objectData.Key} not found in scene");
                }
            }

            _gameLogger.Log($"Loaded {levelData.Coins.Count} coins");
        }


    }
}
