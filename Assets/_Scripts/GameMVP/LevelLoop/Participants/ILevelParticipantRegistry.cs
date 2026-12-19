using System;

namespace Assets._Scripts.GameMVP.LevelLoop.Participants
{
    public interface ILevelParticipantRegistry
    {
        /// <summary>
        /// Registers a ready participant. Dispose the returned handle to detach it.
        /// Registration and removal must happen outside a participant operation.
        /// </summary>
        IDisposable Register(ILevelParticipant participant);
    }
}
