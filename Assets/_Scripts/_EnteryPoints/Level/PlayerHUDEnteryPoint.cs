using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.ObjectsScripts.UI.GamePanel;
using Assets.Scripts.UI;
using System;
using VContainer.Unity;

namespace Assets._Scripts.EnteryPoints
{
    public sealed class PlayerHUDEnteryPoint : IInitializable, IDisposable
    {
        private readonly Func<GamePanelView> _create;
        private readonly WalletController _wallet;
        private readonly GamePanelController _controller;
        private GamePanelView _view;

        public PlayerHUDEnteryPoint(Func<GamePanelView> create, WalletController wallet, GamePanelController controller)
        {
            _create = create;
            _wallet = wallet;
            _controller = controller;
        }

        public void Initialize()
        {
            _view = _create();
            _wallet.AddView(_view);
            _controller.Bind(_view);
        }

        public void Dispose()
        {
            _controller.Unbind();
            _wallet.RemoveView(_view);
            if (_view) UnityEngine.Object.Destroy(_view.gameObject);
        }
    }
}
