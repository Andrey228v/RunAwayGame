//using Assets._Scripts.GameControllers.Settings;
using Assets._Scripts.UI._1MenuWindow.Language;
using Assets.Scripts.UI;
using System;

namespace Assets._Scripts.ObjectsScripts.UI.GamePanel
{
    public sealed class GamePanelController : IDisposable
    {
        //private readonly SettingsModel _settings;
        private readonly GamePanelModel _model;
        private readonly LanguageManger _language;
        private GamePanelView _view;

        public GamePanelController(GamePanelModel model, 
            LanguageManger language
            //SettingsModel settings
            )
        {
            //_settings = settings;
            _model = model;
            _language = language;
        }

        public void AddGamePaneView(GamePanelView view)
        {
            _view = view;
            //_view.GameInterfacePanelView.SetSoundStatus(_settings.IsSoundOn);
            _model.OnWindowChange += _view.ShowPanel;
            _view.ShowPanel(_model.Current);
            //_view.GameInterfacePanelView.OnTransitFromGameToMenu += _model.SetWindow;
            //_view.GameInterfacePanelView.OnChangeStatusSoundButtonClick += _settings.ToggleSound;
            //_settings.OnSoundStatusChanged += _view.GameInterfacePanelView.SetSoundStatus;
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
            //_view.GameInterfacePanelView.OnTransitFromGameToMenu -= _model.SetWindow;
            //_view.GameInterfacePanelView.OnChangeStatusSoundButtonClick -= _settings.ToggleSound;
            //_settings.OnSoundStatusChanged -= _view.GameInterfacePanelView.SetSoundStatus;
            _view.GameMenuPanelView.OnButtonBackToGameClick -= _model.SetWindow;
            _view = null;
        }
    }
}
