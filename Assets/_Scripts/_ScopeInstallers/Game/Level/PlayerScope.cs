using Assets._Scripts.Audio;
using Assets._Scripts.EnteryPoints;
using Assets._Scripts.ObjectsScripts.Camera;
using Assets._Scripts.ObjectsScripts.Player;
using Assets._Scripts.ObjectsScripts.Player.Factorys;
using Assets.Input;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Assets._Scripts.Installers
{
    public class PlayerScope : LifetimeScope
    {
        
        [SerializeField] private CameraView _cameraController;

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (_cameraController == null)
            {
                Debug.LogError($"{name}: _cameraController is not set!", this);
            }
        }
#endif

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterComponent(_cameraController);
            builder.Register<InputReader>(Lifetime.Singleton);
            builder.Register<PlayerMoveDirectionCalculator>(Lifetime.Singleton);
            builder.Register<PlayerController>(Lifetime.Singleton).AsSelf().As<IFixedTickable>();
            builder.Register<PlayerStateMachineFactory>(Lifetime.Singleton);
            builder.Register<PlayerFactory>(Lifetime.Singleton);
            builder.RegisterEntryPoint<PlayerEnteryPoint>();
            builder.RegisterEntryPoint<PlayerFootsteps>();
        }
    }
}
