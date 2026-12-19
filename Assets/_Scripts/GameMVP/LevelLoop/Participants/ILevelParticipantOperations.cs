using Assets.Scripts.SaveLoad.Data;

namespace Assets._Scripts.GameMVP.LevelLoop.Participants
{
    public interface ILevelParticipantOperations
    {
        void SaveAll(LevelData levelData);
        void LoadAll(LevelData levelData);
        void DieRestartAll(LevelData levelData);
        void FinishAll(LevelData levelData);
        void ResetAll(LevelConfig levelConfig);
    }
}
