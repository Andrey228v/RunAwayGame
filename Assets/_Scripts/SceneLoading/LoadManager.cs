using Assets._Scripts.SaveLoad.Service;
using Assets._Scripts.Utilites.Loger;
using Eflatun.SceneReference;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.SceneManagement;

namespace Assets._Scripts.SceneLoading
{
    public class LoadManager : IDisposable
    {
        private Dictionary<string, Scene> _loadsScenes;
        
        public LoadManager(LoadScreenView loadScreenView, 
            GameSaveLoadService gameSaveLoadService,
            IGameLogger gameLogger)
        {
            _loadsScenes = new Dictionary<string, Scene>();
        }

        public void Dispose()
        {
            foreach (string key in _loadsScenes.Keys)
            {
                Scene scene = _loadsScenes[key];

                if (scene.IsValid())
                {
                    SceneManager.UnloadSceneAsync(scene);
                }
            }
            _loadsScenes.Clear();
        }

        public void LoadScene(SceneGroupHandle sceneGroup)
        {
            UnloadCurrentContent();
            LoadNewContent(sceneGroup);
        }


        private void UnloadCurrentContent()
        {
            List<string> keys = _loadsScenes.Keys.ToList(); // Копия. Оказывается напрямую удалять нельзя ......

            foreach (string key in keys)
            {
                if (_loadsScenes.TryGetValue(key, out Scene scene) && scene.IsValid())
                {
                    SceneManager.UnloadSceneAsync(scene);
                }
                _loadsScenes.Remove(key);
            }

            //Resources.UnloadUnusedAssets();
        }

        private void LoadNewContent(SceneGroupHandle sceneGroup)
        {

            foreach (SceneWrapper sceneWrapper in sceneGroup.scenesNames)
            {
                SceneReference scene = sceneWrapper.scene;

                SceneManager.LoadScene(scene.BuildIndex, LoadSceneMode.Additive);

                _loadsScenes.Add(sceneWrapper.Name, scene.LoadedScene);
            }
        }
    }
}
