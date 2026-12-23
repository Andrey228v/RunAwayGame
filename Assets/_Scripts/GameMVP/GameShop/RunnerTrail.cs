using UnityEngine;

namespace Assets._Scripts.GameControllers.GameShop
{
    [RequireComponent(typeof(TrailRenderer))]
    public sealed class RunnerTrail : MonoBehaviour
    {
        private TrailRenderer _trail;
        private Vector3 _previous;

        private void OnEnable()
        {
            _trail = GetComponent<TrailRenderer>();
            _trail.Clear();
            _previous = transform.position;
        }

        private void LateUpdate()
        {
            Vector3 position = transform.position;
            // Do not draw a ribbon across the map on a checkpoint respawn.
            float limit = Mathf.Max(4f, Time.deltaTime * 80f);
            if ((position - _previous).sqrMagnitude > limit * limit)
                _trail.Clear();
            _previous = position;
        }
    }
}