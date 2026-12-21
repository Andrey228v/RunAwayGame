using Assets._Scripts.ObjectsScripts.Bots.Factorys;
using System;
using System.Collections.Generic;
using VContainer.Unity;

namespace Assets._Scripts.ObjectsScripts.Bots
{
    public sealed class BotsController : IFixedTickable, IDisposable
    {
        private readonly List<Bot> _bots = new();
        private readonly BotFactory _botFactory;

        public BotsController(BotFactory botFactory)
        {
            _botFactory = botFactory;
        }

        public void CreateBot()
        {
            _bots.Add(_botFactory.CreateBot());
        }

        public void FixedTick()
        {
            foreach (var bot in _bots)
            {
                bot.FixedUpdateSM();
            }
        }

        public void Dispose()
        {
            foreach (var bot in _bots)
            {
                bot.Dispose();
            }

            _bots.Clear();
        }
    }
}
