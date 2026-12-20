using Assets._Scripts.GameMVP;
using Assets._Scripts.GameMVP.LevelLoop.Participants;
using Assets._Scripts.ObjectsScripts.Player;
using Assets._Scripts.ObjectsScripts.Player.Factorys;
using Assets.Scripts.SaveLoad.Data;
using System;
using VContainer.Unity;

namespace Assets._Scripts.EnteryPoints
{
    public sealed class PlayerEnteryPoint : IStartable, IDisposable
    {
        private readonly PlayerFactory _factory;
        private readonly LevelData _levelData;
        private readonly ILevelParticipantRegistry _registry;
        private readonly LevelLoopService _levelLoop;
        private PlayerInstance _player;
        private IDisposable _registration;

        public PlayerEnteryPoint(PlayerFactory factory, LevelData levelData,
            ILevelParticipantRegistry registry, LevelLoopService levelLoop)
        {
            _factory = factory;
            _levelData = levelData;
            _registry = registry;
            _levelLoop = levelLoop;
        }

        public void Start()
        {
            _player = _factory.Create();
            _player.Controller.Load(_levelData);
            _registration = _registry.Register(_player.Controller);
            _player.View.OnDie += _levelLoop.DieRestart;
        }

        public void Dispose()
        {
            if (_player == null)
            {
                return;
            }

            _player.View.OnDie -= _levelLoop.DieRestart;
            _registration?.Dispose();
            _registration = null;
            _player.Dispose();
            _player = null;
        }
    }
}
