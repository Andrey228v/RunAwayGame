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

        private bool _paused, _previousAudio;
        private float _previousScale;

        [UnityEngine.Scripting.Preserve]
        public void SetPlatformPause(string value)
        {
            bool pause = value == "1";
            if (_paused == pause) return;
            _paused = pause;
            if (pause)
            {
                FindAnyObjectByType<UI._2GameHUD.MobileControlsView>()?.CancelTouches();
                _previousScale = Time.timeScale;
                _previousAudio = AudioListener.pause;
                Time.timeScale = 0;
                AudioListener.pause = true;
                PlayerPrefs.Save();
            }
            else
            {
                Time.timeScale = _previousScale;
                AudioListener.pause = _previousAudio;
            }
        }

        [UnityEngine.Scripting.Preserve]
        public void VideoResult(string result) => Assets._Scripts.UI.RewardedVideoButton.Receive(result);

        [UnityEngine.Scripting.Preserve]
        public void PremiumResult(string json) => GameControllers.GameShop.PremiumStore.Receive(json);

        [UnityEngine.Scripting.Preserve]
        public void ReplayReady(string _) => UI._2GameHUD.GameWinPanelView.ResumeReplay();

        [DllImport("__Internal")] private static extern int RunAwayInspectTouch();
        [DllImport("__Internal")] private static extern void RunAwayPose(float x, float y, float z, float yaw, float pitch, float radius);

        // Enabled only by the explicit mobile QA payload. No reporting to analytics.
        private IEnumerator InspectTouch()
        {
            var player = FindAnyObjectByType<PlayerMB>();
            var delay = new WaitForSecondsRealtime(.1f);
            while (player)
            {
                var cam = Camera.main;
                if (cam && !_paused)
                {
                    var p = player.transform.position;
                    var angles = cam.transform.eulerAngles;
                    RunAwayPose(p.x, p.y, p.z, angles.y, angles.x, Vector3.Distance(p, cam.transform.position));
                }
                yield return delay;
            }
        }

        private IEnumerator Start()
        {
            while (SceneManager.loadedSceneCount < SceneManager.sceneCountInBuildSettings ||
                   !Camera.main || !FindAnyObjectByType<PlayerMB>())
                yield return null;
            yield return new WaitForEndOfFrame();
            RunAwayReady();
            if (RunAwayInspectTouch() != 0) StartCoroutine(InspectTouch());
#if RUNAWAY_WEB_TEST
            _ready = RunAwayMeasure() != 0;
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