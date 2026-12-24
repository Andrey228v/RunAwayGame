using Assets._Scripts.ObjectsScripts.Points.CheckPoint;
using System.Linq;
using Assets._Scripts.ObjectsScripts.Coins;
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

        private readonly CheckPointsController _points;
        private readonly CheckPointDictinaryModel _flags;
        private readonly LevelConfig _config;
        private readonly AchievmentDictinaryModel _achievements;
        private readonly WalletController _wallet;
        private readonly CoinController _coins;

        public LevelAchievementTracker(
            LevelConfig config, CoinController coins,
            AchievmentDictinaryModel achievements,
            WalletController wallet, CheckPointsController points, CheckPointDictinaryModel flags)
        {
            _coins = coins;
            _points = points;
            _flags = flags;
            _config = config;
            _achievements = achievements;
            _wallet = wallet;
        }

        public void PostInitialize()
        {
            Advance(_config.StartAchievementId, 1);
            _points.ProgressChanged += OnProgress;
            OnProgress(_flags.ObjectModelds.Values.Count(p => p.IsActivate), _flags.ObjectModelds.Count);
            _wallet.OnAddCoin += OnCoinsEarned;
            _coins.PickupRegistered += OnPickup;
            OnPickup();
        }

        public void Finish(LevelData levelData)
        {
            Advance(_config.FinishAchievementId, 1);
            Advance("triple", 1);
            Advance("champion", 1);
        }

        public void Dispose()
        {
            _points.ProgressChanged -= OnProgress;
            _wallet.OnAddCoin -= OnCoinsEarned;
            _coins.PickupRegistered -= OnPickup;
        }

        private void OnProgress(int reached, int total)
        {
            if (reached <= 0) return;
            // A profile reset can start a fresh run without recreating the level scope.
            Advance(_config.StartAchievementId, 1);
            Advance("first_flag", 1);
            Best("sprint", reached);
            Best("flags15", reached);
            Best("flags25", reached);
            Best("flags35", reached);
        }

        private void OnPickup()
        {
            int count = _coins.Collected;
            Best("gold30", count);
            Best("gold75", count);
            Best("gold146", count);
        }

        private void Best(string id, int value)
        {
            if (_achievements.TryGetModel(id, out var model))
                Advance(id, value - model.Data.CurrentValue);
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
