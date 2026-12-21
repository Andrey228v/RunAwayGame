using System;
using UnityEngine;

namespace Assets._Scripts.GameMVP
{
    public sealed class LevelAttemptTimer
    {
        private double _startedAt;
        private double _elapsed;
        private bool _running;

        public int ElapsedCentiseconds => (int)(ElapsedSeconds * 100);

        public double ElapsedSeconds => _running
            ? _elapsed + Math.Max(0d, Time.timeAsDouble - _startedAt)
            : _elapsed;

        internal void Start(double previousSeconds = 0d)
        {
            _elapsed = previousSeconds;
            _startedAt = Time.timeAsDouble;
            _running = true;
        }

        internal void Stop()
        {
            _elapsed = ElapsedSeconds;
            _running = false;
        }
    }
}
