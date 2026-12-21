using Assets._Scripts.Audio;
using Assets._Scripts.EnteryPoints;
using Assets._Scripts.GameControllers;
using Assets._Scripts.GameControllers.Achievments;
using Assets._Scripts.GameControllers.GameShop;
using Assets._Scripts.GameControllers.Levels;
using Assets._Scripts.GameControllers.Menu;
using Assets._Scripts.GameControllers.Settings;
using Assets._Scripts.GameControllers.Wallets;
using Assets._Scripts.GameMVP.Achievments;
using Assets._Scripts.GameMVP.Language;
using Assets._Scripts.GameMVP.Levels;
using Assets._Scripts.SaveLoad.Service;
using Assets._Scripts.SceneLoading;
using Assets._Scripts.UI;
using Assets._Scripts.UI._1MenuWindow.Language;
using Assets._Scripts.Utilites.Loger;
using Assets.ScriptableObjects.Language;
using Assets.Scripts.SaveLoad;
using ECM2;
using System.Collections.Generic;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Assets._Scripts.Installers
{
    public class RootScope : LifetimeScope
    {
        [SerializeField] private AudioSetup _audio;
        [SerializeField] private LevelConfig _hubLevel;
        [SerializeField] private List<LanguageConfig> _languages;
        [SerializeField] private List<SceneGroupHandle> _sceneGroupHandle;
        [SerializeField] private LoadScreenView _loadScreenView;
        [SerializeField] private UnitInfoUIView _unitInfoUIPrefab;
        [SerializeField] private Character _characterPrefab; // префаб Unit, тут надо префаб делать пустой без Player и Bot. Потом переделать.
        [SerializeField] private NavMeshCharacter _navMeshCharacterPrefab;

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (_unitInfoUIPrefab == null)
            {
                Debug.LogError($"{_unitInfoUIPrefab.name}: _unitInfoUIPrefab is not set!", this);
            }

            if (_characterPrefab == null)
            {
                Debug.LogError($"{_characterPrefab.name}: _character is not set!", this);
            }
        }
#endif

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterInstance(_audio);
            builder.RegisterEntryPoint<AudioManager>(Lifetime.Singleton).AsSelf();
            builder.RegisterInstance(_languages);
            builder.Register<SceneRouteCatalog>(resolver =>
                new SceneRouteCatalog(_sceneGroupHandle, _hubLevel, gameObject.scene.buildIndex, resolver.Resolve<IGameLogger>()),
                Lifetime.Singleton);
            builder.RegisterInstance(_loadScreenView);
            builder.RegisterEntryPoint<RootEntryPoint>().AsSelf();
            builder.Register<EasySaveSystem>(Lifetime.Singleton);
            builder.Register<LoadManager>(Lifetime.Singleton).As<ISceneNavigator>();
            builder.Register<GameSaveLoadService>(Lifetime.Singleton);
            builder.Register<LevelsDictinaryModel>(Lifetime.Singleton);
            builder.Register<LevelsController>(resolver => new LevelsController(
                resolver.Resolve<LevelsDictinaryModel>(), resolver.Resolve<SceneRouteCatalog>().Levels),
                Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<WalletController>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<AchievmentsController>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
            builder.Register<ShopController>(Lifetime.Singleton);
            builder.Register<IGameLogger>(container => new UnityLogger("Game"), Lifetime.Singleton);
            builder.Register<GameLoopService>(Lifetime.Singleton).AsSelf().As<IGameLoopService>();

            builder.Register<AchievmentDictinaryModel>(Lifetime.Singleton);

            builder.Register<LanguageController>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
            builder.Register<LanguageModel>(Lifetime.Singleton);

            builder.Register<SettingsController>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
            builder.Register<SettingsModel>(Lifetime.Singleton);

            builder.Register<MenuController>(Lifetime.Singleton);
            builder.Register<MenuModel>(Lifetime.Singleton);

            builder.Register<LanguageManger>(Lifetime.Singleton).AsSelf();

            builder.RegisterFactory<UnitInfoUIView>(container => () =>
            {
                return container.Instantiate(_unitInfoUIPrefab);
            }, Lifetime.Transient);

            builder.RegisterFactory<Character>(container => () =>
            {
                var chp = container.Instantiate(_characterPrefab);
                return chp;
            }, Lifetime.Transient);

            builder.RegisterInstance(_navMeshCharacterPrefab);
        }
    }
}
