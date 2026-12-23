using Assets._Scripts.ObjectsScripts.DiePlatform;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Assets._Scripts.ObjectsScripts.Points
{
    // One static level route, with independent progress for each bot.
    public sealed class RoadPointAIController
    {
        private readonly IReadOnlyList<Vector3> _points;
        private int _indexPoint;

        public Vector3 SafePoint => _points[_indexPoint - 1];
        public Vector3 Target => _points[_indexPoint];

        public int Marker => _indexPoint - 1;

        public void SetMarker(int marker) => _indexPoint = marker + 1;

        public RoadPointAIController(IReadOnlyList<Vector3> points, int marker)
        {
            _points = points;
            SetMarker(marker);
        }

        public bool Advance()
        {
            if (_indexPoint == _points.Count - 1) return false;
            _indexPoint++;
            return true;
        }

        public void Restart() => _indexPoint = 1;

        public static List<Vector3> Build(Transform parent, NavMeshAgent agent)
        {
            var route = new List<Vector3>();
            if (!parent || !agent) return route;

            var filter = new NavMeshQueryFilter
            {
                agentTypeID = agent.agentTypeID,
                areaMask = agent.areaMask
            };
            var path = new NavMeshPath();
            foreach (Transform marker in parent)
            {
                // Some markers float six units above their platform. Never snap to a distant neighbour.
                if (!NavMesh.SamplePosition(marker.position, out var hit, 8f, filter)) continue;
                var offset = hit.position - marker.position;
                if (offset.x * offset.x + offset.z * offset.z > 4f) continue;
                if (IsHazard(hit.position)) continue;
                if (route.Count > 0)
                {
                    var previous = route[route.Count - 1];
                    if ((hit.position - previous).sqrMagnitude < 0.25f) continue;
                    if (!NavMesh.CalculatePath(previous, hit.position, filter, path)
                        || path.status != NavMeshPathStatus.PathComplete) continue;
                }
                route.Add(hit.position);
            }
            return route;
        }

        private static bool IsHazard(Vector3 point)
        {
            foreach (var collider in Physics.OverlapSphere(point + Vector3.up * 0.4f, 1f,
                         Physics.AllLayers, QueryTriggerInteraction.Collide))
                if (collider.isTrigger && collider.GetComponentInParent<DiePlatformMB>()) return true;
            return false;
        }
    }
}
