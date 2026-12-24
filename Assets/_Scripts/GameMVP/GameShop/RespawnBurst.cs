using UnityEngine;
using UnityEngine.Rendering;

namespace Assets._Scripts.GameControllers.GameShop
{
    public sealed class RespawnBurst : MonoBehaviour
    {
        public const float ExitTime = .32f;
        public Mesh Shape;
        public Material Surface;
        private static readonly int Phase = Shader.PropertyToID("_Phase");
        private MaterialPropertyBlock _properties;
        private Matrix4x4 _matrix;
        private float _start, _duration;
        private bool _returning;

        private void Awake() => _properties = new MaterialPropertyBlock();

        public void Play(bool returning)
        {
            _start = Time.time;
            _duration = returning ? .48f : ExitTime;
            _returning = returning;
            var camera = Camera.main;
            var direction = camera ? camera.transform.forward : transform.forward;
            direction.y = 0;
            _matrix = Matrix4x4.TRS(transform.position,
                direction.sqrMagnitude > .001f ? Quaternion.LookRotation(direction) : Quaternion.identity,
                Vector3.one);
        }

        private void LateUpdate()
        {
            float elapsed = Time.time - _start;
            if (elapsed >= _duration || _duration <= 0) return;
            float age = elapsed / _duration;
            _properties.SetFloat(Phase, _returning ? 1 - age : age);
            Graphics.DrawMesh(Shape, _matrix, Surface, gameObject.layer, null, 0,
                _properties, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
        }
    }
}
