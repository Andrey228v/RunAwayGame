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

            // A few matching sets, plus runners with a single accessory.
            switch (index % 12)
            {
                case 0: Attach(agent, "frost", "stream"); break;
                case 1: Attach(agent, null, "orbit"); break;
                case 2: Attach(agent, "nova", null); break;
                case 4: Attach(agent, "blaze", "flare"); break;
                case 7: Attach(agent, "frost", null); break;
                case 10: Attach(agent, null, "stream"); break;
            }

            return new Bot(agent, _states.Create(agent), progress);
        }

        private static void Attach(NavMeshCharacter agent, string wings, string trail)
        {
            if (wings != null)
            {
                var body = agent.GetComponentInChildren<SkinnedMeshRenderer>();
                var spine = body ? Array.Find(body.bones, b => b && b.name == "mixamorig:Spine2") : null;
                if (spine) Equip(wings, spine);
            }
            if (trail != null) Equip(trail, agent.transform);
        }

        private static void Equip(string id, Transform anchor)
        {
            var prefab = Resources.Load<GameObject>("RunShop/" + id);
            if (prefab) UnityEngine.Object.Instantiate(prefab, anchor, false);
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
