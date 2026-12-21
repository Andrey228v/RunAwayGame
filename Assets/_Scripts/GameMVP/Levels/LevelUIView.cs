using Assets._Scripts.UI;
using TMPro;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace Assets._Scripts.GameMVP.Levels
{
    [RequireComponent(typeof(Button))]
    public sealed class LevelUIView : MonoBehaviour
    {
        [SerializeField] private LevelConfig _level;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _recordLabel;
        [SerializeField] private TextMeshProUGUI _bestTime;
        private Button _button;

        public LevelConfig Level => _level;
        public event Action<LevelConfig> Selected;

        public void SetRecordLabel(string label)
        {
            _recordLabel.text = label;
        }

        public void SetBestTime(int centiseconds)
        {
            _title.text = _level.LevelName;
            _bestTime.text = LevelTimeText.PersonalBest(centiseconds);
        }

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            _button.onClick.AddListener(SelectLevel);
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(SelectLevel);
        }

        private void SelectLevel()
        {
            Selected?.Invoke(_level);
        }
    }
}
