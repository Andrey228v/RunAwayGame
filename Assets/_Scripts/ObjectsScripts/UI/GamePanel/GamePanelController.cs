using Assets.Scripts.UI;
using System;

namespace Assets._Scripts.ObjectsScripts.UI.GamePanel
{
    public sealed class GamePanelController : IDisposable
    {
        private readonly GamePanelModel _model;
        private GamePanelView _view;

        public GamePanelController(GamePanelModel model)
        {
            _model = model;
        }

        public void AddGamePaneView(GamePanelView view)
        {
            _view = view;
            _model.OnWindowChange += _view.ShowPanel;
            _view.GameInterfacePanelView.OnTransitFromGameToMenu += _model.SetWindow;
            _view.GameMenuPanelView.OnButtonBackToGameClick += _model.SetWindow;
        }

        public void ShowVictory()
        {
            _model.SetWindow(WindowType.WinPanel);
        }

        public void ShowGame()
        {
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
            _view.GameMenuPanelView.OnButtonBackToGameClick -= _model.SetWindow;
            _view = null;
        }
    }
}
