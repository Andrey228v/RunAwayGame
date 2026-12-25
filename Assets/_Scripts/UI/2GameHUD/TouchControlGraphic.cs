using UnityEngine;
using UnityEngine.UI;

namespace Assets._Scripts.UI._2GameHUD
{
    // Geometry is rebuilt only on layout or input changes. TouchArea owns all pointer events.
    public sealed class TouchControlGraphic : MaskableGraphic
    {
        public enum Part { Pad, Thumb, Jump }
        [SerializeField] private Part _part;
        private bool _pressed;
        private int _direction = -1;
        private static readonly Color32 Ink = new(15, 23, 55, 255);
        private static readonly Color32 White = new(255, 255, 255, 255);
        private const int Segments = 48;

        public bool Pressed
        {
            set
            {
                if (_pressed == value) return;
                _pressed = value;
                SetVerticesDirty();
            }
        }

        public Vector2 Direction
        {
            set
            {
                int next = value.sqrMagnitude < .015f ? -1 :
                    (Mathf.RoundToInt(Mathf.Atan2(value.x, value.y) * 2f / Mathf.PI) + 4) % 4;
                if (_direction == next) return;
                _direction = next;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float unit = rectTransform.rect.width * .005f;
            Vector2 origin = rectTransform.rect.center;
            if (_part != Part.Thumb)
            {
                Disc(mesh, origin, unit * 90, new Color32(16, 36, 76, 158), new Color32(33, 85, 145, 172));
                Ring(mesh, origin, unit * 99, unit * 94, new Color32(13, 30, 65, 225));
                Ring(mesh, origin, unit * 94, unit * 89, new Color32(108, 220, 255, 236));
                Ring(mesh, origin, unit * 89, unit * 86, new Color32(17, 47, 98, 205));
                if (_part == Part.Jump)
                {
                    float scale = unit * (_pressed ? .88f : 1f);
                    if (_pressed) Ring(mesh, origin, 89*unit, 79*unit, new Color32(63, 206, 255, 215));
                    var center = origin + Vector2.down * (_pressed ? 7*unit : 0f);
                    Chevron(mesh, center + Vector2.up * (19*scale), scale, White);
                    Chevron(mesh, center - Vector2.up * (20*scale), scale, new Color32(88, 225, 255, 255));
                    return;
                }
                for (int i = 0; i < 4; i++)
                {
                    Vector2 up = i switch { 0 => Vector2.up, 1 => Vector2.right, 2 => Vector2.down, _ => Vector2.left };
                    Vector2 side = Vector2.Perpendicular(up);
                    var center = origin + up * (unit * 69);
                    var tint = i == _direction ? new Color32(255, 214, 38, 255) : White;
                    if (i == _direction)
                    {
                        for (int j = -5; j < 5; j++)
                        {
                            var a = Axis(i * Segments / 4 + j);
                            var b = Axis(i * Segments / 4 + j + 1);
                            Quad(mesh, origin + a * (95 * unit), origin + b * (95 * unit),
                                origin + b * (87 * unit), origin + a * (87 * unit), tint);
                        }
                    }
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        Vector2 end = center + side * (sign * 16 * unit);
                        Quad(mesh, center + up * (10*unit), end, end - up * (10*unit), center, tint);
                    }
                }
                return;
            }

            float radius = unit * 94;
            var face = origin + Vector2.up * 4 * unit;
            Disc(mesh, origin + Vector2.down * (3 * unit), radius + 3*unit, Ink, Ink);
            Disc(mesh, face, radius, Ink, Ink);
            Disc(mesh, face, radius * .93f, new Color32(18, 90, 195, 255), White);
            Disc(mesh, face, radius * .84f, new Color32(9, 133, 255, 255), new Color32(100, 243, 255, 255));
            Ring(mesh, face, radius * .48f, radius * .39f, new Color32(238, 255, 255, 225));
        }

        private static void Chevron(VertexHelper mesh, Vector2 center, float unit, Color32 tint)
        {
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector2 At(float x, float y) => center + new Vector2(sign*x, y) * unit;
                Quad(mesh, At(0,39), At(55,2), At(55,-34), At(0,1), Ink);
                Quad(mesh, At(0,31), At(48,-1), At(48,-21), At(0,11), tint);
            }
        }

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 tint)
        {
            int n = mesh.currentVertCount;
            mesh.AddVert(a, tint, Vector2.zero);
            mesh.AddVert(b, tint, Vector2.zero);
            mesh.AddVert(c, tint, Vector2.zero);
            mesh.AddVert(d, tint, Vector2.zero);
            mesh.AddTriangle(n, n+1, n+2);
            mesh.AddTriangle(n, n+2, n+3);
        }

        private static Vector2 Axis(int i)
        {
            float angle = i * (2 * Mathf.PI / Segments);
            return new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
        }

        private static void Disc(VertexHelper mesh, Vector2 center, float radius, Color32 bottom, Color32 top)
        {
            int n = mesh.currentVertCount;
            mesh.AddVert(center, Color32.Lerp(bottom, top, .5f), Vector2.zero);
            for (int i = 0; i < Segments; i++)
            {
                Vector2 v = Axis(i);
                mesh.AddVert(center + v * radius, Color32.Lerp(bottom, top, .5f + .5f * v.y), Vector2.zero);
            }
            for (int i = 0; i < Segments; i++)
                mesh.AddTriangle(n, n+1+i, n+1+(i+1)%Segments);
        }

        private static void Ring(VertexHelper mesh, Vector2 center, float outer, float inner, Color32 tint)
        {
            int n = mesh.currentVertCount;
            for (int i = 0; i < Segments; i++)
            {
                Vector2 v = Axis(i);
                mesh.AddVert(center + v * outer, tint, Vector2.zero);
                mesh.AddVert(center + v * inner, tint, Vector2.zero);
            }
            for (int i = 0; i < Segments; i++)
            {
                int a = n + 2*i, b = n + 2*((i+1)%Segments);
                mesh.AddTriangle(a,b,b+1);
                mesh.AddTriangle(a,b+1,a+1);
            }
        }
    }
}
