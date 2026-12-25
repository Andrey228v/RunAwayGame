using Assets.Input;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using VContainer;
using Screen = UnityEngine.Device.Screen;
using Application = UnityEngine.Device.Application;

namespace Assets._Scripts.UI._2GameHUD
{
    public sealed class MobileControlsView : MonoBehaviour, IPointerDownHandler,
        IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler
    {
        [SerializeField] private RectTransform _controls;
        [SerializeField] private RectTransform _stick;
        [SerializeField] private RectTransform _knob;
        [SerializeField] private RectTransform _jump;
        [SerializeField, Range(0f, 0.5f)] private float _deadZone = 0.12f;
        [SerializeField] private float _degreesPerScreen = 180f;

        private MobileInput _input;
        private TouchControlGraphic _padArt, _jumpArt;

        private void Awake()
        {
            _padArt = _stick.GetComponent<TouchControlGraphic>();
            _jumpArt = _jump.GetComponent<TouchControlGraphic>();
        }
        private int? _moveId;
        private int? _lookId, _pinchId;
        private Vector2 _lookPoint, _pinchPoint;
        private int? _jumpId;
        private Rect _safeArea;
        private Vector2 _screen;

        [Inject]
        public void Construct(MobileInput input)
        {
            _input = input;
        }

        private void OnDisable() => Release();

        private void Update()
        {
            // Device callbacks can run before the simulator has installed its screen and platform.
            bool visible = Touchscreen.current != null || Application.isMobilePlatform;
            bool changed = _controls.gameObject.activeSelf != visible;
            if (changed)
            {
                Release();
                _controls.gameObject.SetActive(visible);
            }

            if (!visible) return;
            if (changed || _screen.x != Screen.width || _screen.y != Screen.height || _safeArea != Screen.safeArea)
            {
                if (!changed) Release();
                UpdateLayout();
            }
        }

        private void UpdateLayout()
        {
            if (Screen.width <= 0 || Screen.height <= 0 ||
                Screen.safeArea.width <= 0 || Screen.safeArea.height <= 0) return;
            _screen = new Vector2(Screen.width, Screen.height);
            _safeArea = Screen.safeArea;
            _controls.anchorMin = _safeArea.min / _screen;
            _controls.anchorMax = _safeArea.max / _screen;
            float scale = Mathf.Min(_safeArea.width, _safeArea.height) / 720f / _controls.GetComponentInParent<Canvas>().scaleFactor;
            _stick.localScale = _jump.localScale = Vector3.one * scale;
            _stick.anchoredPosition = new Vector2(157f, 151f) * scale;
            _jump.anchoredPosition = new Vector2(-133f, 139f) * scale;
        }

        public void OnInitializePotentialDrag(PointerEventData data)
        {
            data.useDragThreshold = false;
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (!_controls.gameObject.activeInHierarchy || Time.timeScale <= 0f ||
                data.button != PointerEventData.InputButton.Left || _input == null ||
                !_safeArea.Contains(data.position)) return;

            if (RectTransformUtility.RectangleContainsScreenPoint(_jump, data.position, data.pressEventCamera))
            {
                if (_jumpId.HasValue) return;
                _jumpId = data.pointerId;
                _jumpArt.Pressed = true;
                _input.Jump();
            }
            else if (RectTransformUtility.RectangleContainsScreenPoint(_stick, data.position, data.pressEventCamera))
            {
                if (_moveId.HasValue) return;
                _moveId = data.pointerId;
                MoveStick(data);
            }
            else if (!_lookId.HasValue)
            {
                _lookId = data.pointerId;
                _lookPoint = data.position;
            }
            else if (!_pinchId.HasValue)
            {
                _pinchId = data.pointerId;
                _pinchPoint = data.position;
            }
        }

        public void OnDrag(PointerEventData data)
        {
            if (!_controls.gameObject.activeInHierarchy || Time.timeScale <= 0f) return;
            if (data.pointerId == _moveId)
            {
                MoveStick(data);
            }
            else if (_pinchId.HasValue && (data.pointerId == _lookId || data.pointerId == _pinchId))
            {
                float previous = Vector2.Distance(_lookPoint, _pinchPoint);
                if (data.pointerId == _lookId) _lookPoint = data.position;
                else _pinchPoint = data.position;
                float distance = Vector2.Distance(_lookPoint, _pinchPoint);
                _input.Zoom((previous - distance) * 64f / Mathf.Min(_safeArea.width, _safeArea.height));
            }
            else if (data.pointerId == _lookId)
            {
                // Look owns any free area. Stick and jump keep their own pointer IDs.
                var delta = data.position - _lookPoint;
                _lookPoint = data.position;
                _input.Look(delta * (_degreesPerScreen / _safeArea.width));
            }
        }

        private void MoveStick(PointerEventData data)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _stick, data.position, data.pressEventCamera, out var point)) return;

            float radius = (_stick.rect.width - _knob.rect.width) * 0.5f;
            var direction = Vector2.ClampMagnitude(point / radius, 1f);
            _knob.anchoredPosition = direction * radius;
            _padArt.Direction = direction;
            _input.Move(direction.normalized * Mathf.InverseLerp(_deadZone, 1f, direction.magnitude));
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (data.pointerId == _moveId)
            {
                _moveId = null;
                _knob.anchoredPosition = Vector2.zero;
                _padArt.Direction = Vector2.zero;
                _input.Move(Vector2.zero);
            }
            if (data.pointerId == _jumpId)
            {
                _jumpId = null;
                _jumpArt.Pressed = false;
            }
            if (data.pointerId == _lookId)
            {
                _lookId = _pinchId;
                _lookPoint = _pinchPoint;
                _pinchId = null;
            }
            else if (data.pointerId == _pinchId) _pinchId = null;
        }

        internal void CancelTouches() => Release();

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) Release();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Release();
        }

        private void Release()
        {
            _moveId = _lookId = _pinchId = _jumpId = null;
            _knob.anchoredPosition = Vector2.zero;
            _padArt.Direction = Vector2.zero;
            _jumpArt.Pressed = false;
            _input?.Release();
        }
    }
}
