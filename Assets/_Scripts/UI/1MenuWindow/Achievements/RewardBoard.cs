using Assets._Scripts.GameControllers.Achievments;
using Assets._Scripts.GameMVP.Language;
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Assets._Scripts.UI._1MenuWindow.Achievements
{
    public sealed class RewardBoard : MonoBehaviour
    {
        [Serializable]
        private class Row
        {
            public Image Panel, Icon, Fill, Currency;
            public TMP_Text Title, Task, Progress, Amount, Action;
            public Button Claim;
            public RectTransform Track, Prize;

            public void Layout(bool tall, int i)
            {
                Place(Panel.rectTransform, 0, tall ? 234 - i * 373 : 86 - i * 209, tall ? 958 : 1380, tall ? 358 : 196);
                Place(Icon.rectTransform, tall ? -350 : -575, tall ? 65 : 0, 164, 164);
                Place(Title.rectTransform, tall ? 98 : -200, tall ? 120 : 56, tall ? 660 : 550, 64);
                Place(Task.rectTransform, tall ? 98 : -200, tall ? 55 : -1, tall ? 660 : 550, 54);
                Place(Track, tall ? 98 : -200, tall ? -10 : -58, tall ? 660 : 550, 48);
                Place(Prize, tall ? -220 : 204, tall ? -100 : 0, 210, 108);
                Place((RectTransform)Claim.transform, tall ? 193 : 484, tall ? -100 : 0, tall ? 464 : 316, 114);
            }
        }

        [SerializeField] private RectTransform _header;
        [SerializeField] private Button _close;
        [SerializeField] private Button[] _tabs;
        [SerializeField] private TMP_Text[] _labels, _dots;
        [SerializeField] private TMP_Text _title, _count, _badge, _float;
        [SerializeField] private Row[] _rows;
        [SerializeField] private Sprite[] _icons;
        [SerializeField] private Sprite _normal, _ready, _done, _claim, _locked, _taken,
            _active, _idle, _coin, _cup, _progress, _full;

        private AchievmentsController _controller;
        private LanguageModel _language;
        public Sprite Icon(int index) => _icons[index];
        private int _page;
        private int _pending;
        private float _pulse;

        public void AnimateBadge()
        {
            if (_pulse <= 0 || !_badge.isActiveAndEnabled) return;
            _pulse = Mathf.Max(0, _pulse - Time.unscaledDeltaTime);
            float t = _pulse / .45f;
            _badge.transform.parent.localScale = Vector3.one * (1 + .24f * t * Mathf.Sin(t * Mathf.PI));
        }
        private bool? _portrait;
        private Coroutine _animation;
        private int Lang => _language.CurrentLanguage switch
        {
            LanguageType.Russian => 0, LanguageType.Turkish => 2, _ => 1
        };
        private string T(string ru, string en, string tr) => Lang == 0 ? ru : Lang == 2 ? tr : en;

        public void Bind(AchievmentsController controller, LanguageModel language)
        {
            _controller = controller;
            _language = language;
            _controller.Changed += Refresh;
            _language.OnLanguageChanged += Localize;
            Refresh();
        }

        public void Unbind()
        {
            _controller.Changed -= Refresh;
            _language.OnLanguageChanged -= Localize;
        }

        private void Awake()
        {
            for (int i = 0; i < _tabs.Length; i++)
            {
                int slot = i;
                _tabs[i].onClick.AddListener(() => Select(slot));
                if (i < _rows.Length) _rows[i].Claim.onClick.AddListener(() => Claim(slot));
            }
        }

        private void OnEnable()
        {
            Layout();
            if (_controller == null) return;
            for (int i = 0; i < AchievmentsController.Goals.Count; i++)
                if (_controller.Data(i).IsRevardEnable) { _page = i / 3; break; }
            Refresh();
        }

        private void OnDisable()
        {
            _float.gameObject.SetActive(false);
            _animation = null;
        }

        private void Update()
        {
            Layout();
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) _close.onClick.Invoke();
        }

        private void Select(int slot)
        {
            _page = slot;
            _float.gameObject.SetActive(false);
            Refresh();
        }

        private void Localize(LanguageType _) => Refresh();

        private void Refresh()
        {
            int complete = 0, ready = 0;
            for (int tab = 0; tab < _tabs.Length; tab++)
            {
                int pending = 0;
                for (int i = 0; i < 3; i++)
                {
                    var data = _controller.Data(tab * 3 + i);
                    if (data.IsUnlock) complete++;
                    if (data.IsRevardEnable) pending++;
                }
                ready += pending;
                _dots[tab].transform.parent.gameObject.SetActive(pending > 0);
                _dots[tab].text = pending.ToString();
            }
            if (ready > _pending) _pulse = .45f;
            _pending = ready;
            _badge.transform.parent.gameObject.SetActive(ready > 0);
            _badge.text = ready.ToString();
            if (!isActiveAndEnabled) return;
            _title.text = T("Достижения", "Achievements", "Başarılar");
            _count.text = complete + " / " + AchievmentsController.Goals.Count;
            _labels[0].text = T("Забег","Run","Koşu");
            _labels[1].text = T("Финиш","Finish","Bitiş");
            _labels[2].text = T("Коллекция","Collection","Koleksiyon");
            _labels[3].text = T("Точки","Flags","Noktalar");
            _labels[4].text = T("Золото","Gold","Altın");
            _labels[5].text = T("Стиль","Style","Tarz");
            for (int i = 0; i < _tabs.Length; i++)
                _tabs[i].image.sprite = i == _page ? _active : _idle;
            for (int i = 0; i < _rows.Length; i++)
            {
                int index = _page * 3 + i;
                var row = _rows[i];
                var goal = AchievmentsController.Goals[index];
                var data = _controller.Data(index);
                bool claimable = data.IsRevardEnable;
                row.Panel.sprite = claimable ? _ready : data.IsUnlock ? _done : _normal;
                row.Icon.sprite = _icons[index];
                row.Title.text = goal.Title(Lang);
                row.Task.text = goal.Task(Lang);
                row.Fill.sprite = data.IsUnlock ? _full : _progress;
                row.Fill.fillAmount = data.Progress;
                row.Progress.text = data.CurrentValue + " / " + data.TargetValue;
                row.Currency.sprite = goal.Coins > 0 ? _coin : _cup;
                row.Amount.text = "+" + (goal.Coins > 0 ? goal.Coins : goal.Cups);
                var extra = row.Prize.GetChild(2);
                extra.gameObject.SetActive(goal.Coins > 0 && goal.Cups > 0);
                if (extra.gameObject.activeSelf)
                    extra.GetComponentInChildren<TMP_Text>().text = "+" + goal.Cups;
                float y = goal.Coins > 0 && goal.Cups > 0 ? 37 : 0;
                row.Currency.rectTransform.anchoredPosition = new Vector2(-60,y);
                row.Amount.rectTransform.anchoredPosition = new Vector2(42,y);
                row.Claim.interactable = claimable;
                row.Claim.image.sprite = claimable ? _claim : data.IsUnlock ? _taken : _locked;
                row.Action.text = claimable ? T("Забрать","Claim","Al") : data.IsUnlock
                    ? T("Получено","Claimed","Alındı") : T("В процессе","In progress","Devam ediyor");
            }
        }

        private void Claim(int slot)
        {
            int index = _page * 3 + slot;
            if (!_controller.Claim(index)) return;
            if (_animation != null) StopCoroutine(_animation);
            _animation = StartCoroutine(FloatPrize(_rows[slot], AchievmentsController.Goals[index]));
        }

        private IEnumerator FloatPrize(Row row, AchievementGoal goal)
        {
            _float.text = (goal.Coins > 0 ? "+" + goal.Coins + T(" монет"," coins"," altın") : "") +
                (goal.Cups > 0 ? " +" + goal.Cups + T(goal.Cups == 1 ? " кубок" : " кубка",goal.Cups == 1 ? " cup" : " cups"," kupa") : "");
            _float.gameObject.SetActive(true);
            var start = row.Panel.rectTransform.anchoredPosition + new Vector2(_portrait == true ? 188 : 420, _portrait == true ? -25 : 52);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime)
            {
                _float.rectTransform.anchoredPosition = start + Vector2.up * (t * 100);
                _float.alpha = Mathf.Clamp01(3 - 3 * t);
                yield return null;
            }
            _float.gameObject.SetActive(false);
            _animation = null;
        }

        private static void Place(RectTransform r, float x, float y, float w, float h)
        {
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(w, h);
        }

        private void Layout()
        {
            var safe = UnityEngine.Device.Screen.safeArea;
            bool tall = safe.width < safe.height;
            if (_portrait == tall) return;
            _portrait = tall;
            float w = tall ? 1020 : 1460, h = tall ? 1540 : 910;
            Place((RectTransform)transform, 0, 0, w, h);
            Place(_header, 0, h/2 - 74, w, 148);
            int columns = tall ? 3 : 6;
            float step = (w - 48) / columns;
            for (int i = 0; i < _tabs.Length; i++)
                Place((RectTransform)_tabs[i].transform, (i % columns - (columns-1)*.5f)*step,
                    h/2 - (tall ? 195 + i / columns * 82 : 210), step-12, tall ? 74 : 102);
            for (int i = 0; i < _rows.Length; i++) _rows[i].Layout(tall,i);
        }
    }
}