using Assets._Scripts.SaveLoad.Data;
using Assets.Scripts.SaveLoad.Data;
using System;

namespace Assets._Scripts.GameControllers.Settings
{
    public enum GraphicsMode { Low, Medium, High }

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
        public event Action<bool> OnCameraChanged;
        public bool HoldRightMouse => _settingsData?.HoldRightMouse ?? SettingsData.DefaultHoldRightMouse;

        public int MousePercent => _settingsData?.MousePercent > 0 ? Math.Clamp(_settingsData.MousePercent, 25, 200) : 100;
        public GraphicsMode Graphics => _settingsData?.ExtendedView == true ? GraphicsMode.High :
            _settingsData?.HighGraphics == true ? GraphicsMode.Medium : GraphicsMode.Low;
        public const float MediumDistance = 620f;
        public event Action DisplayChanged;

        public void SetDisplay(int percent, GraphicsMode graphics)
        {
            percent = Math.Clamp(percent, 25, 200);
            if (percent == MousePercent && graphics == Graphics) return;
            _settingsData.MousePercent = percent;
            _settingsData.HighGraphics = graphics != GraphicsMode.Low;
            _settingsData.ExtendedView = graphics == GraphicsMode.High;
            ApplyDisplay();
            RaiseChangedForSave();
        }

        private void ApplyDisplay()
        {
            UnityEngine.RenderSettings.fog = Graphics != GraphicsMode.High;
            UnityEngine.RenderSettings.fogStartDistance = Graphics == GraphicsMode.Medium ? 300f : 140f;
            UnityEngine.RenderSettings.fogEndDistance = Graphics == GraphicsMode.Medium ? MediumDistance - 15f : 296f;
            DisplayChanged?.Invoke();
        }

        public void SetCameraMode(bool hold)
        {
            if (hold == HoldRightMouse) return;
            _settingsData.HoldRightMouse = hold;
            OnCameraChanged?.Invoke(hold);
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
                OnCameraChanged?.Invoke(HoldRightMouse);
                ApplyDisplay();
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
                SetAudioValue(SettingsData.DefaultVolume);
                SetMusicValue(SettingsData.DefaultVolume);
                SetEffectsValue(SettingsData.DefaultVolume);
                SetSoundStatus(true);
                SetCameraMode(false);
                SetDisplay(100, GraphicsMode.High);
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
