using Assets._Scripts.GameMVP.Language;
using Assets._Scripts.ObjectsScripts.UI.GamePanel;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets._Scripts.UI._2GameHUD
{
    public class GameWinPanelView : MonoBehaviour, IPanel
    {
        [SerializeField] private Button _reloudButton;
        [SerializeField] private RectTransform _card;
        [SerializeField] private TMP_Text _title, _prize, _again;
        [SerializeField] private TMP_Text _flags, _coins;
        private float _opened;

        public void SetResults(GamePanelModel model)
        {
            _flags.text = model.FinishFlags + " / " + model.Total;
            _coins.text = model.FinishCoins + " / " + model.TotalCoins;
        }
        public event Action<WindowType> OnButtonBackToGameClick;
        public bool IsVisible { get; private set; }
        public string Name { get; set; }

        public void Localize(LanguageType language)
        {
            (_title.text, _prize.text, _again.text) = language switch
            {
                LanguageType.Russian => ("Финиш!", "Кубок получен", "Ещё раз"),
                LanguageType.Turkish => ("Bitiş!", "Kupa kazandın", "Tekrar oyna"),
                _ => ("Finish!", "Trophy earned", "Play again")
            };
        }

        private void OnEnable()
        {
            _opened = Time.unscaledTime;
            _reloudButton.onClick.AddListener(ClickBackToGame);
            LateUpdate();
        }

        private void LateUpdate()
        {
            var area = UnityEngine.Device.Screen.safeArea;
            var panel = (RectTransform)transform;
            if (Screen.width == 0 || Screen.height == 0 || area.width <= 0 || area.height <= 0) return;
            float unit = panel.rect.width / Screen.width;
            _card.anchoredPosition = (area.center - new Vector2(Screen.width, Screen.height) * .5f) * unit;
            // Leave the upper strip clear for a finish achievement.
            _card.anchoredPosition += Vector2.down * (area.height * .045f * unit);
            float fit = Mathf.Min(area.width / 1020f, area.height / 950f) * unit;
            float t = Mathf.Clamp01((Time.unscaledTime - _opened) / .32f) - 1f;
            _card.localScale = Vector3.one * (fit * (1f + .32f * t * t * (2.6f * t + 1.6f)));
        }

        private void OnDisable() => _reloudButton.onClick.RemoveListener(ClickBackToGame);

        public void Show()
        {
            gameObject.SetActive(true);
            IsVisible = true;
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            IsVisible = false;
        }

        private void ClickBackToGame() => OnButtonBackToGameClick?.Invoke(WindowType.InterfacePanel);
    }
}