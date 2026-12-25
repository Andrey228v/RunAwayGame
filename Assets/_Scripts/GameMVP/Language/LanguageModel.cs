using Assets._Scripts.SaveLoad.Data;
using Assets.Scripts.SaveLoad.Data;
using System;

namespace Assets._Scripts.GameMVP.Language
{
    public enum LanguageType
    {
        Russian = 0,
        English = 1,
        Turkish = 2,
        None = 100,
    }

    public class LanguageModel
    {
        private LanguageType _currentLanguage = LanguageType.None;
        private bool _isMenuVisible;
        private bool _manual;

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int RunAwayLanguage();
#endif

        public event Action OnChangedForSave;
        public event Action<LanguageType> OnLanguageChanged;
        public event Action<int> OnLangageIdChanged;
        public event Action<bool> OnMenuVisibilityChanged;

        public bool IsMenuVisible => _isMenuVisible;
        public LanguageType CurrentLanguage => _currentLanguage;


        public void Save(GameSaveData gameSaveData)
        {
            if (gameSaveData.SettingsData == null)
            {
                gameSaveData.SettingsData = new SettingsData();
            }
            gameSaveData.SettingsData.AutoLocale = !_manual;
            gameSaveData.SettingsData.LanguageSelected = _manual;
            gameSaveData.SettingsData.IdLanguage = (int)_currentLanguage;
        }

        public void Load(GameSaveData gameSaveData)
        {
            var settings = gameSaveData.SettingsData;

            _manual = settings != null && settings.IdLanguage >= 0 && settings.IdLanguage <= 2 &&
                (settings.LanguageSelected || settings.IdLanguage != 0 && !settings.AutoLocale);
            int id = settings?.IdLanguage ?? 0;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!_manual) id = RunAwayLanguage();
#endif
            Apply(id >= 0 && id <= 2 ? (LanguageType)id : LanguageType.English);
        }

        public void ToggleMenuVisibility()
        {
            _isMenuVisible = !_isMenuVisible;
            SetVisibility(_isMenuVisible);
        }

        public void SetLanguage(LanguageType language)
        {
            _manual = true;
            Apply(language);
        }

        private void Apply(LanguageType language)
        {
            _currentLanguage = language;
            OnLanguageChanged?.Invoke(language);
            _isMenuVisible = false;
            SetVisibility(_isMenuVisible);
            OnLangageIdChanged?.Invoke(((int)language));
            OnChangedForSave?.Invoke();
        }

        public void Reset()
        {
            _manual = false;
#if UNITY_WEBGL && !UNITY_EDITOR
            Apply((LanguageType)RunAwayLanguage());
#else
            Apply(LanguageType.Russian);
#endif
        }

        private void SetVisibility(bool IsVisible)
        {
            OnMenuVisibilityChanged?.Invoke(_isMenuVisible);
        }
    }
}
