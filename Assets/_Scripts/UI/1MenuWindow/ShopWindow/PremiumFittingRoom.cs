using TMPro;
using Assets._Scripts.UI._1MenuWindow;
using Assets._Scripts.ObjectsScripts.Player;
using UnityEngine.InputSystem;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Assets._Scripts.GameControllers.GameShop.Views
{
    // One small render target, only for the lifetime of the open fitting room.
    public sealed class PremiumFittingRoom : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
    {
        private static readonly string[] Ids = { "neonDash", "solarKnight", "cosmicRift" };
        private GameObject _stage;
        private Transform _avatar;
        private RenderTexture _target;
        private bool _held;
        private float _resume;

        private static GameObject Spawn(int slot, string suffix, Transform parent) =>
            Instantiate(Resources.Load<GameObject>("RunShop/" + Ids[slot] + suffix), parent, false);

        public static TMP_Text[] BuildRoadside(Transform gate, Transform parent)
        {
            // Gate forward follows the course. Keep the centre lane and first checkpoint clear.
            var labels = new TMP_Text[3];
            var group = new GameObject("Premium gallery").transform;
            group.SetParent(parent, false);
            group.SetPositionAndRotation(gate.position, gate.rotation);
            for (int i = 0; i < 3; i++)
            {
                var stand = Spawn(i, "Stand", group).transform;
                float side = i == 1 ? -1 : 1;
                stand.localPosition = new Vector3(side * 13, .02f, i == 0 ? -23 : -39);
                stand.localRotation = Quaternion.LookRotation(new Vector3(-side, 0, -.76f));
                stand.localScale = Vector3.one * 1.33f;
                var avatar = Spawn(i, "Display", stand).transform;
                avatar.localPosition = Vector3.up;
                var caption = new GameObject("Name", typeof(Canvas));
                caption.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                var rect = (RectTransform)caption.transform;
                rect.SetParent(stand, false);
                rect.localPosition = new Vector3(0, .56f, 3.8f);
                rect.localRotation = Quaternion.Euler(0,180,0);
                rect.localScale = Vector3.one * .006f;
                rect.sizeDelta = new Vector2(850, 102);
                var title = caption.AddComponent<TextMeshProUGUI>();
                labels[i] = title;
                title.enableAutoSizing = true;
                title.textWrappingMode = TextWrappingModes.NoWrap;
                title.fontSizeMin = 34;
                title.fontSizeMax = 84;
                title.fontSize = 84;
                title.fontStyle = FontStyles.Bold;
                title.alignment = TextAlignmentOptions.Center;
                title.raycastTarget = false;
            }
            group.gameObject.AddComponent<GalleryVisibility>();
            return labels;
        }

        public void Open(int slot)
        {
            _stage = new GameObject("Fitting studio");
            _stage.transform.position = new Vector3(0, -1800, 0);
            _avatar = Spawn(slot, "Display", _stage.transform).transform;
            _avatar.localRotation = Quaternion.Euler(0, -28, 0);
            var view = new GameObject("Fitting camera").AddComponent<Camera>();
            view.transform.SetParent(_stage.transform,false);
            view.transform.localPosition = new Vector3(0, 4.65f, 14);
            view.transform.LookAt(_stage.transform.position + Vector3.up * 3.22f);
            view.orthographic = true;
            view.orthographicSize = 4.08f;
            view.nearClipPlane = .3f;
            view.farClipPlane = 21;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color32(27, 16, 62, 255);
            int layer = LayerMask.NameToLayer("Ignore Raycast");
            foreach (var visual in _avatar.GetComponentsInChildren<Renderer>())
                visual.gameObject.layer = layer;
            view.cullingMask = 1 << layer;
            view.allowHDR = false;
            view.allowMSAA = false;
            view.useOcclusionCulling = false;
            _target = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32);
            view.targetTexture = _target;
            GetComponent<RawImage>().texture = _target;
            _resume = Time.unscaledTime + 1;
        }

        public void OnPointerDown(PointerEventData e) => _held = true;
        public void OnPointerUp(PointerEventData e)
        {
            _held = false;
            _resume = Time.unscaledTime + 3;
        }
        public void OnDrag(PointerEventData e)
        {
            float width = ((RectTransform)transform).rect.width * transform.lossyScale.x;
            _avatar.Rotate(0, -e.delta.x * 240 / Mathf.Max(width, 1), 0);
        }
        private void Update()
        {
            if (!_held && Time.unscaledTime > _resume)
                _avatar.Rotate(0, Time.unscaledDeltaTime * 28, 0);
        }
        private void OnDisable()
        {
            if (_stage) _stage.SetActive(false);
        }
        private void OnEnable()
        {
            if (_stage) _stage.SetActive(true);
        }
        private void OnDestroy()
        {
            if (_stage) Destroy(_stage);
            if (_target) Destroy(_target);
        }
    }

    internal sealed class GalleryVisibility : MonoBehaviour
    {
        private Camera _view;
        private bool _visible = true;
        private MenuTabsView _menu;
        private Transform _player;
        private int _near = -1;
        private Vector2 _press;
        private bool _tracking;
        private readonly System.Collections.Generic.List<RaycastResult> _hits = new();

        private bool OverControls(Vector2 point)
        {
            var events = EventSystem.current;
            if (!events) return false;
            events.RaycastAll(new PointerEventData(events) { position = point }, _hits);
            // The camera swipe surface covers the entire game view, including the displays.
            return _hits.Count > 0 && _hits[0].gameObject.name != "TouchArea";
        }

        private void Update()
        {
            if (!_visible || !_view || Time.timeScale <= 0) { _tracking = false; return; }
            if (!_menu) _menu = FindAnyObjectByType<MenuTabsView>();
            if (!_player) _player = FindAnyObjectByType<PlayerMB>()?.transform;
            if (!_player || !_menu || !_menu.IsPlaying) { _tracking = false; return; }

            int hit = -1;
            for (int i = 0; i < transform.childCount; i++)
            {
                var delta = transform.GetChild(i).position - _player.position;
                if (delta.sqrMagnitude < (i == _near ? 64 : 34)) { hit = i; break; }
            }
            if (hit != _near)
            {
                _near = hit;
                if (hit >= 0) { Select(hit); return; }
            }
            var pointer = Pointer.current;
            if (pointer == null) return;
            Vector2 point = pointer.position.ReadValue();
            if (pointer.press.wasPressedThisFrame)
            {
                _press = point;
                _tracking = (pointer is Touchscreen || Cursor.lockState != CursorLockMode.Locked)
                    && !OverControls(point);
            }
            if (!_tracking) return;
            if ((point - _press).sqrMagnitude > 400) { _tracking = false; return; }
            if (!pointer.press.wasReleasedThisFrame) return;
            _tracking = false;
            if (OverControls(point)) return;
            var ray = _view.ScreenPointToRay(point);
            float best = 65;
            int choice = -1;
            for (int i = 0; i < transform.childCount; i++)
            {
                var stand = transform.GetChild(i);
                var box = new Bounds(stand.position + Vector3.up * 4.7f, new Vector3(7, 9.4f, 7));
                if (!box.IntersectRay(ray, out float distance) || distance >= best) continue;
                if (Physics.Raycast(ray, distance, 1 << LayerMask.NameToLayer("Ground"), QueryTriggerInteraction.Ignore)) continue;
                best = distance;
                choice = i;
            }
            if (choice >= 0) Select(choice);
        }

        private void Select(int slot)
        {
            _tracking = false;
            _menu.ShowPage(PageName.Shop);
            _menu.GetComponentInChildren<ShopTabs>(true).OpenOffer(slot);
        }

        private void Start() => InvokeRepeating(nameof(Check), 0, .35f);
        private void Check()
        {
            if (!_view) _view = Camera.main;
            if (!_view) return;
            bool next = (_view.transform.position - transform.position).sqrMagnitude < 135 * 135;
            if (_visible == next) return;
            _visible = next;
            foreach (Transform child in transform) child.gameObject.SetActive(next);
        }
    }
}