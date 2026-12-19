using Assets._Scripts.GameMVP.LevelLoop.Participants;
using Assets.Scripts.SaveLoad.Data;

namespace Assets._Scripts.SaveLoad.Data.Interfaces
{
    public interface IFinish : ILevelParticipant
    {
        public void Finish(LevelData levelData);
    }
}
