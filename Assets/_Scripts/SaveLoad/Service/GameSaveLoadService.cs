using Assets._Scripts.SaveLoad.Data;
using Assets._Scripts.Utilites.Loger;
using Assets.Scripts.SaveLoad;
using Assets.Scripts.SaveLoad.Data;
using System;
using System.Collections.Generic;

namespace Assets._Scripts.SaveLoad.Service
{
    public class GameSaveLoadService : IDisposable
    {
        private readonly EasySaveSystem _saveSystem;
        private readonly string _key = SaveUtilites.GAME_SAVE_KEY;
#if UNITY_WEBGL && !UNITY_EDITOR
        private bool _sync;
#endif
        private GameSaveData _gameSaveData;
        private readonly IGameLogger _gameLogger;

        public GameSaveData GameSaveData => _gameSaveData;

        public GameSaveLoadService(EasySaveSystem saveSystem,
            IGameLogger gameLogger) 
        {
            _saveSystem = saveSystem;
            _gameLogger = gameLogger;

#if UNITY_WEBGL && !UNITY_EDITOR
            var account = CloudProfile.RunAwayAccount();
            _sync = !string.IsNullOrEmpty(account);
            if (_sync) _key += "_" + account;
#endif
            LoadOrCreateSave();
        }

        public void Dispose()
        {
            _gameLogger.Log("GameSaveLoadService Dispose", "Service");

            SaveGame();

            _gameLogger.Log("GameSaveLoadService Dispose complite", "Service");
        }

        public void SaveGame()
        {
            _gameLogger.Log("GameSaveLoadService Save game", "Save");
            _gameSaveData.LastSaveTime = DateTime.UtcNow;
            _saveSystem.Save(_key, _gameSaveData);
#if UNITY_WEBGL && !UNITY_EDITOR
            if (_sync)
            {
                try { CloudProfile.RunAwaySave(Convert.ToBase64String(ES3.Serialize(_gameSaveData))); }
                catch (Exception) { UnityEngine.Debug.LogWarning("Cloud snapshot unavailable. Saved locally."); }
            }
#endif
        }

        public void ResetSaveData()
        {
            _gameSaveData = CreateSaveDataStandart();
            //тут должно быть обновление всех элементов ...
        }

        private GameSaveData CreateSaveDataStandart()
        {
            var data = new GameSaveData(
                new Dictionary<string, LevelData>(),
                new Dictionary<string, AchievmentData>(),
                new ShopData(),
                new WalletData(),
                new SettingsData(),
                DateTime.Now)
                        { };

            return data;
        }

        private void LoadOrCreateSave()
        {
            _gameLogger.Log("GameSaveLoadService LoadOrCreateSave", "Service");

            var local = _saveSystem.HasKey(_key) ? _saveSystem.Load<GameSaveData>(_key) : null;
            _gameSaveData = local;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (_sync)
            {
                try
                {
                    var remote = CloudProfile.RunAwayLoad();
                    int preference = CloudProfile.RunAwayPreferCloud();
                    _gameSaveData = CloudProfile.Choose(preference != 0 ? null : local, remote);
                    if (preference == 2 || (local != null && ReferenceEquals(local, _gameSaveData)))
                    {
                        var snapshot = Convert.ToBase64String(ES3.Serialize(_gameSaveData));
                        if (snapshot != remote || preference == 2) CloudProfile.RunAwaySave(snapshot);
                    }
                }
                catch (Exception)
                {
                    _sync = false;
                    UnityEngine.Debug.LogWarning("Invalid cloud profile. Cloud writes disabled for this session.");
                }
            }
#endif
            _gameSaveData ??= CreateSaveDataStandart();
            LevelSaveMigration.Apply(_gameSaveData);
            if (_gameSaveData != local) _saveSystem.Save(_key, _gameSaveData);
        }
    }
}