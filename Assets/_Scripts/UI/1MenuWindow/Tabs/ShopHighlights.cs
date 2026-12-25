using UnityEngine;
using UnityEngine.UI;

namespace Assets._Scripts.UI._1MenuWindow
{
    // Keep decorative geometry out of pointer hit testing.
    public sealed class ShopHighlights : MaskableGraphic
    {
        private float _nextFrame;
        private ShopHighlights _glint;
        private bool _onStar;
        private float _flash;
        private static readonly Color32 Ray = new(255, 248, 142, 245);
        private static readonly Color32 Clear = new(255, 141, 0, 0);

        public static void Attach(Button button)
        {
            var icon = button.transform.Find("Icon");
            var go = new GameObject("Shop lights", typeof(RectTransform), typeof(CanvasRenderer));
            var lights = go.AddComponent<ShopHighlights>();
            lights.raycastTarget = false;
            var rect = lights.rectTransform;
            rect.SetParent(button.transform, false);
            rect.SetSiblingIndex(icon.GetSiblingIndex());
            rect.sizeDelta = new Vector2(158, 132);
            rect.anchoredPosition = new Vector2(0, 15);
            var glint = new GameObject("Star glint", typeof(RectTransform), typeof(CanvasRenderer))
                .AddComponent<ShopHighlights>();
            lights._glint = glint;
            glint._onStar = true;
            glint.raycastTarget = false;
            glint.rectTransform.SetParent(icon, false);
            glint.rectTransform.sizeDelta = new Vector2(44, 44);
            glint.rectTransform.anchoredPosition = new Vector2(8, -11);
        }

        private void Update()
        {
            if (_onStar || Time.unscaledTime < _nextFrame) return;
            float t = Time.unscaledTime;
            float flash = (t + .6f) % 3.2f;
            if (flash < .55f || _glint._flash < 1f)
            {
                _glint._flash = Mathf.Clamp01(flash / .55f);
                _glint.SetVerticesDirty();
            }
            _nextFrame = Time.unscaledTime + 1f / 24;
            SetVerticesDirty();
        }

        private static Vector2 Direction(float angle) => new(Mathf.Cos(angle), Mathf.Sin(angle));

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_onStar)
            {
                if (_flash > 0 && _flash < 1)
                {
                    float x = Mathf.Lerp(-11, 10, _flash);
                    Spark(mesh, new Vector2(x, 3 + x * .26f), Mathf.Sin(_flash * Mathf.PI) * 13);
                }
                return;
            }
            float t = Time.unscaledTime;
            for (int i = 0; i < 12; i++)
            {
                float angle = t * .54f + i * Mathf.PI / 6;
                int n = mesh.currentVertCount;
                mesh.AddVert(Direction(angle) * 35, Ray, Vector2.zero);
                mesh.AddVert(Direction(angle - .15f) * 78, Clear, Vector2.zero);
                mesh.AddVert(Direction(angle + .15f) * 78, Clear, Vector2.zero);
                mesh.AddTriangle(n, n + 1, n + 2);
            }
            Spark(mesh, new Vector2(-52, 33), 8 + 7 * Mathf.Sin(t * 3));
            Spark(mesh, new Vector2(53, 26), 8 + 7 * Mathf.Sin(t * 3 + 4.2f));
            Spark(mesh, new Vector2(51, -18), 8 + 7 * Mathf.Sin(t * 3 + 7.5f));
        }

        private static void Spark(VertexHelper mesh, Vector2 center, float radius)
        {
            int n = mesh.currentVertCount;
            mesh.AddVert(center, Color.white, Vector2.zero);
            for (int j = 0; j < 8; j++)
            {
                float length = j % 2 == 0 ? radius : radius * .28f;
                mesh.AddVert(center + Direction(j * Mathf.PI / 4) * length, Color.white, Vector2.zero);
            }
            for (int j = 0; j < 8; j++)
                mesh.AddTriangle(n, n + 1 + j, n + 1 + (j + 1) % 8);
        }
    }
}
