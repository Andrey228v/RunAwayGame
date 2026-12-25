using Assets._Scripts.GameControllers.Achievments;
using Assets._Scripts.GameMVP.Language;
using Assets._Scripts.ObjectsScripts.UI.GamePanel;
using Assets._Scripts.UI._1MenuWindow.Achievements;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Assets._Scripts.UI._1MenuWindow
{
    public sealed class RunFeedback : MonoBehaviour
    {
        [SerializeField] private RectTransform _hint, _toast, _shine;
        [SerializeField] private TMP_Text _prompt, _heading, _name;
        [SerializeField] private Image _icon;
        private AchievmentsController _goals;
        private RewardBoard _board;
        private LanguageModel _language;
        private GamePanelModel _windows;
        private bool _desktop, _free;
        private float _elapsed;
        private int _notice = -1;
        private float _nextShine;

        public void Bind(AchievmentsController goals, RewardBoard board, LanguageModel language, GamePanelModel windows)
        {
            _goals = goals;
            _board = board;
            _language = language;
            _windows = windows;
            windows.OnWindowChange += WindowChanged;
            language.OnLanguageChanged += Localize;
            _desktop = Desktop();
            Localize(language.CurrentLanguage);
            WindowChanged(windows.Current);
        }

        private static bool Desktop() => !UnityEngine.Device.Application.isMobilePlatform &&
            Touchscreen.current == null && (Mouse.current != null || Keyboard.current != null);

        private void OnDisable()
        {
            if (_desktop) Release();
        }

        private void OnDestroy()
        {
            if (_windows == null) return;
            _windows.OnWindowChange -= WindowChanged;
            _language.OnLanguageChanged -= Localize;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!_desktop || _windows == null) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            _captured = false;
#endif
            if (focused) ApplyCursor();
            else Release();
        }

        private static void Release()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void WindowChanged(WindowType window)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            _captured = false;
#endif
            _free = false;
            ApplyCursor();
        }

        private void ApplyCursor()
        {
            bool play = _windows.Current == WindowType.InterfacePanel;
            _windows.FreeCursor = _desktop && play && _free;
            _hint.gameObject.SetActive(_desktop && play);
            bool lockPointer = _desktop && play && !_free;
#if UNITY_WEBGL && !UNITY_EDITOR
            lockPointer &= _captured && Time.timeScale > 0;
#endif
            if (lockPointer)
            {
                Cursor.visible = false;
                Cursor.lockState = CursorLockMode.Locked;
            }
            else Release();
            Localize(_language.CurrentLanguage);
        }

        private void Localize(LanguageType language)
        {
            bool ru = language == LanguageType.Russian, tr = language == LanguageType.Turkish;
            _heading.text = ru ? "Достижение открыто!" : tr ? "Başarı açıldı!" : "Achievement unlocked!";
            _prompt.text = _free ? (ru ? "Вернуться к игре" : tr ? "Oyuna dön" : "Back to game")
                : (ru ? "Показать курсор" : tr ? "İmleci göster" : "Show cursor");
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!_captured && !_free)
                _prompt.text = ru ? "ПКМ — камера" : tr ? "Sağ tık — kamera" : "RMB — camera";
#endif
            if (_notice >= 0) _name.text = AchievmentsController.Goals[_notice].Title(ru ? 0 : tr ? 2 : 1);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private bool _captured;
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int RunAwayConsumeTab();
        private static bool TabPressed() => RunAwayConsumeTab() != 0;
#else
        private static bool TabPressed() => Keyboard.current?.tabKey.wasPressedThisFrame == true;
#endif

        private void Update()
        {
            if (_windows == null) return;
            _board.AnimateBadge();
            bool desktop = Desktop();
            if (_desktop != desktop)
            {
                _desktop = desktop;
                WindowChanged(_windows.Current);
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            if (_desktop && _windows.Current == WindowType.InterfacePanel)
            {
                if (_captured && (Time.timeScale == 0 || Keyboard.current?.escapeKey.wasPressedThisFrame == true))
                {
                    _captured = false;
                    ApplyCursor();
                }
                else if (!_captured && Time.timeScale > 0 && Mouse.current?.rightButton.wasPressedThisFrame == true)
                {
                    _captured = true;
                    _free = false;
                    ApplyCursor();
                }
            }
#endif
            if (TabPressed() && _desktop && _windows.Current == WindowType.InterfacePanel)
            {
                _free = !_free;
#if UNITY_WEBGL && !UNITY_EDITOR
                _captured = !_free;
#endif
                ApplyCursor();
            }
            if (_shine.gameObject.activeInHierarchy && Time.unscaledTime >= _nextShine)
            {
                float t = (Time.unscaledTime - _nextShine) / .75f;
                _shine.anchoredPosition = new Vector2(Mathf.Lerp(-126,126,t), 0);
                if (t >= 1) _nextShine = Time.unscaledTime + 5;
            }
            // Keep the queue and the current animation intact while a dialog or ad is open.
            if (_windows.Current != WindowType.InterfacePanel || Time.timeScale == 0)
            {
                if (_toast.gameObject.activeSelf) _toast.gameObject.SetActive(false);
                return;
            }
            if (_notice < 0)
            {
                if (!_goals.TryGetNotice(out int index)) return;
                _notice = index;
                _elapsed = 0;
                _icon.sprite = _board.Icon(index);
                Localize(_language.CurrentLanguage);
            }
            if (!_toast.gameObject.activeSelf) _toast.gameObject.SetActive(true);
            _elapsed += Time.unscaledDeltaTime;
            var safe = UnityEngine.Device.Screen.safeArea;
            float unit = ((RectTransform)_toast.parent).rect.width / Mathf.Max(Screen.width, 1);
            float scale = Mathf.Min(1, safe.width * unit * .55f / _toast.rect.width);
            _toast.localScale = Vector3.one * scale;
            float slide = Mathf.SmoothStep(0, 1, Mathf.Min(_elapsed, 3.4f - _elapsed) / .32f);
            float left = (Screen.width - safe.xMax) * unit + 22;
            // Leave room for both the skip button and active bonus timers.
            scale = Mathf.Min(scale, safe.height * unit * .115f / _toast.rect.height);
            _toast.localScale = Vector3.one * scale;
            float top = (Screen.height - safe.yMax + safe.height * .39f) * unit;
            _toast.anchoredPosition = new Vector2(Mathf.Lerp(_toast.rect.width * scale, -left, slide), -top);
            if (_elapsed >= 3.4f)
            {
                _toast.gameObject.SetActive(false);
                _notice = -1;
            }
        }
    }
}