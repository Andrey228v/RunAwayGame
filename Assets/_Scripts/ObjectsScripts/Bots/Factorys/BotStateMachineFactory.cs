using Assets._Scripts.ObjectsScripts.Bots.BotStateMachine;
using ECM2;

namespace Assets._Scripts.ObjectsScripts.Bots.Factorys
{
    public class BotStateMachineFactory
    {
        private int _nextBot;

        public BotAISM Create(NavMeshCharacter agent)
        {
            // Spread consecutive spawns across the range, even with a small population.
            float confidence = UnityEngine.Mathf.Repeat(++_nextBot * 0.618034f, 1f);
            return new BotAISM(agent, confidence);
        }
    }
}
