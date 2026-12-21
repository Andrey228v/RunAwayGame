using Assets.Input;
using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

namespace Assets._Scripts.ObjectsScripts.Camera
{
    public class CameraView : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera _cameraCinemachine;

        private MobileInput _mobile;
        private CinemachineOrbitalFollow _orbit;
        private CinemachineInputAxisController _axes;

        public event Action<Quaternion> OnCameraAngleChanged;

        public CinemachineCamera CameraCinemachine => _cameraCinemachine;

        [Inject]
        public void Construct(MobileInput mobile, CameraInputMode input)
        {
            _mobile = mobile;
            _orbit = _cameraCinemachine.GetComponent<CinemachineOrbitalFollow>();
            _axes = _cameraCinemachine.GetComponent<CinemachineInputAxisController>();

            // The default Look action also matches touchscreen drags on the joystick.
            _axes.ReadControlValueOverride = (action, hint, context, read) =>
                action.activeControl?.device is Touchscreen || input.Modal ? 0f :
                read(action, hint, context, null) * (action.activeControl?.device is Mouse ? input.LookScale : 1f);
            _mobile.LookDelta += RotateBySwipe;
        }

        private void OnDestroy()
        {
            if (_mobile != null) _mobile.LookDelta -= RotateBySwipe;
            if (_axes != null) _axes.ReadControlValueOverride = null;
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
