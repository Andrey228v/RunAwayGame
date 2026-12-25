using Assets._Scripts.GameControllers.Settings;
using Assets._Scripts.ObjectsScripts.UI.GamePanel;
using Assets.Input;
using System;
using Unity.Cinemachine;
using Assets.Scripts.SaveLoad.Data;
using Assets._Scripts.ObjectsScripts.Points.CheckPoint;
using Assets._Scripts.ObjectsScripts.Points.Finish;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

namespace Assets._Scripts.ObjectsScripts.Camera
{
    public class CameraView : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera _cameraCinemachine;

        private SettingsModel _settings;
        private Assets._Scripts.GameMVP.LevelLoopService _loop;
        private float _normalFar;
        private Dictionary<string, CheckPointView> _points;
        private FinishPointView _finish;

        private void ApplyDistance()
        {
            var lens = _cameraCinemachine.Lens;
            lens.FarClipPlane = _settings.Graphics switch
            {
                GraphicsMode.High => 1800f,
                GraphicsMode.Medium => SettingsModel.MediumDistance,
                _ => _normalFar
            };
            _cameraCinemachine.Lens = lens;
        }

        private MobileInput _mobile;
        private GamePanelModel _windows;
        private float _desiredRadius, _zoomVelocity, _normalFraming;
        private CinemachineRotationComposer _composer;
        private CinemachineOrbitalFollow _orbit;
        private CinemachineInputAxisController _axes;

        public event Action<Quaternion> OnCameraAngleChanged;

        public CinemachineCamera CameraCinemachine => _cameraCinemachine;

        [Inject]
        public void Construct(MobileInput mobile, SettingsModel settings, GamePanelModel windows,
            Assets.Scripts.SaveLoad.Data.LevelData data, Assets._Scripts.GameMVP.LevelLoopService loop,
            Dictionary<string, CheckPointView> points, FinishPointView finish)
        {
            _settings = settings;
            _normalFar = _cameraCinemachine.Lens.FarClipPlane;
            settings.DisplayChanged += ApplyDistance;
            ApplyDistance();
            _mobile = mobile;
            _orbit = _cameraCinemachine.GetComponent<CinemachineOrbitalFollow>();
            _axes = _cameraCinemachine.GetComponent<CinemachineInputAxisController>();

            // The default Look action also matches touchscreen drags on the joystick.
            _axes.ReadControlValueOverride = (action, hint, context, read) =>
            {
                var device = action.activeControl?.device;
                if (windows.Current != WindowType.InterfacePanel || device is Touchscreen ||
                    (windows.FreeCursor && device is Mouse)) return 0f;
                if (device is Mouse mouse && settings.HoldRightMouse && !mouse.rightButton.isPressed)
                    return 0f;
                float value = read(action, hint, context, null);
                return device is Mouse ? value * (settings.MousePercent * .01f) : value;
            };
            _windows = windows;
            _desiredRadius = _orbit.Radius;
            _orbit.VerticalAxis.Range = new Vector2(0, 60);
            _composer = _cameraCinemachine.GetComponent<CinemachineRotationComposer>();
            _normalFraming = _composer.Composition.ScreenPosition.y;
            _loop = loop;
            _loop.LevelFinished += FaceStart;
            _points = points;
            _finish = finish;
            _loop.PlayerPlaced += FaceRoute;
            FaceRoute(data);
            _mobile.ZoomDelta += Zoom;
            _mobile.LookDelta += RotateBySwipe;
        }

        private void FaceRoute(LevelData data)
        {
            if (!data.HasActiveCheckpoint()) { FaceStart(); return; }
            int last = 0;
            foreach (var pair in data.CheckPoints)
                if (pair.Value?.IsActivated == true && _points.ContainsKey(pair.Key) &&
                    int.TryParse(pair.Key.Substring(2), out int n)) last = Mathf.Max(last, n);
            var target = _points.TryGetValue("Ch" + (last + 1), out var next)
                ? next.transform : _finish.transform;
            var direction = target.position - data.LastCheckPointPosition.position;
            if (direction.x * direction.x + direction.z * direction.z < .01f) return;
            SetYaw(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg);
        }

        private void FaceStart() => SetYaw(-90);

        private void SetYaw(float yaw)
        {
            _cameraCinemachine.PreviousStateIsValid = false;
            _orbit.HorizontalAxis.Value = yaw;
            _orbit.VerticalAxis.Value = 8.5f;
        }

        private void OnDestroy()
        {
            if (_loop != null)
            {
                _loop.LevelFinished -= FaceStart;
                _loop.PlayerPlaced -= FaceRoute;
            }
            if (_settings != null) _settings.DisplayChanged -= ApplyDistance;
            if (_mobile != null)
            {
                _mobile.LookDelta -= RotateBySwipe;
                _mobile.ZoomDelta -= Zoom;
            }
            if (_axes != null) _axes.ReadControlValueOverride = null;
        }

        private void Zoom(float change)
        {
            if (_windows.Current == WindowType.InterfacePanel)
                _desiredRadius = Mathf.Clamp(_desiredRadius + change, 14f, 46f);
        }

        private void Update()
        {
            if (Time.timeScale == 0 || _orbit == null || _windows.Current != WindowType.InterfacePanel) return;
            if (!_windows.FreeCursor && Mouse.current != null)
            {
                float wheel = Mouse.current.scroll.ReadValue().y;
                if (wheel != 0) Zoom(-Mathf.Clamp(wheel, -1f, 1f) * 3f);
            }
            // Tilt the view up without orbiting below the floor and triggering the deoccluder.
            float tilt = Mathf.InverseLerp(15f, 0f, _orbit.VerticalAxis.Value);
            _composer.Composition.ScreenPosition.y = Mathf.SmoothStep(_normalFraming, .32f, tilt);
            _orbit.Radius = Mathf.SmoothDamp(_orbit.Radius, _desiredRadius, ref _zoomVelocity, .13f);
        }

        private void RotateBySwipe(Vector2 degrees)
        {
            _orbit.HorizontalAxis.Value = _orbit.HorizontalAxis.ClampValue(_orbit.HorizontalAxis.Value + degrees.x);
            _orbit.VerticalAxis.Value = _orbit.VerticalAxis.ClampValue(_orbit.VerticalAxis.Value - degrees.y);
        }

        private void FixedUpdate()
        {
            var yaw = Quaternion.AngleAxis(_cameraCinemachine.transform.eulerAngles.y, Vector3.up);
            OnCameraAngleChanged?.Invoke(yaw);
        }

        public void SetTarget(Transform target)
        {
            _cameraCinemachine.Follow = target;
        }
    }
}
