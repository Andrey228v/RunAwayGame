using Assets.Scripts.SaveLoad.Data;
using System.Collections.Generic;

namespace Assets._Scripts.SaveLoad.Service
{
    public static class LevelSaveMigration
    {
        public static void Apply(GameSaveData profile)
        {
            var levels = profile.LevelsData ??= new Dictionary<string, LevelData>();

            // Historical assignments are fixed, independent of the current menu and build order.
            Migrate(levels, "0", "Lvl0");
            Migrate(levels, "1", "Lvl1");
            Migrate(levels, "2", "Lvl2");
        }

        private static void Migrate(Dictionary<string, LevelData> levels, string legacyKey, string id)
        {
            if (!levels.TryGetValue(id, out var data) || data == null)
            {
                if (!levels.TryGetValue(legacyKey, out data) || data == null)
                {
                    return;
                }

                levels[id] = data;
                levels.Remove(legacyKey);
            }

            // The old record ID was a placeholder. Only the dictionary key identified the level.
            data.Id = id;
        }
    }
}
