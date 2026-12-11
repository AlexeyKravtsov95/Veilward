using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Veilward.Presentation
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CampaignRoute : MaskableGraphic
    {
        private static readonly Color32 BackingColor = new Color32(10, 17, 36, 215);
        private static readonly Color32 UnlockedColor = new Color32(236, 198, 122, 255);
        private static readonly Color32 LockedColor = new Color32(124, 152, 200, 235);

        private readonly List<Vector2> _points = new List<Vector2>(48);
        private Vector2[] _positions;
        private bool[] _unlocked;

        internal void SetRoute(Vector2[] positions, bool[] unlocked)
        {
            _positions = positions;
            _unlocked = unlocked;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_positions == null || _positions.Length < 2) return;
            var rect = GetPixelAdjustedRect();
            if (rect.width <= 0f || rect.height <= 0f) return;

            for (var index = 1; index < _positions.Length; index++)
            {
                var from = rect.min + Vector2.Scale(rect.size, _positions[index - 1]);
                var to = rect.min + Vector2.Scale(rect.size, _positions[index]);
                BuildSegmentPoints(rect, from, to, index);
                var segmentUnlocked = _unlocked != null && index < _unlocked.Length && _unlocked[index - 1] && _unlocked[index];
                var tint = segmentUnlocked ? UnlockedColor : LockedColor;
                DrawPolyline(mesh, _points, 6.2f, BackingColor);
                DrawPolyline(mesh, _points, 2.7f, tint);
            }
        }

        private void BuildSegmentPoints(Rect rect, Vector2 from, Vector2 to, int segmentIndex)
        {
            _points.Clear();
            // Плавный разворот у правого края между верхним рядом (1–5) и нижним рядом (6–10).
            var isRowTurn = segmentIndex == 5 || Mathf.Abs(from.y - to.y) > rect.height * 0.22f;
            if (!isRowTurn)
            {
                _points.Add(from);
                _points.Add(to);
                return;
            }

            var rightEdge = Mathf.Min(rect.xMax - 12f, Mathf.Max(from.x, to.x) + rect.width * 0.132f);
            var availableX = Mathf.Max(8f, rightEdge - Mathf.Max(from.x, to.x));
            var verticalSpan = Mathf.Abs(from.y - to.y);
            var radius = Mathf.Min(verticalSpan * 0.48f, availableX * 0.85f);
            var dirY = to.y < from.y ? -1f : 1f;
            var arcCenterX = rightEdge - radius;
            var topArcCenterY = from.y + dirY * radius;
            var botArcCenterY = to.y - dirY * radius;

            _points.Add(from);
            if (arcCenterX > from.x + 0.5f)
                _points.Add(new Vector2(arcCenterX, from.y));

            const int arcSteps = 16;
            var startAngle = dirY < 0f ? Mathf.PI * 0.5f : -Mathf.PI * 0.5f;
            for (var step = 0; step <= arcSteps; step++)
            {
                var t = step / (float)arcSteps;
                var angle = Mathf.Lerp(startAngle, 0f, t);
                _points.Add(new Vector2(arcCenterX + Mathf.Cos(angle) * radius, topArcCenterY + Mathf.Sin(angle) * radius));
            }

            var endAngle = dirY < 0f ? -Mathf.PI * 0.5f : Mathf.PI * 0.5f;
            for (var step = 0; step <= arcSteps; step++)
            {
                var t = step / (float)arcSteps;
                var angle = Mathf.Lerp(0f, endAngle, t);
                _points.Add(new Vector2(arcCenterX + Mathf.Cos(angle) * radius, botArcCenterY + Mathf.Sin(angle) * radius));
            }

            if (arcCenterX > to.x + 0.5f)
                _points.Add(new Vector2(arcCenterX, to.y));
            _points.Add(to);
        }

        private static void DrawPolyline(VertexHelper mesh, List<Vector2> points, float width, Color tint)
        {
            if (points.Count < 2) return;
            var halfWidth = width * 0.5f;
            var startVertex = mesh.currentVertCount;
            var added = 0;

            for (var i = 0; i < points.Count; i++)
            {
                if (i > 0 && (points[i] - points[i - 1]).sqrMagnitude < 0.01f) continue;

                Vector2 tangent;
                if (i == 0)
                {
                    tangent = (points[1] - points[0]).normalized;
                }
                else if (i == points.Count - 1)
                {
                    tangent = (points[i] - points[i - 1]).normalized;
                }
                else
                {
                    var prev = (points[i] - points[i - 1]).normalized;
                    var next = (points[i + 1] - points[i]).normalized;
                    var sum = prev + next;
                    tangent = sum.sqrMagnitude > 0.0001f ? sum.normalized : next;
                }

                var normal = new Vector2(-tangent.y, tangent.x) * halfWidth;
                mesh.AddVert(points[i] + normal, tint, Vector2.zero);
                mesh.AddVert(points[i] - normal, tint, Vector2.zero);
                if (added > 0)
                {
                    var current = startVertex + added * 2;
                    mesh.AddTriangle(current - 2, current, current - 1);
                    mesh.AddTriangle(current, current + 1, current - 1);
                }
                added++;
            }
        }
    }
}
