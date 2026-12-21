using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.SaveLoad.Data.Interfaces;
using Assets.Scripts.SaveLoad.Data;
using System;
using VContainer.Unity;

namespace Assets._Scripts.GameMVP.Achievments
{
    public sealed class LevelAchievementTracker : IPostInitializable, IFinish, IDisposable
    {
        private const string COINS_EARNED_ID = "ACh_6";

        private readonly Lazy<LevelLoopService> _loop;
        private readonly LevelConfig _config;
        private readonly AchievmentDictinaryModel _achievements;
        private readonly WalletController _wallet;

        public LevelAchievementTracker(
            LevelConfig config, Lazy<LevelLoopService> loop,
            AchievmentDictinaryModel achievements,
            WalletController wallet)
        {
            _loop = loop;
            _config = config;
            _achievements = achievements;
            _wallet = wallet;
        }

        public void PostInitialize()
        {
            _loop.Value.AttemptStarted += OnStart;
            if (_loop.Value.State == LevelState.Playing) OnStart();
            _wallet.OnAddCoin += OnCoinsEarned;
        }

        private void OnStart() => Advance(_config.StartAchievementId, 1);

        public void Finish(LevelData levelData)
        {
            Advance(_config.FinishAchievementId, 1);
        }

        public void Dispose()
        {
            if (_loop.IsValueCreated) _loop.Value.AttemptStarted -= OnStart;
            _wallet.OnAddCoin -= OnCoinsEarned;
        }

        private void OnCoinsEarned(int amount)
        {
            Advance(COINS_EARNED_ID, amount);
        }

        private void Advance(string id, int amount)
        {
            if (amount <= 0 || string.IsNullOrWhiteSpace(id) || !_achievements.TryGetModel(id, out var model))
            {
                return;
            }

            var data = model.Data;
            if (data.IsUnlock || data.CurrentValue >= data.TargetValue)
            {
                return;
            }

            model.ChangeCurrentProgress(Math.Min(amount, data.TargetValue - data.CurrentValue));
        }
    }
}
