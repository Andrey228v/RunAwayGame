using Assets._Scripts.SaveLoad.Data;
using Assets.Scripts.SaveLoad.Data;
using System;

namespace Assets._Scripts.GameControllers.Settings
{
    public class SettingsModel
    {
        private SettingsData _settingsData;
        private const double MinSliderValue = 0d;
        private double _maxSliderValue = 1;
        private bool _suppressSaveNotification;

        public event Action<double> OnAudioValueChanged;
        public event Action<double> OnMusicValueChanged;
        public event Action<double> OnEffectsValueChanged;
        public event Action<bool> OnSoundStatusChanged;
        public event Action OnChangedForSave;

        public bool HoldRightButton => _settingsData.HoldRightButton;
        public float Sensitivity => _settingsData.CameraSensitivity > 0 ? _settingsData.CameraSensitivity : 1f;

        public void ApplyOptions(float music, float effects, bool hold, float sensitivity)
        {
            _settingsData.VolumeMusic = Clamp(music);
            _settingsData.VolumeEffects = Clamp(effects);
            OnMusicValueChanged?.Invoke(VolumeMusic);
            OnEffectsValueChanged?.Invoke(VolumeEffects);
            _settingsData.HoldRightButton = hold;
            _settingsData.CameraSensitivity = UnityEngine.Mathf.Clamp(sensitivity, 0.1f, 2f);
            RaiseChangedForSave();
        }

        public bool IsSoundOn => _settingsData.IsSoundOn;
        public double VolumeAudio => _settingsData.VolumeAudio;
        public double VolumeMusic => _settingsData.VolumeMusic;
        public double VolumeEffects => _settingsData.VolumeEffects;

        public void Save(GameSaveData gameSaveData)
        {
            if (gameSaveData.SettingsData == null)
            {
                gameSaveData.SettingsData = new SettingsData();
            }
        }

        public void Load(GameSaveData gameSaveData)
        {
            _settingsData = gameSaveData.SettingsData;

            if (_settingsData == null) return;

            _suppressSaveNotification = true;

            try
            {
                SetAudioValue(_settingsData.VolumeAudio);
                SetMusicValue(_settingsData.VolumeMusic);
                SetEffectsValue(_settingsData.VolumeEffects);
                OnSoundStatusChanged?.Invoke(_settingsData.IsSoundOn);
            }
            finally
            {
                _suppressSaveNotification = false;
            }

        }

        public void SetAudioValue(double value)
        {
            value = Clamp(value);

            //if (Math.Abs(_settingsData.VolumeAudio - value) < double.Epsilon) return;

            _settingsData.VolumeAudio = value;
            OnAudioValueChanged?.Invoke(value);
            RaiseChangedForSave();

        }

        public void SetMusicValue(double value) 
        {
            value = Clamp(value);

            //if (Math.Abs(_settingsData.VolumeMusic - value) < double.Epsilon) return;

            _settingsData.VolumeMusic = value;
            OnMusicValueChanged?.Invoke(value);
            RaiseChangedForSave();
        }

        public void SetEffectsValue(double value) 
        {
            value = Clamp(value);

            //if (Math.Abs(_settingsData.VolumeEffects - value) < double.Epsilon) return;

            _settingsData.VolumeEffects = value;
            OnEffectsValueChanged?.Invoke(value);
            RaiseChangedForSave();
        }

        public void ToggleSound() => SetSoundStatus(!IsSoundOn);

        public void SetSoundStatus(bool value)
        {
            _settingsData.IsSoundOn = value;
            OnSoundStatusChanged?.Invoke(value);

            RaiseChangedForSave();
        }

        public void Reset()
        {
            _suppressSaveNotification = true;

            try
            {
                SetAudioValue(0.5);
                SetMusicValue(0.5);
                SetEffectsValue(0.5);
                SetSoundStatus(true);
                ApplyOptions(.5f, .5f, false, 1f);
            }
            finally 
            { 
                _suppressSaveNotification = false; 
            }

            RaiseChangedForSave(); // одно сохранение на весь reset

        }

        private void RaiseChangedForSave()
        {
            if (_suppressSaveNotification) return;
            OnChangedForSave?.Invoke();
        }

        private double Clamp(double value)
        {
            if (value < MinSliderValue) return MinSliderValue;
            if (value > _maxSliderValue) return _maxSliderValue;
            return value;
        }
    }
}
