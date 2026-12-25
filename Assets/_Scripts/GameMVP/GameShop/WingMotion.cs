using UnityEngine;

namespace Assets._Scripts.GameControllers.GameShop
{
    // Only the two visual hinges move. The spine supplies the character's pose.
    public sealed class WingMotion : MonoBehaviour
    {
        [SerializeField] private Transform _left;
        [SerializeField] private Transform _right;
        [SerializeField] private float _frequency;
        [SerializeField] private float _sweep;
        [SerializeField] private float _lift;

        private ECM2.Character _character;
        private float _phase;
        private float _activity;

        private void Awake() => _character = GetComponentInParent<ECM2.Character>();

        private void LateUpdate()
        {
            float speed = _character ? _character.velocity.magnitude : 0f;
            _activity = Mathf.MoveTowards(_activity, Mathf.Clamp01(speed / 10f), Time.deltaTime * 4f);
            _phase = Mathf.Repeat(_phase + Time.deltaTime * _frequency * (1f + _activity) * 2f * Mathf.PI, 2f * Mathf.PI);
            float strength = Mathf.Lerp(.45f, 1f, _activity);
            float sweep = 12f + _sweep * strength * Mathf.Sin(_phase);
            float lift = _lift * strength * Mathf.Sin(_phase + 1.1f);
            _right.localRotation = Quaternion.Euler(0f, sweep, lift);
            _left.localRotation = Quaternion.Euler(0f, -sweep, -lift);
        }
    }
}