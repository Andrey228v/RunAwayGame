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
        private readonly Dictionary<string, LevelConfig> _menuLevels = new(StringComparer.Ordinal);

        public LevelsController(LevelsDictinaryModel models)
        {
            _models = models;
        }

        public void AddMenuView(IReadOnlyList<LevelUIView> views)
        {
            RemoveMenuView();
            foreach (var view in views)
            {
                var config = view.Level;
                string id = GetId(config);
                if (!_menuLevels.TryAdd(id, config))
                {
                    throw new InvalidOperationException($"Duplicate menu LevelId '{id}'.");
                }
            }
        }

        public void RemoveMenuView()
        {
            _menuLevels.Clear();
            _models.Clear();
        }

        public void Load(GameSaveData profile)
        {
            foreach (var entry in _menuLevels)
            {
                // A menu preview must not create progress for an unplayed level.
                var data = Find(profile, entry.Key) ?? CreateData(entry.Value);
                if (_models.TryGetModel(entry.Key, out var model))
                {
                    model.SetData(data);
                }
                else
                {
                    _models.AddObject(data);
                }
            }
        }

        public LevelData GetOrCreateLevelData(GameSaveData profile, LevelConfig config)
        {
            string id = GetId(config);
            var data = Find(profile, id) ?? CreateData(config);
            profile.LevelsData[id] = data;
            return data;
        }

        private static string GetId(LevelConfig config)
        {
            if (config == null || string.IsNullOrWhiteSpace(config.LevelId))
            {
                throw new InvalidOperationException("A level requires a non-empty LevelId.");
            }

            return config.LevelId;
        }

        private static LevelData Find(GameSaveData profile, string id)
        {
            profile.LevelsData ??= new Dictionary<string, LevelData>();
            if (!profile.LevelsData.TryGetValue(id, out var data) || data == null)
            {
                return null;
            }

            data.Id = id;
            return data;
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
