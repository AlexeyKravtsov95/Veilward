using UnityEngine;
using UnityEngine.UI;

namespace Veilward.Presentation
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CampaignRoute : MaskableGraphic
    {
        private Vector2[] _positions;

        internal void SetPositions(Vector2[] positions)
        {
            _positions = positions;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_positions == null) return;
            var rect = GetPixelAdjustedRect();
            for (var index = 1; index < _positions.Length; index++)
            {
                var from = rect.min + Vector2.Scale(rect.size, _positions[index - 1]);
                var to = rect.min + Vector2.Scale(rect.size, _positions[index]);
                DrawSegment(mesh, from, to, 7, new Color32(37, 24, 39, 222));
                DrawSegment(mesh, from, to, 3, color);
            }
        }

        private static void DrawSegment(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color tint)
        {
            const int steps = 24;
            var start = mesh.currentVertCount;
            for (var step = 0; step <= steps; step++)
            {
                var t = (float)step / steps;
                var point = Vector2.Lerp(from, to, t) + Vector2.down * (11 * Mathf.Sin(Mathf.PI * t));
                var direction = to - from + Vector2.down * (11 * Mathf.PI * Mathf.Cos(Mathf.PI * t));
                var normal = new Vector2(-direction.y, direction.x).normalized * (width * .5f);
                mesh.AddVert(point + normal, tint, Vector2.zero);
                mesh.AddVert(point - normal, tint, Vector2.zero);
                if (step == 0) continue;
                var current = start + step * 2;
                mesh.AddTriangle(current - 2, current, current - 1);
                mesh.AddTriangle(current, current + 1, current - 1);
            }
        }
    }
}
