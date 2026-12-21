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
        public IReadOnlyList<int> Hub { get; }
        public LevelConfig HubLevel { get; }

        public SceneRouteCatalog(IEnumerable<SceneGroupHandle> groups, LevelConfig hub, int bootIndex, IGameLogger logger)
        {
            var registered = new HashSet<string>(StringComparer.Ordinal);
            foreach (SceneGroupHandle group in groups)
            {
                if (group?.scenesNames == null || group.scenesNames.Any(scene => scene == null))
                {
                    logger.LogError($"Missing scene references in group '{group?.groupName}'.");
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
                    // A broken level must not prevent opening other levels.
                    logger.LogError(exception.Message);
                }
            }

            if (hub == null || !_levels.TryGetValue(hub, out var plan))
                throw new ArgumentException("Missing start level route.");

            HubLevel = hub;
            Hub = plan;
        }

        public bool TryGetLevel(LevelConfig level, out IReadOnlyList<int> plan)
        {
            plan = null;
            return level != null && _levels.TryGetValue(level, out plan);
        }

        private static IReadOnlyList<int> BuildPlan(SceneGroupHandle group, int bootIndex)
        {
            var scenes = group.scenesNames;
            int roots = scenes.Count(item => item.type == SceneType.Active);
            int players = scenes.Count(item => item.type == SceneType.Player);
            int huds = scenes.Count(item => item.type == SceneType.HUD);
            if (roots != 1 || players != 1 || huds != 1)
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
                SceneType.Active => 0,
                SceneType.NoMain => 1,
                SceneType.Player => 2,
                SceneType.HUD => 3,
                _ => throw new ArgumentOutOfRangeException(nameof(type))
            };
        }
    }
}
