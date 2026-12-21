using Assets._Scripts.GameMVP;
using Assets._Scripts.ObjectsScripts.Coins;
using Assets._Scripts.ObjectsScripts.Points.CheckPoint;
using System;
using UnityEngine;
using VContainer.Unity;

namespace Assets._Scripts.Audio
{
    public sealed class LevelAudio : IInitializable, IDisposable
    {
        private readonly AudioManager _audio;
        //private readonly CoinController _coins;
        //private readonly CheckPointsController _checkpoints;
        private readonly LevelLoopService _loop;

        public LevelAudio(AudioManager audio, 
            //CoinController coins,
            //CheckPointsController checkpoints, 
            LevelLoopService loop)
        {
            _audio = audio;
            //_coins = coins;
            //_checkpoints = checkpoints;
            _loop = loop;
        }

        public void Initialize()
        {
            //_coins.CoinCollected += OnCoinCollected;
            //_checkpoints.CheckPointReached += OnCheckpointReached;
            _loop.LevelFinished += _audio.PlayFinish;
        }

        public void Dispose()
        {
            //_coins.CoinCollected -= OnCoinCollected;
            //_checkpoints.CheckPointReached -= OnCheckpointReached;
            _loop.LevelFinished -= _audio.PlayFinish;
            _audio.StopEffects();
        }

        private void OnCoinCollected(int amount)
        {
            if (_loop.State == LevelState.Playing && amount > 0)
            {
                _audio.PlayCoin();
            }
        }

        private void OnCheckpointReached(Vector3 _)
        {
            if (_loop.State == LevelState.Playing)
            {
                _audio.PlayCheckpoint();
            }
        }
    }
}
