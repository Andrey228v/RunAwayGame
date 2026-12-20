using Assets._Scripts.GameMVP;
using Assets.Scripts.UI;
using System;
using VContainer.Unity;

namespace Assets._Scripts.ObjectsScripts.UI.GamePanel
{
    public sealed class GamePanelController : ITickable, IDisposable
    {
        private readonly GamePanelModel _model;
        private readonly LevelAttemptTimer _timer;
        private readonly char[] _clock = new char[16];
        private int _lastCentiseconds = -1;
        private GamePanelView _view;

        public GamePanelController(GamePanelModel model, LevelAttemptTimer timer)
        {
            _model = model;
            _timer = timer;
        }

        public void AddGamePaneView(GamePanelView view)
        {
            _view = view;
            Tick();
            _model.OnWindowChange += _view.ShowPanel;
            _view.GameInterfacePanelView.OnTransitFromGameToMenu += _model.SetWindow;
            _view.GameMenuPanelView.OnButtonBackToGameClick += _model.SetWindow;
        }

        public void Tick()
        {
            int time = (int)(_timer.ElapsedSeconds * 100);
            if (_view == null || time == _lastCentiseconds)
            {
                return;
            }

            _lastCentiseconds = time;
            _view.GameInterfacePanelView.SetTime(_clock, FormatTime(time));
        }

        public void ShowVictory()
        {
            int time = (int)(_timer.ElapsedSeconds * 100);
            _view.GameWinPanelView.SetTime(_clock, FormatTime(time));
            _model.SetWindow(WindowType.WinPanel);
        }

        public void ShowGame()
        {
            Tick();
            _model.SetWindow(WindowType.InterfacePanel);
        }

        // Reuse the buffer for both TMP labels, including attempts longer than one hour.
        private int FormatTime(int centiseconds)
        {
            int minutes = centiseconds / 6000;
            minutes.TryFormat(_clock, out int length, "00");
            _clock[length++] = ':';
            int seconds = centiseconds / 100 % 60;
            _clock[length++] = (char)('0' + seconds / 10);
            _clock[length++] = (char)('0' + seconds % 10);
            _clock[length++] = '.';
            _clock[length++] = (char)('0' + centiseconds / 10 % 10);
            _clock[length++] = (char)('0' + centiseconds % 10);
            return length;
        }

        public void Dispose()
        {
            if (_view is null)
            {
                return;
            }

            _model.OnWindowChange -= _view.ShowPanel;
            _view.GameInterfacePanelView.OnTransitFromGameToMenu -= _model.SetWindow;
            _view.GameMenuPanelView.OnButtonBackToGameClick -= _model.SetWindow;
            _view = null;
        }
    }
}
