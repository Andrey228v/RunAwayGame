using Assets._Scripts.EnteryPoints;
using Assets._Scripts.GameControllers;
using Assets._Scripts.GameControllers.Levels;
using Assets._Scripts.GameMVP;
using Assets._Scripts.GameMVP.Achievments;
using Assets._Scripts.GameMVP.LevelLoop.Participants;
using Assets._Scripts.ObjectsScripts.Coins;
using Assets._Scripts.ObjectsScripts.Points.CheckPoint;
using Assets._Scripts.ObjectsScripts.Points.Finish;
using Assets._Scripts.SaveLoad.Service;
using Assets.Scripts.Points;
using Assets.Scripts.SaveLoad.Data;
using System.Collections.Generic;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Assets._Scripts.Installers
{
    public class LevelScope : LifetimeScope
    {
        [SerializeField] private LevelConfig _levelConfig;

        [SerializeField] private FinishPointView _finishPoint;
        [SerializeField] private Transform _checkPoints; 
        [SerializeField] private Transform _coins; 
        [SerializeField] private Transform _botsRoad; 

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterInstance(new GamePoints(_finishPoint, _checkPoints, _coins, _botsRoad));

            var coinDictionary = DictionaryCoinViewCreate(_coins);
            var checkPoinDictinary = DictinaryCheckPoinViewCreate(_checkPoints);

            builder.RegisterInstance(coinDictionary);
            builder.RegisterInstance(checkPoinDictinary);
            builder.RegisterInstance(_finishPoint);

            builder.RegisterInstance(_levelConfig);
            builder.Register<LevelData>(resolver =>
            {
                var profile = resolver.Resolve<GameSaveLoadService>().GameSaveData;
                return resolver.Resolve<LevelsController>().GetOrCreateLevelData(profile, _levelConfig.LevelName);
            }, Lifetime.Singleton);

            builder.RegisterEntryPoint<BillboardManager>().AsSelf();
            builder.Register<LevelLoopService>(Lifetime.Singleton);
            builder.Register<LevelParticipantRegistry>(Lifetime.Singleton)
                .As<ILevelParticipantRegistry, ILevelParticipantOperations>();

            builder.RegisterEntryPoint<CoinController>().AsSelf();
            builder.RegisterEntryPoint<CheckPointsController>().AsSelf();
            builder.RegisterEntryPoint<FinishController>().AsSelf();
            builder.RegisterEntryPoint<FinishModel>().AsSelf();
            builder.RegisterEntryPoint<LevelEnteryPoint>();
            builder.RegisterEntryPoint<LevelAchievementTracker>();

            builder.RegisterEntryPoint<LastCheckPointController>().AsSelf();
            builder.RegisterEntryPoint<LastCheckPointModel>().AsSelf();
        }

        private Dictionary<string, CoinView> DictionaryCoinViewCreate(Transform objectParent)
        {
            var views = new Dictionary<string, CoinView>();
            var coinViews = objectParent.GetComponentsInChildren<CoinView>();

            foreach (var view in coinViews)
            {
                if (!string.IsNullOrEmpty(view.Id))
                {
                    views[view.Id] = view;
                }
                else
                {
                    Debug.LogWarning($"CoinView without ID found: {view.name}");
                }
            }

            return views;
        }

        private Dictionary<string, CheckPointView> DictinaryCheckPoinViewCreate(Transform objectParent)
        {
            var views = new Dictionary<string, CheckPointView>();
            var checkPointViews = objectParent.GetComponentsInChildren<CheckPointView>();

            foreach (var view in checkPointViews)
            {
                if (!string.IsNullOrEmpty(view.Id))
                {
                    views[view.Id] = view;
                }
                else
                {
                    Debug.LogWarning($"CoinView without ID found: {view.name}");
                }
            }

            return views;
        }
    }
}
