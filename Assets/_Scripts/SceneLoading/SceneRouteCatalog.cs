using Assets._Scripts.Utilites.Loger;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Assets._Scripts.SceneLoading
{
    public sealed class SceneRouteCatalog
    {
        private readonly Dictionary<LevelConfig, IReadOnlyList<int>> _levels = new Dictionary<LevelConfig, IReadOnlyList<int>>();

        public IEnumerable<LevelConfig> Levels => _levels.Keys;
        public IReadOnlyList<int> Menu { get; }

        public SceneRouteCatalog(IEnumerable<SceneGroupHandle> groups, int bootIndex, IGameLogger logger)
        {
            var registered = new HashSet<string>(StringComparer.Ordinal);
            foreach (SceneGroupHandle group in groups)
            {
                if (group?.scenesNames == null || group.scenesNames.Any(scene => scene == null))
                {
                    logger.LogError($"Missing scene references in group '{group?.groupName}'.");
                    continue;
                }

                if (group.scenesNames.Any(scene => scene.type == SceneType.Menu))
                {
                    if (Menu != null || group.level != null)
                    {
                        throw new ArgumentException("Expected one menu group without a level configuration.");
                    }

                    Menu = BuildPlan(group, bootIndex);
                    continue;
                }

                if (group.level == null || string.IsNullOrWhiteSpace(group.level.LevelId)
                    || !registered.Add(group.level.LevelId))
                {
                    throw new ArgumentException($"Missing or duplicate LevelId in {group.groupName}.");
                }

                try
                {
                    _levels.Add(group.level, BuildPlan(group, bootIndex));
                }
                catch (ArgumentException exception)
                {
                    // A broken level must not prevent opening the menu or other levels.
                    logger.LogError(exception.Message);
                }
            }

            if (Menu == null)
            {
                throw new ArgumentException("No group contains a menu scene.");
            }
        }

        public bool TryGetLevel(LevelConfig level, out IReadOnlyList<int> plan)
        {
            plan = null;
            return level != null && _levels.TryGetValue(level, out plan);
        }

        private static IReadOnlyList<int> BuildPlan(SceneGroupHandle group, int bootIndex)
        {
            var scenes = group.scenesNames;
            int roots = scenes.Count(item => item.type == SceneType.Active || item.type == SceneType.Menu);
            int players = scenes.Count(item => item.type == SceneType.Player);
            int huds = scenes.Count(item => item.type == SceneType.HUD);
            if (roots != 1 || players > 1 || huds > players || (group.level == null && players > 0))
            {
                throw new ArgumentException($"Invalid scope dependencies in {group.groupName}.");
            }

            int[] indices = scenes
                .OrderBy(item => GetLoadOrder(item.type))
                .Select(item => item.scene?.BuildIndex ?? -1)
                .ToArray();

            if (indices.Any(index => index < 0 || index == bootIndex || !Application.CanStreamedLevelBeLoaded(index))
                || indices.Distinct().Count() != indices.Length)
            {
                throw new ArgumentException($"Invalid or duplicate scenes in {group.groupName}.");
            }

            return Array.AsReadOnly(indices);
        }

        private static int GetLoadOrder(SceneType type)
        {
            return type switch
            {
                SceneType.Active or SceneType.Menu => 0,
                SceneType.NoMain => 1,
                SceneType.Player => 2,
                SceneType.HUD => 3,
                _ => throw new ArgumentOutOfRangeException(nameof(type))
            };
        }
    }
}
