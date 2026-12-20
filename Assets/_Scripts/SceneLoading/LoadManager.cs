using Assets._Scripts.GameMVP.Language;
using Assets._Scripts.Utilites.Loger;
using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets._Scripts.SceneLoading
{
    public sealed class LoadManager : IDisposable
    {
        private readonly List<Scene> _loadedScenes = new List<Scene>();
        private readonly LoadScreenView _screen;
        private readonly LanguageModel _language;
        private readonly IGameLogger _logger;
        private readonly SceneGroupHandle _menu;
        private readonly Dictionary<LevelConfig, SceneGroupHandle> _levels = new Dictionary<LevelConfig, SceneGroupHandle>();
        private int[] _currentPlan;
        private bool _disposed;
        private int _completedSteps;
        private int _totalSteps;

        public bool IsLoading { get; private set; }

        public LoadManager(LoadScreenView loadScreenView, LanguageModel language,
            IGameLogger logger, List<SceneGroupHandle> groups)
        {
            _screen = loadScreenView;
            _language = language;
            _logger = logger;
            foreach (SceneGroupHandle group in groups)
            {
                if (group.scenesNames.Any(scene => scene.type == SceneType.Menu))
                {
                    if (_menu != null || group.level != null)
                    {
                        throw new ArgumentException("Expected one menu group without a level configuration.");
                    }

                    _menu = group;
                }
                else if (group.level == null || !_levels.TryAdd(group.level, group))
                {
                    throw new ArgumentException($"Missing or duplicate level configuration in {group.groupName}.");
                }
            }

            if (_menu == null)
            {
                throw new ArgumentException("No group contains a menu scene.");
            }
        }

        public UniTask<bool> LoadMenuAsync()
        {
            return LoadSceneAsync(_menu);
        }

        public UniTask<bool> LoadLevelAsync(LevelConfig level)
        {
            if (level == null || !_levels.TryGetValue(level, out SceneGroupHandle group))
            {
                _logger.LogError($"No scene group registered for level '{level}'.");
                return UniTask.FromResult(false);
            }

            return LoadSceneAsync(group);
        }

        private async UniTask<bool> LoadSceneAsync(SceneGroupHandle group)
        {
            if (_disposed || IsLoading)
            {
                return false;
            }

            int[] plan;
            try
            {
                plan = BuildPlan(group);
            }
            catch (Exception exception)
            {
                _logger.LogError($"Invalid scene group: {exception.Message}");
                return false;
            }

            if (_currentPlan != null && _currentPlan.SequenceEqual(plan))
            {
                return false;
            }

            IsLoading = true;
            float previousTimeScale = Time.timeScale;
            try
            {
                Time.timeScale = 0f;
                _screen.Show(_language.CurrentLanguage);
                await UniTask.NextFrame();

                await SwitchGroupAsync(plan);
                return !_disposed;
            }
            catch (Exception exception)
            {
                _logger.LogError($"Scene transition failed: {exception}");
                if (!_disposed && group != _menu)
                {
                    await RecoverMenuAsync();
                }

                return false;
            }
            finally
            {
                Time.timeScale = previousTimeScale;
                IsLoading = false;
                if (_screen != null)
                {
                    _screen.Hide();
                }
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (!IsLoading && Application.isPlaying && !Application.exitCancellationToken.IsCancellationRequested)
            {
                UnloadAsync().Forget();
            }
        }

        private int[] BuildPlan(SceneGroupHandle group)
        {
            if (group?.scenesNames == null || group.scenesNames.Count == 0)
            {
                throw new ArgumentException("Scene group is empty.", nameof(group));
            }

            var scenes = group.scenesNames;
            if (scenes.Count(item => item.type == SceneType.Active || item.type == SceneType.Menu) != 1
                || (scenes.Any(item => item.type == SceneType.HUD) && !scenes.Any(item => item.type == SceneType.Player)))
            {
                throw new ArgumentException($"Missing or ambiguous scope dependencies in {group.groupName}.");
            }

            // Parent scope first, then the player and finally the HUD.
            int[] indices = scenes
                .OrderBy(item => item.type == SceneType.HUD ? 2 : item.type == SceneType.Player ? 1 : 0)
                .Select(item => item.scene.BuildIndex)
                .ToArray();

            int bootIndex = _screen.gameObject.scene.buildIndex;
            if (indices.Any(index => index < 0 || index == bootIndex || !Application.CanStreamedLevelBeLoaded(index))
                || indices.Distinct().Count() != indices.Length)
            {
                throw new ArgumentException($"Invalid or duplicate scenes in {group.groupName}.");
            }

            return indices;
        }

        private async UniTask SwitchGroupAsync(int[] plan)
        {
            _currentPlan = null;
            _completedSteps = 0;
            _totalSteps = _loadedScenes.Count + plan.Length;
            await UnloadAsync();

            foreach (int index in plan)
            {
                if (_disposed)
                {
                    break;
                }

                await RunStepAsync(SceneManager.LoadSceneAsync(index, LoadSceneMode.Additive));
                Scene scene = SceneManager.GetSceneByBuildIndex(index);
                if (!scene.isLoaded)
                {
                    throw new InvalidOperationException($"Scene {index} did not load.");
                }

                _loadedScenes.Add(scene);
            }

            // Allow Start and VContainer's IStartable to run before enabling gameplay.
            await UniTask.NextFrame(PlayerLoopTiming.LastPostLateUpdate);
            if (_disposed)
            {
                await UnloadAsync();
                return;
            }

            _currentPlan = plan;
        }

        private async UniTask UnloadAsync()
        {
            while (_loadedScenes.Count > 0)
            {
                int last = _loadedScenes.Count - 1;
                Scene scene = _loadedScenes[last];
                if (scene.IsValid() && scene.isLoaded)
                {
                    await RunStepAsync(SceneManager.UnloadSceneAsync(scene));
                }

                _loadedScenes.RemoveAt(last);
            }
        }

        private async UniTask RunStepAsync(AsyncOperation operation)
        {
            if (operation == null)
            {
                throw new InvalidOperationException("Unity could not start the scene operation.");
            }

            while (!operation.isDone)
            {
                if (!_disposed)
                {
                    _screen.SetProgress((_completedSteps + operation.progress) / _totalSteps);
                }

                await UniTask.Yield();
            }

            _completedSteps++;
            if (!_disposed)
            {
                _screen.SetProgress((float)_completedSteps / _totalSteps);
            }
        }

        private async UniTask RecoverMenuAsync()
        {
            try
            {
                await SwitchGroupAsync(BuildPlan(_menu));
            }
            catch (Exception exception)
            {
                _logger.LogError($"Menu recovery failed: {exception}");
            }
        }
    }
}
