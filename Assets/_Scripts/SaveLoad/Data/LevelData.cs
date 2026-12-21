using Assets._Scripts.SaveLoad.Data;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts.SaveLoad.Data
{
    [Serializable]
    public class LevelData
    {
        public string Id;
        public bool IsLevelStart; // Был ли уровень запущен до этого запуска ??
        public int ProgressMax;
        public int CurrentProgress;
        public double AttemptSeconds;
        // Zero also represents saves created before personal bests were tracked.
        public int BestTimeCentiseconds;
        public LastCheckPointData LastCheckPointPosition;
        public PlayerData PlayerData; // под вопросом. Вроде как не используется...
        public Dictionary<string, CheckPointData> CheckPoints;
        public Dictionary<string, CoinData> Coins;

        public bool TrySetPersonalBest(int centiseconds)
        {
            if (centiseconds <= 0 || (BestTimeCentiseconds > 0 && centiseconds >= BestTimeCentiseconds))
            {
                return false;
            }

            BestTimeCentiseconds = centiseconds;
            return true;
        }

        public bool HasActiveCheckpoint()
        {
            if (LastCheckPointPosition == null || CheckPoints == null)
            {
                return false;
            }

            foreach (var point in CheckPoints.Values)
            {
                if (point != null && point.IsActivated)
                {
                    return true;
                }
            }

            return false;
        }

        public LevelData(
            string id,
            bool isLevelStart,
            LastCheckPointData lastCheckPointPosition, 
            PlayerData playerData,
            Dictionary<string, CheckPointData> checkPoints,
            Dictionary<string, CoinData> coins)
        {
            Id = id;
            IsLevelStart = isLevelStart;
            LastCheckPointPosition = lastCheckPointPosition;
            PlayerData = playerData;
            CheckPoints = checkPoints;
            Coins = coins;
        }
    }
}
