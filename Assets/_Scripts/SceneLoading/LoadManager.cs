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
    public sealed class LoadManager : ISceneNavigator, IDisposable
    {
        private readonly List<Scene> _loadedScenes = new List<Scene>();
        private readonly LoadScreenView _screen;
        private readonly LanguageModel _language;
        private readonly IGameLogger _logger;
        private readonly SceneRouteCatalog _routes;
        private IReadOnlyList<int> _currentPlan;
        private bool _disposed;
        private int _completedSteps;
        private int _totalSteps;

        public bool IsLoading { get; private set; }

        public LoadManager(LoadScreenView loadScreenView, LanguageModel language,
            IGameLogger logger, SceneRouteCatalog routes)
        {
            _screen = loadScreenView;
            _language = language;
            _logger = logger;
            _routes = routes;
        }

        public UniTask<bool> LoadHubAsync()
        {
            return LoadSceneAsync(_routes.Hub);
        }

        public UniTask<bool> LoadLevelAsync(LevelConfig level)
        {
            if (!_routes.TryGetLevel(level, out IReadOnlyList<int> plan))
            {
                _logger.LogError($"No scene group registered for level '{level}'.");
                return UniTask.FromResult(false);
            }

            return LoadSceneAsync(plan);
        }

        private async UniTask<bool> LoadSceneAsync(IReadOnlyList<int> plan)
        {
            if (_disposed || IsLoading)
            {
                return false;
            }

            if (plan != _routes.Hub && _currentPlan != null && _currentPlan.SequenceEqual(plan))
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
                if (!_disposed && plan != _routes.Hub)
                {
                    await RecoverHubAsync();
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

        private async UniTask SwitchGroupAsync(IReadOnlyList<int> plan)
        {
            _currentPlan = null;
            _completedSteps = 0;
            _totalSteps = _loadedScenes.Count + plan.Count;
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

        private async UniTask RecoverHubAsync()
        {
            try
            {
                await SwitchGroupAsync(_routes.Hub);
            }
            catch (Exception exception)
            {
                _logger.LogError($"Hub recovery failed: {exception}");
            }
        }
    }
}
