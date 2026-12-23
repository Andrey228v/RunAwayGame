#if UNITY_WEBGL && !UNITY_EDITOR
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.SceneManagement;
using Assets._Scripts.ObjectsScripts.Player;

namespace Assets._Scripts.SceneLoading
{
    public sealed class WebGameReady : MonoBehaviour
    {
        [DllImport("__Internal")] private static extern void RunAwayReady();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var host = new GameObject(nameof(WebGameReady));
            DontDestroyOnLoad(host);
            host.AddComponent<WebGameReady>();
        }

        private IEnumerator Start()
        {
            while (SceneManager.loadedSceneCount < SceneManager.sceneCountInBuildSettings ||
                   !Camera.main || !FindAnyObjectByType<PlayerMB>())
                yield return null;
            yield return new WaitForEndOfFrame();
            RunAwayReady();
#if RUNAWAY_WEB_TEST
            if (RunAwayMeasure() == 0) { Destroy(gameObject); yield break; }
            _ready = true;
#else
            Destroy(gameObject);
#endif
        }

#if RUNAWAY_WEB_TEST
        [DllImport("__Internal")] private static extern int RunAwayMeasure();
        [DllImport("__Internal")] private static extern void RunAwayFrame(int bots, int coins, double allocated);
        private bool _ready;
        private float _next;
        private void LateUpdate()
        {
            if (!_ready) return;
            if (Time.realtimeSinceStartup < _next)
            {
                RunAwayFrame(-1, -1, 0);
                return;
            }
            _next = Time.realtimeSinceStartup + 2;
            RunAwayFrame(FindObjectsByType<ObjectsScripts.Bots.BotMB>().Length,
                FindObjectsByType<ObjectsScripts.Coins.CoinView>().Length,
                UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong());
        }
#endif
    }
}
#endif