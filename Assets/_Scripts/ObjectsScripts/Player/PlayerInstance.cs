using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.ObjectsScripts.Camera;
using Assets._Scripts.UI;
using System;

namespace Assets._Scripts.ObjectsScripts.Player
{
    // PlayerScope owns the controller. The instance owns the links to longer-lived services.
    public sealed class PlayerInstance : IDisposable
    {
        private readonly CameraView _camera;
        private readonly WalletController _wallet;
        private readonly UnitInfoUIView _info;
        private readonly IDisposable _billboard;
        private bool _disposed;

        public PlayerController Controller { get; }
        public PlayerMB View { get; }

        internal PlayerInstance(PlayerController controller, PlayerMB view, CameraView camera,
            WalletController wallet, UnitInfoUIView info, IDisposable billboard)
        {
            Controller = controller;
            View = view;
            _camera = camera;
            _wallet = wallet;
            _info = info;
            _billboard = billboard;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _billboard.Dispose();
            _wallet.RemoveView(_info);
            if (_camera != null && _camera.CameraCinemachine != null && View != null
                && _camera.CameraCinemachine.Follow == View.transform)
            {
                _camera.SetTarget(null);
            }
        }
    }
}
