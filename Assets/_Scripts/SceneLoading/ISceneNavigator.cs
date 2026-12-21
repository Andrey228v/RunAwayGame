using Cysharp.Threading.Tasks;

namespace Assets._Scripts.SceneLoading
{
    public interface ISceneNavigator
    {
        bool IsLoading { get; }

        UniTask<bool> LoadHubAsync();
        UniTask<bool> LoadLevelAsync(LevelConfig level);
    }
}
