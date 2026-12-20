using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Assets.Input
{
    public sealed class InputReader : IDisposable
    {
        private readonly InputSystem_Actions _inputSystem;
        private readonly MobileInput _mobile;
        private Vector2 _keyboardMove;
        private Vector2 _stickMove;
        private Vector2 _movement;
        private bool _mobileJump;
        private bool _isDisposed;

        public event Action<Vector2> OnDirectionMoveChandged;
        public event Action<bool> OnMoved;
        public event Action OnStartMove;
        public event Action OnStoped;

        private bool _isJumpPressThisFrame = false;
        public bool IsJumpPress => _isJumpPressThisFrame || _mobileJump;

        public InputReader(MobileInput mobile)
        {
            _mobile = mobile;
            _mobile.MovementChanged += OnStick;
            _mobile.JumpPressed += OnMobileJump;
            _mobile.Released += ReleaseMobile;
            _inputSystem = new InputSystem_Actions();
            _inputSystem.Player.Enable();
            _inputSystem.Player.Move.performed += OnMove;
            _inputSystem.Player.Move.canceled += OnMove;

            _inputSystem.Player.Jump.started += OnJump;
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            _mobile.MovementChanged -= OnStick;
            _mobile.JumpPressed -= OnMobileJump;
            _mobile.Released -= ReleaseMobile;
            _inputSystem.Player.Move.performed -= OnMove;
            _inputSystem.Player.Move.canceled -= OnMove;
            _inputSystem.Player.Jump.started -= OnJump;

            _inputSystem.Player.Disable();
            _inputSystem.Dispose();
            ResetJump();
            OnDirectionMoveChandged = null;
            OnMoved = null;
            OnStartMove = null;
            OnStoped = null;
        }

        private void OnStick(Vector2 direction)
        {
            _stickMove = direction;
            UpdateMovement();
        }

        private void OnMobileJump() => _mobileJump = true;

        private void ReleaseMobile()
        {
            _mobileJump = false;
            OnStick(Vector2.zero);
        }

        private void OnMove(InputAction.CallbackContext context)
        {
            _keyboardMove = context.ReadValue<Vector2>();
            UpdateMovement();
        }

        private void UpdateMovement()
        {
            var next = _stickMove != Vector2.zero ? _stickMove : _keyboardMove;
            if (next == _movement) return;

            bool wasMoving = _movement != Vector2.zero;
            bool moving = next != Vector2.zero;
            _movement = next;
            if (!wasMoving && moving) OnStartMove?.Invoke();
            OnDirectionMoveChandged?.Invoke(next);
            OnMoved?.Invoke(moving);
            if (wasMoving && !moving) OnStoped?.Invoke();
        }

        private void OnJump(InputAction.CallbackContext context)
        {
            if(context.started)
            {
                _isJumpPressThisFrame = true;
            }
        }

        public void ResetJump()  // Вызывать после прыжка
        {
            _isJumpPressThisFrame = false;
            _mobileJump = false;
        }
    }
}
