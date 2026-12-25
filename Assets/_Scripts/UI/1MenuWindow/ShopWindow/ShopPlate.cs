using UnityEngine;
using UnityEngine.UI;

namespace Assets._Scripts.GameControllers.GameShop.Views
{
    // One UI mesh per beveled panel. No extra materials or render textures.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class ShopPlate : MaskableGraphic
    {
        private Color32 _top, _bottom, _rim;
        private float _radius;
        private const int Steps = 6;
        private const int Count = 4 * (Steps + 1);

        public void Style(Color32 top, Color32 bottom, Color32 rim, float radius)
        {
            _top = top;
            _bottom = bottom;
            _rim = rim;
            _radius = radius;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect bounds = rectTransform.rect;
            if (bounds.width < 18 || bounds.height < 18) return;
            Color32 ink = new(18, 8, 41, 255);
            Ring(0, ink, ink);
            Ring(3, ink, ink);
            Ring(3, Color.Lerp(_rim, Color.white, .4f), _rim);
            Ring(7, _rim, _rim);
            Ring(7, Color.Lerp(_top, Color.white, .24f), _bottom);
            Ring(11, _top, _bottom);
            int start = mesh.currentVertCount - Count;
            for (int i = 1; i < Count - 1; i++) mesh.AddTriangle(start, start + i + 1, start + i);

            void Ring(float inset, Color high, Color low)
            {
                int first = mesh.currentVertCount;
                float r = Mathf.Max(0, _radius - inset);
                for (int corner = 0; corner < 4; corner++)
                {
                    var center = new Vector2(corner is 0 or 3 ? bounds.xMax - _radius : bounds.xMin + _radius,
                        corner < 2 ? bounds.yMax - _radius : bounds.yMin + _radius);
                    for (int j = 0; j <= Steps; j++)
                    {
                        float angle = (corner + j / (float)Steps) * Mathf.PI * .5f;
                        var p = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
                        mesh.AddVert(p, Color.Lerp(low, high, Mathf.InverseLerp(bounds.yMin, bounds.yMax, p.y)) * color, Vector2.zero);
                    }
                }
                if (first == 0) return;
                for (int i = 0; i < Count; i++)
                {
                    int a = first + i, b = first + (i + 1) % Count;
                    mesh.AddTriangle(a - Count, a, b);
                    mesh.AddTriangle(a - Count, b, b - Count);
                }
            }
        }
    }
}