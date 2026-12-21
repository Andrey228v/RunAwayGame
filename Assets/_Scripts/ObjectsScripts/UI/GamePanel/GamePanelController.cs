using Assets._Scripts.GameControllers.Settings;
using Assets._Scripts.UI;
using Assets._Scripts.UI._1MenuWindow.Language;
using Assets._Scripts.GameMVP;
using Assets.Scripts.UI;
using System;
using VContainer.Unity;

namespace Assets._Scripts.ObjectsScripts.UI.GamePanel
{
    public sealed class GamePanelController : ITickable, IDisposable
    {
        private readonly SettingsModel _settings;
        private readonly GamePanelModel _model;
        private readonly LevelAttemptTimer _timer;
        private readonly LevelLoopService _loop;
        private readonly LanguageManger _language;
        private readonly char[] _clock = new char[LevelTimeText.BufferSize];
        private int _lastCentiseconds = -1;
        private GamePanelView _view;

        public GamePanelController(GamePanelModel model, LevelAttemptTimer timer,
            LevelLoopService loop, LanguageManger language, SettingsModel settings)
        {
            _settings = settings;
            _model = model;
            _timer = timer;
            _loop = loop;
            _language = language;
        }

        public void AddGamePaneView(GamePanelView view)
        {
            _view = view;
            _view.GameInterfacePanelView.SetSoundStatus(_settings.IsSoundOn);
            Tick();
            _model.OnWindowChange += _view.ShowPanel;
            _view.GameInterfacePanelView.OnTransitFromGameToMenu += _model.SetWindow;
            _view.GameInterfacePanelView.OnChangeStatusSoundButtonClick += _settings.ToggleSound;
            _settings.OnSoundStatusChanged += _view.GameInterfacePanelView.SetSoundStatus;
            _view.GameMenuPanelView.OnButtonBackToGameClick += _model.SetWindow;
        }

        public void Tick()
        {
            int time = _timer.ElapsedCentiseconds;
            if (_view == null || time == _lastCentiseconds)
            {
                return;
            }

            _lastCentiseconds = time;
            _view.GameInterfacePanelView.SetTime(_clock, LevelTimeText.Write(_clock, time));
        }

        public void ShowVictory()
        {
            int time = _timer.ElapsedCentiseconds;
            _view.GameWinPanelView.SetTime(_clock, LevelTimeText.Write(_clock, time));
            var language = _language.Current;
            _view.GameWinPanelView.SetPersonalBest(
                _loop.IsNewPersonalBest ? language.NewPersonalBest : language.PersonalBest,
                _loop.BestTimeCentiseconds);
            _model.SetWindow(WindowType.WinPanel);
        }

        public void ShowGame()
        {
            Tick();
            _model.SetWindow(WindowType.InterfacePanel);
        }

        public void Dispose()
        {
            if (_view is null)
            {
                return;
            }

            _model.OnWindowChange -= _view.ShowPanel;
            _view.GameInterfacePanelView.OnTransitFromGameToMenu -= _model.SetWindow;
            _view.GameInterfacePanelView.OnChangeStatusSoundButtonClick -= _settings.ToggleSound;
            _settings.OnSoundStatusChanged -= _view.GameInterfacePanelView.SetSoundStatus;
            _view.GameMenuPanelView.OnButtonBackToGameClick -= _model.SetWindow;
            _view = null;
        }
    }
}
