using Assets._Scripts.GameMVP.Language;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace Assets._Scripts.UI._1MenuWindow.Language
{
    public interface ILanguageView
    {
        void UpdateLanguageDisplay(LanguageType language);
        void UpdateVisibility(bool isVisible);
        event Action OnToggleClicked;
        event Action<LanguageType> OnLanguageSelected;
    }

    public class LanguageViewMenu: MonoBehaviour, ILanguageView
    {
        [SerializeField] private Button _mainLanguageButton;
        [SerializeField] private Transform _buttonsParent;
        [SerializeField] private List<Button> _languageButtons;

        [SerializeField] private Image _flag;
        [SerializeField] private TMPro.TMP_Text _current;
        [SerializeField] private Image[] _flags;
        [SerializeField] private Button _dismiss;
        [SerializeField] private CanvasGroup _content;

        private readonly List<UnityAction> _languageHandlers = new();

        public event Action OnToggleClicked;
        public event Action<LanguageType> OnLanguageSelected;

        private void Start()
        {
            InitializeButtons();
        }

        private void InitializeButtons()
        {
            for (int i = 0; i < _languageButtons.Count; i++)
            {
                var button = _languageButtons[i];
                var language = (LanguageType)i;
                UnityAction select = () => OnLanguageSelected?.Invoke(language);
                _languageHandlers.Add(select);
                button.onClick.AddListener(select);
            }

            _mainLanguageButton.onClick.AddListener(Toggle);
            _dismiss.onClick.AddListener(Toggle);
        }

        private void Toggle() => OnToggleClicked?.Invoke();

        private void OnDestroy()
        {
            _mainLanguageButton.onClick.RemoveListener(Toggle);
            _dismiss.onClick.RemoveListener(Toggle);
            for (int i = 0; i < _languageHandlers.Count; i++)
            {
                _languageButtons[i].onClick.RemoveListener(_languageHandlers[i]);
            }

            _languageHandlers.Clear();
        }

        public void UpdateLanguageDisplay(LanguageType language)
        {
            var targetButton = _languageButtons[(int)language];
            _flag.sprite = _flags[(int)language].sprite;
            _current.text = targetButton.GetComponentInChildren<TMPro.TMP_Text>(true).text;
        }

        public void UpdateVisibility(bool isVisible)
        {
            _buttonsParent.gameObject.SetActive(isVisible);
            _content.interactable = !isVisible;
            _content.blocksRaycasts = !isVisible;
        }

        public bool CloseList()
        {
            if (!_buttonsParent || !_buttonsParent.gameObject.activeSelf) return false;
            Toggle();
            return true;
        }
    }
}
