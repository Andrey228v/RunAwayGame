using Assets.Scripts.SaveLoad.Data;
using System;
using Assets._Scripts.SaveLoad.Data.Interfaces.Game;
using Assets._Scripts.SaveLoad.Service;
using System.Collections.Generic;

namespace Assets._Scripts.GameControllers
{
    public sealed class GameLoopService : IGameLoopService
    {
        private readonly GameSaveLoadService _storage;
        private readonly IReadOnlyList<IInitGame> _initializers;
        private readonly IReadOnlyList<ILoadGame> _loaders;
        private readonly IReadOnlyList<ISaveGame> _savers;
        private readonly IReadOnlyList<IDieRestartGame> _respawnHandlers;
        private readonly IReadOnlyList<IFinishGame> _finishHandlers;

        public event Action<GameSaveData> ProfileResetting;

        private bool _isInitialized;
        private bool _isLoading;

        public GameLoopService(
            GameSaveLoadService storage,
            IReadOnlyList<IInitGame> initializers,
            IReadOnlyList<ILoadGame> loaders,
            IReadOnlyList<ISaveGame> savers,
            IReadOnlyList<IDieRestartGame> respawnHandlers,
            IReadOnlyList<IFinishGame> finishHandlers)
        {
            _storage = storage;
            _initializers = initializers;
            _loaders = loaders;
            _savers = savers;
            _respawnHandlers = respawnHandlers;
            _finishHandlers = finishHandlers;
        }

        public void InitializeProfile()
        {
            if (_isInitialized)
            {
                return;
            }

            var profile = _storage.GameSaveData;
            foreach (var participant in _initializers)
            {
                participant.Initialization(profile);
            }

            _isInitialized = true;
        }

        public void LoadProfile()
        {
            var profile = _storage.GameSaveData;
            _isLoading = true;
            try
            {
                foreach (var participant in _loaders)
                {
                    participant.Load(profile);
                }
            }
            finally
            {
                _isLoading = false;
            }
        }

        public void CollectProfileData()
        {
            var profile = _storage.GameSaveData;
            foreach (var participant in _savers)
            {
                participant.Save(profile);
            }
        }

        public void SaveNow()
        {
            // Восстановление языка вызывает OnChangedForSave до загрузки остальных моделей.
            if (_isLoading)
            {
                return;
            }

            CollectProfileData();
            _storage.SaveGame();
        }

        public void ResetProfile()
        {
            _storage.ResetSaveData();
            ProfileResetting?.Invoke(_storage.GameSaveData);
            LoadProfile();
            SaveNow();
        }

        public void NotifyPlayerDied()
        {
            foreach (var participant in _respawnHandlers)
            {
                participant.DieRestart(_storage.GameSaveData);
            }
        }

        public void NotifyLevelFinished()
        {
            foreach (var participant in _finishHandlers)
            {
                participant.Finish(_storage.GameSaveData);
            }
        }
    }
}
