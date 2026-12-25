using Assets._Scripts.GameControllers.GameShop;
using Assets._Scripts.GameControllers.GameShop.Views;
using Assets._Scripts.GameMVP.Language;
using Assets._Scripts.ObjectsScripts.UI.GamePanel;
using TMPro;
using UnityEngine;

namespace Assets._Scripts.UI._1MenuWindow
{
    internal sealed class RunOffers : MonoBehaviour
    {
        private GamePanelModel _run;
        private ShopController _shop;
        private LanguageModel _language;
        private RewardedVideoButton _boost, _skip;
        private TMP_Text _timer;
        private RectTransform _badge;
        private int _gold = -1, _rent = -1;
        private LanguageType _lang;

        internal void Bind(GamePanelModel run, ShopController shop, LanguageModel language, TMP_Text style)
        {
            _run = run;
            _language = language;
            _shop = shop;
            var parent = (RectTransform)transform;
            _boost = RewardedVideoButton.Offer(parent, style, "Gold boost", () => run.GoldSeconds == 0,
                () => { run.DoubleGold(); return true; },
                () => T("Золото ×2 · 5 мин", "Gold ×2 · 5 min", "Altın ×2 · 5 dk"));
            _skip = RewardedVideoButton.Offer(parent, style, "Skip stage", () => run.CanSkip,
                () => run.Skip?.Invoke() == true,
                () => T("Пропустить этап", "Skip stage", "Etap atla"));
            Place((RectTransform)_boost.transform, 122);
            Place((RectTransform)_skip.transform, 122);
            _badge = new GameObject("Bonus timers", typeof(RectTransform), typeof(ShopPlate)).GetComponent<RectTransform>();
            _badge.SetParent(parent, false);
            var plate = _badge.GetComponent<ShopPlate>();
            plate.Style(new Color32(64, 46, 130, 255), new Color32(22, 18, 54, 255), new Color32(117, 81, 202, 255), 20);
            plate.raycastTarget = false;
            _timer = Instantiate(style, _badge, false);
            var rect = _timer.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(12, 7);
            rect.offsetMax = new Vector2(-12, -6);
            _timer.name = "Active bonuses";
            _timer.raycastTarget = false;
            _timer.alignment = TextAlignmentOptions.Center;
            _timer.fontSizeMax = 36;
            _timer.fontSizeMin = 18;
            _timer.enableAutoSizing = true;
            _timer.textWrappingMode = TextWrappingModes.NoWrap;
            _timer.color = new Color32(255, 242, 98, 255);
            Render(true);
        }

        private static void Place(RectTransform rect, float y)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.sizeDelta = new Vector2(347, 108);
            rect.anchoredPosition = new Vector2(-24, -y);
        }

        private string T(string ru, string en, string tr) =>
            _lang == LanguageType.Russian ? ru : _lang == LanguageType.Turkish ? tr : en;

        private static string TimeLeft(int seconds) => $"{seconds / 60}:{seconds % 60:00}";
        private void Update() => Render(false);

        private void Render(bool force)
        {
            if (_run == null) return;
            int gold = _run.GoldSeconds, rent = _shop.RentSeconds;
            bool skip = _run.CanSkip;
            bool boost = !skip && _run.Reached <= 1 && gold == 0;
            if (!force && gold == _gold && rent == _rent && _lang == _language.CurrentLanguage &&
                skip == _skip.gameObject.activeSelf && boost == _boost.gameObject.activeSelf) return;
            _gold = gold;
            _rent = rent;
            _lang = _language.CurrentLanguage;
            _skip.gameObject.SetActive(skip);
            _boost.gameObject.SetActive(boost);
            _skip.Localize(_lang);
            _boost.Localize(_lang);
            _badge.gameObject.SetActive(gold + rent > 0);
            Place(_badge, skip || boost ? 240 : 122);
            _badge.sizeDelta = new Vector2(347, gold > 0 && rent > 0 ? 108 : 68);
            _timer.text = (gold > 0 ? T("Золото", "Gold", "Altın") + " ×2 · " + TimeLeft(gold) : "") +
                (gold > 0 && rent > 0 ? "\n" : "") +
                (rent > 0 ? ShopTabs.KitName(_shop.Rental, (int)_lang) + " · " + TimeLeft(rent) : "");
        }
    }
}