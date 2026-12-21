using Assets._Scripts.GameMVP.Language;
using Assets._Scripts.GameMVP.Levels;
using Assets._Scripts.UI._1MenuWindow.Language;
using Assets.ScriptableObjects.Language;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets._Scripts.UI._1MenuWindow
{
    public enum PageName
    {
        Menu,
        Settings,
        Shop,
        Achievements
    }

    public interface ISettingsView
    {
        public void UpdateSettingsDisplay();
        public void SetAudioValue(double value);
        public void SetMusicValue(double value);
        public void SetEffectValue(double value);
        public void SetSoundStatus(bool enabled);

        public event Action<double> OnAudioValueChanged;
        public event Action<double> OnMusicValueChanged;
        public event Action<double> OnEffectValueChanged;
        public event Action<bool> OnSoundStatusChanged;

    }

    public interface IWalletView
    {
        public void SetCoinsCountText(int current, int value);
        public void SetGobeletsCountText(int current, int value);
    }

    public class MenuTabsView : MonoBehaviour, ILanguageFlip, ISettingsView, IWalletView
    {
        [Header("Tabs")]
        [SerializeField] private List<GameObject> _panels;

        [Header("Text")]
        [SerializeField] private TextMeshProUGUI _goldsTextAmount;
        [SerializeField] private TextMeshProUGUI _gobeletsTextAmount;

        [SerializeField] private TextMeshProUGUI _goldsText;
        [SerializeField] private TextMeshProUGUI _gobeletsText;
        [SerializeField] private TextMeshProUGUI _textSliderAllAudio;
        [SerializeField] private TextMeshProUGUI _textSliderMusic;
        [SerializeField] private TextMeshProUGUI _textSliderEffect;
        [SerializeField] private TextMeshProUGUI _textAudioFlipToggle;

        [Header("Buttons")]
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _soundControllButton;
        [SerializeField] private Button _shopButton;
        [SerializeField] private Button _achievementsButton;
        [SerializeField] private Button _deletSaveButton;
        [SerializeField] private Button _backButtonSetting;
        [SerializeField] private Button _backButtonShop;
        [SerializeField] private Button _backButtonAchievements;
        [SerializeField] private Button _exitButton;
        [SerializeField] private LanguageViewMenu _languageViewMenu;

        [Header("Sliders")]
        [SerializeField] private Slider _sliderAllAudio;
        [SerializeField] private Slider _sliderMusic;
        [SerializeField] private Slider _sliderEffect;

        [Header("Parents")]
        [SerializeField] private Transform _achievmentsParent;
        [SerializeField] private Transform _levelsParent;

        [Header("Toggle")]
        [SerializeField] private Toggle _audioFlipToggle;

        private LevelUIView[] _levelViews;
        private GameObject _currentPanel;
        private GameObject _previousPanel;

        public Transform AchievmentsParent => _achievmentsParent;
        public IReadOnlyList<LevelUIView> LevelViews =>
            _levelViews ??= _levelsParent.GetComponentsInChildren<LevelUIView>(true);

        public event Action OnDestroyView;
        public event Action OnLanguageButtonClick;
        public event Action<LevelConfig> OnLevelSelected;
        public event Action OnButtonDeletSaveClick;
        public event Action<double> OnAudioValueChanged;
        public event Action<double> OnMusicValueChanged;
        public event Action<double> OnEffectValueChanged;
        public event Action<bool> OnSoundStatusChanged;


        private void OnEnable()
        {
            _currentPanel = _panels[0];
            _previousPanel = null;

            _sliderAllAudio.onValueChanged.AddListener(UpdateAudioValue);
            _sliderMusic.onValueChanged.AddListener(UpdateMusicValue);
            _sliderEffect.onValueChanged.AddListener(UpdateEffectValue);
            _audioFlipToggle.onValueChanged.AddListener(ChangeSoundStatus);
            _soundControllButton.onClick.AddListener(ToggleSound);
        }

        private void OnDisable()
        {
            _sliderAllAudio.onValueChanged.RemoveListener(UpdateAudioValue);
            _sliderMusic.onValueChanged.RemoveListener(UpdateMusicValue);
            _sliderEffect.onValueChanged.RemoveListener(UpdateEffectValue);
            _audioFlipToggle.onValueChanged.RemoveListener(ChangeSoundStatus);
            _soundControllButton.onClick.RemoveListener(ToggleSound);
        }

        private void Start()
        {
            SetupButtons();

            //Закрыли все окна.
            for(int i = 0; i < _panels.Count; i++)
            {
                _panels[i].SetActive(false);
            }

            ShowPage(PageName.Menu);
        }

        private void OnDestroy()
        {
            UnSetupButtons();
            OnDestroyView?.Invoke();
        }

        public void ShowPage(PageName pageName)
        {
            _previousPanel = _currentPanel;

            if (pageName == PageName.Menu)
            {
                _currentPanel = _panels[0];
            }
            else if (pageName == PageName.Settings)
            {
                _currentPanel = _panels[1];
            }
            else if(pageName == PageName.Shop)
            {
                _currentPanel = _panels[2];
            }
            else if (pageName == PageName.Achievements)
            {
                _currentPanel = _panels[3];
            }
            else
            {
                throw new Exception(); // так ли ....
            }

            _previousPanel.SetActive(false);
            _currentPanel.SetActive(true);
        }

        private void SelectLevel(LevelConfig level)
        {
            OnLevelSelected?.Invoke(level);
        }

        private void ClickBackButton()
        {
            _currentPanel.SetActive(false);
            _currentPanel = _previousPanel;
            _previousPanel.SetActive(true);
        }

        private void ShowSettings() => ShowPage(PageName.Settings);
        private void ShowShop() => ShowPage(PageName.Shop);
        private void ShowAchievements() => ShowPage(PageName.Achievements);

        private void SetupButtons()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var view in LevelViews)
            {
                if (view.Level == null || string.IsNullOrWhiteSpace(view.Level.LevelId) || !ids.Add(view.Level.LevelId))
                {
                    throw new InvalidOperationException($"Missing or duplicate menu LevelId on '{view.name}'.");
                }

                view.Selected += SelectLevel;
            }

            _settingsButton.onClick.AddListener(ShowSettings);
            _shopButton.onClick.AddListener(ShowShop);
            _achievementsButton.onClick.AddListener(ShowAchievements);

            _backButtonSetting.onClick.AddListener(ClickBackButton);
            _backButtonShop.onClick.AddListener(ClickBackButton);
            _backButtonAchievements.onClick.AddListener(ClickBackButton);

            _deletSaveButton.onClick.AddListener(DeletSave);
            _exitButton.onClick.AddListener(ClickExit);

            //_lanuageButton.onClick.AddListener(LanguageButtonClick);
        }

        private void UnSetupButtons()
        {
            _settingsButton.onClick.RemoveListener(ShowSettings);
            _shopButton.onClick.RemoveListener(ShowShop);
            _achievementsButton.onClick.RemoveListener(ShowAchievements);

            _backButtonSetting.onClick.RemoveListener(ClickBackButton);
            _backButtonShop.onClick.RemoveListener(ClickBackButton);
            _backButtonAchievements.onClick.RemoveListener(ClickBackButton);

            _deletSaveButton.onClick.RemoveListener(DeletSave);
            _exitButton.onClick.RemoveListener(ClickExit);

            foreach (var view in LevelViews)
            {
                view.Selected -= SelectLevel;
            }
        }

        private void ClickExit()
        {
            Application.Quit();
        }

        private void DeletSave()
        {
            OnButtonDeletSaveClick?.Invoke();
        }

        public void SetCoinsCountText(int actualCoin, int addCoin)
        {
            _goldsTextAmount.text  = actualCoin.ToString();
        }

        public void SetGobeletsCountText(int actualGobelets, int addGobelets)
        {
            _gobeletsTextAmount.text = actualGobelets.ToString();
        }

        public void SetLanguage(LanguageConfig languageConfig)
        {
            foreach (var card in LevelViews)
            {
                card.SetRecordLabel(languageConfig.PersonalBest);
            }

            SetButtonText(_settingsButton, languageConfig.ButtonSettingName);
            SetButtonText(_shopButton, languageConfig.ButtonShopName);
            SetButtonText(_achievementsButton, languageConfig.ButtonAchievmentsName);
            SetButtonText(_soundControllButton, languageConfig.ButtonSoundName);

            _goldsText.text = languageConfig.TextGoldName;
            _gobeletsText.text = languageConfig.TextGobeletsName;

            _textSliderAllAudio.text = languageConfig.TextAllAudioSetting;
            _textSliderMusic.text = languageConfig.TextMusicSetting;
            _textSliderEffect.text = languageConfig.TextEffectSetting;
            _textAudioFlipToggle.text = languageConfig.TextFlipAudio;

            SetButtonText(_deletSaveButton, languageConfig.TextDeletSaveButton);
            SetButtonText(_backButtonSetting, languageConfig.TextBackButton);
            SetButtonText(_backButtonShop, languageConfig.TextBackButton);
            SetButtonText(_backButtonAchievements, languageConfig.TextBackButton);
            SetButtonText(_exitButton, languageConfig.ButtonExitName);
        }

        private void SetButtonText(Button button, string text)
        {
            TextMeshProUGUI buttonText = button.GetComponentInChildren<TextMeshProUGUI>();

            if (buttonText != null)
            {
                buttonText.text = text;
            }
        }

        public void UpdateSettingsDisplay()
        {

        }

        public void SetSoundStatus(bool enabled)
        {
            _audioFlipToggle.SetIsOnWithoutNotify(enabled);
            _soundControllButton.image.color = enabled ? Color.white : Color.gray;
        }

        private void ToggleSound() => _audioFlipToggle.isOn = !_audioFlipToggle.isOn;

        private void ChangeSoundStatus(bool enabled) => OnSoundStatusChanged?.Invoke(enabled);

        public void UpdateAudioValue(float value)
        {
            //_sliderAllAudio.value = (float)value;

            var dvalue = _sliderAllAudio.value;

            OnAudioValueChanged?.Invoke(dvalue);

        }

        public void UpdateMusicValue(float value)
        {
            //_sliderMusic.value = (float)value;

            var dvalue = _sliderMusic.value;

            OnMusicValueChanged?.Invoke(dvalue);
        }

        public void UpdateEffectValue(float value)
        {
            //_sliderEffect.value = (float)value;

            var dvalue = _sliderEffect.value;

            OnEffectValueChanged?.Invoke(dvalue);
        }

        public void SetAudioValue(double value)
        {
            _sliderAllAudio.SetValueWithoutNotify((float)value);
        }

        public void SetMusicValue(double value)
        {
            _sliderMusic.SetValueWithoutNotify((float)value);
        }

        public void SetEffectValue(double value)
        {
            _sliderEffect.SetValueWithoutNotify((float)value);
        }

    }
}
