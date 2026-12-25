using System;
using UnityEngine;

namespace Assets.Input
{
    // Player and HUD are sibling scopes. Only their shared level owns this channel.
    public sealed class MobileInput
    {
        public event Action<Vector2> MovementChanged;
        public event Action<Vector2> LookDelta;
        public event Action<float> ZoomDelta;
        public void Zoom(float delta) => ZoomDelta?.Invoke(delta);
        public event Action JumpPressed;
        public event Action Released;

        public void Move(Vector2 direction) => MovementChanged?.Invoke(direction);
        public void Look(Vector2 delta) => LookDelta?.Invoke(delta);
        public void Jump() => JumpPressed?.Invoke();
        public void Release() => Released?.Invoke();
    }
}
