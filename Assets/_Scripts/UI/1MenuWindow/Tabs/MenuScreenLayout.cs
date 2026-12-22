using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Screen = UnityEngine.Device.Screen;

namespace Assets._Scripts.UI._1MenuWindow
{
    // Keep each page inside the usable screen, but let its background fill the display.
    internal sealed class MenuScreenLayout
    {
        private readonly RectTransform[] _pages;
        private readonly RectTransform[] _backgrounds;
        private readonly Canvas _canvas;
        private readonly RectTransform[] _settingsOverlays;
        private readonly RectTransform _progress;
        private Rect _lastSafe;
        private Vector2 _lastSize;
        private float _lastScale;

        public MenuScreenLayout(List<GameObject> panels, RectTransform progress,
            Button achievementsBack)
        {
            _pages = panels.ConvertAll(p => (RectTransform)p.transform).ToArray();
            _backgrounds = System.Array.ConvertAll(_pages, p => p.Find("BackGround") as RectTransform);
            _canvas = _pages[0].GetComponentInParent<Canvas>(true);
            _progress = progress;
            var settings = _pages[(int)PageName.Settings];
            _settingsOverlays = new[] { settings.Find("ResetConfirmation") as RectTransform,
                settings.Find("LanguagesTypes") as RectTransform };


            PlaceBackButton((RectTransform)achievementsBack.transform);
            var scroll = _pages[(int)PageName.Achievements].GetComponentInChildren<ScrollRect>(true);
            var list = (RectTransform)scroll.transform;
            list.offsetMin = new Vector2(24, 132);
            list.offsetMax = new Vector2(-24, -120);
        }

        private static void PlaceBackButton(RectTransform button)
        {
            button.anchorMin = button.anchorMax = button.pivot = new Vector2(.5f, 0);
            button.sizeDelta = new Vector2(320, 90);
            button.anchoredPosition = new Vector2(0, 18);
            button.SetAsLastSibling();
        }

        public void Refresh()
        {
            var size = new Vector2(Screen.width, Screen.height);
            var safe = Screen.safeArea;
            float scale = _canvas.scaleFactor;
            if (safe.width <= 0 || safe.height <= 0 || scale <= 0 ||
                (safe == _lastSafe && size == _lastSize && Mathf.Approximately(scale, _lastScale))) return;
            _lastSafe = safe;
            _lastSize = size;
            _lastScale = scale;

            bool compact = safe.width < safe.height * 1.35f;
            for (int i = 0; i < _pages.Length; i++)
            {
                var page = _pages[i];
                float minWidth = i == (int)PageName.Menu ? (compact ? 1120 : 1720) :
                    i == (int)PageName.Achievements ? 1280 : 1100;
                float minHeight = i == (int)PageName.Menu ? 960 : 1080;
                if (i == (int)PageName.Shop)
                {
                    bool portrait = safe.width < safe.height;
                    minWidth = portrait ? 1100f : 1540f;
                    minHeight = portrait ? 1620f : 970f;
                }
                float zoom = Mathf.Max(1f, minWidth * scale / safe.width, minHeight * scale / safe.height);
                page.anchorMin = safe.min / size;
                page.anchorMax = safe.max / size;
                page.sizeDelta = safe.size * ((zoom - 1f) / scale);
                page.localScale = Vector3.one / zoom;
                var background = _backgrounds[i];
                if (background == null) continue;
                background.offsetMin = -safe.min * (zoom / scale);
                background.offsetMax = (size - safe.max) * (zoom / scale);
                if (i == (int)PageName.Settings)
                {
                    foreach (var overlay in _settingsOverlays)
                    {
                        overlay.offsetMin = background.offsetMin;
                        overlay.offsetMax = background.offsetMax;
                        ((RectTransform)overlay.GetChild(0)).anchoredPosition =
                            (safe.center - size * .5f) * (zoom / scale);
                    }
                }
            }

            // Keep the flag clear of the exit and wallet even in portrait.
            float width = _pages[(int)PageName.Menu].rect.width;
            float fit = Mathf.Clamp01((width - 636f) / 548f);
            _progress.localScale = new Vector3(fit, 1, 1);
            _progress.anchoredPosition = new Vector2(Mathf.Min(0, width * .5f - 488f - 248f * fit), -66f);
        }
    }
}
