using Assets._Scripts.SaveLoad.Data;
using System;
using System.Collections.Generic;

namespace Assets.Scripts.SaveLoad.Data
{
    [Serializable]
    public class GameSaveData
    {
        public SettingsData SettingsData;
        [UnityEngine.SerializeField] public Dictionary<string, LevelData> LevelsData = new Dictionary<string, LevelData>(); // LevelController
        [UnityEngine.SerializeField] public Dictionary<string, AchievmentData> AchievmentsData; // AchievmentsController
        public ShopData ShopData; // ShopController
        public WalletData WalletData;
        public DateTime LastSaveTime;

        public GameSaveData(Dictionary<string, LevelData> levelsData,
            Dictionary<string, AchievmentData> achievmentsData, 
            ShopData shopData, 
            WalletData walletData,
            SettingsData settingsData,
            DateTime lastSaveTime)
        {
            LevelsData = levelsData;
            AchievmentsData = achievmentsData;
            ShopData = shopData;
            WalletData = walletData;
            SettingsData = settingsData;
            LastSaveTime = lastSaveTime;

            AchievmentData achData0 = new AchievmentData()
            {
                Id = "ACh_0",
                IsUnlock = false,
                TargetValue = 1,
                IsRevardEnable = false
            };

            AchievmentData achData3 = new AchievmentData()
            {
                Id = "ACh_3",
                IsUnlock = false,
                TargetValue = 1,
                IsRevardEnable = false
            };


            AchievmentData achData6 = new AchievmentData()
            {
                Id = "ACh_6",
                IsUnlock = false,
                TargetValue = 10,
                IsRevardEnable = false
            };


            AchievmentsData.Add("ACh_0", achData0);
            AchievmentsData.Add("ACh_3", achData3);
            AchievmentsData.Add("ACh_6", achData6);
        }
    }
}
