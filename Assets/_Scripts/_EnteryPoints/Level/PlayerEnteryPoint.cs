using Assets._Scripts.GameMVP;
using Assets._Scripts.GameMVP.LevelLoop.Participants;
using Assets._Scripts.ObjectsScripts.Player;
using Assets._Scripts.ObjectsScripts.Player.Factorys;
using Assets.Scripts.SaveLoad.Data;
using System;
using Cysharp.Threading.Tasks;
using Assets._Scripts.SceneLoading;
using VContainer.Unity;
using Assets._Scripts.ObjectsScripts.Portals;

namespace Assets._Scripts.EnteryPoints
{
    public sealed class PlayerEnteryPoint : IStartable, IDisposable
    {
        private readonly PlayerFactory _factory;
        private readonly LevelData _levelData;
        private readonly ILevelParticipantRegistry _registry;
        private readonly LevelLoopService _levelLoop;
        private readonly HubLayout _hub;
        private readonly ISceneNavigator _navigator;
        private PlayerInstance _player;
        private IDisposable _registration;

        public PlayerEnteryPoint(PlayerFactory factory, LevelData levelData,
            ILevelParticipantRegistry registry, LevelLoopService levelLoop,
            HubLayout hub, ISceneNavigator navigator)
        {
            _hub = hub;
            _navigator = navigator;
            _factory = factory;
            _levelData = levelData;
            _registry = registry;
            _levelLoop = levelLoop;
        }

        public void Start()
        {
            _player = _factory.Create();
            if (_levelLoop.State == LevelState.Hub)
            {
                _player.Controller.Initialization(_levelData);
                _player.Controller.SpawnAt(_hub.Spawn);
                foreach (var entrance in _hub.Entrances) entrance.Entered += Enter;
            }
            else _player.Controller.Load(_levelData);
            _registration = _registry.Register(_player.Controller);
            _player.View.OnDie += Respawn;
        }

        private void Enter(PlayerMB player, LevelConfig destination)
        {
            if (_levelLoop.State != LevelState.Hub || _navigator.IsLoading || player != _player.View) return;
            if (destination == null)
            {
                _levelLoop.EnterCourse();
                return;
            }
            _levelLoop.SaveProgress();
            _navigator.LoadLevelAsync(destination).Forget();
        }

        private void Respawn()
        {
            if (_levelLoop.State == LevelState.Hub) _player.Controller.SpawnAt(_hub.Spawn);
            else _levelLoop.DieRestart();
        }

        public void Dispose()
        {
            if (_player == null)
            {
                return;
            }

            _player.View.OnDie -= Respawn;
            foreach (var entrance in _hub.Entrances) entrance.Entered -= Enter;
            _registration?.Dispose();
            _registration = null;
            _player.Dispose();
            _player = null;
        }
    }
}
