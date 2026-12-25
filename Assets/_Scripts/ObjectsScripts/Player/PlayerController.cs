using Assets._Scripts.ObjectsScripts.StateMachines.Player;
using Assets._Scripts.SaveLoad.Data.Interfaces;
using Assets.Scripts.SaveLoad;
using Assets.Scripts.SaveLoad.Data;
using ECM2;
using Assets._Scripts.ObjectsScripts.Points.CheckPoint;
using Assets._Scripts.ObjectsScripts.UI.GamePanel;
using System;
using UnityEngine;
using VContainer.Unity;

namespace Assets._Scripts.ObjectsScripts.Player
{
    public class PlayerController : IFixedTickable, ISave, ILoad, IDieRestart, IFinish, IReset, IDisposable
    {
        private readonly CheckPointsController _points;
        private readonly GamePanelModel _windows;

        public PlayerController(CheckPointsController points, GamePanelModel windows)
        {
            _points = points;
            _windows = windows;
        }

        private UnitStateMachine _playerStateMachine;
        private Character _character;
        private float _baseSpeed, _baseJump;
        private PlayerMB _playerMB; //view
        private bool _isDisposed = false;

        public PlayerMB PlayerMB => _playerMB;

        public float GroundSpeed
        {
            get
            {
                if (_character == null || _character.isPaused || !_character.IsGrounded())
                {
                    return 0f;
                }

                var velocity = _character.velocity;
                return new Vector2(velocity.x, velocity.z).magnitude;
            }
        }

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
                if (_windows.Current == WindowType.InterfacePanel && _playerStateMachine?.HasRunInput == true)
                    _points.RecordInput();
                _playerStateMachine?.FixedTick();
            }
        }

        internal void Bind(Character character, PlayerMB player, UnitStateMachine stateMachine)
        {
            _character = character;
            _baseSpeed = character.maxWalkSpeed;
            _baseJump = character.jumpImpulse;
            _playerMB = player;
            _playerStateMachine = stateMachine;
        }

        public void Finish(LevelData levelData)
        {
            Reset();
            levelData.PlayerData.FinishBoost = levelData.PlayerData.NextBoost;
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
            int rank = Mathf.Max(0, levelData.PlayerData.FinishBoost);
            _character.maxWalkSpeed = _baseSpeed * (1 + rank * PlayerData.SpeedPercent * .01f);
            // Ballistic height scales with the square of the launch speed.
            _character.jumpImpulse = _baseJump * Mathf.Sqrt(1 + rank * PlayerData.HeightPercent * .01f);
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
