using Assets._Scripts.EnteryPoints.Level;
using Assets._Scripts.ObjectsScripts.Bots;
using Assets._Scripts.ObjectsScripts.Bots.Factorys;
using ECM2;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Assets._Scripts.Installers.Level
{
    public class BotAIScope : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterFactory<Vector3, NavMeshCharacter>(resolver =>
            {
                var prefab = resolver.Resolve<NavMeshCharacter>();
                return position => resolver.Instantiate(prefab, position, prefab.transform.rotation, transform);
            }, Lifetime.Singleton);

            builder.Register<BotFactory>(Lifetime.Singleton);
            builder.Register<BotsController>(Lifetime.Singleton).As<IFixedTickable>().AsSelf();
            builder.Register<BotStateMachineFactory>(Lifetime.Singleton);

            builder.RegisterEntryPoint<BotAIEnteryPoint>();
        }
    }
}
