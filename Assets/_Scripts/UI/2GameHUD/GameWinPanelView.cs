using TMPro;
using Assets._Scripts.ObjectsScripts.UI.GamePanel;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace Assets._Scripts.UI._2GameHUD
{
    public class GameWinPanelView : MonoBehaviour, IPanel
    {
        [SerializeField] private TextMeshProUGUI _resultTime;

        [SerializeField] private TextMeshProUGUI _personalBest;

        [Header("Buttons")]
        [SerializeField] private Button _backToMenuButton;
        [SerializeField] private Button _reloudButton;

        public event Action OnButtonBackToMenuClick;
        public event Action<WindowType> OnButtonBackToGameClick;

        public bool IsVisible { get; private set; }

        public string Name {  get;  set; } 

#if UNITY_EDITOR
        public void OnValidate()
        {
            if (_backToMenuButton == null)
            {
                Debug.LogError($"{gameObject.name}: _backToMenuButton is not set!", this);
            }

            if (_reloudButton == null)
            {
                Debug.LogError($"{gameObject.name}: _reloudButton is not set!", this);
            }
        }
#endif

        private void OnEnable()
        {
            _backToMenuButton.onClick.AddListener(ClickBackToMenu);
            _reloudButton.onClick.AddListener(ClickBackToGame);
        }

        private void OnDisable()
        {
            _backToMenuButton.onClick.RemoveListener(ClickBackToMenu);
            _reloudButton.onClick.RemoveListener(ClickBackToGame);
        }

        public void SetPersonalBest(string label, int centiseconds)
        {
            _personalBest.text = $"{label}  {LevelTimeText.PersonalBest(centiseconds)}";
        }

        public void SetTime(char[] buffer, int length)
        {
            _resultTime.SetCharArray(buffer, 0, length);
        }

        public void Show()
        {
            gameObject.SetActive(true);
            IsVisible = true;
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            IsVisible = false;
        }

        private void ClickBackToMenu()
        {
            OnButtonBackToMenuClick?.Invoke();
        }

        private void ClickBackToGame()
        {
            OnButtonBackToGameClick?.Invoke(WindowType.InterfacePanel);
        }
    }
}
