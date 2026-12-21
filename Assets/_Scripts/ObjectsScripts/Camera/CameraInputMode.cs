using Assets._Scripts.GameControllers.Settings;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer.Unity;

namespace Assets._Scripts.ObjectsScripts.Camera
{
    public sealed class CameraInputMode : ITickable, System.IDisposable
    {
        private readonly SettingsModel _settings;
        private bool _cursor;
        private bool _locked;
        private float _previousScale;
        public bool Modal { get; private set; }
        public bool CursorFree => !_locked;
        public float LookScale => _locked ? _settings.Sensitivity : 0f;

        public CameraInputMode(SettingsModel settings) => _settings = settings;

        public void SetModal(bool open)
        {
            if (Modal == open) return;
            Modal = open;
            if (open)
            {
                _previousScale = Time.timeScale;
                Time.timeScale = 0f;
                Lock(false);
            }
            else Time.timeScale = _previousScale;
        }

        public void Tick()
        {
            var mouse = Mouse.current;
            if (Modal || mouse == null || !Application.isFocused)
            {
                Lock(false);
                return;
            }

            if (!_settings.HoldRightButton && Keyboard.current?.tabKey.wasPressedThisFrame == true)
                _cursor = !_cursor;

            Lock(_settings.HoldRightButton ? mouse.rightButton.isPressed : !_cursor);
        }

        private void Lock(bool value)
        {
            var mode = value ? CursorLockMode.Locked : CursorLockMode.None;
            if (_locked == value && Cursor.lockState == mode && Cursor.visible != value) return;
            _locked = value;
            Cursor.lockState = mode;
            Cursor.visible = !value;
        }

        public void Dispose()
        {
            SetModal(false);
            Lock(false);
        }
    }
}
