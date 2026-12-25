using Assets._Scripts.SaveLoad.Data.Interfaces;
using Assets._Scripts.Utilites.Loger;
using Assets.Scripts.SaveLoad.Data;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Scripts.ObjectsScripts.Points.CheckPoint
{
    public class CheckPointsController : IInit, ISave, ILoad, IDieRestart, IFinish, IReset, IDisposable
    {
        private readonly IGameLogger _gameLogger;
        private readonly CheckPointDictinaryModel _dictinaryModel;
        private readonly Dictionary<string, CheckPointView> _dictinaryView;

        private readonly GameMVP.RunMetrics _metrics = new();
        internal void RecordInput() => _metrics.StartPlaying();
        internal void RecordDeath() => _metrics.Death();
        private double? _startedAt;
        private int ElapsedMs => _startedAt is double start
            ? (int)Math.Clamp((Time.timeAsDouble - start) * 1000, 1, int.MaxValue) : 0;

        public event Action<Vector3> CheckPointReached;
        public event Action<int, int> ProgressChanged;

        private void PublishProgress()
        {
            int reached = 0;
            foreach (var model in _dictinaryModel.ObjectModelds.Values)
                if (model.IsActivate) reached++;
            ProgressChanged?.Invoke(reached, _dictinaryView.Count);
        }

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

            foreach (var pair in _dictinaryView)
            {
                string id = pair.Key;
                if (!levelData.CheckPoints.TryGetValue(id, out var data) || data == null)
                {
                    data = new CheckPointData();
                    levelData.CheckPoints[id] = data;
                }

                data.Id = id;
                pair.Value.OnActivateObject += ObjectActivateView;

                AddModel(data);
            }

            PublishProgress();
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

        public void ObjectActivateView(string id, bool status, Vector3 coords) => Activate(id, status, coords, false);

        private void Activate(string id, bool status, Vector3 coords, bool skipped)
        {
            if (_dictinaryModel.ObjectModelds.TryGetValue(id, out var model))
            {
                if (status && id == "Ch1" && !model.IsActivate) _startedAt ??= Time.timeAsDouble;
                if (status && !model.IsActivate && id.StartsWith("Ch") && int.TryParse(id.Substring(2), out int number))
                    _metrics.Reach(number, skipped);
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
                PublishProgress();
            }
        }

        public bool SkipNext()
        {
            int last = 0;
            foreach (var pair in _dictinaryModel.ObjectModelds)
                if (pair.Value.IsActivate && pair.Key.StartsWith("Ch") &&
                    int.TryParse(pair.Key.Substring(2), out int number)) last = Mathf.Max(last, number);
            if (last == 0 || !_dictinaryView.TryGetValue("Ch" + (last + 1), out var next)) return false;
            // Keep the finish and trophy, but exclude assisted runs from the time leaderboard.
            _startedAt = null;
            Activate(next.Id, true, next.Spawn, true);
            return true;
        }

        public void Finish(LevelData levelData)
        {
            _metrics.Finish();
            int elapsed = ElapsedMs;
            if (elapsed > 0 && (levelData.BestRunMs == 0 || elapsed < levelData.BestRunMs))
                levelData.BestRunMs = elapsed;
            _startedAt = null;
            levelData.ActiveRunMs = 0;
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
            _startedAt = null;
            foreach (var model in _dictinaryModel.ObjectModelds.Values)
            {
                model.Reset();
            }
        }

        public void Save(LevelData levelData)
        {
            if (levelData == null) return;

            levelData.ActiveRunMs = ElapsedMs;
            // Keep records belonging to objects absent from this version of the scene.
            foreach (var pair in _dictinaryModel.ObjectModelds)
            {
                levelData.CheckPoints[pair.Key] = pair.Value.Data;
            }

            _gameLogger.Log($"Saved {levelData.CheckPoints.Count} check points", "Service");
        }

        public void Load(LevelData levelData)
        {
            int last = 0;
            if (levelData?.CheckPoints != null)
                foreach (var pair in levelData.CheckPoints)
                    if (pair.Value?.IsActivated == true && _dictinaryView.ContainsKey(pair.Key) &&
                        pair.Key.StartsWith("Ch") && int.TryParse(pair.Key.Substring(2), out int n))
                        last = Mathf.Max(last, n);
            _metrics.Begin(last);
            _startedAt = levelData != null && levelData.ActiveRunMs > 0 && levelData.HasActiveCheckpoint()
                ? Time.timeAsDouble - levelData.ActiveRunMs / 1000d : (double?)null;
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