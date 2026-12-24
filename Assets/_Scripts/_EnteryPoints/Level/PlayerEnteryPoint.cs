using Assets._Scripts.GameControllers.GameShop;
using Assets._Scripts.GameMVP;
using Assets._Scripts.GameMVP.LevelLoop.Participants;
using Assets._Scripts.ObjectsScripts.Player;
using Assets._Scripts.ObjectsScripts.Player.Factorys;
using Assets.Scripts.SaveLoad.Data;
using System;
using VContainer.Unity;

namespace Assets._Scripts.EnteryPoints
{
    public sealed class PlayerEnteryPoint : IStartable, ITickable, IDisposable
    {
        private readonly PlayerFactory _factory;
        private readonly LevelData _levelData;
        private readonly ILevelParticipantRegistry _registry;
        private readonly LevelLoopService _levelLoop;
        private readonly ShopController _shop;
        private PlayerCosmetics _cosmetics;
        private PlayerInstance _player;
        private IDisposable _registration;

        public PlayerEnteryPoint(ShopController shop, PlayerFactory factory, LevelData levelData,
            ILevelParticipantRegistry registry, LevelLoopService levelLoop)
        {
            _shop = shop;
            _factory = factory;
            _levelData = levelData;
            _registry = registry;
            _levelLoop = levelLoop;
        }

        public void Start()
        {
            _player = _factory.Create();
            _player.Controller.Load(_levelData);
            _cosmetics = new PlayerCosmetics(_shop, _player.View.transform);
            _registration = _registry.Register(_player.Controller);
            _player.View.OnDie += _levelLoop.DieRestart;
        }

        public void Tick() => _cosmetics?.Tick();

        public void Dispose()
        {
            if (_player == null)
            {
                return;
            }

            _player.View.OnDie -= _levelLoop.DieRestart;
            _registration?.Dispose();
            _registration = null;
            _cosmetics?.Dispose();
            _player.Dispose();
            _player = null;
        }
    }
}
