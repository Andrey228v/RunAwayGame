using Assets._Scripts.GameControllers;
using Assets._Scripts.GameControllers.Settings;
using Assets._Scripts.GameMVP;
using Assets._Scripts.GameMVP.Achievments;
using Assets._Scripts.GameMVP.Language;
using Assets._Scripts.ObjectsScripts.Camera;
using Assets._Scripts.ObjectsScripts.Points.CheckPoint;
using Assets._Scripts.SceneLoading;
using Assets.Scripts.UI;
using Cysharp.Threading.Tasks;
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer.Unity;
using static Assets.Scripts.UI.GamePanelView;

namespace Assets._Scripts.ObjectsScripts.UI.GamePanel
{
    public sealed class GamePanelControllerParkour : ITickable
    {
        private readonly LevelLoopService _loop;
        private readonly ISceneNavigator _navigator;
        private readonly IGameLoopService _game;
        private readonly CheckPointsController _points;
        private readonly CameraInputMode _camera;
        private readonly SettingsModel _settings;
        private readonly LanguageModel _language;
        private readonly AchievmentDictinaryModel _awards;
        private GamePanelView _view;
        private Action _confirm;
        private bool _editing;
        private bool _hold;

        public GamePanelControllerParkour(LevelLoopService loop, ISceneNavigator navigator, IGameLoopService game,
            CheckPointsController points, CameraInputMode camera, SettingsModel settings,
            LanguageModel language, AchievmentDictinaryModel awards)
        {
            _loop = loop;
            _navigator = navigator;
            _game = game;
            _points = points;
            _camera = camera;
            _settings = settings;
            _language = language;
            _awards = awards;
        }

        private string T(string ru, string en, string tr) => _language.CurrentLanguage switch
        {
            LanguageType.English => en,
            LanguageType.Turkish => tr,
            _ => ru
        };

        public void Bind(GamePanelView view)
        {
            _view = view;
            _loop.LevelFinished += Victory;
            _loop.AttemptStarted += Course;
            _points.CheckPointReached += Reached;
            _settings.OnSoundStatusChanged += Sound;
            view.Sound.onClick.AddListener(_settings.ToggleSound);
            view.Settings.onClick.AddListener(Options);
            view.Awards.onClick.AddListener(Awards);
            view.Exit.onClick.AddListener(() => Ask(T("Выйти из игры?", "Quit game?", "Oyundan çık?"), Saved(), T("Выйти", "Quit", "Çık"), Quit));
            view.Home.onClick.AddListener(() => Ask(T("К порталам?", "Return to portals?", "Portallara dön?"), Saved(), T("Вернуться", "Return", "Dön"), Return));
            view.Cancel.onClick.AddListener(Close);
            view.Close.onClick.AddListener(Close);
            view.Confirm.onClick.AddListener(() => { if (!_navigator.IsLoading) _confirm?.Invoke(); });
            view.CameraMode.onClick.AddListener(() => { _hold = !_hold; Translate(); });
            view.Language.onClick.AddListener(() =>
            {
                _language.SetLanguage((LanguageType)(((int)_language.CurrentLanguage + 1) % 3));
                Translate();
            });
            view.ResetProfile.onClick.AddListener(ResetPrompt);
            for (int i = 0; i < view.Rewards.Length; i++)
            {
                string id = $"ACh_{i}";
                view.Rewards[i].onClick.AddListener(() =>
                {
                    if (!_awards.TryGetModel(id, out var model)) return;
                    model.TakeReward();
                    _game.SaveNow();
                    Awards();
                });
            }

            Sound(_settings.IsSoundOn);
            Course();
            if (_loop.State == LevelState.Finished) Victory();
        }

        public void Unbind()
        {
            _loop.LevelFinished -= Victory;
            _loop.AttemptStarted -= Course;
            _points.CheckPointReached -= Reached;
            _settings.OnSoundStatusChanged -= Sound;
            _camera.SetModal(false);
            _view = null;
        }

        public void Tick()
        {
            if (!_view || _navigator.IsLoading) return;
            if (_camera.Modal)
            {
                if (_loop.State != LevelState.Finished && Keyboard.current?.escapeKey.wasPressedThisFrame == true) Close();
                return;
            }
            bool hint = !_settings.HoldRightButton && Mouse.current != null;
            var plate = _view.Hint.transform.parent.gameObject;
            if (plate.activeSelf != hint) plate.SetActive(hint);
            if (!hint) return;
            _view.Hint.text = _camera.CursorFree
                ? T("Tab   •   Вернуться к камере", "Tab   •   Camera", "Tab   •   Kamera")
                : T("Tab   •   Показать курсор", "Tab   •   Show cursor", "Tab   •   İmleci göster");
        }

        private string Saved() => T("Прогресс сохранится", "Progress will be saved", "İlerleme kaydedilecek");
        private void Reached(Vector3 _) => Course();
        private void Course() => _view.SetCourse(_loop.State == LevelState.Playing, _points.Reached, _points.Total);
        private void Sound(bool enabled) => _view.Sound.image.sprite = enabled ? _view.Audible : _view.Muted;

        private void Close()
        {
            if (_editing) ApplySettings();
            _confirm = null;
            _view.HideWindow();
            _camera.SetModal(false);
        }

        private void Ask(string title, string message, string action, Action confirm, bool cancel = true)
        {
            _camera.SetModal(true);
            _view.ShowWindow(title, 292);
            _view.Message.text = message;
            Label(_view.Confirm, action);
            _view.Cancel.gameObject.SetActive(cancel);
            Label(_view.Cancel, T("Отмена", "Cancel", "İptal"));
            _view.Confirm.GetComponent<RectTransform>().anchoredPosition = new Vector2(cancel ? 134 : 0, -76);
            _confirm = confirm;
        }

        private void Victory() => Ask(T("Победа!", "Victory!", "Zafer!"),
            T("Уровень пройден!", "Level complete!", "Bölüm tamamlandı!"),
            T("Продолжить", "Continue", "Devam"), Return, false);

        private void Return()
        {
            _loop.SaveProgress();
            Close();
            _navigator.LoadHubAsync().Forget();
        }

        private void Quit()
        {
            _loop.SaveProgress();
            Close();
            Application.Quit();
        }

        private void Options()
        {
            _editing = true;
            _camera.SetModal(true);
            _view.ShowWindow("", 582, _view.Options);
            _view.Music.SetValueWithoutNotify((float)_settings.VolumeMusic);
            _view.Effects.SetValueWithoutNotify((float)_settings.VolumeEffects);
            _view.Sensitivity.SetValueWithoutNotify(_settings.Sensitivity);
            _hold = _settings.HoldRightButton;
            Translate();
        }

        private void Translate()
        {
            _view.Title.text = T("Настройки", "Settings", "Ayarlar");
            _view.MusicTitle.text = T("Музыка", "Music", "Müzik");
            _view.EffectsTitle.text = T("Эффекты", "Effects", "Efektler");
            _view.SensitivityTitle.text = T("Чувствительность", "Sensitivity", "Hassasiyet");
            Label(_view.CameraMode, _hold ? T("Камера • Удерживать ПКМ", "Camera • Hold right mouse", "Kamera • Sağ tuş")
                : T("Камера • Свободная", "Camera • Free look", "Kamera • Serbest"));
            Label(_view.Language, T("Язык • Русский", "Language • English", "Dil • Türkçe"));
            Label(_view.ResetProfile, T("Сбросить прогресс", "Reset progress", "İlerlemeyi sıfırla"));
        }

        private void ApplySettings()
        {
            _editing = false;
            _settings.ApplyOptions(_view.Music.value, _view.Effects.value, _hold, _view.Sensitivity.value);
        }

        private void ResetPrompt()
        {
            ApplySettings();
            string reset = T("Сбросить", "Reset", "Sıfırla");
            Ask(T("Сбросить прогресс?", "Reset progress?", "İlerlemeyi sıfırla?"),
                T("Все трассы и награды будут сброшены", "All courses and rewards will reset", "Tüm ödüller ve bölümler sıfırlanacak"),
                reset, () => Ask(T("Точно сбросить?", "Are you sure?", "Emin misin?"),
                    T("Отменить это действие нельзя", "This cannot be undone", "Bu işlem geri alınamaz"), reset, () =>
                    {
                        _game.ResetProfile();
                        Close();
                        _navigator.LoadHubAsync().Forget();
                    }));
        }

        private void Awards()
        {
            _camera.SetModal(true);
            _view.ShowWindow(T("Достижения", "Achievements", "Başarılar"), 596, _view.Achievements);
            for (int i = 0; i < _view.Rewards.Length; i++)
            {
                var button = _view.Rewards[i];
                if (!_awards.TryGetModel($"ACh_{i}", out var model)) continue;
                var data = model.Data;
                string goal = i < 3 ? T("Начать уровень ", "Start level ", "Bölüme başla ") + (i + 1)
                    : i < 6 ? T("Пройти уровень ", "Finish level ", "Bölümü bitir ") + (i - 2)
                    : T("Собрать монеты", "Collect coins", "Para topla");
                button.interactable = data.IsUnlock && data.IsRevardEnable;
                string status = button.interactable ? T("Забрать", "Claim", "Al")
                    : data.IsUnlock ? T("Получено", "Claimed", "Alındı") : $"{data.CurrentValue}/{data.TargetValue}";
                Label(button, $"{goal}     •     {status}");
            }
        }

    }
}
