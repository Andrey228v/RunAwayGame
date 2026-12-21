using Assets._Scripts.UI._1MenuWindow;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts.UI
{
    public sealed class GamePanelView : MonoBehaviour, IWalletView
    {
        [Header("HUD")]
        public GameObject Controls;
        public Text Coins, Cups, Progress, Hint;
        public Button Awards, Settings, Sound, Home, Exit;
        public Sprite Audible, Muted;

        [Header("Dialog")]
        public GameObject Overlay, Options, Achievements;
        public RectTransform Card;
        public Text Title, Message;
        public Button Confirm, Cancel, Close;
        public Button[] Rewards;

        [Header("Settings")]
        public Slider Music, Effects, Sensitivity;
        public Text MusicTitle, EffectsTitle, SensitivityTitle;
        public Button CameraMode, Language, ResetProfile;

        public void SetCoinsCountText(int actualCoin, int addCoin) => Coins.text = actualCoin.ToString();
        public void SetGobeletsCountText(int actualGobelets, int addGobelets) => Cups.text = actualGobelets.ToString();

        public void SetCourse(bool active, int reached, int total)
        {
            Home.gameObject.SetActive(active);
            Exit.GetComponent<RectTransform>().anchoredPosition = new Vector2(60, active ? -174 : -87);
            Progress.transform.parent.gameObject.SetActive(active && total > 0);
            Progress.text = $"{reached} / {total}";
        }

        public void ShowWindow(string title, float height, GameObject content = null)
        {
            Controls.SetActive(false);
            Overlay.SetActive(true);
            Card.sizeDelta = new Vector2(620, height);
            Title.text = title;
            Options.SetActive(content == Options);
            Achievements.SetActive(content == Achievements);
            Close.gameObject.SetActive(content != null);
            Message.gameObject.SetActive(content == null);
            Confirm.gameObject.SetActive(content == null);
            Cancel.gameObject.SetActive(false);
        }

        public void HideWindow()
        {
            Overlay.SetActive(false);
            Controls.SetActive(true);
        }

        public static void Label(Button button, string text) => button.GetComponentInChildren<Text>(true).text = text;
    }
}
