using Assets.Input;
using Assets._Scripts.ObjectsScripts.Camera;
using Assets._Scripts.Audio;
using Assets._Scripts.EnteryPoints;
using Assets._Scripts.GameControllers.Levels;
using Assets._Scripts.GameMVP;
using Assets._Scripts.GameMVP.Achievments;
using Assets._Scripts.GameMVP.LevelLoop.Participants;
using Assets._Scripts.Installers.Level;
using Assets._Scripts.ObjectsScripts.Coins;
using Assets._Scripts.ObjectsScripts.Points.CheckPoint;
using Assets._Scripts.ObjectsScripts.Points.Finish;
using Assets.Scripts.Points;
using Assets.Scripts.SaveLoad.Data;
using System.Collections.Generic;
using UnityEngine;
using VContainer;
using VContainer.Unity;
using Assets._Scripts.GameMVP.UIinGame;
using Assets._Scripts.ObjectsScripts.Portals;

namespace Assets._Scripts.Installers
{
    public class LevelScope : LifetimeScope
    {
        [SerializeField] private LevelConfig _levelConfig;
        [SerializeField] private Transform _startGate;
        [SerializeField] private Transform _hubSpawn;
        [SerializeField] private HubPortal[] _entrances = System.Array.Empty<HubPortal>();
        //[SerializeField] private FinishPointView _finishPoint;
        //[SerializeField] private Transform _checkPoints; 
        //[SerializeField] private Transform _coins; 
        [SerializeField] private Transform _botsRoad; 

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterInstance(new HubLayout(_hubSpawn, _entrances));
            builder.RegisterInstance(new GamePoints(null, null, null, _botsRoad));

            //var coinDictionary = DictionaryCoinViewCreate(_coins);
            //var checkPoinDictinary = DictinaryCheckPoinViewCreate(_checkPoints);

            //builder.RegisterInstance(coinDictionary);
            //builder.RegisterInstance(checkPoinDictinary);
            //builder.RegisterInstance(_finishPoint);

            builder.RegisterInstance(_levelConfig);
            builder.Register<LevelData>(resolver =>
                resolver.Resolve<LevelsController>().GetOrCreateLevelData(_levelConfig), Lifetime.Singleton);

            builder.RegisterEntryPoint<BillboardManager>().AsSelf();
            builder.Register<MobileInput>(Lifetime.Singleton);
            builder.RegisterEntryPoint<CameraInputMode>().AsSelf();
            builder.Register<LevelLoopService>(Lifetime.Singleton);
            builder.Register<LevelParticipantRegistry>(Lifetime.Singleton)
                .As<ILevelParticipantRegistry, ILevelParticipantOperations>();

            //builder.Register<CoinDictinaryModel>(Lifetime.Singleton);
            //builder.Register<CheckPointDictinaryModel>(Lifetime.Singleton);
            //builder.Register<CoinController>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            //builder.Register<CheckPointsController>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            //builder.Register<FinishController>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            //builder.Register<FinishModel>(Lifetime.Singleton);
            builder.RegisterEntryPoint<LevelEnteryPoint>();
            builder.RegisterEntryPoint<LevelAudio>();
            builder.Register(resolver => new System.Lazy<LevelLoopService>(() => resolver.Resolve<LevelLoopService>()), Lifetime.Singleton);
            builder.RegisterEntryPoint<LevelAchievementTracker>();

            var start = _startGate != null
                ? new Pose(_startGate.position, _startGate.rotation)
                : new Pose(_levelConfig.StartPosition, _levelConfig.PlayerStartRotation);

            builder.Register<LastCheckPointController>(resolver =>
                new LastCheckPointController(resolver.Resolve<LastCheckPointModel>(), start),
                Lifetime.Singleton).AsSelf().AsImplementedInterfaces();

            builder.Register<LastCheckPointModel>(Lifetime.Singleton);

            if (_botsRoad != null && _botsRoad.childCount > 1)
            {
                builder.RegisterBuildCallback(_ => CreateChild<BotAIScope>(childScopeName: "Bots"));
            }
        }

        //private Dictionary<string, CoinView> DictionaryCoinViewCreate(Transform objectParent)
        //{
        //    var views = new Dictionary<string, CoinView>();
        //    var coinViews = objectParent.GetComponentsInChildren<CoinView>();

        //    foreach (var view in coinViews)
        //    {
        //        if (!string.IsNullOrEmpty(view.Id))
        //        {
        //            views[view.Id] = view;
        //        }
        //        else
        //        {
        //            Debug.LogWarning($"CoinView without ID found: {view.name}");
        //        }
        //    }

        //    return views;
        //}

        //private Dictionary<string, CheckPointView> DictinaryCheckPoinViewCreate(Transform objectParent)
        //{
        //    var views = new Dictionary<string, CheckPointView>();
        //    var checkPointViews = objectParent.GetComponentsInChildren<CheckPointView>();

        //    foreach (var view in checkPointViews)
        //    {
        //        if (!string.IsNullOrEmpty(view.Id))
        //        {
        //            views[view.Id] = view;
        //        }
        //        else
        //        {
        //            Debug.LogWarning($"CoinView without ID found: {view.name}");
        //        }
        //    }

        //    return views;
        //}
    }
}
