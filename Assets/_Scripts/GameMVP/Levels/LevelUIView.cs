using System;
using UnityEngine;
using UnityEngine.UI;

namespace Assets._Scripts.GameMVP.Levels
{
    [RequireComponent(typeof(Button))]
    public sealed class LevelUIView : MonoBehaviour
    {
        [SerializeField] private LevelConfig _level;
        private Button _button;

        public LevelConfig Level => _level;
        public event Action<LevelConfig> Selected;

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
