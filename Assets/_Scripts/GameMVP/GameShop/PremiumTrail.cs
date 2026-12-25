using UnityEngine;

namespace Assets._Scripts.GameControllers.GameShop
{
    // One dynamic mesh for the entire trail. No per-marker GameObjects or per-frame arrays.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class PremiumTrail : MonoBehaviour
    {
        public bool Shards;
        private const int Capacity = 12;
        private const float Lifetime = .86f;
        private struct Marker { public Vector3 Position, Forward; public float Start; }
        private readonly Marker[] _markers = new Marker[Capacity];
        private readonly Vector3[] _vertices = new Vector3[Capacity * 8];
        private int _next, _count;
        private Mesh _mesh;
        private MeshRenderer _renderer;
        private Vector3 _previous;

        private void Awake()
        {
            _mesh = new Mesh { name = "Premium trail" };
            _mesh.MarkDynamic();
            _renderer = GetComponent<MeshRenderer>();
            var colors = new Color32[_vertices.Length];
            var indices = new int[Capacity * 12];
            for (int i = 0; i < Capacity * 2; i++)
            {
                int k = i * 4, t = i * 6;
                var tint = Shards ? (i % 3 == 0 ? new Color32(255, 54, 244, 255) : new Color32(147, 55, 255, 255))
                    : new Color32(0, 248, 198, 255);
                colors[k] = colors[k + 1] = tint;
                colors[k + 2] = colors[k + 3] = Shards ? new Color32(255, 174, 255, 255) : new Color32(166, 255, 250, 255);
                indices[t] = indices[t + 5] = k;
                indices[t + 1] = k + 1;
                indices[t + 2] = indices[t + 3] = k + 2;
                indices[t + 4] = k + 3;
            }
            _mesh.vertices = _vertices;
            _mesh.colors32 = colors;
            // Aura uses the fourth UV component as upward drift. Explicitly disable it.
            _mesh.SetUVs(0, new Vector4[_vertices.Length]);
            _mesh.triangles = indices;
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private void OnEnable()
        {
            _previous = transform.position;
            Clear();
        }

        public void Clear()
        {
            _count = _next = 0;
            _previous = transform.position;
            _renderer.enabled = false;
            System.Array.Clear(_vertices, 0, _vertices.Length);
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0) return;
            Vector3 position = transform.position;
            Vector3 step = position - _previous;
            if (step.sqrMagnitude > 100) { Clear(); return; }
            step.y = 0;
            if (step.sqrMagnitude > .92f)
            {
                _markers[_next] = new Marker { Position = position, Forward = step.normalized, Start = Time.time };
                _next = (_next + 1) % Capacity;
                _count = Mathf.Min(Capacity, _count + 1);
                _previous = position;
            }
            if (_count == 0) return;
            var inverse = transform.worldToLocalMatrix;
            var bounds = new Bounds();
            for (int i = 0; i < _count; i++)
            {
                int index = (_next + Capacity - 1 - i) % Capacity;
                var marker = _markers[index];
                float age = (Time.time - marker.Start) / Lifetime;
                if (age >= 1)
                {
                    System.Array.Clear(_vertices, i * 8, (_count - i) * 8);
                    _count = i;
                    break;
                }
                float scale = 1 - age;
                var forward = inverse.MultiplyVector(marker.Forward);
                var side = Vector3.Cross(Vector3.up, forward);
                var p = inverse.MultiplyPoint3x4(marker.Position) - forward * 1.12f;
                bounds.Encapsulate(p);
                for (int j = 0; j < 2; j++)
                {
                    int k = 8 * i + 4 * j;
                    float sign = j == 0 ? -1 : 1;
                    if (!Shards)
                    {
                        var tip = p + Vector3.up * (.09f + .56f * scale);
                        var end = tip + (side * (1.14f * sign) - forward * .65f - Vector3.up * .29f) * scale;
                        var thickness = (forward * .45f + Vector3.up * .25f) * scale;
                        _vertices[k] = tip;
                        _vertices[k + 1] = end;
                        _vertices[k + 2] = end - thickness;
                        _vertices[k + 3] = tip - thickness;
                    }
                    else
                    {
                        var center = p + side * (sign * (.43f + age)) + Vector3.up * (.65f + ((index + 2 * j) % 4) * .43f + age);
                        var axis = (forward * .55f + Vector3.up * .68f + side * (.28f * sign)) * scale;
                        var offset = (side * sign - Vector3.up * .29f) * (.29f * scale);
                        _vertices[k] = center - axis;
                        _vertices[k + 1] = center - offset;
                        _vertices[k + 2] = center + axis;
                        _vertices[k + 3] = center + offset;
                    }
                }
            }
            _renderer.enabled = _count > 0;
            if (!_renderer.enabled) return;
            _mesh.SetVertices(_vertices, 0, _vertices.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            bounds.Expand(8);
            _mesh.bounds = bounds;
        }

        private void OnDestroy() { if (_mesh) Destroy(_mesh); }
    }
}