using Assets._Scripts.ObjectsScripts.Points;
using Assets.Scripts.Points;
using ECM2;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Assets._Scripts.ObjectsScripts.Bots.Factorys
{
    public sealed class BotFactory
    {
        private readonly BotStateMachineFactory _states;
        private readonly Func<Vector3, NavMeshCharacter> _spawn;
        private readonly GamePoints _points;
        private readonly NavMeshAgent _prefabAgent;
        private List<Vector3> _route;

        public BotFactory(BotStateMachineFactory states, Func<Vector3, NavMeshCharacter> spawn,
            GamePoints points, NavMeshCharacter prefab)
        {
            _states = states;
            _spawn = spawn;
            _points = points;
            _prefabAgent = prefab.GetComponent<NavMeshAgent>();
        }

        public IReadOnlyList<Vector3> Route =>
            _route ??= RoadPointAIController.Build(_points.BotsRoad, _prefabAgent);

        public Bot CreateBot(int marker)
        {
            var progress = new RoadPointAIController(Route, marker);
            var agent = _spawn(progress.SafePoint);
            return new Bot(agent, _states.Create(agent), progress);
        }
    }
}
