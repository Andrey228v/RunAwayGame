using Cysharp.Threading.Tasks;

namespace Assets._Scripts.SceneLoading
{
    public interface ISceneNavigator
    {
        bool IsLoading { get; }

        UniTask<bool> LoadMenuAsync();
        UniTask<bool> LoadLevelAsync(LevelConfig level);
    }
}
