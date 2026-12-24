using Assets._Scripts.GameControllers.Settings;
using System;
using UnityEngine;
using VContainer.Unity;

namespace Assets._Scripts.Audio
{
    [Serializable]
    public sealed class AudioSetup
    {
        public AudioSource Music;
        public AudioSource Effects;
        public AudioSource Steps;
        public AudioClip Coin;
        public AudioClip Checkpoint;
        public AudioClip Finish;
        public AudioClip[] Footsteps;
    }

    public sealed class AudioManager : IStartable, IDisposable
    {
        private readonly AudioSetup _audio;
        private readonly SettingsModel _settings;
        private int _nextStep;

        public AudioManager(AudioSetup audio, SettingsModel settings)
        {
            _audio = audio;
            _settings = settings;
        }

        public void Start()
        {
            // All three buses are screen-relative, including on mobile Web Audio.
            foreach (var source in new[] { _audio.Music, _audio.Effects, _audio.Steps })
            {
                source.spatialBlend = 0f;
                source.dopplerLevel = 0f;
                source.panStereo = 0f;
            }
            _settings.OnAudioValueChanged += ApplyVolume;
            _settings.OnMusicValueChanged += ApplyVolume;
            _settings.OnEffectsValueChanged += ApplyVolume;
            _settings.OnSoundStatusChanged += ApplySoundStatus;

            ApplySoundStatus(_settings.IsSoundOn);
            _audio.Music.loop = true;
            _audio.Music.Play();
        }

        public void Dispose()
        {
            _settings.OnAudioValueChanged -= ApplyVolume;
            _settings.OnMusicValueChanged -= ApplyVolume;
            _settings.OnEffectsValueChanged -= ApplyVolume;
            _settings.OnSoundStatusChanged -= ApplySoundStatus;

            StopEffects();
            if (_audio.Music != null) _audio.Music.Stop();
        }

        public void PlayCoin() => PlayEffect(_audio.Coin, 0.75f);

        public void PlayCheckpoint() => PlayEffect(_audio.Checkpoint, 0.85f);

        public void PlayFinish()
        {
            StopEffects();
            PlayEffect(_audio.Finish, 1f);
        }

        public void PlayStep()
        {
            if (_audio.Steps.volume <= 0f || _audio.Footsteps.Length == 0)
            {
                return;
            }

            _audio.Steps.PlayOneShot(_audio.Footsteps[_nextStep], 0.48f);
            _nextStep = (_nextStep + 1) % _audio.Footsteps.Length;
        }

        public void StopEffects()
        {
            if (_audio.Steps != null) _audio.Steps.Stop();
            if (_audio.Effects != null) _audio.Effects.Stop();
        }



        private void PlayEffect(AudioClip clip, float gain)
        {
            if (_audio.Effects.volume > 0f)
            {
                _audio.Effects.PlayOneShot(clip, gain);
            }
        }

        private void ApplySoundStatus(bool enabled)
        {
            if (!enabled)
            {
                StopEffects();
            }

            ApplyVolume(_settings.VolumeAudio);
        }

        private void ApplyVolume(double _)
        {
            // Two linear sliders at 15% otherwise yield only 2.25% gain.
            double master = _settings.IsSoundOn ? System.Math.Sqrt(Mathf.Clamp01((float)_settings.VolumeAudio)) : 0d;
            _audio.Music.volume = (float)(master * _settings.VolumeMusic * 0.62);
            _audio.Effects.volume = (float)(master * _settings.VolumeEffects);
            _audio.Steps.volume = _audio.Effects.volume;
        }
    }
}
