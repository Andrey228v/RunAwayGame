using Assets._Scripts.UI._1MenuWindow.Achievements;
using Assets._Scripts.GameControllers.GameShop;
using Assets._Scripts.GameControllers.GameShop.Views;
using Assets._Scripts.ObjectsScripts.UI.GamePanel;
using Assets._Scripts.GameControllers;
using Assets._Scripts.GameControllers.Achievments;
using Assets._Scripts.GameControllers.Settings;
using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.GameMVP.Language;
using Assets._Scripts.UI._1MenuWindow;
using Assets._Scripts.UI._1MenuWindow.Language;
using Assets._Scripts.Utilites.Loger;
using System;
using VContainer.Unity;

namespace Assets._Scripts.EnteryPoints
{
    public class MenuEnteryPoint : IInitializable, IDisposable
    {
        private AchievmentsController _achievmentsController;
        private WalletController _walletController;
        private IGameLogger _gameLogger;
        private LanguageController _languageController;
        private LanguageViewMenu _viewLanguageMenu;
        private readonly GamePanelModel _windows;
        private MenuTabsView _menuTabsView;
        private readonly RewardBoard _rewards;
        private readonly ShopTabs _shopView;
        private readonly ShopController _shop;
        private readonly LanguageModel _language;
        private readonly LanguageManger _languageManger;
        private SettingsController _settingsController;
        private IGameLoopService _gameLoopController;

        public MenuEnteryPoint(
            AchievmentsController achievmentsController,
            IGameLogger gameLogger,
            WalletController walletController,
            LanguageController languageController,
            MenuTabsView menuTabsView,
            ShopController shop,
            LanguageModel language,
            GamePanelModel windows,
            LanguageViewMenu viewLanguageMenu,
            LanguageManger languageManger,
            SettingsController settingsController,
            IGameLoopService gameLoopController)
        {
            _achievmentsController = achievmentsController;
            _walletController = walletController;
            _gameLogger = gameLogger;
            _languageController = languageController;
            _viewLanguageMenu = viewLanguageMenu;
            _menuTabsView = menuTabsView;
            _rewards = menuTabsView.AchievmentsParent.GetComponent<RewardBoard>();
            _shopView = menuTabsView.GetComponentInChildren<ShopTabs>(true);
            _shop = shop;
            _language = language;
            _windows = windows;
            _languageManger = languageManger;
            _settingsController = settingsController;
            _gameLoopController = gameLoopController;
        }

        public void Initialize()
        {
            _walletController.AddView(_menuTabsView);
            _menuTabsView.BindRewards(_windows, _shop, _language);
            _shopView.Bind(_shop, _walletController, _language, _gameLoopController);

            _rewards.Bind(_achievmentsController, _language);
            _menuTabsView.GetComponent<RunFeedback>().Bind(_achievmentsController, _rewards, _language, _windows);
            _languageManger.AddLangageFlip(_menuTabsView);
            _languageController.AddView(_viewLanguageMenu);
            _settingsController.AddView(_menuTabsView);

            _windows.ProgressChanged += _menuTabsView.SetProgress;
            _menuTabsView.SetProgress(_windows.Reached, _windows.Total);
            _windows.OnWindowChange += OnWindowChanged;
            _menuTabsView.PageChanged += OnPageChanged;
            _menuTabsView.OnButtonDeletSaveClick += ResetSaveData;
        }

        public void Dispose()
        {
            _gameLogger.Log("MenuEnteryPoint OnDestroy", "Warning");
            _rewards.Unbind();

            _windows.ProgressChanged -= _menuTabsView.SetProgress;
            _windows.OnWindowChange -= OnWindowChanged;
            _menuTabsView.PageChanged -= OnPageChanged;
            _menuTabsView.OnButtonDeletSaveClick -= ResetSaveData;

            _shopView.Unbind();
            _walletController.RemoveView(_menuTabsView);
            _languageManger.RemoveLanguageFlip(_menuTabsView);
            _languageController.RemoveView(_viewLanguageMenu);
            _settingsController.RemoveView(_menuTabsView);
        }

        private void OnPageChanged(PageName page)
        {
            if (_windows.Current == WindowType.WinPanel)
            {
                _menuTabsView.SetMenuVisible(false);
                return;
            }

            _windows.SetWindow(page == PageName.Menu ? WindowType.InterfacePanel : WindowType.MenuPage);
        }

        private void OnWindowChanged(WindowType window)
        {
            _menuTabsView.SetMenuVisible(window == WindowType.InterfacePanel || window == WindowType.MenuPage);
        }

        private void ResetSaveData()
        {
            _gameLoopController.ResetProfile();
        }
    }
}