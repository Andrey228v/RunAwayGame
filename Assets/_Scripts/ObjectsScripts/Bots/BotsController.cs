using Assets._Scripts.ObjectsScripts.Bots.Factorys;
using Assets._Scripts.ObjectsScripts.Player;
using Assets._Scripts.ObjectsScripts.Camera;
using System;
using System.Collections.Generic;
using UnityEngine;
using VContainer.Unity;

namespace Assets._Scripts.ObjectsScripts.Bots
{
    public sealed class BotsController : IFixedTickable, IDisposable
    {
        private const float Ahead = 140f;
        private const float Behind = 520f;
        private const float MinSpacing = 280f;
        private const float MinPlayerDistance = 75f;
        private float _lastPlacement;
        private float _nextPlacement;
        private const float CheckInterval = 0.6f;
        private readonly List<Bot> _bots = new();
        private readonly BotFactory _botFactory;
        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private readonly Plane[] _planes = new Plane[6];
        private IReadOnlyList<Vector3> _route;
        private float[] _distance;
        private PlayerMB _player;
        private UnityEngine.Camera _camera;
        private int _requested;
        private float _nextCheck;

        public BotsController(BotFactory botFactory) => _botFactory = botFactory;

        // Player and bots start in separate scopes. Keep spawn requests until both are ready.
        public void CreateBot() => _requested++;

        public void FixedTick()
        {
            if (_requested > 0 && Time.fixedTime >= _nextCheck)
            {
                _nextCheck = Time.fixedTime + CheckInterval;
                if (!_player) _player = UnityEngine.Object.FindAnyObjectByType<PlayerMB>();
                if (_player && _player.isActiveAndEnabled)
                {
                    var position = _player.transform.position;
                    Distribute(position);
                    foreach (var bot in _bots) bot.UpdateCosmetics(position);
                }
            }

            foreach (var bot in _bots)
            {
                if (bot.ReturningToStart && _player && _camera) CheckStartSpacing(bot);
                bot.FixedUpdateSM();
            }
        }

        private void CheckStartSpacing(Bot returning)
        {
            // Keep normal finish/retry behavior unless the start is already occupied.
            foreach (var other in _bots)
            {
                if (other == returning || BotDistance(other) >= MinSpacing) continue;
                var player = _player.transform.position;
                float progress = PlayerDistance(player);
                if (progress < 0f) return;
                GeometryUtility.CalculateFrustumPlanes(_camera, _planes);
                int free = FindMarker(player, progress, -1f, returning);
                if (free >= 0) returning.Relocate(free);
                return;
            }
        }

        private void Distribute(Vector3 player)
        {
            if (_distance == null)
            {
                _route = _botFactory.Route;
                if (_route.Count < 2) return;
                _distance = new float[_route.Count];
                for (int i = 1; i < _distance.Length; i++)
                {
                    // Weight long drops by travel time. Falling at 40 units/s covers the
                    // shaft much sooner than running the same distance at 15 units/s.
                    Vector3 leg = _route[i] - _route[i - 1];
                    if (leg.y < -30f) leg.y *= 0.4f;
                    _distance[i] = _distance[i - 1] + leg.magnitude;
                }
            }

            float progress = PlayerDistance(player);
            if (progress < 0) return;
            // Use the final camera pose after Cinemachine resolves obstacles.
            if (!_camera)
            {
                var view = UnityEngine.Object.FindAnyObjectByType<CameraView>();
                if (view)
                    _camera = view.GetComponent<UnityEngine.Camera>();
            }
            if (!_camera || !_camera.isActiveAndEnabled) return;
            // Cinemachine follows a checkpoint reset on the next camera update.
            if ((_camera.transform.position - player).sqrMagnitude > 65f * 65f) return;
            GeometryUtility.CalculateFrustumPlanes(_camera, _planes);

            float end = _distance[_distance.Length - 1];
            if (_bots.Count < _requested)
            {
                // One runner in sight, one well behind, the rest in the widest free gaps.
                float target = _bots.Count == 0 && end - progress > MinPlayerDistance
                    ? progress + Ahead
                    : _bots.Count < 2 && progress > MinPlayerDistance ? Mathf.Max(0f, progress - Behind) : -1f;
                int start = FindMarker(player, progress, target, null);
                if (start >= 0) _bots.Add(_botFactory.CreateBot(start));
                _lastPlacement = progress;
                return;
            }

            // Do not feed runners past an idle player. Refresh only after substantial travel.
            float travel = Mathf.Abs(progress - _lastPlacement);
            if (travel < MinSpacing || (Time.fixedTime < _nextPlacement && travel < 900f)) return;
            Bot candidate = null;
            float farthest = 2f * MinSpacing;
            foreach (var bot in _bots)
            {
                float offset = BotDistance(bot) - progress;
                if (offset > -MinSpacing && offset < MinSpacing) return;
                float gap = Mathf.Abs(offset);
                if (gap <= farthest || (bot.Position - player).sqrMagnitude < MinSpacing * MinSpacing) continue;
                if (InView(bot.Position) && !DistantSilhouette(bot.Position)) continue;
                candidate = bot;
                farthest = gap;
            }
            if (candidate == null) return;
            float destination = end - progress > MinPlayerDistance ? progress + Ahead : progress - Behind;
            int marker = FindMarker(player, progress, destination, candidate);
            if (marker < 0) return;
            candidate.Relocate(marker);
            _lastPlacement = progress;
            _nextPlacement = Time.fixedTime + 40f;
        }

        // Project onto segments in 3D so stacked platforms and the shaft stay in route order.
        private float PlayerDistance(Vector3 player)
        {
            float best = 50f * 50f;
            float result = -1;
            for (int i = 1; i < _route.Count; i++)
            {
                Vector3 leg = _route[i] - _route[i - 1];
                float t = Mathf.Clamp01(Vector3.Dot(player - _route[i - 1], leg) / leg.sqrMagnitude);
                float error = (player - (_route[i - 1] + leg * t)).sqrMagnitude;
                if (error >= best) continue;
                best = error;
                result = Mathf.Lerp(_distance[i - 1], _distance[i], t);
            }
            return result;
        }

        private float BotDistance(Bot bot)
        {
            int i = bot.Marker;
            var leg = _route[i + 1] - _route[i];
            float t = Vector3.Dot(bot.Position - _route[i], leg) / leg.sqrMagnitude;
            return Mathf.Lerp(_distance[i], _distance[i + 1], t);
        }

        private int FindMarker(Vector3 player, float progress, float target, Bot moving)
        {
            float best = float.NegativeInfinity;
            int index = -1;
            for (int i = 0; i < _route.Count - 1; i++)
            {
                float gap = Mathf.Abs(_distance[i] - progress);
                Vector3 point = _route[i];
                if (gap < MinPlayerDistance || (point - player).sqrMagnitude < MinPlayerDistance * MinPlayerDistance)
                    continue;

                float error = Mathf.Abs(_distance[i] - target);
                if (moving != null && target >= 0f && (error > 200f || (_distance[i] < progress) != (target < progress))) continue;
                float clearance = float.MaxValue;
                foreach (var other in _bots)
                {
                    if (other == moving) continue;
                    clearance = Mathf.Min(clearance, Mathf.Abs(_distance[i] - BotDistance(other)));
                    if ((other.Position - point).sqrMagnitude < MinPlayerDistance * MinPlayerDistance)
                    {
                        clearance = 0;
                        break;
                    }
                }
                if (clearance < MinSpacing) continue;
                clearance = Mathf.Min(clearance, gap);
                float score = target >= 0f ? -error : Mathf.Min(clearance, _distance[_distance.Length - 1] - _distance[i]);
                if (score <= best || (moving != null && InView(point))) continue;
                best = score;
                index = i;
            }
            return index;
        }

        // A distant runner can remain inside the frustum across several floors.
        // Only release it when its projected height is under 2% of the screen.
        // Destinations still have to be hidden, regardless of distance.
        private bool DistantSilhouette(Vector3 feet)
        {
            if (_camera.orthographic) return false;
            float depth = Vector3.Dot(feet - _camera.transform.position, _camera.transform.forward);
            float viewHeight = 2f * depth * Mathf.Tan(0.5f * _camera.fieldOfView * Mathf.Deg2Rad);
            return 6f < 0.02f * viewHeight;
        }

        private bool InView(Vector3 feet)
        {
            Vector3 center = feet + Vector3.up * 3f;
            if (!GeometryUtility.TestPlanesAABB(_planes, new Bounds(center, new Vector3(6f, 9f, 6f))))
                return false;

            // Stacked parts of the level often lie in the frustum behind a solid platform.
            Vector3 side = _camera.transform.right * 2f;
            return !Blocked(center) || !Blocked(feet) || !Blocked(feet + Vector3.up * 7f)
                || !Blocked(center - side) || !Blocked(center + side);
        }

        private bool Blocked(Vector3 point)
        {
            Vector3 origin = _camera.transform.position;
            Vector3 ray = point - origin;
            float length = ray.magnitude;
            if (length < 20f) return false;
            int count = Physics.RaycastNonAlloc(origin, ray / length, _hits, length - 3f,
                _camera.cullingMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var collider = _hits[i].collider;
                if (collider.attachedRigidbody || !collider.TryGetComponent<Renderer>(out var renderer)) continue;
                if (renderer.enabled && renderer.sharedMaterial && renderer.sharedMaterial.renderQueue <= 2500)
                    return true;
            }
            return false;
        }

        public void Dispose()
        {
            foreach (var bot in _bots) bot.Dispose();
            _bots.Clear();
        }
    }
}