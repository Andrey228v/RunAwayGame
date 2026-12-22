using Assets.Scripts.SaveLoad.Data;
using System;
namespace Assets._Scripts.GameControllers
{
    public interface IGameLoopService
    {
        event Action<GameSaveData> ProfileResetting;
        void InitializeProfile();
        void LoadProfile();

        // Обновляет текущий профиль в памяти без обращения к хранилищу.
        void CollectProfileData();

        // Собирает данные профиля и записывает их через GameSaveLoadService.
        void SaveNow();
        void ResetProfile();
        void NotifyPlayerDied();
        void NotifyLevelFinished();
    }
}
