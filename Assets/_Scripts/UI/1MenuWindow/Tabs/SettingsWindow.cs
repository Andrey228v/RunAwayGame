using Assets.ScriptableObjects.Language;
using Assets._Scripts.GameControllers.Settings;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Assets._Scripts.UI._1MenuWindow
{
    public sealed class SettingsWindow : MonoBehaviour
    {
        [SerializeField] private RectTransform _frame;
        [SerializeField] private CanvasGroup _content;
        [SerializeField] private TMP_Text _title, _state, _language, _camera, _warning, _question;
        [SerializeField] private TMP_Text[] _percents;
        [SerializeField] private Image _switch;
        [SerializeField] private RectTransform _knob;
        [SerializeField] private Sprite _on, _off, _selected, _idle;
        [SerializeField] private Button _free, _hold, _reset, _cancel, _confirm, _close;
        [SerializeField] private GameObject _confirmation;
        [SerializeField] private Language.LanguageViewMenu _languages;

        [SerializeField] private Slider _sensitivity;
        [SerializeField] private TMP_Text _mouseLabel, _mouseValue, _graphicsLabel;
        [SerializeField] private Button _low, _medium, _high;
        private SettingsModel _display;
        private LanguageConfig _strings;

        public void BindDisplay(SettingsModel model)
        {
            _display = model;
            model.DisplayChanged += RefreshDisplay;
            RefreshDisplay();
        }

        public void UnbindDisplay()
        {
            if (_display != null) _display.DisplayChanged -= RefreshDisplay;
            _display = null;
        }

        private void RefreshDisplay()
        {
            _sensitivity.SetValueWithoutNotify(_display.MousePercent);
            _mouseValue.text = _display.MousePercent + "%";
            _low.image.sprite = _display.Graphics == GraphicsMode.Low ? _selected : _idle;
            _medium.image.sprite = _display.Graphics == GraphicsMode.Medium ? _selected : _idle;
            _high.image.sprite = _display.Graphics == GraphicsMode.High ? _selected : _idle;
        }
        private bool _soundOn;
        private bool? _mobile;
        public event Action<bool> CameraModeChanged;
        public event Action ResetConfirmed;

        private void Awake()
        {
            _sensitivity.onValueChanged.AddListener(value => _display.SetDisplay((int)value, _display.Graphics));
            _low.onClick.AddListener(() => _display.SetDisplay(_display.MousePercent, GraphicsMode.Low));
            _medium.onClick.AddListener(() => _display.SetDisplay(_display.MousePercent, GraphicsMode.Medium));
            _high.onClick.AddListener(() => _display.SetDisplay(_display.MousePercent, GraphicsMode.High));
            _free.onClick.AddListener(() => CameraModeChanged?.Invoke(false));
            _hold.onClick.AddListener(() => CameraModeChanged?.Invoke(true));
            _reset.onClick.AddListener(() => Confirm(true));
            _cancel.onClick.AddListener(() => Confirm(false));
            _confirm.onClick.AddListener(() =>
            {
                Confirm(false);
                ResetConfirmed?.Invoke();
            });
        }

        private void OnEnable() => Adapt();

        private void Adapt()
        {
            bool mobile = Touchscreen.current != null || UnityEngine.Device.Application.isMobilePlatform;
            if (_mobile == mobile) return;
            _mobile = mobile;
            _hold.transform.parent.gameObject.SetActive(!mobile);
            _sensitivity.transform.parent.gameObject.SetActive(!mobile);
            _frame.sizeDelta = new Vector2(1040, mobile ? 996 : 1240);
            _frame.localScale = Vector3.one * (mobile ? 1f : .84f);
            ((RectTransform)_low.transform.parent).anchoredPosition = new Vector2(0, mobile ? -826 : -1070);
            ((RectTransform)_reset.transform).anchoredPosition = new Vector2(0, mobile ? -936 : -1180);
        }

        private void OnDisable()
        {
            Confirm(false);
            _languages.CloseList();
        }

        private void Update()
        {
            Adapt();
            if (Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
            if (_confirmation.activeSelf) Confirm(false);
            else if (!_languages.CloseList()) _close.onClick.Invoke();
        }

        private void Confirm(bool visible)
        {
            _confirmation.SetActive(visible);
            _content.interactable = !visible;
            _content.blocksRaycasts = !visible;
            if (visible) _cancel.Select();
        }

        private static void Caption(Button button, string text) =>
            button.GetComponentInChildren<TMP_Text>(true).text = text;

        public void Localize(LanguageConfig language)
        {
            _strings = language;
            _title.text = language.ButtonSettingName;
            _language.text = language.LanguageLabel;
            _camera.text = language.CameraLabel;
            _graphicsLabel.text = language.GraphicsLabel;
            _mouseLabel.text = language.Sensitivity;
            Caption(_low, language.Low);
            Caption(_medium, language.Medium);
            Caption(_high, language.High);
            _question.text = language.ResetQuestion;
            _warning.text = language.ResetWarning;
            Caption(_free, language.FreeCamera);
            Caption(_hold, language.HoldCamera);
            Caption(_cancel, language.Cancel);
            Caption(_confirm, language.ConfirmReset);
            SetSound(_soundOn);
        }

        public void SetCamera(bool hold)
        {
            _free.image.sprite = hold ? _idle : _selected;
            _hold.image.sprite = hold ? _selected : _idle;
        }

        public void SetSound(bool enabled)
        {
            _soundOn = enabled;
            _switch.sprite = enabled ? _on : _off;
            _knob.anchoredPosition = new Vector2(enabled ? 94 : -94, 0);
            _state.rectTransform.anchoredPosition = new Vector2(enabled ? -40 : 40, 1);
            if (_strings != null) _state.text = enabled ? _strings.SoundOn : _strings.SoundOff;
        }

        public void SetPercent(int index, float value) =>
            _percents[index].text = Mathf.RoundToInt(value * 100) + "%";
    }
}
