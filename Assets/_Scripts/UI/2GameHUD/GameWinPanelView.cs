using Assets._Scripts.GameMVP.Language;
using Assets.Scripts.SaveLoad;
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
        [SerializeField] private TMP_Text _bonus;
        private int _rank;
        private LanguageType _language;
        private float _opened;
        private FinishConfetti _confetti;
        private RewardedVideoButton _video;

        public void BindVideo(GameControllers.Wallets.WalletController wallet, GameControllers.IGameLoopService profile)
        {
            if (!RewardedVideoButton.Available || _video) return;
            var restart = (RectTransform)_reloudButton.transform;
            restart.anchoredPosition = new Vector2(-198, -272);
            restart.sizeDelta = new Vector2(370, 126);
            _again.rectTransform.sizeDelta = new Vector2(332, 88);
            _video = RewardedVideoButton.Create(_card, _again, wallet, profile, true);
            var video = (RectTransform)_video.transform;
            video.sizeDelta = new Vector2(380, 126);
            video.anchoredPosition = new Vector2(198, -272);
        }

        public void SetResults(GamePanelModel model)
        {
            _video?.NewFinish();
            _rank = model.BoostRank;
            Localize(_language);
            _flags.text = model.FinishFlags + " / " + model.Total;
            _coins.text = model.FinishCoins + " / " + model.TotalCoins;
        }
        public event Action<WindowType> OnButtonBackToGameClick;
        public bool IsVisible { get; private set; }
        public string Name { get; set; }

        public void Localize(LanguageType language)
        {
            _language = language;
            _video?.Localize(language);
            var (speed, jump) = language switch
            {
                LanguageType.Russian => ("Скорость", "Прыжок"),
                LanguageType.Turkish => ("Hız", "Zıplama"),
                _ => ("Speed", "Jump")
            };
            _bonus.text = $"{speed} +{(long)_rank * PlayerData.SpeedPercent}%   •   {jump} +{(long)_rank * PlayerData.HeightPercent}%";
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
            if (!_confetti)
            {
                _confetti = new GameObject("Finish confetti", typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<FinishConfetti>();
                _confetti.raycastTarget = false;
                var layer = _confetti.rectTransform;
                layer.SetParent(_card.parent, false);
                layer.SetSiblingIndex(_card.GetSiblingIndex());
                layer.anchorMin = Vector2.zero;
                layer.anchorMax = Vector2.one;
                layer.offsetMin = layer.offsetMax = Vector2.zero;
            }
            _confetti.gameObject.SetActive(true);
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

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int RunAwayReplay();
        private static GameWinPanelView _pendingReplay;

        internal static void ResumeReplay()
        {
            var view = _pendingReplay;
            _pendingReplay = null;
            if (view && view.IsVisible) view.OnButtonBackToGameClick?.Invoke(WindowType.InterfacePanel);
        }
#endif
        private void ClickBackToGame()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (_pendingReplay) return;
            if (!_video || !_video.RequestedThisFinish)
            {
                _pendingReplay = this;
                if (RunAwayReplay() != 0) return;
                _pendingReplay = null;
            }
#endif
            OnButtonBackToGameClick?.Invoke(WindowType.InterfacePanel);
        }
    }
}