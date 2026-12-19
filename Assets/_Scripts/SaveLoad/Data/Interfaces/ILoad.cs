using Assets._Scripts.GameMVP.LevelLoop.Participants;
using Assets.Scripts.SaveLoad.Data;

namespace Assets._Scripts.SaveLoad.Data.Interfaces
{
    public interface ILoad : ILevelParticipant
    {
        public void Load(LevelData levelData);
    }
}
