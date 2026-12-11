using UnityEngine;
using UnityEngine.UI;

namespace Veilward.Presentation
{
    // Смещает геометрию глифов текста так, чтобы видимый прямоугольник цифр лежал в оптическом центре контейнера.
    public sealed class OpticalTextCentering : BaseMeshEffect
    {
        [SerializeField] private Vector2 opticalBias;

        private Rect _lastCenteredBounds;
        private bool _hasLastBounds;

        internal bool HasCenteredBounds => _hasLastBounds;
        internal Rect LastCenteredBounds => _lastCenteredBounds;

        internal void SetOpticalBias(Vector2 bias)
        {
            if (opticalBias == bias) return;
            opticalBias = bias;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh == null) return;
            var count = vh.currentVertCount;
            if (count < 4)
            {
                _hasLastBounds = false;
                return;
            }

            var minX = float.PositiveInfinity;
            var maxX = float.NegativeInfinity;
            var minY = float.PositiveInfinity;
            var maxY = float.NegativeInfinity;
            var found = false;

            UIVertex v0 = default, v1 = default, v2 = default, v3 = default;
            for (var i = 0; i + 3 < count; i += 4)
            {
                vh.PopulateUIVertex(ref v0, i);
                vh.PopulateUIVertex(ref v1, i + 1);
                vh.PopulateUIVertex(ref v2, i + 2);
                vh.PopulateUIVertex(ref v3, i + 3);
                var qMinX = Mathf.Min(Mathf.Min(v0.position.x, v1.position.x), Mathf.Min(v2.position.x, v3.position.x));
                var qMaxX = Mathf.Max(Mathf.Max(v0.position.x, v1.position.x), Mathf.Max(v2.position.x, v3.position.x));
                var qMinY = Mathf.Min(Mathf.Min(v0.position.y, v1.position.y), Mathf.Min(v2.position.y, v3.position.y));
                var qMaxY = Mathf.Max(Mathf.Max(v0.position.y, v1.position.y), Mathf.Max(v2.position.y, v3.position.y));
                if (qMaxX - qMinX <= 0.001f || qMaxY - qMinY <= 0.001f) continue;

                if (qMinX < minX) minX = qMinX;
                if (qMaxX > maxX) maxX = qMaxX;
                if (qMinY < minY) minY = qMinY;
                if (qMaxY > maxY) maxY = qMaxY;
                found = true;
            }

            if (!found)
            {
                _hasLastBounds = false;
                return;
            }

            var targetCenter = graphic != null ? graphic.rectTransform.rect.center : Vector2.zero;
            var shiftX = targetCenter.x - (minX + maxX) * 0.5f + opticalBias.x;
            var shiftY = targetCenter.y - (minY + maxY) * 0.5f + opticalBias.y;

            UIVertex vertex = default;
            for (var i = 0; i < count; i++)
            {
                vh.PopulateUIVertex(ref vertex, i);
                vertex.position.x += shiftX;
                vertex.position.y += shiftY;
                vh.SetUIVertex(vertex, i);
            }

            _lastCenteredBounds = Rect.MinMaxRect(minX + shiftX, minY + shiftY, maxX + shiftX, maxY + shiftY);
            _hasLastBounds = true;
        }
    }
}
