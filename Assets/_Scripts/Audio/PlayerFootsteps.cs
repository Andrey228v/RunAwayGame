using Assets._Scripts.ObjectsScripts.Player;
using UnityEngine;
using VContainer.Unity;

namespace Assets._Scripts.Audio
{
    public sealed class PlayerFootsteps : IFixedTickable
    {
        private readonly PlayerController _player;
        private readonly AudioManager _audio;
        private float _remaining;

        public PlayerFootsteps(PlayerController player, AudioManager audio)
        {
            _player = player;
            _audio = audio;
        }

        public void FixedTick()
        {
            float speed = _player.GroundSpeed;
            if (speed < 0.5f)
            {
                _remaining = 0f;
                return;
            }

            _remaining -= Time.fixedDeltaTime;
            if (_remaining <= 0f)
            {
                _audio.PlayStep();
                _remaining = Mathf.Clamp(3.6f / speed, 0.2f, 0.48f);
            }
        }
    }
}
