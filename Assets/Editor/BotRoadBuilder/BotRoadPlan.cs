using System;
using System.Collections.Generic;
using System.Linq;
using Assets._Scripts.ObjectsScripts.Bots.BotStateMachine.States;
using Assets._Scripts.ObjectsScripts.DiePlatform;
using ECM2;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace RunAway.EditorTools
{
    public sealed class BotRoadPlan
    {
        public sealed class Node
        {
            public readonly string Name;
            public readonly Vector3 Position;
            public readonly bool New;
            public Node(string Name, Vector3 Position, bool New)
            {
                this.Name = Name;
                this.Position = Position;
                this.New = New;
            }
        }
        public sealed class Segment
        {
            public readonly Vector3[] Line;
            public readonly Color Color;
            public readonly bool Jump;
            public Segment(Vector3[] Line, Color Color, bool Jump)
            {
                this.Line = Line;
                this.Color = Color;
                this.Jump = Jump;
            }
        }
        public sealed class Issue
        {
            public readonly string Text;
            public readonly Vector3 Position;
            public readonly bool Error;
            public Issue(string Text, Vector3 Position, bool Error)
            {
                this.Text = Text;
                this.Position = Position;
                this.Error = Error;
            }
        }
        public sealed class Bridge
        {
            public readonly Vector3 Start;
            public readonly Vector3 End;
            public readonly float Width;
            public Bridge(Vector3 Start, Vector3 End, float Width)
            {
                this.Start = Start;
                this.End = End;
                this.Width = Width;
            }
        }
        public static readonly Color Walk = new(0.28f, 1, 0.58f), Single = new(0.16f, 0.77f, 1),
            Double = new(0.84f, 0.48f, 1), Problem = new(1, 0.28f, 0.23f), Proposed = new(1, 0.76f, 0.19f);

        public readonly List<Node> Nodes = new();
        public readonly List<Segment> Segments = new();
        public readonly List<Bridge> Bridges = new();
        public readonly List<Issue> Issues = new();
        public int Complete { get; private set; }
        public int NewCount => Nodes.Count(n => n.New);
        public int Errors => Issues.Count(i => i.Error);
        private readonly Transform _road, _links;
        private readonly NavMeshQueryFilter _all, _walk;
        private readonly Character _bot;
        private readonly float _radius, _height;
        private readonly int _jump;
        private readonly NavMeshPath _path = new();

        public BotRoadPlan(Transform road, Transform links, NavMeshSurface surface, NavMeshAgent prefab)
        {
            _road = road;
            _links = links;
            if (!road || !links || !prefab || !surface || !surface.navMeshData || !surface.isActiveAndEnabled)
                throw new InvalidOperationException("Укажи контейнеры, активную запечённую поверхность и префаб бота.");
            if (!road.gameObject.activeInHierarchy || !links.gameObject.activeInHierarchy || !road.gameObject.scene.isLoaded || road.gameObject.scene != links.gameObject.scene ||
                road.gameObject.scene != surface.gameObject.scene || road.IsChildOf(links) || links.IsChildOf(road))
                throw new InvalidOperationException("Нужны два независимых контейнера в сцене поверхности.");
            _bot = prefab.GetComponent<Character>();
            if (!_bot || prefab.agentTypeID != surface.agentTypeID || _bot.GetGravityMagnitude() <= 0 ||
                _bot.maxWalkSpeed <= 0 || _bot.jumpImpulse <= 0)
                throw new InvalidOperationException("Проверь тип агента и параметры ECM2 на префабе.");
            _radius = prefab.radius;
            _height = prefab.height;
            _jump = NavMesh.GetAreaFromName("Jump");
            if (_jump < 0 || (prefab.areaMask & (1 << _jump)) == 0)
                throw new InvalidOperationException("Агенту недоступна область Jump.");
            _all = new NavMeshQueryFilter { agentTypeID = prefab.agentTypeID, areaMask = prefab.areaMask };
            _walk = new NavMeshQueryFilter { agentTypeID = prefab.agentTypeID, areaMask = prefab.areaMask & ~(1 << _jump) };
        }

        private void Report(string text, Vector3 position, bool error = true) =>
            Issues.Add(new Issue(text, position, error));

        private bool Hazard(Vector3 p)
        {
            foreach (var c in Physics.OverlapSphere(p + Vector3.up * 0.4f, Mathf.Max(_radius, 1f),
                         Physics.AllLayers, QueryTriggerInteraction.Collide))
                if (c.isTrigger && c.GetComponentInParent<DiePlatformMB>()) return true;
            return false;
        }

        private bool Candidate(Collider c, out Vector3 position)
        {
            // Search near the top centre first, then try insets around it for obstructed surfaces.
            var bounds = c.bounds;
            position = bounds.center;
            for (int i = -1; i < 8; i++)
            {
                var origin = new Vector3(bounds.center.x, bounds.max.y + 1, bounds.center.z);
                if (i >= 0)
                {
                    float angle = i * Mathf.PI / 4;
                    origin.x += Mathf.Cos(angle) * bounds.extents.x * 0.55f;
                    origin.z += Mathf.Sin(angle) * bounds.extents.z * 0.55f;
                }
                if (!c.Raycast(new Ray(origin, Vector3.down), out var top, bounds.size.y + 2) ||
                    top.normal.y < 0.7f || !NavMesh.SamplePosition(top.point, out var hit, 1f, _walk) ||
                    Hazard(hit.position)) continue;
                if (Physics.CheckCapsule(hit.position + Vector3.up * (_radius + 0.25f),
                        hit.position + Vector3.up * (_height - _radius), _radius * 0.9f,
                        Physics.AllLayers, QueryTriggerInteraction.Ignore)) continue;
                position = hit.position;
                return true;
            }
            return false;
        }

        public void Analyze(IEnumerable<Transform> platforms, bool nearest, bool suggestLinks, float width)
        {
            Physics.SyncTransforms();
            Nodes.Clear();
            Segments.Clear();
            Bridges.Clear();
            Issues.Clear();
            Complete = 0;
            foreach (Transform marker in _road)
            {
                var p = marker.position;
                if (!NavMesh.SamplePosition(p, out var hit, 8, _all) ||
                    Vector3.ProjectOnPlane(hit.position - p, Vector3.up).sqrMagnitude > 4)
                    Report(marker.name + " вне NavMesh", p);
                else
                {
                    if (hit.distance > 0.5f) Report(marker.name + " смещена относительно NavMesh", p, false);
                    p = hit.position;
                }
                if (Hazard(p)) Report(marker.name + " попадает в ловушку", p);
                if (Nodes.Count > 0 && Vector3.Distance(Nodes[^1].Position, p) < 0.5f)
                    Report(marker.name + " дублирует предыдущую точку", p);
                Nodes.Add(new Node(marker.name, p, false));
            }

            var pending = new List<Node>();
            foreach (var t in platforms.Distinct())
            {
                if (!t || !t.gameObject.activeInHierarchy || t.gameObject.scene != _road.gameObject.scene)
                {
                    Report("Платформа удалена, отключена или в другой сцене", _road.position);
                    continue;
                }
                var colliders = t.GetComponents<Collider>().Where(c => c.enabled && !c.isTrigger).ToList();
                if (colliders.Count == 0)
                    colliders = t.GetComponentsInChildren<Collider>().Where(c => c.enabled && !c.isTrigger).ToList();
                Vector3 p = default;
                if (!colliders.OrderByDescending(c => c.bounds.size.x * c.bounds.size.z).Any(c => Candidate(c, out p)))
                {
                    Report(t.name + " — нет безопасной площадки. Проверь коллайдер и Bake.", t.position);
                    continue;
                }
                if (Nodes.Concat(pending).Any(n => Vector3.Distance(p, n.Position) < 0.5f))
                {
                    Report(t.name + " — точка уже есть", p, false);
                    continue;
                }
                pending.Add(new Node("BR " + t.name, p, true));
            }
            while (pending.Count > 0)
            {
                var next = nearest && Nodes.Count > 0
                    ? pending.OrderBy(n => (n.Position - Nodes[^1].Position).sqrMagnitude).First() : pending[0];
                Nodes.Add(next);
                pending.Remove(next);
            }

            if (Nodes.Count < 2) Report("Нужно минимум две точки.", _road.position);
            foreach (var link in _links.GetComponentsInChildren<NavMeshLink>(true))
            {
                Vector3 World(Transform anchor, Vector3 local) =>
                    anchor ? anchor.position : link.transform.position + link.transform.rotation * local;
                var a = World(link.startTransform, link.startPoint);
                var b = World(link.endTransform, link.endPoint);
                if (!link.isActiveAndEnabled || !link.activated || link.agentTypeID != _all.agentTypeID ||
                    (_all.areaMask & (1 << link.area)) == 0)
                    Report(link.name + " отключена или недоступна боту", a, false);
                else if (!NavMesh.SamplePosition(a, out _, 1f, _walk) || !NavMesh.SamplePosition(b, out _, 1f, _walk))
                    Report(link.name + " — проверь концы связи", a, false);
            }
            for (int i = 1; i < Nodes.Count; i++)
                Inspect(i, suggestLinks, Mathf.Clamp(width, 0.1f, 6f));
        }

        private void Inspect(int i, bool suggest, float width)
        {
            var a = Nodes[i-1].Position;
            var b = Nodes[i].Position;
            string label = i + " → " + (i+1);
            if (NavMesh.CalculatePath(a, b, _all, _path) && _path.status == NavMeshPathStatus.PathComplete)
            {
                Complete++;
                var corners = _path.corners;
                for (int k = 1; k < corners.Length; k++)
                {
                    var from = corners[k-1];
                    var to = corners[k];
                    if (NavMesh.Raycast(from, to, out var edge, _walk) && Vector3.Distance(edge.position, to) > 0.35f)
                        Arc(from, BotJumpArc.Landing(to, b), label, false);
                    else Ground(from, to, label);
                }
                return;
            }
            if (suggest && NavMesh.Raycast(a, b, out var left, _walk) && NavMesh.Raycast(b, a, out var right, _walk))
            {
                var start = Vector3.MoveTowards(left.position, a, 0.75f);
                var end = Vector3.MoveTowards(right.position, b, 1.25f);
                if (NavMesh.SamplePosition(start, out var s, 0.5f, _walk) &&
                    NavMesh.SamplePosition(end, out var e, 0.5f, _walk) &&
                    !Hazard(s.position) && !Hazard(e.position) &&
                    !NavMesh.Raycast(a, s.position, out _, _walk) && !NavMesh.Raycast(b, e.position, out _, _walk))
                {
                    var landing = BotJumpArc.Landing(e.position, b);
                    if (Arc(s.position, landing, label, true))
                    {
                        Bridges.Add(new Bridge(s.position, e.position, width));
                        Ground(a, s.position, label);
                        Ground(landing, b, label);
                    }
                    return;
                }
            }
            Report(label + " — путь разорван. Нужна промежуточная площадка или связь.", a);
            Segments.Add(new Segment(new[] { a, b }, Problem, false));
        }

        private void Ground(Vector3 a, Vector3 b, string label)
        {
            if (Vector3.Distance(a,b) < 0.1f) return;
            var direction = (b-a).normalized;
            var hits = MoveAI.Uphill(direction)
                ? Physics.CapsuleCastAll(a + Vector3.up * 0.25f, a + Vector3.up * 5f, 0.24f, direction,
                    Vector3.Distance(a,b), Physics.AllLayers, QueryTriggerInteraction.Collide)
                : Physics.RaycastAll(a + Vector3.up * 0.45f, direction, Vector3.Distance(a,b),
                Physics.AllLayers, QueryTriggerInteraction.Collide);
            var cursor = a;
            foreach (var hit in hits.OrderBy(h => h.distance))
            {
                if (!hit.collider.isTrigger || !hit.collider.GetComponentInParent<DiePlatformMB>()) continue;
                var start = Vector3.MoveTowards(a, b, Mathf.Max(0, hit.distance - MoveAI.TrapLookahead(direction)));
                if (Vector3.Dot(start - cursor, direction) < 0) start = cursor;
                var end = Vector3.MoveTowards(start, b, MoveAI.TrapRange(direction));
                Segments.Add(new Segment(new[] {cursor,start}, Walk, false));
                Arc(start, end, label, false);
                cursor = end;
            }
            Segments.Add(new Segment(new[] {cursor,b}, Walk, false));
        }

        private bool Arc(Vector3 start, Vector3 end, string label, bool proposed)
        {
            var arc = new BotJumpArc(end-start, _bot.GetGravityMagnitude(), _bot.maxWalkSpeed,
                _bot.jumpImpulse, _bot.jumpMaxCount, _bot.maxFallSpeed);
            bool ok = arc.Reachable && !Hazard(end);
            var line = new Vector3[33];
            bool obstructed = false;
            for (int i = 0; i < line.Length; i++)
            {
                float f = i / 32f;
                line[i] = Vector3.Lerp(start, end, arc.Flight * f / arc.HorizontalTime);
                line[i].y = start.y + arc.Height(arc.Flight * f);
                if (!obstructed && i > 2 && i < 30 && Physics.CheckCapsule(line[i]+Vector3.up*(_radius+0.2f),
                        line[i]+Vector3.up*(_height-_radius), _radius*0.9f, Physics.AllLayers,
                        QueryTriggerInteraction.Ignore))
                {
                    Report(label + " — возможен контакт с краем или препятствием", line[i], proposed);
                    if (proposed) ok = false;
                    obstructed = true;
                }
            }
            if (!ok && !obstructed) Report(label + " — небезопасный прыжок. Проверь высоту и дальность.", start);
            Segments.Add(new Segment(line, !ok ? Problem : proposed ? Proposed : arc.Second > 0 ? Double : Single, true));
            return ok;
        }

        public bool SamePreview(BotRoadPlan other)
        {
            return other != null && Nodes.Select(n => (n.Name,n.Position,n.New))
                .SequenceEqual(other.Nodes.Select(n => (n.Name,n.Position,n.New))) &&
                Bridges.Select(b => (b.Start,b.End,b.Width))
                .SequenceEqual(other.Bridges.Select(b => (b.Start,b.End,b.Width)));
        }

        public void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Errors != 0)
                throw new InvalidOperationException("Применение доступно только в Edit Mode без ошибок проверки.");
            if (NewCount + Bridges.Count == 0) return;
            const string action = "Bot Road Builder";
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(action);
            GameObject Create(string name, Transform parent, Vector3 position)
            {
                var obj = new GameObject(name);
                Undo.RegisterCreatedObjectUndo(obj, action);
                Undo.SetTransformParent(obj.transform, parent, action);
                Undo.RecordObject(obj.transform, action);
                obj.transform.position = position;
                obj.transform.rotation = Quaternion.identity;
                return obj;
            }
            try
            {
                foreach (var node in Nodes.Where(n => n.New))
                    Create(node.Name, _road, node.Position);
                foreach (var bridge in Bridges)
                {
                    var center = (bridge.Start + bridge.End) * 0.5f;
                    var obj = Create("BR Jump " + (_links.childCount + 1), _links, center);
                    var link = Undo.AddComponent<NavMeshLink>(obj);
                    Undo.RecordObject(link, action);
                    link.enabled = false;
                    link.agentTypeID = _all.agentTypeID;
                    link.area = _jump;
                    link.width = bridge.Width;
                    link.bidirectional = false;
                    link.startPoint = bridge.Start - center;
                    link.endPoint = bridge.End - center;
                    link.enabled = true;
                }
                var check = new NavMeshPath();
                for (int i = 1; i < _road.childCount; i++)
                    if (!NavMesh.CalculatePath(Nodes[i-1].Position, Nodes[i].Position, _all, check) ||
                        check.status != NavMeshPathStatus.PathComplete)
                        throw new InvalidOperationException("Переход " + i + " не построен. Изменения отменены.");
                Undo.CollapseUndoOperations(group);
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
        }
    }
}
