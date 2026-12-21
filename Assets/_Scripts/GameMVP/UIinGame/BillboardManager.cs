using Assets._Scripts.ObjectsScripts.Camera;
using Assets._Scripts.UI;
using System;
using System.Collections.Generic;
using VContainer.Unity;

namespace Assets._Scripts.GameMVP.UIinGame
{
    public sealed class BillboardManager : ILateTickable, IDisposable
    {
        private readonly List<Registration> _registrations = new();
        private bool _isDisposed;

        public IDisposable Register(UnitInfoUIView view, CameraView camera)
        {
            if (_isDisposed)
            {
                throw new ObjectDisposedException(nameof(BillboardManager));
            }

            var registration = new Registration(this, view, camera);
            _registrations.Add(registration);
            return registration;
        }

        public void LateTick()
        {
            foreach (var registration in _registrations)
            {
                registration.FaceCamera();
            }
        }

        public void Dispose()
        {
            _isDisposed = true;
            _registrations.Clear();
        }

        private sealed class Registration : IDisposable
        {
            private BillboardManager _owner;
            private UnitInfoUIView _view;
            private CameraView _camera;

            public Registration(BillboardManager owner, UnitInfoUIView view, CameraView camera)
            {
                _owner = owner;
                _view = view;
                _camera = camera;
            }

            public void FaceCamera()
            {
                if (_view == null || _camera == null || _camera.CameraCinemachine == null)
                {
                    return;
                }

                _view.transform.LookAt(_camera.CameraCinemachine.transform);
                _view.transform.Rotate(0, 180, 0);
            }

            public void Dispose()
            {
                _owner?._registrations.Remove(this);
                _owner = null;
                _view = null;
                _camera = null;
            }
        }
    }
}
