using System;

namespace Assets._Scripts.ObjectsScripts.UI.GamePanel
{
    public enum WindowType
    {
        InterfacePanel = 0,
        MenuPanel = 1,
        WinPanel = 2,
        MenuPage = 3,
    }

    public class GamePanelModel
    {
        public WindowType Current { get; private set; } = WindowType.InterfacePanel;

        public int Reached { get; private set; }
        public int Total { get; private set; }
        public event Action<int, int> ProgressChanged;

        public void SetProgress(int reached, int total)
        {
            if (Reached == reached && Total == total) return;
            Reached = reached;
            Total = total;
            ProgressChanged?.Invoke(reached, total);
        }

        public event Action<WindowType> OnWindowChange;

        public void SetWindow(WindowType windowType) 
        {
            Current = windowType;
            OnWindowChange?.Invoke(windowType);
        }
    }
}
