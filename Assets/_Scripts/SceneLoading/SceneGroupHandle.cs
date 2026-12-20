using System;
using System.Collections.Generic;

namespace Assets._Scripts.SceneLoading
{
    [Serializable]
    public class SceneGroupHandle
    {
        public string groupName;
        public LevelConfig level;
        public List<SceneWrapper> scenesNames;
    }
}
