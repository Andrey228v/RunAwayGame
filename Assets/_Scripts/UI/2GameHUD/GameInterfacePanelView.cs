using Assets._Scripts.UI;
using Assets._Scripts.Utilites.Loger;
using System;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Assets.Scripts.UI
{
    public class GameInterfacePanelView : MonoBehaviour, IPanel
    {
        [Header("Buttons")]
        [SerializeField] private Button _loadButton;

        private IGameLogger _gameLogger;

        public bool IsVisible { get; private set; }

        public event Action OnLoadButtonClick;


#if UNITY_EDITOR
        public void OnValidate()
        {
            if (_loadButton == null)
            {
                Debug.LogError($"{gameObject.name}: _loadButton is not set!", this);
            }
        }
#endif

        [Inject]
        public void Construct(IGameLogger gameLogger)
        {
            _gameLogger = gameLogger;
        }

        private void OnEnable()
        {
            _loadButton.onClick.AddListener(ClickLoadButton);
        }

        private void OnDisable()
        {
            _loadButton.onClick.RemoveListener(ClickLoadButton);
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

        private void ClickLoadButton()
        {
            _gameLogger.Log("ClickLoadButton", "Event");
            OnLoadButtonClick?.Invoke();
        }
    }
}
