using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Assets.Input
{
    public sealed class InputReader : IDisposable
    {
        private readonly InputSystem_Actions _inputSystem;
        private bool _isDisposed;

        public event Action<Vector2> OnDirectionMoveChandged;
        public event Action<bool> OnMoved;
        public event Action OnStartMove;
        public event Action OnStoped;

        private bool _isJumpPressThisFrame = false;
        public bool IsJumpPress => _isJumpPressThisFrame;

        public InputReader()
        {
            _inputSystem = new InputSystem_Actions();
            _inputSystem.Player.Enable();
            _inputSystem.Player.Move.started += OnMove;
            _inputSystem.Player.Move.performed += OnMove;
            _inputSystem.Player.Move.canceled += OnMove;

            _inputSystem.Player.Jump.started += OnJump;
            _inputSystem.Player.Jump.performed += OnJump;
            _inputSystem.Player.Jump.canceled += OnJump;
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            _inputSystem.Player.Move.started -= OnMove;
            _inputSystem.Player.Move.performed -= OnMove;
            _inputSystem.Player.Move.canceled -= OnMove;
            _inputSystem.Player.Jump.started -= OnJump;
            _inputSystem.Player.Jump.performed -= OnJump;
            _inputSystem.Player.Jump.canceled -= OnJump;

            _inputSystem.Player.Disable();
            _inputSystem.Dispose();
            _isJumpPressThisFrame = false;
            OnDirectionMoveChandged = null;
            OnMoved = null;
            OnStartMove = null;
            OnStoped = null;
        }

        public void OnMove(InputAction.CallbackContext context)
        {
            if (context.started == true)
            {
                OnStartMove?.Invoke();
            }
            else if (context.performed == true)
            {
                OnDirectionMoveChandged?.Invoke(context.ReadValue<Vector2>());
                OnMoved?.Invoke(true);
            }
            else if (context.canceled == true)
            {
                OnDirectionMoveChandged?.Invoke(context.ReadValue<Vector2>());
                OnMoved?.Invoke(false);
                OnStoped?.Invoke();
            }
        }

        public void OnJump(InputAction.CallbackContext context) 
        {
            if(context.started)
            {
                _isJumpPressThisFrame = true;
            }
        }

        public void ResetJump()  // Вызывать после прыжка
        {
            _isJumpPressThisFrame = false;
        }
    }
}
