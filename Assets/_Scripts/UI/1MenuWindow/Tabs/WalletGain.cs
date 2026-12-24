using TMPro;
using UnityEngine;

namespace Assets._Scripts.UI._1MenuWindow
{
    internal sealed class WalletGain
    {
        private readonly TextMeshProUGUI _label;
        private readonly Transform _plate;
        private readonly Vector3 _rest;
        private int _gain;
        private float _elapsed;

        public WalletGain(TextMeshProUGUI balance, Color color)
        {
            _plate = balance.transform.parent;
            _rest = _plate.localScale;
            _label = Object.Instantiate(balance, _plate);
            _label.name = "Gain";
            _label.raycastTarget = false;
            _label.alignment = TextAlignmentOptions.Center;
            _label.color = color;
            _label.enableAutoSizing = true;
            _label.fontSizeMax = 42;
            _label.fontSizeMin = 18;
            _label.rectTransform.sizeDelta = new Vector2(180, 56);
            _label.gameObject.SetActive(false);
        }

        public void Show(int delta)
        {
            if (delta <= 0)
            {
                Clear();
                return;
            }
            _gain = (_elapsed < .38f ? _gain : 0) + delta;
            _elapsed = 0;
            _label.text = "+" + _gain;
            _label.gameObject.SetActive(true);
        }

        public void Tick()
        {
            if (_gain == 0 || !_plate.gameObject.activeInHierarchy) return;
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed >= .95f)
            {
                Clear();
                return;
            }
            float pulse = Mathf.Clamp01(_elapsed / .3f);
            _plate.localScale = _rest * (1 + .065f * Mathf.Sin(Mathf.PI * pulse));
            _label.rectTransform.anchoredPosition = new Vector2(0, Mathf.Lerp(-99, -68, _elapsed));
            _label.alpha = Mathf.Clamp01((.95f - _elapsed) / .32f);
        }

        private void Clear()
        {
            _gain = 0;
            _plate.localScale = _rest;
            _label.gameObject.SetActive(false);
        }
    }
}
