using Assets._Scripts.GameControllers;
using Assets._Scripts.GameControllers.GameShop;
using ECM2;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Scripts.ObjectsScripts.Player
{
    public class PlayerMB : MonoBehaviour, IDie
    {
        public event Action OnDie;
        private readonly List<Renderer> _hidden = new List<Renderer>(24);
        private Character _paused;
        private float _restartAt;

        public void Die()
        {
            if (_paused) return;
            var effect = GetComponentInChildren<RespawnBurst>();
            if (!effect || !TryGetComponent(out Character player) || player.isPaused)
            {
                OnDie?.Invoke();
                return;
            }

            _paused = player;
            player.Pause(true);
            GetComponentsInChildren(false, _hidden);
            for (int i = _hidden.Count - 1; i >= 0; i--)
            {
                var renderer = _hidden[i];
                if (renderer.forceRenderingOff) _hidden.RemoveAt(i);
                else renderer.forceRenderingOff = true;
            }
            effect.Play(false);
            _restartAt = Time.time + RespawnBurst.ExitTime;
        }

        private void Update()
        {
            if (!_paused || Time.time < _restartAt) return;
            Restore();
            OnDie?.Invoke();
            GetComponentInChildren<PremiumTrail>()?.Clear();
            var effect = GetComponentInChildren<RespawnBurst>();
            if (effect) effect.Play(true);
        }

        private void OnDisable()
        {
            if (_paused) Restore();
        }

        private void Restore()
        {
            foreach (var renderer in _hidden)
            {
                if (!renderer) continue;
                if (renderer is TrailRenderer trail) trail.Clear();
                renderer.forceRenderingOff = false;
            }
            _hidden.Clear();
            _paused.Pause(false);
            _paused = null;
        }
    }
}
