using Assets._Scripts.ObjectsScripts.Camera;
using Assets.Input;
using System;
using UnityEngine;

namespace Assets._Scripts.ObjectsScripts.Player
{
    public class PlayerMoveDirectionCalculator : IDisposable
    {
        private CameraView _cameraController;
        private InputReader _inputReader;
        private Vector3 _inputDirection;
        private Quaternion _cameraAngleRotation;
        private Vector3 _direction;

        public PlayerMoveDirectionCalculator(CameraView cameraController, InputReader inputReader)
        {
            _cameraController = cameraController;
            _inputReader = inputReader;

            _inputReader.OnDirectionMoveChandged += SetInputDirection;
            _cameraController.OnCameraAngleChanged += SetAngleCameraRotation;
        }

        public void Dispose()
        {
            _inputReader.OnDirectionMoveChandged -= SetInputDirection;
            _cameraController.OnCameraAngleChanged -= SetAngleCameraRotation;
        }

        public Vector3 GetMoveDirection()
        {
            _direction = _cameraAngleRotation * _inputDirection;

            return _direction;
        }

        private void SetInputDirection(Vector2 direction)
        {
            _inputDirection = Vector3.ClampMagnitude(new Vector3(direction.x, 0, direction.y), 1f);
        }

        private void SetAngleCameraRotation(Quaternion rotation)
        {
            _cameraAngleRotation = rotation;
        }
    }
}
