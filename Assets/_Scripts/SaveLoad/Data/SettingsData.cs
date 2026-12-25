using System;
using System.Collections.Generic;
using System.Text;

namespace Assets._Scripts.SaveLoad.Data
{
    [Serializable]
    public class SettingsData
    {
        public const double DefaultVolume = 0.15;
        public int IdLanguage;
        public bool LanguageSelected, AutoLocale;
        public double VolumeAudio;
        public double VolumeMusic;
        public double VolumeEffects;
        public bool IsSoundOn;
        public const bool DefaultHoldRightMouse = true;
        public bool HoldRightMouse = DefaultHoldRightMouse;
        public int MousePercent = 100;
        public bool HighGraphics = true; // Legacy no-fog setting maps to Medium.
        public bool ExtendedView = true;

        public SettingsData(int idLanguage = 0, double volumeAudion = DefaultVolume,
            double volumeMusic = DefaultVolume, double volumeEffects = DefaultVolume, bool isSoundOn = true)
        {
            IdLanguage = idLanguage;
            VolumeAudio = volumeAudion;
            VolumeMusic = volumeMusic;
            VolumeEffects = volumeEffects;
            IsSoundOn = isSoundOn;
        }
    }
}
