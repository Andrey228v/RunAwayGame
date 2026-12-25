using UnityEngine;
using UnityEngine.UI;

namespace Assets._Scripts.UI._2GameHUD
{
    // One UI mesh, independent of the level's time scale.
    public sealed class FinishConfetti : MaskableGraphic
    {
        private static readonly Color32[] Palette =
        {
            new(255,215,32,255), new(255,78,130,255), new(75,255,194,255),
            new(60,198,255,255), new(197,119,255,255), new(255,255,224,255)
        };
        private float _start;

        protected override void OnEnable()
        {
            base.OnEnable();
            _start = Time.unscaledTime;
        }

        private void Update()
        {
            if (Time.unscaledTime - _start > 2.5f) gameObject.SetActive(false);
            else SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            float unit = Mathf.Min(rect.width, rect.height) * .009f;
            float elapsed = Time.unscaledTime - _start;
            for (int i = 0; i < 80; i++)
            {
                float t = elapsed - (i % 7) * .038f;
                if (t <= 0) continue;
                float side = (i & 1) == 0 ? -1 : 1;
                float speed = .91f + (i * 13 % 19) * .033f;
                float y = .17f + speed * t - .71f * t * t;
                if (y < -.03f || y > 1.03f) continue;
                float x = side * (.5f - (.04f + (i * 7 % 17) * .022f) * t);
                float spin = i + t * (4 + i % 8);
                var center = new Vector2(x * rect.width, (y - .5f) * rect.height);
                var axis = new Vector2(Mathf.Sin(spin), Mathf.Cos(spin));
                var right = Vector2.Perpendicular(axis) * (unit * (.13f + .46f * Mathf.Abs(Mathf.Cos(spin * 2))));
                var up = axis * unit * (1 + i % 3 * .26f);
                var color = Palette[(i + i / 6) % Palette.Length];
                int n = mesh.currentVertCount;
                mesh.AddVert(center - right - up, color, Vector2.zero);
                mesh.AddVert(center - right + up, color, Vector2.zero);
                mesh.AddVert(center + right + up, color, Vector2.zero);
                mesh.AddVert(center + right - up, color, Vector2.zero);
                mesh.AddTriangle(n, n+1, n+2);
                mesh.AddTriangle(n, n+2, n+3);
            }
        }
    }
}
