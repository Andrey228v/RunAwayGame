using Assets._Scripts.GameControllers;
using Assets._Scripts.GameControllers.Achievments;
using Assets._Scripts.GameControllers.Levels;
using Assets._Scripts.GameControllers.Settings;
using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.GameMVP.Language;
using Assets._Scripts.SaveLoad.Service;
using Assets._Scripts.SceneLoading;
using Assets._Scripts.UI._1MenuWindow;
using Assets._Scripts.UI._1MenuWindow.Language;
using Assets._Scripts.Utilites.Loger;
using Cysharp.Threading.Tasks;
using System;
using VContainer.Unity;

namespace Assets._Scripts.EnteryPoints
{
    public class MenuEnteryPoint : IInitializable, IStartable, IDisposable
    {
        private GameSaveLoadService _gameSaveLoadService;
        private AchievmentsController _achievmentsController;
        private LevelsController _levelsController;
        private WalletController _walletController;
        private IGameLogger _gameLogger;
        private LanguageController _languageController;
        private LanguageViewMenu _viewLanguageMenu;
        private MenuTabsView _menuTabsView;
        private readonly ISceneNavigator _sceneNavigator;
        private readonly LanguageManger _languageManger;
        private SettingsController _settingsController;
        private IGameLoopService _gameLoopController;

        public MenuEnteryPoint(
            AchievmentsController achievmentsController,
            IGameLogger gameLogger,
            WalletController walletController,
            GameSaveLoadService gameSaveLoadService,
            LevelsController levelsController,
            LanguageController languageController,
            MenuTabsView menuTabsView,
            ISceneNavigator sceneNavigator,
            LanguageViewMenu viewLanguageMenu,
            LanguageManger languageManger,
            SettingsController settingsController,
            IGameLoopService gameLoopController)
        {
            _achievmentsController = achievmentsController;
            _walletController = walletController;
            _gameLogger = gameLogger;
            _levelsController = levelsController;
            _gameSaveLoadService = gameSaveLoadService;
            _languageController = languageController;
            _viewLanguageMenu = viewLanguageMenu;
            _menuTabsView = menuTabsView;
            _sceneNavigator = sceneNavigator;
            _languageManger = languageManger;
            _settingsController = settingsController;
            _gameLoopController = gameLoopController;
        }

        public void Initialize()
        {
            var gameSaveData = _gameSaveLoadService.GameSaveData;

            _walletController.AddView(_menuTabsView, gameSaveData);

            _achievmentsController.AddMenuView(_menuTabsView.AchievmentsParent);
            _levelsController.AddMenuView(_menuTabsView.LevelsParent);
            _languageManger.AddLangageFlip(_menuTabsView);
            _languageController.AddView(_viewLanguageMenu);
            _settingsController.AddView(_menuTabsView);
        }

        public void Start()
        {
            var gameSaveData = _gameSaveLoadService.GameSaveData;

            _levelsController.Initialization(gameSaveData);

            _gameLoopController.LoadProfile();


            _menuTabsView.OnLevelSelected += LoadLevel;

            _menuTabsView.OnButtonDeletSaveClick += ResetSaveData;
        }

        public void Dispose()
        {
            _gameLogger.Log("MenuEnteryPoint OnDestroy", "Warning");
            _achievmentsController.DisposeMenuView();
            _levelsController.DisposeMenuView();

            _menuTabsView.OnLevelSelected -= LoadLevel;

            _menuTabsView.OnButtonDeletSaveClick -= ResetSaveData;

            _walletController.RemoveView(_menuTabsView);
            _languageManger.RemoveLanguageFlip(_menuTabsView);
            _languageController.RemoveView(_viewLanguageMenu);
            _settingsController.RemoveView(_menuTabsView);
        }

        private void LoadLevel(LevelConfig level)
        {
            _sceneNavigator.LoadLevelAsync(level).Forget();
        }

        private void ResetSaveData()
        {
            _gameLoopController.ResetProfile();
        }
    }
}
