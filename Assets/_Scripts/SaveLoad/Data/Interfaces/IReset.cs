using Assets._Scripts.GameMVP.LevelLoop.Participants;

namespace Assets._Scripts.SaveLoad.Data.Interfaces
{
    public interface IReset : ILevelParticipant
    {
        public void ResetAllObjects(LevelConfig config);
    }
}
