using Assets._Scripts.GameControllers;
using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.GameMVP.Language;
using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets._Scripts.UI
{
    internal sealed class RewardedVideoButton : MonoBehaviour
    {
        private const int Coins = 50;
        private static RewardedVideoButton _active;
        private WalletController _wallet;
        private IGameLoopService _profile;
        private Button _button;
        private TMP_Text _label;
        private LanguageType _language;
        private bool _finish, _claimed;
        private float _until;
        private string _status;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int RunAwayHasVideo();
        [DllImport("__Internal")] private static extern void RunAwayShowVideo();
        internal static bool Available => RunAwayHasVideo() != 0;
#else
        internal static bool Available => false;
#endif

        internal static RewardedVideoButton Create(RectTransform parent, Sprite background, TMP_Text style,
            WalletController wallet, IGameLoopService profile, bool finish)
        {
            var obj = new GameObject(finish ? "Finish video" : "Shop video", typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var view = obj.AddComponent<RewardedVideoButton>();
            view._wallet = wallet;
            view._profile = profile;
            view._finish = finish;
            view._button = obj.GetComponent<Button>();
            var image = obj.GetComponent<Image>();
            image.sprite = background;
            view._button.targetGraphic = image;
            view._button.onClick.AddListener(view.Request);
            view._label = Instantiate(style, obj.transform, false);
            view._label.gameObject.SetActive(true);
            view._label.raycastTarget = false;
            view._label.enableAutoSizing = true;
            view._label.fontSizeMin = 18;
            view._label.fontSizeMax = finish ? 40 : 39;
            view._label.alignment = TextAlignmentOptions.Center;
            view._label.lineSpacing = -8;
            view._label.margin = Vector4.zero;
            view._label.richText = true;
            var text = view._label.rectTransform;
            text.anchorMin = Vector2.zero;
            text.anchorMax = Vector2.one;
            text.offsetMin = new Vector2(16, 10);
            text.offsetMax = new Vector2(-16, -6);
            return view;
        }

        internal void Localize(LanguageType language)
        {
            _language = language;
            Refresh();
        }

        internal void NewFinish()
        {
            if (_active == this) return;
            _claimed = false;
            _status = null;
            Refresh();
        }

        private string T(string ru, string en, string tr) =>
            _language == LanguageType.Russian ? ru : _language == LanguageType.Turkish ? tr : en;

        private void Refresh()
        {
            bool full = !_wallet.CanReceiveCoins(Coins);
            _button.interactable = !_active && !_claimed && !full && _status == null;
            string amount = $"<color=#FFEC73>+{Coins} " + T("монет", "coins", "altın") + "</color>";
            _label.text = _active == this ? T("Загрузка…", "Loading…", "Yükleniyor…") :
                _claimed ? T("Получено", "Claimed", "Alındı") + "\n" + amount :
                _status == "error" ? T("Нет рекламы", "Ad unavailable", "Reklam yok") :
                _status == "cancel" ? T("Без награды", "No reward", "Ödül yok") :
                full ? T("Кошелёк полон", "Wallet full", "Cüzdan dolu") :
                T("Смотреть рекламу", "Watch ad", "Reklam izle") + "\n" + amount;
        }

        private void Request()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (_active || _claimed || _status != null || !_wallet.CanReceiveCoins(Coins)) return;
            _active = this;
            Refresh();
            RunAwayShowVideo();
#endif
        }

        internal static void Receive(string result)
        {
            var view = _active;
            if (!view) return;
            if (result == "reward")
            {
                if (view._claimed) return;
                view._claimed = true;
                view._wallet.AddConis(Coins);
                view._profile.SaveNow();
                return;
            }
            _active = null;
            view._status = view._claimed ? "reward" : result;
            view._until = Time.unscaledTime + 2;
            view.Refresh();
        }

        private void Update()
        {
            if (_status == null || Time.unscaledTime < _until) return;
            _status = null;
            if (!_finish) _claimed = false;
            Refresh();
        }
    }
}