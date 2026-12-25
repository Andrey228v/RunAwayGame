using UnityEngine;
using UnityEngine.UI;

namespace Assets._Scripts.GameControllers.GameShop.Views
{
    // Trace the two badges in the same atlas as the three illustrations.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class PremiumBadge : MaskableGraphic
    {
        private static readonly Vector2[] Crown =
        {
            new(1052, 60), new(1060, 57), new(1080, 69), new(1096, 51), new(1105, 51),
            new(1121, 69), new(1140, 57), new(1150, 60), new(1140, 105), new(1136, 111),
            new(1064, 111), new(1060, 105)
        };
        private static readonly Vector2[] Shield =
        {
            new(234, 836), new(269, 816), new(277, 816), new(310, 835), new(309, 860),
            new(302, 874), new(274, 895), new(246, 880), new(236, 864)
        };

        private Texture _texture;
        private bool _crown;
        public override Texture mainTexture => _texture;

        public void SetArt(Texture atlas, bool crown)
        {
            raycastTarget = false;
            _texture = atlas;
            _crown = crown;
            SetAllDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!_texture) return;
            var points = _crown ? Crown : Shield;
            var origin = _crown ? new Vector2(1101, 81) : new Vector2(272, 855);
            Add(_crown ? new Vector2(1101, 94) : origin);
            foreach (var p in points) Add(p);
            for (int i = 0; i < points.Length; i++) mesh.AddTriangle(0, i + 1, (i + 1) % points.Length + 1);

            void Add(Vector2 p)
            {
                var delta = p - origin;
                mesh.AddVert(new Vector2(delta.x, -delta.y), color, new Vector2(p.x / 1672f, 1f - p.y / 941f));
            }
        }
    }
}