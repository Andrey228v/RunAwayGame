using Assets._Scripts.GameControllers;
using Assets._Scripts.GameControllers.Settings;
using Assets._Scripts.GameMVP.Language;
using Assets._Scripts.SceneLoading;
using Assets._Scripts.UI._1MenuWindow.Language;
using DG.Tweening;
using Cysharp.Threading.Tasks;
using System;
using UnityEngine;
using VContainer.Unity;

namespace Assets._Scripts.EnteryPoints
{
    public sealed class RootEntryPoint : IInitializable, IDisposable
    {
        private readonly ISceneNavigator _sceneNavigator;
        private readonly IGameLoopService _gameLoopService;
        private readonly LanguageModel _languageModel;
        private readonly LanguageManger _languageManager;
        private readonly SettingsModel _settingsModel;

        public RootEntryPoint(
            ISceneNavigator sceneNavigator,
            IGameLoopService gameLoopService,
            LanguageModel languageModel,
            LanguageManger languageManager,
            SettingsModel settingsModel)
        {
            _sceneNavigator = sceneNavigator;
            _gameLoopService = gameLoopService;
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
            _languageModel.OnLangageIdChanged += _languageManager.SetLanguageId;
            _gameLoopService.LoadProfile();

            _languageModel.OnChangedForSave += _gameLoopService.SaveNow;
            _settingsModel.OnChangedForSave += _gameLoopService.SaveNow;

            _sceneNavigator.LoadMenuAsync().Forget();
        }

        public void Dispose()
        {
            _languageModel.OnChangedForSave -= _gameLoopService.SaveNow;
            _settingsModel.OnChangedForSave -= _gameLoopService.SaveNow;
            _languageModel.OnLangageIdChanged -= _languageManager.SetLanguageId;
        }
    }
}
