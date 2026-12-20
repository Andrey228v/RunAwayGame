using Assets._Scripts.ObjectsScripts.StateMachines.Player;
using Assets._Scripts.SaveLoad.Data.Interfaces;
using Assets.Scripts.SaveLoad;
using Assets.Scripts.SaveLoad.Data;
using ECM2;
using System;
using UnityEngine;
using VContainer.Unity;

namespace Assets._Scripts.ObjectsScripts.Player
{
    public class PlayerController : IFixedTickable, ISave, ILoad, IDieRestart, IFinish, IReset, IDisposable
    {
        private UnitStateMachine _playerStateMachine;
        private Character _character;
        private PlayerMB _playerMB; //view
        private bool _isDisposed = false;

        public PlayerMB PlayerMB => _playerMB;

        public void Initialization(LevelData levelData)
        {
            if(levelData.PlayerData == null)
            {
                levelData.PlayerData = new PlayerData();
            }
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            _playerStateMachine?.Dispose();
            _playerMB = null;

            _playerStateMachine = null;
            _character = null;
        }

        public void FixedTick()
        {
            if (_character != null && !_character.isPaused)
            {
                _playerStateMachine?.FixedTick();
            }
        }

        public void SetPlayerStateMachine(UnitStateMachine playerStateMachine)
        {
            _playerStateMachine = playerStateMachine;
        }

        public void SetCharacter(Character character)
        {
            _character = character;
        }

        public void SetPlayerMB(PlayerMB playerMB)
        {
            _playerMB = playerMB;
        }

        public void Finish(LevelData levelData)
        {
            Reset();
            _character.Pause(true);
            _character.transform.SetLocalPositionAndRotation(levelData.LastCheckPointPosition.position, levelData.LastCheckPointPosition.rotation);
        }

        public void DieRestart(LevelData levelData)
        {
            Reset();
            _playerMB.transform.SetLocalPositionAndRotation(levelData.LastCheckPointPosition.position, levelData.LastCheckPointPosition.rotation);
        }

        public void Save(LevelData levelData)
        {
            levelData.PlayerData.PlayerPosition = _character.transform.position;
            levelData.PlayerData.PlayerRotation = _character.transform.rotation;
        }

        public void Load(LevelData levelData)
        {
            Initialization(levelData);
            _character.transform.SetLocalPositionAndRotation(levelData.LastCheckPointPosition.position, levelData.LastCheckPointPosition.rotation);
            if (_character.isPaused)
            {
                _playerStateMachine.Restart();
                _character.Pause(false);
            }
        }

        private void Reset()
        {
            if (_playerStateMachine != null)
            {
                _playerStateMachine.Restart();
            }

            if (_character != null)
            {
                _character.SetVelocity(Vector3.zero);
                _character.StopJumping();

                _character.SetMovementMode(Character.MovementMode.Falling);
            }
        }

        //Сброска при удалении сохранения...
        public void ResetAllObjects(LevelConfig config)
        {
            Reset();
        }
    }
}
