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
        public LastCheckPointData LastCheckPointPosition;
        public PlayerData PlayerData; // под вопросом. Вроде как не используется...
        public Dictionary<string, CheckPointData> CheckPoints;
        public Dictionary<string, CoinData> Coins;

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
