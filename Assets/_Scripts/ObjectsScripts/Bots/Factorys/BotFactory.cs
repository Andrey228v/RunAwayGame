using Assets._Scripts.ObjectsScripts.Bots.BotStateMachine;
using Assets._Scripts.ObjectsScripts.Points;
using Assets.Scripts.Points;
using ECM2;
using System;
using UnityEngine;

namespace Assets._Scripts.ObjectsScripts.Bots.Factorys
{
    public class BotFactory
    {
        private readonly BotStateMachineFactory _botStateMachineFactory;
        private readonly Func<Vector3, NavMeshCharacter> _characterFactory;
        private readonly GamePoints _gamePoints;

        public BotFactory(BotStateMachineFactory botStateMachineFactory, 
            Func<Vector3, NavMeshCharacter> characterFactory, GamePoints gamePoints)
        {
            _botStateMachineFactory = botStateMachineFactory;
            _characterFactory = characterFactory;
            _gamePoints = gamePoints;
        }

        public Bot CreateBot()
        {
            RoadPointAIController roadPointAIController = new RoadPointAIController();
            roadPointAIController.SetRoadPointAIController(_gamePoints);
            Vector3 startPosition = roadPointAIController.GetRandomPosition();
            roadPointAIController.AddPointCounter();
            Vector3 destination = roadPointAIController.GetCurrentPoint();

            var agent = _characterFactory(startPosition);
            var botAISM = _botStateMachineFactory.Create(agent, roadPointAIController);
            return new Bot(agent, botAISM, roadPointAIController, startPosition, destination);
        }
    }
}
