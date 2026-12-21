using Assets._Scripts.GameMVP.Levels;
using Assets._Scripts.SaveLoad.Data;
using Assets._Scripts.SaveLoad.Data.Interfaces.Game;
using Assets.Scripts.SaveLoad;
using Assets.Scripts.SaveLoad.Data;
using System;
using System.Collections.Generic;

namespace Assets._Scripts.GameControllers.Levels
{
    public sealed class LevelsController : ILoadGame
    {
        private readonly LevelsDictinaryModel _models;
        private readonly IEnumerable<LevelConfig> _levels;
        private Dictionary<string, LevelData> _progress;

        public LevelsController(LevelsDictinaryModel models, IEnumerable<LevelConfig> levels)
        {
            _models = models;
            _levels = levels;
        }

        public void Load(GameSaveData profile)
        {
            _progress = profile.LevelsData ??= new Dictionary<string, LevelData>();
            foreach (var level in _levels)
            {
                string id = GetId(level);
                if (!_progress.TryGetValue(id, out var data) || data == null)
                {
                    data = CreateData(level);
                }

                data.Id = id;
                if (_models.TryGetModel(id, out var model))
                {
                    model.SetData(data);
                }
                else
                {
                    _models.AddObject(data);
                }
            }
        }

        public int GetBestTimeCentiseconds(LevelConfig config)
        {
            return _models.TryGetModel(GetId(config), out var model)
                ? model.Data.BestTimeCentiseconds
                : 0;
        }

        public LevelData GetOrCreateLevelData(LevelConfig config)
        {
            string id = GetId(config);
            if (!_models.TryGetModel(id, out var model))
            {
                throw new InvalidOperationException($"Level '{id}' has no initialized profile model.");
            }

            // Only persist a level once the player enters it.
            _progress[id] = model.Data;
            return model.Data;
        }

        private static string GetId(LevelConfig config)
        {
            if (config == null || string.IsNullOrWhiteSpace(config.LevelId))
            {
                throw new InvalidOperationException("A level requires a non-empty LevelId.");
            }

            return config.LevelId;
        }

        private static LevelData CreateData(LevelConfig config)
        {
            return new LevelData(config.LevelId, false, new LastCheckPointData
            {
                position = config.StartPosition,
                rotation = config.PlayerStartRotation
            }, new PlayerData(), new Dictionary<string, CheckPointData>(), new Dictionary<string, CoinData>());
        }
    }
}
