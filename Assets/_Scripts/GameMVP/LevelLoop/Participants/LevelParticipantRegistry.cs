using Assets._Scripts.SaveLoad.Data.Interfaces;
using Assets.Scripts.SaveLoad.Data;
using System;
using System.Collections.Generic;

namespace Assets._Scripts.GameMVP.LevelLoop.Participants
{
    public sealed class LevelParticipantRegistry :
        ILevelParticipantRegistry, ILevelParticipantOperations, IDisposable
    {
        private readonly List<ILevelParticipant> _participants = new();

        private bool _isDispatching;
        private bool _isDisposed;

        public LevelParticipantRegistry(IReadOnlyList<ILevelParticipant> participants)
        {
            if (participants == null)
            {
                throw new ArgumentNullException(nameof(participants));
            }

            foreach (var participant in participants)
            {
                AddParticipant(participant);
            }
        }

        public IDisposable Register(ILevelParticipant participant)
        {
            AddParticipant(participant);
            return new Registration(this, participant);
        }

        public void SaveAll(LevelData levelData)
        {
            Dispatch<ISave, LevelData>(levelData, static (target, data) => target.Save(data));
        }

        public void LoadAll(LevelData levelData)
        {
            Dispatch<ILoad, LevelData>(levelData, static (target, data) => target.Load(data));
        }

        public void DieRestartAll(LevelData levelData)
        {
            Dispatch<IDieRestart, LevelData>(levelData, static (target, data) => target.DieRestart(data));
        }

        public void FinishAll(LevelData levelData)
        {
            Dispatch<IFinish, LevelData>(levelData, static (target, data) => target.Finish(data));
        }

        public void ResetAll(LevelConfig levelConfig)
        {
            Dispatch<IReset, LevelConfig>(levelConfig, static (target, config) => target.ResetAllObjects(config));
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            EnsureIdle();
            _isDisposed = true;
            _participants.Clear();
        }

        private void Dispatch<TParticipant, TData>(TData data, Action<TParticipant, TData> operation)
            where TParticipant : ILevelParticipant
            where TData : class
        {
            EnsureIdle();

            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            _isDispatching = true;
            try
            {
                foreach (var participant in _participants)
                {
                    if (participant is TParticipant target)
                    {
                        operation(target, data);
                    }
                }
            }
            finally
            {
                _isDispatching = false;
            }
        }

        private void AddParticipant(ILevelParticipant participant)
        {
            EnsureIdle();

            if (participant == null)
            {
                throw new ArgumentNullException(nameof(participant));
            }

            if (FindParticipantIndex(participant) >= 0)
            {
                throw new InvalidOperationException($"{participant.GetType().Name} is already registered.");
            }

            _participants.Add(participant);
        }

        private void RemoveParticipant(ILevelParticipant participant)
        {
            if (_isDisposed)
            {
                return;
            }

            EnsureIdle();
            int index = FindParticipantIndex(participant);
            if (index >= 0)
            {
                _participants.RemoveAt(index);
            }
        }

        private int FindParticipantIndex(ILevelParticipant participant)
        {
            for (int i = 0; i < _participants.Count; i++)
            {
                if (ReferenceEquals(_participants[i], participant))
                {
                    return i;
                }
            }

            return -1;
        }

        private void EnsureIdle()
        {
            if (_isDisposed)
            {
                throw new ObjectDisposedException(nameof(LevelParticipantRegistry));
            }

            if (_isDispatching)
            {
                throw new InvalidOperationException("A level participant operation is already in progress.");
            }
        }

        private sealed class Registration : IDisposable
        {
            private LevelParticipantRegistry _registry;
            private ILevelParticipant _participant;

            public Registration(LevelParticipantRegistry registry, ILevelParticipant participant)
            {
                _registry = registry;
                _participant = participant;
            }

            public void Dispose()
            {
                if (_registry == null)
                {
                    return;
                }

                _registry.RemoveParticipant(_participant);
                _registry = null;
                _participant = null;
            }
        }
    }
}
