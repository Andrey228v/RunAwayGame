using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Assets._Scripts.UI._1MenuWindow
{
    // Keep the button hit area fixed, including during touch release near an edge.
    public sealed class HudPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private Button _button;
        private Transform _icon;
        private Vector3 _rest;
        private int? _pointer;
        private float _release, _pressedAt, _releaseScale;
        private bool _shop;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _shop = GetComponentInChildren<ShopHighlights>(true) != null;
            _icon = transform.Find("Icon");
            if (_icon) _rest = _icon.localScale;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!_icon || _pointer.HasValue || !_button.IsInteractable() ||
                e.button != PointerEventData.InputButton.Left) return;
            _pointer = e.pointerId;
            _pressedAt = Time.unscaledTime;
            _icon.localScale = _rest * .84f;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (_pointer != e.pointerId) return;
            _pointer = null;
            _releaseScale = _icon.localScale.x / _rest.x;
            _release = .19f;
        }

        private void Update()
        {
            if (_pointer.HasValue)
            {
                if (_shop)
                {
                    float elapsed = Time.unscaledTime - _pressedAt;
                    _icon.localScale = _rest * (.95f - .11f * Mathf.Exp(-10f * elapsed) * Mathf.Cos(37f * elapsed));
                }
                return;
            }
            if (_release <= 0) return;
            _release = Mathf.Max(0, _release - Time.unscaledDeltaTime);
            float t = _release / .19f;
            _icon.localScale = _rest * (1f + t * t * (3f - 4f * t) * (1f - _releaseScale));
        }

        private void OnDisable() => ResetPress();

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) ResetPress();
        }

        private void ResetPress()
        {
            _pointer = null;
            _release = 0;
            if (_icon) _icon.localScale = _rest;
        }
    }
}
