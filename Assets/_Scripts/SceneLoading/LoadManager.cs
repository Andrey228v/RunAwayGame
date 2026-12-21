using UnityEngine.SceneManagement;

namespace Assets._Scripts.SceneLoading
{
    public sealed class LoadManager
    {
        private bool _started;

        public void LoadSceneAsync(SceneGroupHandle scenes)
        {
            if (_started)
            {
                return;
            }

            _started = true;

            foreach (SceneWrapper sceneref in scenes.scenesNames)
            {
                SceneManager.LoadSceneAsync(sceneref.scene.BuildIndex, LoadSceneMode.Additive);
            }
        }
    }
}
