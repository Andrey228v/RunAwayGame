using Assets._Scripts.GameMVP;
using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.ObjectsScripts.UI.GamePanel;
using Assets._Scripts.SaveLoad.Service;
using Assets._Scripts.SceneLoading;
using Assets.Scripts.UI;
using Cysharp.Threading.Tasks;
using System;
using VContainer.Unity;

namespace Assets._Scripts.EnteryPoints
{
    public class PlayerHUDEnteryPoint : IInitializable, IDisposable
    {
        private Func<GamePanelView> _gamePanelFactory;
        private WalletController _walletController;
        private GamePanelController _gamePanelController;
        private readonly LevelLoopService _levelLoopService;
        private readonly ISceneNavigator _sceneNavigator;
        private GamePanelView _panel;
        private GameSaveLoadService _gameSaveLoadService;

        public PlayerHUDEnteryPoint(Func<GamePanelView> gamePanelFactory,
            GamePanelController gamePanelController,
            LevelLoopService levelLoopService,
            ISceneNavigator sceneNavigator,
            GameSaveLoadService gameSaveLoadService,
            WalletController walletController) 
        {
            _walletController = walletController;
            _gamePanelFactory = gamePanelFactory;
            _gamePanelController = gamePanelController;
            _levelLoopService = levelLoopService;
            _sceneNavigator = sceneNavigator;
            _gameSaveLoadService = gameSaveLoadService;
        }

        public void Initialize()
        {
            var gameSaveData = _gameSaveLoadService.GameSaveData;

            _panel = _gamePanelFactory();
            _walletController.AddView(_panel, gameSaveData);

            _gamePanelController.AddGamePaneView(_panel);
            _levelLoopService.LevelFinished += _gamePanelController.ShowVictory;
            _panel.GameWinPanelView.OnButtonBackToGameClick += StartNextAttempt;
            _panel.GameWinPanelView.OnButtonBackToMenuClick += TransitToMenuWindow;
            _panel.GameMenuPanelView.OnButtonBackToMenuClick += TransitToMenuWindow;

            if (_levelLoopService.State == LevelState.Finished)
            {
                _gamePanelController.ShowVictory();
            }
        }

        public void Dispose()
        {
            _levelLoopService.LevelFinished -= _gamePanelController.ShowVictory;
            if (_panel is null)
            {
                return;
            }

            _walletController.RemoveView(_panel);
            _panel.GameWinPanelView.OnButtonBackToGameClick -= StartNextAttempt;

            _panel.GameWinPanelView.OnButtonBackToMenuClick -= TransitToMenuWindow;
            _panel.GameMenuPanelView.OnButtonBackToMenuClick -= TransitToMenuWindow;
        }

        private void StartNextAttempt(WindowType _)
        {
            if (!_sceneNavigator.IsLoading && _levelLoopService.TryStartNextAttempt())
            {
                _gamePanelController.ShowGame();
            }
        }

        private void TransitToMenuWindow()
        {
            if (_sceneNavigator.IsLoading)
            {
                return;
            }

            _levelLoopService.SaveProgress();
            _sceneNavigator.LoadMenuAsync().Forget();
        }
    }
}
