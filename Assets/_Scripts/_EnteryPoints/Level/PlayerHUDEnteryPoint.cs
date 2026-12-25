using Assets._Scripts.GameMVP;
using Assets._Scripts.ObjectsScripts.UI.GamePanel;
using Assets.Scripts.UI;
using Assets._Scripts.GameMVP.Language;
using System;
using VContainer.Unity;
using Assets._Scripts.GameControllers;
using Assets._Scripts.GameControllers.Wallets;

namespace Assets._Scripts.EnteryPoints
{
    public class PlayerHUDEnteryPoint : IInitializable, IDisposable
    {
        private Func<GamePanelView> _gamePanelFactory;
        private GamePanelController _gamePanelController;
        private readonly LevelLoopService _levelLoopService;
        private GamePanelView _panel;
        private readonly LanguageModel _language;
        private readonly WalletController _wallet;
        private readonly IGameLoopService _profile;

        public PlayerHUDEnteryPoint(Func<GamePanelView> gamePanelFactory,
            GamePanelController gamePanelController,
            LevelLoopService levelLoopService, LanguageModel language, WalletController wallet, IGameLoopService profile)
        {
            _gamePanelFactory = gamePanelFactory;
            _gamePanelController = gamePanelController;
            _levelLoopService = levelLoopService;
            _language = language;
            _wallet = wallet;
            _profile = profile;
        }

        public void Initialize()
        {
            _panel = _gamePanelFactory();
            _panel.GameWinPanelView.BindVideo(_wallet, _profile);
            _panel.GameWinPanelView.Localize(_language.CurrentLanguage);
            _language.OnLanguageChanged += _panel.GameWinPanelView.Localize;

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

            _language.OnLanguageChanged -= _panel.GameWinPanelView.Localize;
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
