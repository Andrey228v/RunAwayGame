using Assets._Scripts.GameMVP.Language;
using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.UI._1MenuWindow;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Assets._Scripts.UI;

namespace Assets._Scripts.GameControllers.GameShop.Views
{
    public sealed partial class ShopTabs : MonoBehaviour, IWalletView
    {
        [Serializable]
        private class Card
        {
            public RectTransform Panel;
            public Image Preview;
            public TMP_Text Name, Status, Caption;
            public Button Action;
            public Image Coin;

            public void Arrange(bool portrait, int slot)
            {
                if (portrait)
                {
                    Place(Panel, 0, 258 - slot * 404, 958, 384);
                    Place(Preview.rectTransform, -266, 0, 374, 318);
                    Place(Name.rectTransform, 174, 106, 530, 80);
                    Place(Status.rectTransform, 174, 5, 490, 73);
                    Place((RectTransform)Action.transform, 174, -105, 478, 116);
                }
                else
                {
                    Place(Panel, (slot - 1) * 470, -136, 452, 568);
                    Place(Preview.rectTransform, 0, 60, 328, 266);
                    Place(Name.rectTransform, 0, 226, 406, 74);
                    Place(Status.rectTransform, 0, -117, 392, 64);
                    Place((RectTransform)Action.transform, 0, -207, 380, 100);
                }
            }
        }

        [SerializeField] private CanvasGroup _content;
        [SerializeField] private RectTransform _header;
        [SerializeField] private TMP_Text _title, _balance;
        [SerializeField] private Button _close;
        [SerializeField] private Button[] _tabs;
        [SerializeField] private Card[] _cards;
        [SerializeField] private Sprite[] _art;
        [SerializeField] private Sprite _buy, _equip, _disabled, _activeTab, _idleTab;
        [SerializeField] private GameObject _confirmation;
        [SerializeField] private TMP_Text _question, _detail;
        [SerializeField] private Button _accept, _cancel;
        private ShopController _shop;
        private WalletController _wallet;
        private LanguageModel _language;
        private int _category, _coins;
        private int _pending = -1;
        private bool? _portrait;
        private int Lang => (int)_language.CurrentLanguage;
        private string T(string ru, string en, string tr) => Lang == 0 ? ru : Lang == 2 ? tr : en;

        private RewardedVideoButton _video;

        public void Bind(ShopController shop, WalletController wallet, LanguageModel language, IGameLoopService profile)
        {
            _shop = shop;
            _language = language;
            _wallet = wallet;
            if (RewardedVideoButton.Available && !_video)
            {
                _video = RewardedVideoButton.Create(_header, _cards[0].Caption, wallet, profile, false);
                _portrait = null;
            }
            _wallet.AddView(this);
            _shop.Changed += Refresh;
            _shop.Premium.Bind();
            _language.OnLanguageChanged += Localize;
            Refresh();
        }

        public void Unbind()
        {
            _shop.Changed -= Refresh;
            _shop.Premium.Unbind();
            _wallet.RemoveView(this);
            _language.OnLanguageChanged -= Localize;
        }

        private void Awake()
        {
            for (int i = 0; i < _tabs.Length; i++)
            {
                int slot = i;
                _tabs[i].onClick.AddListener(() => SelectTab(slot));
            }
            for (int i = 0; i < _cards.Length; i++)
            {
                int slot = i;
                _cards[i].Action.onClick.AddListener(() => Choose(slot));
            }
            _accept.onClick.AddListener(Confirm);
            _cancel.onClick.AddListener(Dismiss);
        }

        private void OnEnable()
        {
            GameMVP.RunMetrics.Shop("shopOpen", "store");
            Arrange();
            Refresh();
        }

        private void OnDisable()
        {
            Dismiss();
            if (_premium && _premium.gameObject.activeSelf) ShowGold();
        }

        private void Update()
        {
            Arrange();
            if (_rental && _lastRentSeconds != _shop.RentSeconds)
            {
                _lastRentSeconds = _shop.RentSeconds;
                _rental.Refresh();
            }
            if (Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
            if (_popup) CloseDetails();
            else if (_premium && _premium.gameObject.activeSelf) ShowGold();
            else if (_pending >= 0) Dismiss();
            else _close.onClick.Invoke();
        }

        private void Localize(LanguageType _) => Refresh();
        public void SetCoinsCountText(int actual, int delta)
        {
            _coins = actual;
            Refresh();
        }

        public void SetGobeletsCountText(int actual, int delta) { }

        private void SelectTab(int slot)
        {
            if (_pending >= 0) return;
            _category = slot;
            GameMVP.RunMetrics.Shop("shopTab", ((Category)slot).ToString());
            Refresh();
        }

        private void Choose(int slot)
        {
            if (_pending >= 0) return;
            int index = _category * 3 + slot;
            var item = ShopController.Items[index];
            GameMVP.RunMetrics.Shop("itemSelect", item.Id, item.Price);
            if (_shop.Owns(item))
            {
                _shop.Toggle(item);
                return;
            }
            if (_coins < item.Price) return;
            _pending = index;
            _confirmation.SetActive(true);
            _content.interactable = false;
            _content.blocksRaycasts = false;
            _cancel.Select();
            Refresh();
        }

        private void Confirm()
        {
            if (_pending < 0) return;
            var item = ShopController.Items[_pending];
            Dismiss();
            if (_shop.Buy(item)) GameMVP.RunMetrics.Shop("goldPurchase", item.Id, item.Price);
            Refresh();
        }

        private void Dismiss()
        {
            _pending = -1;
            _confirmation.SetActive(false);
            _content.interactable = true;
            _content.blocksRaycasts = true;
        }

        private void Refresh()
        {
            if (_shop == null || !isActiveAndEnabled) return;
            if (_premiumName)
            {
                _premiumName.text = PremiumText;
                _goldName.text = GoldText;
            }
            if (_premium && _premium.gameObject.activeSelf && _builtLanguage != Lang) BuildPremium();
            RefreshPremium();
            _balance.text = _coins.ToString();
            _video?.Localize(_language.CurrentLanguage);
            _tabs[0].GetComponentInChildren<TMP_Text>().text = T("Персонажи", "Characters", "Karakterler");
            _tabs[1].GetComponentInChildren<TMP_Text>().text = T("Крылья", "Wings", "Kanatlar");
            _tabs[2].GetComponentInChildren<TMP_Text>().text = T("Следы", "Trails", "İzler");
            _tabs[3].GetComponentInChildren<TMP_Text>().text = T("Ауры", "Auras", "Auralar");
            _tabs[4].GetComponentInChildren<TMP_Text>().text = T("Прыжки", "Jumps", "Zıplama");
            _tabs[5].GetComponentInChildren<TMP_Text>().text = T("Возврат", "Respawn", "Dönüş");
            for (int i = 0; i < _tabs.Length; i++)
                _tabs[i].image.sprite = i == _category ? _activeTab : _idleTab;
            for (int i = 0; i < _cards.Length; i++)
            {
                int index = _category * 3 + i;
                var card = _cards[i];
                var item = ShopController.Items[index];
                bool worn = _shop.Equipped(item.Category) == item.Id;
                bool owned = _shop.Owns(item);
                bool enough = _coins >= item.Price;
                card.Preview.sprite = _art[index];
                card.Name.text = item.Name(Lang);
                card.Coin.gameObject.SetActive(!owned);
                card.Status.rectTransform.anchoredPosition = new Vector2(
                    (_portrait == true ? 174 : 0) + (owned ? 0 : 28), _portrait == true ? 5 : -117);
                card.Status.text = !owned ? item.Price.ToString() : worn
                    ? T("Надето", "Equipped", "Kuşanıldı") : T("В коллекции", "Owned", "Sende");
                card.Status.color = owned ? new Color32(206,255,255,255) : new Color32(255,230,92,255);
                card.Action.interactable = owned || enough;
                card.Action.image.sprite = !card.Action.interactable ? _disabled : owned ? _equip : _buy;
                card.Caption.text = worn ? T("Снять","Remove","Çıkar")
                    : owned ? T("Надеть","Equip","Kuşan") : enough ? T("Купить","Buy","Satın al")
                    : T("Не хватает","Need","Eksik") + " " + (item.Price - _coins);
            }
            if (_pending < 0) return;
            var offer = ShopController.Items[_pending];
            _question.text = T("Купить и надеть?", "Buy and equip?", "Satın al ve kuşan?");
            _detail.text = offer.Name(Lang) + "   •   " + offer.Price + T(" золота", " gold", " altın");
            _accept.interactable = _coins >= offer.Price;
            _accept.GetComponentInChildren<TMP_Text>().text = T("Купить","Buy","Satın al");
            _cancel.GetComponentInChildren<TMP_Text>().text = T("Отмена","Cancel","İptal");
        }

        private static void Place(RectTransform r, float x, float y, float w, float h)
        {
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(w, h);
        }

        private void Arrange()
        {
            var safe = UnityEngine.Device.Screen.safeArea;
            bool narrow = safe.width < safe.height;
            if (_portrait == narrow) return;
            _portrait = narrow;
            float width = narrow ? 1020 : 1460;
            float height = narrow ? 1540 : 910;
            Place((RectTransform)transform, 0, 0, width, height);
            Place(_header, 0, height / 2 - 74, width, 148);
            _builtLanguage = -1;
            if (_video)
            {
                var video = (RectTransform)_video.transform;
                video.anchorMin = video.anchorMax = new Vector2(1, .5f);
                Place(video, -660, 0, 414, 116);
            }
            ArrangeEntry(narrow);
            for (int i = 0; i < _tabs.Length; i++)
            {
                float step = (width - 48) / _tabs.Length;
                Place((RectTransform)_tabs[i].transform, (i - (_tabs.Length - 1) * .5f) * step, height / 2 - 218, step - 12, 102);
                var label = _tabs[i].GetComponentInChildren<TMP_Text>().rectTransform;
                label.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, step - 30);
            }
            for (int i = 0; i < _cards.Length; i++)
            {
                _cards[i].Arrange(narrow, i);
            }
            Refresh();
        }
    }
}