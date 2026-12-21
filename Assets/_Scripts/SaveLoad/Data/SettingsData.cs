using System;
using System.Collections.Generic;
using System.Text;

namespace Assets._Scripts.SaveLoad.Data
{
    [Serializable]
    public class SettingsData
    {
        public int IdLanguage;
        public double VolumeAudio;
        public double VolumeMusic;
        public double VolumeEffects;
        public bool IsSoundOn;
        public bool HoldRightButton;
        public float CameraSensitivity = 1f;

        public SettingsData(int idLanguage = 0, double volumeAudion = 0.5, 
            double volumeMusic = 0.5, double volumeEffects = 0.5, bool isSoundOn = true)
        {
            IdLanguage = idLanguage;
            VolumeAudio = volumeAudion;
            VolumeMusic = volumeMusic;
            VolumeEffects = volumeEffects;
            IsSoundOn = isSoundOn;
        }
    }
}
