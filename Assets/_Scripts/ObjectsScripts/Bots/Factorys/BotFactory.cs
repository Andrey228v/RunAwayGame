using Assets._Scripts.ObjectsScripts.Points;
using Assets.Scripts.Points;
using Assets._Scripts.GameControllers.GameShop;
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
        private int _spawnIndex;
        private static readonly string[] Skins = { "street", "pulse", "royal" };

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
            int index = _spawnIndex++;
            if (index % 2 == 0)
                ApplySkin(agent, Skins[index / 2 % Skins.Length]);

            return new Bot(agent, _states.Create(agent), progress);
        }

        private static void ApplySkin(NavMeshCharacter agent, string id)
        {
            var body = agent.GetComponentInChildren<SkinnedMeshRenderer>();
            var skin = Resources.Load<PlayerSkin>("RunShop/Skins/" + id);
            if (!body || !skin) return;

            var bones = body.bones;
            if (!skin.TryApply(body, bones) || !skin.Headgear) return;
            var head = Array.Find(bones, bone => bone && bone.name == "mixamorig:Head");
            if (head) UnityEngine.Object.Instantiate(skin.Headgear, head, false);
        }
    }
}
