using System.Runtime.InteropServices;
using UnityEngine;

namespace Assets._Scripts.GameMVP
{
    // One segment goes from the last checkpoint to the next one (or to the trophy).
    internal sealed class RunMetrics
    {
        private int _from, _deaths;
        private double _started;
        private bool _skipped, _resumed, _pending;

        public void Begin(int checkpoint)
        {
            _skipped = false;
            _resumed = checkpoint > 0;
            ResetSegment(checkpoint);
            _pending = true;
        }

        // Loading a save, browsing a shop and coming back from an ad are not runs.
        public void StartPlaying()
        {
            if (!_pending) return;
            _pending = false;
            _started = Time.timeAsDouble;
            Send(_resumed ? "runResume" : "runStart", _from);
        }

        private void ResetSegment(int checkpoint)
        {
            _from = checkpoint;
            _deaths = 0;
            _started = Time.timeAsDouble;
        }

        public void Reach(int number, bool skipped)
        {
            if (number <= _from) return;
            StartPlaying(); // Assisted skips can precede movement on a resumed run.
            _skipped |= skipped;
            Send(skipped ? "stageSkip" : "checkpoint", number);
            ResetSegment(number);
        }

        public void Death()
        {
            if (_pending) return;
            _deaths++;
            Send("stageDeath", _from + 1);
        }

        public void Finish()
        {
            StartPlaying();
            Send("runFinish", _from + 1);
        }

        private void Send(string action, int target) =>
            Track(action, _from, target, _deaths, (int)((Time.timeAsDouble - _started) * 1000), _skipped ? 1 : 0, _resumed ? 1 : 0, "");

        // Only fixed catalogue keys and UI actions may be passed here.
        internal static void Shop(string action, string item, int coins = 0) =>
            Track(action, coins, 0, 0, 0, 0, 0, item);

        internal static void Unlock(string id) => Track("achievementUnlock", 0, 0, 0, 0, 0, 0, id);

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal", EntryPoint = "RunAwayTrack")]
        private static extern void Track(string action, int from, int target, int deaths, int ms, int skipped, int resumed, string goal);
#else
        private static void Track(string action, int from, int target, int deaths, int ms, int skipped, int resumed, string goal)
        {
#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool("RunAway.TestMetrics", false))
                Debug.Log($"RunMetrics {action} {from}->{target} deaths={deaths} ms={ms} skipped={skipped} resumed={resumed} {goal}");
#endif
        }
#endif
    }
}