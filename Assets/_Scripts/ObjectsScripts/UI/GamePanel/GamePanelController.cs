using Assets._Scripts.UI._1MenuWindow.Language;
using Assets.Scripts.UI;
using System;

namespace Assets._Scripts.ObjectsScripts.UI.GamePanel
{
    public sealed class GamePanelController : IDisposable
    {
        private readonly GamePanelModel _model;
        private readonly LanguageManger _language;
        private GamePanelView _view;

        public GamePanelController(GamePanelModel model, 
            LanguageManger language
            )
        {
            _model = model;
            _language = language;
        }

        public void AddGamePaneView(GamePanelView view)
        {
            _view = view;
            _model.OnWindowChange += _view.ShowPanel;
            _view.ShowPanel(_model.Current);
            _view.GameMenuPanelView.OnButtonBackToGameClick += _model.SetWindow;
        }

        public void ShowVictory()
        {
            var language = _language.Current;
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
            _view.GameMenuPanelView.OnButtonBackToGameClick -= _model.SetWindow;
            _view = null;
        }
    }
}
