using Assets._Scripts.GameMVP;
using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.ObjectsScripts.UI.GamePanel;
using Assets.Scripts.UI;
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
        private GamePanelView _panel;

        public PlayerHUDEnteryPoint(Func<GamePanelView> gamePanelFactory,
            GamePanelController gamePanelController,
            LevelLoopService levelLoopService,
            WalletController walletController) 
        {
            _walletController = walletController;
            _gamePanelFactory = gamePanelFactory;
            _gamePanelController = gamePanelController;
            _levelLoopService = levelLoopService;
        }

        public void Initialize()
        {
            _panel = _gamePanelFactory();
            _walletController.AddView(_panel);

            _gamePanelController.AddGamePaneView(_panel);
            _levelLoopService.LevelFinished += _gamePanelController.ShowVictory;
            _panel.GameWinPanelView.OnButtonBackToGameClick += StartNextAttempt;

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

        }

        private void StartNextAttempt(WindowType _)
        {
            if (_levelLoopService.TryStartNextAttempt())
            {
                _gamePanelController.ShowGame();
            }
        }
    }
}
