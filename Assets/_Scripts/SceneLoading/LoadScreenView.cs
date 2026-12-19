using Assets._Scripts.GameMVP.Language;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets._Scripts.SceneLoading
{
    public sealed class LoadScreenView : MonoBehaviour
    {
        [SerializeField] private Slider _progressBar;
        [SerializeField] private TextMeshProUGUI _statusText;
        [SerializeField] private Canvas _loadingCanvas;

        private int _percent;
        private string _format;

        public void Show(LanguageType language)
        {
            _format = language switch
            {
                LanguageType.Russian => "Загрузка   {0}%",
                LanguageType.Turkish => "Yükleniyor   {0}%",
                _ => "Loading   {0}%"
            };

            _percent = -1;
            _loadingCanvas.gameObject.SetActive(true);
            SetProgress(0f);
        }

        public void SetProgress(float progress)
        {
            progress = Mathf.Clamp01(progress);
            _progressBar.SetValueWithoutNotify(progress);
            int percent = Mathf.FloorToInt(progress * 100f);
            if (_percent != percent)
            {
                _percent = percent;
                _statusText.SetText(_format, (float)percent);
            }
        }

        public void Hide()
        {
            _loadingCanvas.gameObject.SetActive(false);
        }
    }
}
