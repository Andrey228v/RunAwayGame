using Assets._Scripts.GameMVP.LevelLoop.Participants;
using Assets.Scripts.SaveLoad.Data;

namespace Assets._Scripts.SaveLoad.Data.Interfaces
{
    public interface IDieRestart : ILevelParticipant
    {
        public void DieRestart(LevelData levelData);
    }
}
