using ECM2;
using UnityEngine;
using UnityEngine.Rendering;

namespace Assets._Scripts.GameControllers.GameShop
{
    // One world-space burst per event type, even on an immediate second jump.
    public sealed class JumpBurst : MonoBehaviour
    {
        public Mesh Shape;
        public Material Surface;

        private static readonly int Age = Shader.PropertyToID("_Age");
        private MaterialPropertyBlock _properties;
        private Character _player;
        private Burst _launch, _impact;

        private struct Burst
        {
            public Matrix4x4 Matrix;
            public float Start, Duration;
        }

        private void OnEnable()
        {
            _properties ??= new MaterialPropertyBlock();
            _player = GetComponentInParent<Character>();
            _player.Jumped += Launch;
            _player.Landed += Impact;
        }

        private void OnDisable()
        {
            _player.Jumped -= Launch;
            _player.Landed -= Impact;
            _launch = _impact = default;
        }

        private void Launch() => _launch = StartBurst(.38f, new Vector3(.82f, 1.15f, .82f));

        private void Impact(Vector3 velocity)
        {
            // Ignore tiny steps and transitions to walking with no downward motion.
            if (velocity.y < -2f)
                _impact = StartBurst(.48f, new Vector3(1.23f, .65f, 1.23f));
        }

        private Burst StartBurst(float duration, Vector3 scale) => new Burst
        {
            Start = Time.time,
            Duration = duration,
            Matrix = Matrix4x4.TRS(_player.position + Vector3.up * .09f, Quaternion.identity, scale)
        };

        private void LateUpdate()
        {
            Draw(in _launch);
            Draw(in _impact);
        }

        private void Draw(in Burst burst)
        {
            float elapsed = Time.time - burst.Start;
            if (elapsed >= burst.Duration || burst.Duration <= 0) return;
            _properties.SetFloat(Age, elapsed / burst.Duration);
            Graphics.DrawMesh(Shape, burst.Matrix, Surface, gameObject.layer, null, 0,
                _properties, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
        }
    }
}
