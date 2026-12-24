using System;
using System.Collections.Generic;
using System.Linq;
using Assets._Scripts.GameControllers.Settings;
using Assets._Scripts.ObjectsScripts.Points.Finish;
using UnityEngine;
using UnityEngine.Rendering;
using VContainer.Unity;
using Object = UnityEngine.Object;

namespace Assets._Scripts.ObjectsScripts.Points.CheckPoint
{
    public sealed class RouteGuide : IStartable, ILateTickable, IDisposable
    {
        private readonly SettingsModel _settings;
        private readonly CheckPointsController _controller;
        private readonly CheckPointDictinaryModel _models;
        private readonly CheckPointView[] _route;
        private readonly Transform _finish;
        private Transform _root, _arrow, _target, _camera, _ocean;
        private Transform[] _edges;
        private Renderer _water;
        private Material _light, _sea;
        private Mesh _pointer, _rim;
        private bool _dirty = true;

        public RouteGuide(SettingsModel settings, CheckPointsController controller, CheckPointDictinaryModel models,
            Dictionary<string, CheckPointView> views, FinishPointView finish)
        {
            _settings = settings;
            _controller = controller;
            _models = models;
            _finish = finish.transform;
            // Ch13 and Ch14 come last in the level hierarchy.
            _route = views.Values.OrderBy(v => int.Parse(v.Id.Substring(2))).ToArray();
        }

        public void Start()
        {
            _root = new GameObject("Route guide").transform;
            _light = new Material(Resources.Load<Shader>("RouteLight")) { enableInstancing = true };
            _pointer = ArrowMesh();
            _rim = EdgeMesh();
            _arrow = Visual("Next checkpoint", _pointer, _light);
            _edges = new Transform[_route.Length];
            var platforms = new List<Renderer>();
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>())
            {
                if (renderer.gameObject.scene != _finish.gameObject.scene) continue;
                if (renderer.name.StartsWith("SquarePlatform1", StringComparison.Ordinal) || renderer.name == "StartPlatform2")
                    platforms.Add(renderer);
                if (renderer.name == "DiePlatformMB" && renderer.bounds.size.x > 1000) _water = renderer;
            }
            for (int i = 0; i < _route.Length; i++)
            {
                var point = _route[i].transform.position;
                foreach (var platform in platforms)
                {
                    var b = platform.bounds;
                    if (Mathf.Abs(b.max.y - point.y) > 1 || Mathf.Abs(point.x-b.center.x) > b.extents.x ||
                        Mathf.Abs(point.z-b.center.z) > b.extents.z) continue;
                    var edge = Visual("Edge " + _route[i].Id, _rim, _light);
                    edge.position = new Vector3(b.center.x, b.max.y + .08f, b.center.z);
                    edge.localScale = new Vector3(b.size.x, 1, b.size.z);
                    _edges[i] = edge;
                    break;
                }
            }
            _controller.ProgressChanged += Changed;
            _settings.DisplayChanged += Display;
            Display();
            Refresh();
        }

        private void Display()
        {
            if (!_water) return;
            bool high = _settings.Graphics == GraphicsMode.High;
            if (!_ocean)
            {
                // Expand only the drawn plane. Keep the death collider and texture density unchanged.
                var source = _water.sharedMaterial;
                _sea = new Material(Resources.Load<Shader>("OpenWater"))
                {
                    mainTexture = source.mainTexture
                };
                _ocean = Visual("Open water", _water.GetComponent<MeshFilter>().sharedMesh, _sea);
                _ocean.SetPositionAndRotation(_water.transform.position, _water.transform.rotation);
            }
            float scale = high ? 4f : 1f;
            _ocean.localScale = _water.transform.lossyScale * scale;
            _sea.mainTextureScale = _water.sharedMaterial.mainTextureScale * scale;
            _water.enabled = false;
        }

        private Transform Visual(string name, Mesh mesh, Material material)
        {
            var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(_root, false);
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return obj.transform;
        }

        private void Changed(int current, int total) => _dirty = true;

        private void Refresh()
        {
            _dirty = false;
            int next = 0;
            for (int i = 0; i < _route.Length; i++)
            {
                bool active = _models.ObjectModelds[_route[i].Id].IsActivate;
                if (_edges[i]) _edges[i].gameObject.SetActive(active);
                if (active) next = i + 1;
            }
            _target = next < _route.Length ? _route[next].transform : _finish;
        }

        public void LateTick()
        {
            if (!_root) return;
            if (_dirty) Refresh();
            if (!_camera && UnityEngine.Camera.main) _camera = UnityEngine.Camera.main.transform;
            if (!_camera || !_target) return;
            var dir = _camera.position - _target.position;
            float size = Mathf.Clamp(dir.magnitude / 110f, .72f, 1.65f);
            _arrow.localScale = Vector3.one * size;
            _arrow.position = _target.position + Vector3.up * (8 + 8 * size + 1.35f * Mathf.Sin(Time.time * 2.8f));
            dir.y = 0;
            if (dir.sqrMagnitude > .001f) _arrow.rotation = Quaternion.LookRotation(dir);
        }

        private sealed class Shape
        {
            private readonly List<Vector3> _points = new();
            private readonly List<Color> _colors = new();
            private readonly List<int> _indices = new();
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
            {
                int n = _points.Count;
                _points.AddRange(new[]{a,b,c,d});
                for (int i = 0; i < 4; i++) _colors.Add(color);
                _indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            public Mesh Build()
            {
                var mesh = new Mesh();
                mesh.SetVertices(_points);
                mesh.SetColors(_colors);
                mesh.SetTriangles(_indices, 0);
                mesh.UploadMeshData(true);
                return mesh;
            }
        }

        private static Mesh ArrowMesh()
        {
            var shape = new Shape();
            var ink = new Color(.008f,.018f,.06f,0);
            var gold = new Color(1,.63f,.015f,0);
            var orange = new Color(1,.225f,.002f,0);
            var shine = new Color(1,.97f,.61f,0);
            void Bar(float width, float top, float bottom, float z, Color tint) =>
                shape.Quad(new(-width,top,z),new(-width,bottom,z),new(width,bottom,z),new(width,top,z),tint);

            void Layer(float stem, float top, float shoulder, float width, float tip, float z, Color tint)
            {
                Bar(stem,top,shoulder,z,tint);
                shape.Quad(new(-width,shoulder,z),new(0,tip,z),new(width,shoulder,z),new(0,shoulder,z),tint);
            }

            Layer(2.95f,6,.45f,7.3f,-8.6f,0,ink);
            Layer(2.42f,5.46f,-.08f,6.17f,-7.55f,.08f,shine);
            Layer(2.13f,5.12f,-.4f,5.42f,-6.97f,.16f,gold);
            shape.Quad(new(0,-6.97f,.22f),new(5.42f,-.4f,.22f),new(0,-3.3f,.22f),new(-5.42f,-.4f,.22f),orange);
            Bar(2.13f,5.12f,4.35f,.22f,new Color(1,.86f,.14f,0));
            Bar(2.55f,8.35f,6.58f,0,ink);
            Bar(2.15f,7.97f,6.96f,.12f,gold);
            return shape.Build();
        }

        private static Mesh EdgeMesh()
        {
            var shape = new Shape();
            for (int i = 0; i < 4; i++)
            {
                var rotation = Quaternion.Euler(0,90*i,0);
                Vector3 Corner(float x, float y, float z) => rotation * new Vector3(x,y,z);
                void Band(float outer, float top, float inner, float bottom, Color color) =>
                    shape.Quad(Corner(-outer,top,outer),Corner(outer,top,outer),
                        Corner(inner,bottom,inner),Corner(-inner,bottom,inner),color);
                Band(.501f,0,.501f,-.7f,new Color(1,.32f,.01f,1));
                Band(.501f,0,.483f,0,new Color(1,.92f,.37f,1));
                Band(.483f,0,.45f,0,new Color(1,.35f,.004f,1));
                Band(.45f,0,.44f,0,new Color(1,.96f,.66f,1));
            }
            return shape.Build();
        }

        public void Dispose()
        {
            _controller.ProgressChanged -= Changed;
            _settings.DisplayChanged -= Display;
            if (_water) _water.enabled = true;
            if (_root) Object.Destroy(_root.gameObject);
            Object.Destroy(_pointer);
            Object.Destroy(_rim);
            Object.Destroy(_light);
            Object.Destroy(_sea);
        }
    }
}
