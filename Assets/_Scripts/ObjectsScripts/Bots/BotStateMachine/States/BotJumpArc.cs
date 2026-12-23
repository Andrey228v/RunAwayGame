using UnityEngine;

namespace Assets._Scripts.ObjectsScripts.Bots.BotStateMachine.States
{
    // One ballistic model for ECM2 input and the editor's estimated centre-line trajectory.
    public readonly struct BotJumpArc
    {
        public readonly float Flight, HorizontalTime, Impulse, Second, ApexTime;
        public readonly bool Reachable;
        private readonly float _gravity, _terminalTime;

        public static Vector3 Landing(Vector3 end, Vector3 goal) =>
            Vector3.Distance(end, goal) < 7f ? goal : Vector3.MoveTowards(end, goal, 2f);

        public BotJumpArc(Vector3 delta, float gravity, float speed, float maxImpulse, int jumps, float maxFallSpeed)
        {
            float range = new Vector2(delta.x, delta.z).magnitude;
            _gravity = gravity;
            _terminalTime = float.PositiveInfinity;
            // Clear the rim early on deep drops, then descend over the landing.
            if (-delta.y > 2f * maxImpulse * maxImpulse / gravity && maxFallSpeed > 0)
            {
                Impulse = maxImpulse;
                Second = 0;
                ApexTime = Impulse / gravity;
                float descent = Impulse * ApexTime * 0.5f - delta.y;
                float accelerationTime = Mathf.Min(maxFallSpeed / gravity, Mathf.Sqrt(2f * descent / gravity));
                _terminalTime = ApexTime + accelerationTime;
                Flight = _terminalTime + Mathf.Max(0, descent - gravity * accelerationTime * accelerationTime * 0.5f) / maxFallSpeed;
                HorizontalTime = Mathf.Max(0.1f, range / (speed * 0.97f));
                Reachable = jumps > 0 && HorizontalTime <= Flight;
                return;
            }

            // Keep clearance above the higher platform. Short gaps need less lift.
            float clearance = Mathf.Clamp(range * 0.24f, 1.8f, 3.8f);
            float peak = Mathf.Max(0, delta.y) + clearance;
            float arcTime = Mathf.Sqrt(2 * peak / gravity) + Mathf.Sqrt(2 * (peak - delta.y) / gravity);
            float flight = Mathf.Max(arcTime, range / (speed * 0.97f));
            float impulse = delta.y / flight + gravity * flight * 0.5f;
            float second = 0;
            if (impulse > maxImpulse)
            {
                impulse = maxImpulse;
                float maxHeight = impulse * impulse / (2 * gravity);
                float singleTime = impulse / gravity + Mathf.Sqrt(2 * Mathf.Max(0, maxHeight - delta.y) / gravity);
                if (jumps > 1 && (delta.y >= maxHeight || range > singleTime * speed + 0.45f))
                {
                    // Only add the vertical speed still needed at the apex, not another full jump.
                    float remaining = Mathf.Max(0.2f, flight - impulse / gravity);
                    second = Mathf.Clamp((delta.y - maxHeight) / remaining + gravity * remaining * 0.5f,
                        4f, maxImpulse);
                }
                else flight = singleTime;
            }
            Flight = HorizontalTime = flight;
            Impulse = impulse;
            Second = second;
            ApexTime = impulse / gravity;
            float peakHeight = (impulse * impulse + second * second) / (2 * gravity);
            float maxTime = ApexTime + second / gravity +
                Mathf.Sqrt(2 * Mathf.Max(0, peakHeight - delta.y) / gravity);
            Reachable = jumps > 0 && peakHeight >= delta.y && range <= maxTime * speed + 0.45f;
        }

        public float Height(float time)
        {
            if (time > _terminalTime)
                return Height(_terminalTime) + (Impulse - _gravity * _terminalTime) * (time - _terminalTime);
            float height = Impulse * time - 0.5f * _gravity * time * time;
            return height + Second * Mathf.Max(0, time - ApexTime);
        }
    }
}
