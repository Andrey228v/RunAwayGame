using Assets._Scripts.GameControllers;
using Assets._Scripts.GameControllers.GameShop;
using Assets._Scripts.GameControllers.GameShop.Views;
using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.GameMVP.Language;
using System;
using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets._Scripts.UI
{
    internal sealed class RewardedVideoButton : MonoBehaviour
    {
        private ShopController _shop;
        private int _remaining;
        private float _nextCheck;
        private static RewardedVideoButton _active;
        private Button _button;
        private TMP_Text _label;
        private LanguageType _language;
        private bool _finish, _claimed, _coins, _blocked;
        private float _until;
        private string _status;
        private Func<bool> _canClaim, _grant;
        private Func<string> _offer;
        private Action _afterClose;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int RunAwayHasVideo();
        [DllImport("__Internal")] private static extern void RunAwayShowVideo(string placement);
        internal static bool Available => RunAwayHasVideo() != 0;
#elif UNITY_EDITOR
        // Explicit editor-only opt-in for callback tests. No simulated grants in builds.
        internal static bool Available => UnityEditor.SessionState.GetBool("RunAway.TestAds", false);
#else
        internal static bool Available => false;
#endif

        internal static RewardedVideoButton Create(RectTransform parent, TMP_Text style,
            WalletController wallet, IGameLoopService profile, ShopController shop)
        {
            bool finish = shop == null;
            int coins = finish ? ShopController.FinishAdCoins : ShopController.ShopAdCoins;
            var view = Offer(parent, style, finish ? "Finish video" : "Shop video",
                () => wallet.CanReceiveCoins(coins), () =>
                {
                    if (finish)
                    {
                        if (!wallet.CanReceiveCoins(coins)) return false;
                        wallet.AddConis(coins);
                    }
                    else if (!shop.ClaimShopAd()) return false;
                    profile.SaveNow();
                    return true;
                });
            view._shop = shop;
            view._coins = true;
            view._finish = finish;
            view._offer = () => $"+{coins} " + view.T("монет", "coins", "altın");
            return view;
        }

        internal static RewardedVideoButton Offer(RectTransform parent, TMP_Text style, string name,
            Func<bool> canClaim, Func<bool> grant, Func<string> offer = null, Action afterClose = null)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(ShopPlate), typeof(Button));
            obj.transform.SetParent(parent, false);
            var view = obj.AddComponent<RewardedVideoButton>();
            view._canClaim = canClaim;
            view._grant = grant;
            view._offer = offer;
            view._afterClose = afterClose;
            view._button = obj.GetComponent<Button>();
            var plate = obj.GetComponent<ShopPlate>();
            plate.Style(new Color32(139, 76, 254, 255), new Color32(59, 31, 166, 255),
                new Color32(62, 241, 255, 255), 27);
            view._button.targetGraphic = plate;
            view._button.onClick.AddListener(view.Request);
            var icon = new GameObject("Play", typeof(RectTransform), typeof(CanvasRenderer), typeof(PlayBadge)).GetComponent<PlayBadge>();
            icon.raycastTarget = false;
            icon.rectTransform.SetParent(obj.transform, false);
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0, .5f);
            icon.rectTransform.anchoredPosition = new Vector2(46, 0);
            icon.rectTransform.sizeDelta = new Vector2(52, 52);
            var label = view._label = Instantiate(style, obj.transform, false);
            label.gameObject.SetActive(true);
            label.raycastTarget = false;
            label.enableAutoSizing = true;
            label.fontSizeMin = 16;
            label.fontSizeMax = 41;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.lineSpacing = -9;
            label.margin = Vector4.zero;
            label.richText = true;
            var text = label.rectTransform;
            text.anchorMin = Vector2.zero;
            text.anchorMax = Vector2.one;
            text.offsetMin = new Vector2(76, 10);
            text.offsetMax = new Vector2(-14, -8);
            return view;
        }

        internal void Localize(LanguageType language)
        {
            _language = language;
            Refresh();
        }

        internal bool RequestedThisFinish { get; private set; }

        internal void NewFinish()
        {
            if (_active == this) return;
            RequestedThisFinish = false;
            _claimed = false;
            _status = null;
            Refresh();
        }

        private string T(string ru, string en, string tr) =>
            _language == LanguageType.Russian ? ru : _language == LanguageType.Turkish ? tr : en;

        internal void Refresh()
        {
            _blocked = _active;
            _remaining = _shop?.ShopAdSeconds ?? 0;
            bool allowed = _remaining == 0 && _canClaim();
            _button.interactable = !_active && !_claimed && allowed && _status == null;
            string offer = _offer();
            _label.text = _active == this ? T("Загрузка…", "Loading…", "Yükleniyor…") :
                _claimed ? T("Получено!", "Claimed!", "Alındı!") :
                _status == "error" ? T("Нет рекламы", "Ad unavailable", "Reklam yok") :
                _status == "cancel" ? T("Без награды", "No reward", "Ödül yok") :
                _remaining > 0 ? $"{_remaining / 60}:{_remaining % 60:00}" :
                !allowed ? (_coins ? T("Кошелёк полон", "Wallet full", "Cüzdan dolu") : offer) :
                T("За рекламу", "Watch ad", "Reklam izle") + "\n<color=#FFED65>" + offer + "</color>";
        }

        private void Request()
        {
            if (!Available || _active || _claimed || _status != null || _shop?.ShopAdSeconds > 0 || !_canClaim()) return;
            if (_finish) RequestedThisFinish = true;
            _active = this;
            Refresh();
#if UNITY_WEBGL && !UNITY_EDITOR
            RunAwayShowVideo(name switch
            {
                "Finish video" => "finish",
                "Shop video" => "shop",
                "Rental video" => "rental",
                "Gold boost" => "doubleGold",
                "Skip stage" => "skip",
                _ => "other"
            });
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
                if (!view._grant()) view._status = "error";
                return;
            }
            _active = null;
            bool granted = view._claimed && view._status != "error";
            view._claimed = granted;
            view._status = granted ? "reward" : view._status ?? result;
            view._until = Time.unscaledTime + 2;
            view.Refresh();
            if (granted) view._afterClose?.Invoke();
        }

        private void Update()
        {
            if (_shop != null && Time.unscaledTime >= _nextCheck)
            {
                _nextCheck = Time.unscaledTime + .5f;
                if (_remaining != _shop.ShopAdSeconds) Refresh();
            }
            if (_blocked && !_active) Refresh();
            if (_status == null || Time.unscaledTime < _until || _active == this) return;
            _status = null;
            if (!_finish) _claimed = false;
            Refresh();
        }
    }

    internal sealed class PlayBadge : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            for (int i = 0; i < 2; i++)
            {
                var p = new Vector2(3, i == 0 ? -4 : 1);
                var c = i == 0 ? new Color32(30, 12, 75, 255) : new Color32(255, 226, 59, 255);
                mesh.AddVert(p + new Vector2(-20, 24), c, Vector2.zero);
                mesh.AddVert(p + new Vector2(21, 0), c, Vector2.zero);
                mesh.AddVert(p + new Vector2(-20, -24), c, Vector2.zero);
                mesh.AddTriangle(i * 3, i * 3 + 1, i * 3 + 2);
            }
        }
    }
}