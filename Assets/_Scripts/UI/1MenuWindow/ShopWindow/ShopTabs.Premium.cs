using System;
using Assets._Scripts.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets._Scripts.GameControllers.GameShop.Views
{
    public sealed partial class ShopTabs
    {
        private static readonly Color32 Gold = new(255, 190, 43, 255);
        private static readonly Color32 Violet = new(140, 80, 222, 255);
        private static readonly Color32 Plum = new(48, 19, 84, 255);
        private static readonly Color32 Night = new(20, 13, 49, 255);
        private static readonly Color32[] Accents = { new(36, 228, 255, 255), Gold, new(223, 101, 255, 255) };
        internal static readonly string[] Names = { "Neon Dash", "Solar Knight", "Cosmic Rift" };
        internal static readonly string[] ProductIds = { "neon_dash", "solar_knight", "cosmic_rift" };
        private static readonly string[] Russian = { "Неоновый рывок", "Солнечный рыцарь", "Космический разлом" };
        private static readonly string[] Turkish = { "Neon Atılım", "Güneş Şövalyesi", "Kozmik Yarık" };
        internal static string KitName(int i, int language) => (language == 0 ? Russian : language == 2 ? Turkish : Names)[i];
        private readonly TMP_Text[] _prices = new TMP_Text[3];
        private TMP_Text _message, _buyLabel;
        private Button _checkout;
        private RewardedVideoButton _rental;
        private int _lastRentSeconds;

        private string RentalCaption()
        {
            int left = _shop.RentSeconds;
            if (left > 0) return KitName(_shop.Rental, Lang) + $" · {left / 60}:{left % 60:00}";
            return T("Аренда на 5 минут", "Rent for 5 min", "5 dk kirala");
        }
        private int _offer;
        private RectTransform _premium, _popup, _premiumEntry, _goldEntry;
        private TMP_Text _premiumName, _goldName;
        private Texture2D _artwork;
        private int _builtLanguage;

        private static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Place(rect, x, y, w, h);
            return rect;
        }

        private static RectTransform Plate(Transform parent, string name, float x, float y, float w, float h,
            Color32 high, Color32 low, Color32 rim, Action click = null, float radius = 30)
        {
            var rect = Box(parent, name, x, y, w, h);
            var plate = rect.gameObject.AddComponent<ShopPlate>();
            plate.Style(high, low, rim, radius);
            plate.raycastTarget = click != null;
            if (click != null)
            {
                var button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = plate;
                button.onClick.AddListener(() => click());
            }
            return rect;
        }

        private TMP_Text Label(RectTransform parent, string value, float x, float y, float w, float h, float size)
        {
            var label = Instantiate(_title, parent, false);
            label.name = "Label";
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            Place(rect, x, y, w, h);
            label.raycastTarget = false;
            label.margin = Vector4.zero;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 20;
            label.fontSizeMax = size;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.richText = true;
            label.text = value;
            label.gameObject.SetActive(true);
            return label;
        }

        private string PremiumText => T("Премиум", "Premium", "Premium");
        private string GoldText => T("За золото", "Gold", "Altın");
        private string RestoreText => T("Восстановить покупки", "Restore purchases", "Satın alımları geri yükle");
        private string Price(int slot)
        {
            var store = _shop.Premium;
            if (store.Owns(slot)) return T("Куплено", "Owned", "Satın alındı");
            if (store.Busy) return "…";
            return string.IsNullOrEmpty(store.Price(slot)) ? T("Нет цены", "No price", "Fiyat yok") : store.Price(slot);
        }

        public void OpenOffer(int slot)
        {
            GameMVP.RunMetrics.Shop("gallerySelect", ProductIds[slot]);
            OpenPremium();
            if (_premium && _premium.gameObject.activeSelf) ShowDetails(slot);
        }

        private void Checkout()
        {
            var store = _shop.Premium;
            if (store.Busy) return;
            if (store.Owns(_offer))
            {
                _shop.Wear(_offer, !_shop.Wearing(_offer));
                _close.onClick.Invoke();
            }
            else store.Request(string.IsNullOrEmpty(store.Price(_offer)) ? -1 : _offer);
        }

        private TMP_Text _premiumStatus;
        private TMP_Text _rotationHint;
        private static readonly Color32 Slate = new(70, 76, 116, 255);
        private static readonly Color32 Lilac = new(161, 167, 224, 255);
        private string Unavailable => T("Покупки недоступны", "Purchases unavailable", "Satın alma kapalı");
        private string Permanent => T("Покупка навсегда", "Yours forever", "Kalıcı satın alma");

        // SDK images may be cross-origin SVGs. Position them over the Unity price labels
        // without reading back pixels, downloading textures or intercepting input.
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void RunAwayCurrency(int index, int slot, float x, float y, float w, float h);
        private readonly Rect[] _iconRects = new Rect[4];
        private readonly int[] _iconSlots = { -1, -1, -1, -1 };

        private void LateUpdate()
        {
            if (!_premium || !_premium.gameObject.activeInHierarchy) return;
            for (int i = 0; i < 3; i++)
                AlignIcon(i, _popup ? -1 : i, _prices[i]);
            AlignIcon(3, _popup ? _offer : -1, _buyLabel);
        }

        private void AlignIcon(int index, int slot, TMP_Text label)
        {
            Rect rect = default;
            var store = _shop?.Premium;
            if (slot < 0 || store == null || !label || store.Busy || store.Owns(slot) || string.IsNullOrEmpty(store.Price(slot)))
                slot = -1;
            else
            {
                var t = label.rectTransform;
                var canvas = label.canvas.rootCanvas;
                var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                float left = t.rect.xMin + 4;
                var a = RectTransformUtility.WorldToScreenPoint(cam, t.TransformPoint(new Vector3(left, -27)));
                var b = RectTransformUtility.WorldToScreenPoint(cam, t.TransformPoint(new Vector3(left + 54, 27)));
                rect = new Rect(a.x / Screen.width, 1 - b.y / Screen.height,
                    (b.x - a.x) / Screen.width, (b.y - a.y) / Screen.height);
            }
            if (_iconSlots[index] == slot && _iconRects[index] == rect) return;
            _iconSlots[index] = slot;
            _iconRects[index] = rect;
            RunAwayCurrency(index, slot, rect.x, rect.y, rect.width, rect.height);
        }
#endif
        private void HidePrices()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            for (int i = 0; i < 4; i++) AlignIcon(i, -1, null);
#endif
        }

        private void SetPrice(TMP_Text label, int slot, string caption)
        {
            var store = _shop.Premium;
            bool priced = !store.Busy && !store.Owns(slot) && !string.IsNullOrEmpty(store.Price(slot));
            label.margin = priced ? new Vector4(64, 0, 0, 0) : Vector4.zero;
            label.richText = false;
            label.text = caption;
        }

        private void RefreshPremium()
        {
            if (!_premium || !_premium.gameObject.activeSelf) return;
            var store = _shop.Premium;
            int count = 0, missing = 0;
            for (int i = 0; i < 3; i++)
            {
                bool ownedSlot = store.Owns(i);
                bool hasPrice = !string.IsNullOrEmpty(store.Price(i));
                if (ownedSlot) count++;
                else if (!hasPrice) missing++;
                if (!_prices[i]) continue;
                SetPrice(_prices[i], i, Price(i) + "  ›");
                var plate = _prices[i].transform.parent.GetComponent<ShopPlate>();
                if (!ownedSlot && (!hasPrice || !store.SalesEnabled || store.Busy))
                    plate.Style(Slate, Night, Lilac, 30);
                else plate.Style(new Color32(181, 249, 15, 255), new Color32(39, 163, 5, 255), new Color32(126, 223, 22, 255), 30);
            }
            _premiumStatus.text = store.Busy ? T("Проверяем…", "Checking…", "Kontrol ediliyor…")
                : count == 3 ? T("Все наборы куплены", "All bundles owned", "Tüm setler alındı")
                : !store.SalesEnabled || missing == 3 - count ? Unavailable
                : missing > 0 ? T("Не все наборы доступны", "Limited availability", "Bazı setler kapalı") : Permanent;
            if (!_popup || !_message) return;
            bool owned = store.Owns(_offer);
            bool priced = !string.IsNullOrEmpty(store.Price(_offer));
            bool closed = !store.SalesEnabled && !owned && priced;
            if (_offer >= 0)
            {
                _checkout.interactable = !store.Busy && !closed;
                SetPrice(_buyLabel, _offer, store.Busy ? "…" : owned ? (_shop.Wearing(_offer)
                    ? T("Снять", "Remove", "Çıkar") : T("Надеть", "Equip", "Kuşan"))
                    : closed ? Price(_offer)
                    : priced ? T("Купить · ", "Buy · ", "Satın al · ") + Price(_offer)
                    : T("Обновить цены", "Retry prices", "Fiyatları yenile"));
                _checkout.GetComponent<ShopPlate>().Style(closed ? Slate : Gold,
                    closed ? Night : new Color32(235, 89, 11, 255), closed ? Lilac : Gold, 30);
            }
            bool unavailable = !owned && (!priced || !store.SalesEnabled);
            if (_rental)
            {
                bool show = !owned && !store.Busy && store.Status != "cancel";
                _rental.gameObject.SetActive(show);
                _rental.Refresh();
                _message.gameObject.SetActive(!show || unavailable);
                if (_rotationHint) _rotationHint.gameObject.SetActive(!(show && unavailable));
                Place(_message.rectTransform, 0, show && unavailable ? -135 : -189, 877, show && unavailable ? 54 : 112);
                Place((RectTransform)_rental.transform, 0, unavailable ? -211 : -193, 640, unavailable ? 86 : 96);
            }
            _message.text = store.Status switch
            {
                "waiting" => T("Ожидаем ответ Яндекса…", "Waiting for Yandex…", "Yandex bekleniyor…"),
                "error" when _offer < 0 => T("Не удалось проверить покупки. Повторите позже.", "Could not verify purchases. Try again later.", "Satın alımlar doğrulanamadı. Tekrar deneyin."),
                "offline" => T("Покупки доступны в Яндекс Играх", "Available on Yandex Games", "Yandex Games üzerinde kullanılabilir"),
                _ when _offer < 0 => T("Найдено комплектов: ", "Bundles found: ", "Bulunan setler: ") + count + " / 3",
                _ when owned => T("Комплект куплен навсегда", "You own this bundle", "Bu set senin"),
                _ when closed => Unavailable,
                "error" => T("Не удалось проверить покупки", "Could not verify purchases", "Satın alımlar doğrulanamadı"),
                _ when !priced => T("Цена временно недоступна", "Price unavailable", "Fiyat şu an yok"),
                "cancel" => T("Покупка не завершена", "Purchase not completed", "Satın alma tamamlanmadı"),
                _ => Permanent
            };
        }

        private void ArrangeEntry(bool narrow)
        {
            if (!_premiumEntry)
            {
                _title.gameObject.SetActive(false);
                _goldEntry = Plate(_header, "Gold tab", 0, 0, 192, 106, new Color32(45, 114, 75, 255),
                    new Color32(18, 68, 61, 255), new Color32(167, 255, 82, 255));
                _goldName = Label(_goldEntry, "", 0, 0, 170, 80, 37);
                _premiumEntry = Plate(_header, "Premium tab", 0, 0, 233, 106,
                    new Color32(175, 71, 255, 255), new Color32(76, 20, 173, 255), Gold, OpenPremium);
                _premiumName = Label(_premiumEntry, "", 0, 0, 211, 80, 40);
            }
            _goldEntry.gameObject.SetActive(!narrow);
            _header.Find("Basket").gameObject.SetActive(!narrow);
            Place(_goldEntry, _video ? -492 : -364, 0, _video ? 192 : 300, 106);
            Place(_premiumEntry, narrow ? -373 : _video ? -270 : 0, 0, narrow || _video ? 233 : 368, 106);
            if (_video && narrow) Place((RectTransform)_video.transform, -595, 0, 303, 108);
        }

        private void OpenPremium()
        {
            if (_pending >= 0 || _shop == null) return;
            GameMVP.RunMetrics.Shop("shopTab", "premium");
            if (!_premium || _builtLanguage != Lang) BuildPremium();
            _content.gameObject.SetActive(false);
            _premium.gameObject.SetActive(true);
            RefreshPremium();
        }

        private void ShowGold()
        {
            HidePrices();
            CloseDetails();
            if (_premium) _premium.gameObject.SetActive(false);
            _content.gameObject.SetActive(true);
            Refresh();
        }

        private void CloseDetails()
        {
            if (!_popup) return;
            _popup.gameObject.SetActive(false);
            Destroy(_popup.gameObject);
            _popup = null;
            _rental = null;
        }

        private void BuildPremium()
        {
            HidePrices();
            CloseDetails();
            if (_premium)
            {
                _premium.gameObject.SetActive(false);
                Destroy(_premium.gameObject);
            }
            _builtLanguage = Lang;
            _artwork ??= Resources.Load<Texture2D>("RunShop/PremiumArt");
            bool narrow = _portrait == true;
            float w = narrow ? 1020 : 1460, h = narrow ? 1540 : 910;
            _premium = Plate(transform, "Premium", 0, 0, w, h, Plum, Night, Gold, radius: 49);
            float top = h / 2 - 76;
            var header = Plate(_premium, "Header", 0, top, w - 12, 144,
                new Color32(183, 57, 245, 255), new Color32(78, 20, 162, 255), Violet, radius: 40);
            var bag = Box(header, "Shop bag", -w / 2 + 88, 0, 119, 119).gameObject.AddComponent<Image>();
            bag.sprite = _header.Find("Basket").GetComponent<Image>().sprite;
            bag.preserveAspect = true;
            bag.raycastTarget = false;
            if (!narrow) Label(header, T("Магазин", "Shop", "Mağaza"), -390, 0, 365, 102, 73);
            var gold = Plate(header, "Gold", narrow ? -198 : 0, 0, narrow ? 285 : 340, 108,
                new Color32(66, 75, 143, 255), Night, Violet, ShowGold);
            Label(gold, GoldText, 0, 0, narrow ? 255 : 310, 80, 49);
            var active = Plate(header, "Premium selected", narrow ? 145 : 374, 0, narrow ? 355 : 375, 108,
                new Color32(255, 231, 82, 255), new Color32(239, 124, 9, 255), Gold);
            Box(active, "Crown", -105, 0, 98, 60).gameObject.AddComponent<PremiumBadge>().SetArt(_artwork, true);
            Label(active, PremiumText, 51, 0, 225, 80, 49);
            var close = Box(header, "Close", w / 2 - 82, 0, 104, 104);
            var icon = close.gameObject.AddComponent<Image>();
            icon.sprite = _close.image.sprite;
            var exit = close.gameObject.AddComponent<Button>();
            exit.targetGraphic = icon;
            exit.onClick.AddListener(() => _close.onClick.Invoke());

            for (int i = 0; i < 3; i++) BuildOffer(i, narrow);
            float bottom = -h / 2 + 77;
            Box(_premium, "Shield", -w * .441f, bottom, 76, 80).gameObject.AddComponent<PremiumBadge>().SetArt(_artwork, false);
            _premiumStatus = Label(_premium, Permanent,
                -w * .215f, bottom, w * .35f, 85, 44);
            var restore = Plate(_premium, "Restore", w * .225f, bottom, w * .49f, 100,
                new Color32(37, 183, 255, 255), new Color32(20, 72, 196, 255),
                new Color32(91, 207, 255, 255), () => ShowDetails(-1));
            Label(restore, RestoreText, 0, 0, w * .49f - 42, 75, 44);
        }

        // Atlas coordinates are in pixels of the approved 1672 x 941 concept.
        // Only the three illustrations are sampled. All captions and controls are live UI.
        private void Portrait(RectTransform parent, int slot, float x, float y, float width)
        {
            var art = Box(parent, "Illustration", x, y, width, width * 392 / 416).gameObject.AddComponent<RawImage>();
            art.texture = _artwork;
            art.uvRect = new Rect((170 + slot * 454) / 1672f, 319 / 941f, 416 / 1672f, 392 / 941f);
            art.raycastTarget = false;
        }

        private string Contents(int i) => i switch
        {
            0 => T("След и прыжок", "Trail and jump", "İz ve zıplama"),
            1 => T("Скин, крылья и аура", "Skin, wings and aura", "Kostüm, kanatlar ve aura"),
            _ => T("Все 6 предметов", "All 6 items", "6 parçalık tam set")
        };

        private void BuildOffer(int i, bool narrow)
        {
            var card = Plate(_premium, Names[i], narrow ? 0 : (i - 1) * 474, narrow ? 397 - i * 403 : -3,
                narrow ? 954 : 460, narrow ? 385 : 602, Plum, Night, Accents[i], () => ShowDetails(i), 36);
            float x = narrow ? 172 : 0, width = narrow ? 530 : 424;
            Label(card, KitName(i, Lang), x, narrow ? 112 : 251, width, 78, narrow ? 60 : 56);
            Portrait(card, i, narrow ? -278 : 0, narrow ? 0 : 36, narrow ? 342 : 365);
            Label(card, Contents(i), x, narrow ? 15 : -163, width, 61, narrow ? 43 : 37);
            var price = Plate(card, "Preview price", x, narrow ? -101 : -234, width - 12, 99,
                new Color32(181, 249, 15, 255), new Color32(39, 163, 5, 255), new Color32(126, 223, 22, 255));
            _prices[i] = Label(price, Price(i) + "  ›", 0, 0, width - 48, 80, 51);
        }

        private void ShowDetails(int slot)
        {
            if (_popup) return;
            if (slot >= 0) GameMVP.RunMetrics.Shop("bundleView", ProductIds[slot]);
            _offer = slot;
            bool restore = slot < 0;
            _popup = Box(_premium, "Preview", 0, 0, _premium.sizeDelta.x, _premium.sizeDelta.y);
            var shade = _popup.gameObject.AddComponent<Image>();
            shade.color = new Color32(7, 3, 25, 211);
            var dialog = Plate(_popup, "Details", 0, 0, 950, restore ? 495 : 828, Plum, Night,
                restore ? Gold : Accents[slot], radius: 42);
            Label(dialog, restore ? RestoreText : KitName(slot, Lang), 0, restore ? 155 : 324, 880, 104, 68);
            if (!restore)
            {
                var stage = Box(dialog, "Fitting room", -226, 60, 392, 392);
                stage.gameObject.AddComponent<RawImage>();
                stage.gameObject.AddComponent<PremiumFittingRoom>().Open(slot);
                _rotationHint = Label(dialog, T("Вращайте модель", "Drag to rotate", "Döndürmek için sürükle"), 211, -119, 436, 56, 35);
                _rotationHint.color = Accents[slot];
                var items = slot switch
                {
                    0 => T("Неоновый след\nВспышка при прыжке", "Neon trail\nDiamond jump burst", "Neon iz\nZıplama parıltısı"),
                    1 => T("Броня рыцаря\nСолнечные крылья\nАура затмения", "Knight armor\nSolar wings\nEclipse aura", "Şövalye zırhı\nGüneş kanatları\nTutulma aurası"),
                    _ => T("Скин и крылья\nСлед и аура\nПрыжок и возврат", "Skin and wings\nTrail and aura\nJump and respawn", "Kostüm ve kanatlar\nİz ve aura\nZıplama ve dönüş")
                };
                Label(dialog, items, 205, 117, 478, 222, 45);
                var buy = Plate(dialog, "Checkout", 212, -46, 436, 100, Gold, new Color32(235, 89, 11, 255), Gold, Checkout);
                _checkout = buy.GetComponent<Button>();
                _buyLabel = Label(buy, "", 0, 0, 400, 76, 49);
            }
            _message = Label(dialog, "", 0, restore ? 19 : -189, 877, 112, 40);
            if (!restore && RewardedVideoButton.Available)
            {
                _rental = RewardedVideoButton.Offer(dialog, _title, "Rental video",
                    () => _shop.RentSeconds == 0 && !_shop.Premium.Owns(slot),
                    () => { _shop.Rent(slot); if (_shop.Rental != slot) return false;
                        GameMVP.RunMetrics.Shop("bundleRent", ProductIds[slot]);
                        return true; },
                    RentalCaption, () => _close.onClick.Invoke());
                Place((RectTransform)_rental.transform, 0, -193, 640, 96);
                _rental.Localize(_language.CurrentLanguage);
            }
            if (restore) _shop.Premium.Request(-1);
            RefreshPremium();
            if (!restore)
            {
                var fit = Plate(dialog, "Try on", 212, -320, 448, 117,
                    new Color32(172, 245, 23, 255), new Color32(44, 153, 5, 255), new Color32(136, 221, 12, 255),
                    () => { GameMVP.RunMetrics.Shop("bundleTry", ProductIds[slot]); _shop.PreviewKit(slot); _close.onClick.Invoke(); });
                Label(fit, T("Примерить · 30 с", "Try on · 30 s", "Dene · 30 sn"), 0, 0, 405, 86, 47);
            }
            var back = Plate(dialog, "Back", restore ? 0 : -231, restore ? -147 : -320, restore ? 510 : 394, 117,
                new Color32(42, 169, 255, 255), new Color32(37, 68, 205, 255), Violet, CloseDetails);
            Label(back, T("Назад", "Back", "Geri"), 0, 0, 350, 84, 54);
        }
    }
}