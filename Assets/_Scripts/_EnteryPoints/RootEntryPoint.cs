using Assets._Scripts.GameControllers;
using Assets._Scripts.GameControllers.Settings;
using Assets._Scripts.GameMVP.Language;
using Assets._Scripts.SceneLoading;
using Assets._Scripts.UI._1MenuWindow.Language;
using DG.Tweening;
using System;
using UnityEngine;
using VContainer.Unity;

namespace Assets._Scripts.EnteryPoints
{
    public sealed class RootEntryPoint : IInitializable, IDisposable
    {
        private readonly LoadManager _loadManager;
        private readonly IGameLoopService _gameLoopService;
        private readonly LanguageModel _languageModel;
        private readonly LanguageManger _languageManager;
        private readonly SettingsModel _settingsModel;
        private readonly SceneGroupHandle _sceneGroupHandle;

        public RootEntryPoint(
            LoadManager loadManager,
            IGameLoopService gameLoopService,
            LanguageModel languageModel,
            LanguageManger languageManager,
            SceneGroupHandle sceneGroupHandle,
            SettingsModel settingsModel)
        {
            _loadManager = loadManager;
            _gameLoopService = gameLoopService;
            _languageModel = languageModel;
            _languageManager = languageManager;
            _settingsModel = settingsModel;
            _sceneGroupHandle = sceneGroupHandle;
        }

        public void Initialize()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            DOTween.SetTweensCapacity(5000, 100);

            _gameLoopService.InitializeProfile();
            _languageModel.OnLangageIdChanged += _languageManager.SetLanguageId;
            _gameLoopService.LoadProfile();

            _languageModel.OnChangedForSave += _gameLoopService.SaveNow;
            _settingsModel.OnChangedForSave += _gameLoopService.SaveNow;

            _loadManager.LoadSceneAsync(_sceneGroupHandle);

        }

        public void Dispose()
        {
            _languageModel.OnChangedForSave -= _gameLoopService.SaveNow;
            _settingsModel.OnChangedForSave -= _gameLoopService.SaveNow;
            _languageModel.OnLangageIdChanged -= _languageManager.SetLanguageId;
        }
    }
}
