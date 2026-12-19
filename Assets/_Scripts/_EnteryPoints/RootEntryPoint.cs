using Assets._Scripts.GameControllers;
using Assets._Scripts.GameControllers.Settings;
using Assets._Scripts.GameMVP.Language;
using Assets._Scripts.SaveLoad.Service;
using Assets._Scripts.SceneLoading;
using Assets._Scripts.UI._1MenuWindow.Language;
using DG.Tweening;
using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using UnityEngine;
using VContainer.Unity;

namespace Assets._Scripts.EnteryPoints
{
    public sealed class RootEntryPoint : IInitializable, IDisposable
    {
        private readonly LoadManager _loadManager;
        private readonly List<SceneGroupHandle> _sceneGroups;
        private readonly IGameLoopService _gameLoopService;
        private readonly GameSaveLoadService _gameSaveLoadService;
        private readonly LanguageModel _languageModel;
        private readonly LanguageManger _languageManager;
        private readonly SettingsModel _settingsModel;

        public RootEntryPoint(
            LoadManager loadManager,
            List<SceneGroupHandle> sceneGroups,
            IGameLoopService gameLoopService,
            GameSaveLoadService gameSaveLoadService,
            LanguageModel languageModel,
            LanguageManger languageManager,
            SettingsModel settingsModel)
        {
            _loadManager = loadManager;
            _sceneGroups = sceneGroups;
            _gameLoopService = gameLoopService;
            _gameSaveLoadService = gameSaveLoadService;
            _languageModel = languageModel;
            _languageManager = languageManager;
            _settingsModel = settingsModel;
        }

        public void Initialize()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            DOTween.SetTweensCapacity(5000, 100);

            _gameLoopService.InitializeProfile();
            _languageManager.Initialization(_gameSaveLoadService.GameSaveData);

            _languageModel.OnChangedForSave += _gameLoopService.SaveNow;
            _settingsModel.OnChangedForSave += _gameLoopService.SaveNow;
            _languageModel.OnLangageIdChanged += _languageManager.SetLanguageId;

            _loadManager.LoadSceneAsync(_sceneGroups[0]).Forget();
        }

        public void Dispose()
        {
            _languageModel.OnChangedForSave -= _gameLoopService.SaveNow;
            _settingsModel.OnChangedForSave -= _gameLoopService.SaveNow;
            _languageModel.OnLangageIdChanged -= _languageManager.SetLanguageId;
        }
    }
}
