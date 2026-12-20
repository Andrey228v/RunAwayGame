using Assets._Scripts.SaveLoad.Data.Interfaces;
using Assets._Scripts.Utilites.Loger;
using Assets.Scripts.SaveLoad.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Assets._Scripts.ObjectsScripts.Points.CheckPoint
{
    public class CheckPointsController : IInit, ISave, ILoad, IDieRestart, IFinish, IReset, IDisposable
    {
        private readonly IGameLogger _gameLogger;
        private readonly CheckPointDictinaryModel _dictinaryModel;
        private readonly Dictionary<string, CheckPointView> _dictinaryView;

        public event Action<Vector3> CheckPointReached;

        public CheckPointsController(
            CheckPointDictinaryModel dictinaryModel,
            Dictionary<string, CheckPointView> dictinaryView,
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
                model.OnTakePosition -= OnCheckPointReached;
            }
        }

        public void Initialization(LevelData levelData, LevelConfig levelConfig)
        {
            if (levelData == null)
            {
                throw new ArgumentNullException(nameof(levelData), "gameSaveData cannot be null");
            }

            if(levelData.CheckPoints == null)
            {
                levelData.CheckPoints = new Dictionary<string, CheckPointData>();
            }

            var dictSaveData = levelData.CheckPoints;

            foreach (var kye in _dictinaryView.Keys)
            {
                var id = kye;
                var view = _dictinaryView[id];

                CheckPointData data = null;

                if (dictSaveData.ContainsKey(id))
                {
                    data = dictSaveData[id];
                }
                else
                {
                    data = new CheckPointData
                    {
                        Id = id,
                        IsActivated = false
                    };

                    if (dictSaveData.TryAdd(id, data) == false)
                    {
                        throw new ArgumentNullException(nameof(levelData), "key Error");
                    }
                }

                view.OnActivateObject += ObjectActivateView;

                AddModel(data);
            }
        }

        public void AddModel(CheckPointData data)
        {
            var model = _dictinaryModel.AddObject(data);
            model.OnObjectStatusChange += OnModelStatusChanged;
            model.OnTakePosition += OnCheckPointReached;
        }

        private void OnCheckPointReached(Vector3 position)
        {
            CheckPointReached?.Invoke(position);
        }

        public void ObjectActivateView(string id, bool status, Vector3 coords)
        {
            if (_dictinaryModel.ObjectModelds.TryGetValue(id, out var model))
            {
                model.SetActivateStatus(status);
                model.Take(coords);
            }
            else
            {
                _gameLogger.LogWarning($"Object with ID {id} not found in models", "Service");
            }
        }

        private void OnModelStatusChanged(string id, bool isActivated)
        {
            if (_dictinaryView.TryGetValue(id, out var view))
            {
                view.UpdateView(isActivated);
            }
        }

        public void Finish(LevelData levelData)
        {
            foreach (var model in _dictinaryModel.ObjectModelds.Values)
            {
                model.Reset();
            }
        }

        public void DieRestart(LevelData levelData)
        {
            //Тут пусто... а нужен ли этот метод пока не понятно...
        }

        public void ResetAllObjects(LevelConfig levelConfig)
        {
            foreach (var model in _dictinaryModel.ObjectModelds.Values)
            {
                model.Reset();
            }
        }

        public void Save(LevelData levelData)
        {
            if (levelData == null) return;

            var keys = levelData.CheckPoints.Keys.ToList();

            foreach (var key in keys) // под вопросом Keys...
            {
                if (_dictinaryModel.TryGetModel(key, out var model))
                {
                    levelData.CheckPoints[key] = model.Data;
                }
                else
                {
                    throw new ArgumentNullException("ERROR KEY");
                }

            }

            _gameLogger.Log($"Saved {levelData.CheckPoints.Count} check points", "Service");
        }

        public void Load(LevelData levelData)
        {
            if (levelData?.CheckPoints == null || levelData.CheckPoints.Count == 0)
            {
                _gameLogger.Log("No check point data to load, using defaults");
                return;
            }

            //под вопосом...
            foreach (var objectData in levelData.CheckPoints)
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
