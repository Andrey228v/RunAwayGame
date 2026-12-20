using Assets.Input;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using VContainer;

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
        private int? _moveId;
        private int? _lookId;
        private int? _jumpId;
        private Rect _safeArea;
        private Vector2 _screen;

        [Inject]
        public void Construct(MobileInput input)
        {
            _input = input;
        }

        private void OnEnable()
        {
            InputSystem.onDeviceChange += OnDeviceChange;
            RefreshVisibility();
        }

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            Release();
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device is Touchscreen)
            {
                Release();
                RefreshVisibility();
            }
        }

        private void RefreshVisibility()
        {
            bool visible = Application.isMobilePlatform || Touchscreen.current != null;
            _controls.gameObject.SetActive(visible);
            if (visible) UpdateLayout();
        }

        private void Update()
        {
            if (_controls.gameObject.activeSelf &&
                (_screen.x != Screen.width || _screen.y != Screen.height || _safeArea != Screen.safeArea))
            {
                Release();
                UpdateLayout();
            }
        }

        private void UpdateLayout()
        {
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
            if (data.button != PointerEventData.InputButton.Left || _input == null) return;

            if (RectTransformUtility.RectangleContainsScreenPoint(_jump, data.position, data.pressEventCamera))
            {
                if (_jumpId.HasValue) return;
                _jumpId = data.pointerId;
                _jump.GetComponent<Image>().color = new Color(0.65f, 1f, 0.85f);
                _input.Jump();
            }
            else if (RectTransformUtility.RectangleContainsScreenPoint(_stick, data.position, data.pressEventCamera))
            {
                if (_moveId.HasValue) return;
                _moveId = data.pointerId;
                MoveStick(data);
            }
            else if (!_lookId.HasValue && data.position.x >= _safeArea.center.x)
            {
                _lookId = data.pointerId;
            }
        }

        public void OnDrag(PointerEventData data)
        {
            if (data.pointerId == _moveId)
            {
                MoveStick(data);
            }
            else if (data.pointerId == _lookId)
            {
                _input.Look(data.delta * (_degreesPerScreen / _safeArea.width));
            }
        }

        private void MoveStick(PointerEventData data)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _stick, data.position, data.pressEventCamera, out var point)) return;

            float radius = (_stick.rect.width - _knob.rect.width) * 0.5f;
            var direction = Vector2.ClampMagnitude(point / radius, 1f);
            _knob.anchoredPosition = direction * radius;
            _input.Move(direction.normalized * Mathf.InverseLerp(_deadZone, 1f, direction.magnitude));
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (data.pointerId == _moveId)
            {
                _moveId = null;
                _knob.anchoredPosition = Vector2.zero;
                _input.Move(Vector2.zero);
            }
            if (data.pointerId == _jumpId)
            {
                _jumpId = null;
                _jump.GetComponent<Image>().color = Color.white;
            }
            if (data.pointerId == _lookId) _lookId = null;
        }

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
            _moveId = _lookId = _jumpId = null;
            _knob.anchoredPosition = Vector2.zero;
            _jump.GetComponent<Image>().color = Color.white;
            _input?.Release();
        }
    }
}
