using Assets._Scripts.GameMVP;
using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.ObjectsScripts.UI.GamePanel;
using Assets._Scripts.SaveLoad.Service;
using Assets._Scripts.SceneLoading;
using Assets.Scripts.UI;
using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using VContainer.Unity;

namespace Assets._Scripts.EnteryPoints
{
    public class PlayerHUDEnteryPoint : IInitializable, IDisposable
    {
        private Func<GamePanelView> _gamePanelFactory;
        private WalletController _walletController;
        private GamePanelController _gamePanelController;
        private readonly LevelLoopService _levelLoopService;
        private LoadManager _loadManager;
        private List<SceneGroupHandle> _sceneGroupHandle;
        private GamePanelView _panel;
        private GameSaveLoadService _gameSaveLoadService;

        public PlayerHUDEnteryPoint(Func<GamePanelView> gamePanelFactory,
            GamePanelController gamePanelController,
            LevelLoopService levelLoopService,
            LoadManager loadManager,
            GameSaveLoadService gameSaveLoadService,
            List<SceneGroupHandle> sceneGroupHandle,
            WalletController walletController) 
        {
            _walletController = walletController;
            _gamePanelFactory = gamePanelFactory;
            _gamePanelController = gamePanelController;
            _levelLoopService = levelLoopService;
            _loadManager = loadManager;
            _sceneGroupHandle = sceneGroupHandle;
            _gameSaveLoadService = gameSaveLoadService;
        }

        public void Initialize()
        {
            var gameSaveData = _gameSaveLoadService.GameSaveData;

            _panel = _gamePanelFactory();
            _walletController.AddView(_panel, gameSaveData);

            _gamePanelController.AddGamePaneView(_panel);
            _panel.GameWinPanelView.OnButtonBackToMenuClick += TransitToMenuWindow;
            _panel.GameMenuPanelView.OnButtonBackToMenuClick += TransitToMenuWindow;
        }

        public void Dispose()
        {
            _walletController.RemoveView(_panel);

            _panel.GameWinPanelView.OnButtonBackToMenuClick -= TransitToMenuWindow;
            _panel.GameMenuPanelView.OnButtonBackToMenuClick -= TransitToMenuWindow;
        }

        private void TransitToMenuWindow()
        {
            if (_loadManager.IsLoading)
            {
                return;
            }

            _levelLoopService.SaveProgress();
            _loadManager.LoadSceneAsync(_sceneGroupHandle[0]).Forget();
        }
    }
}
