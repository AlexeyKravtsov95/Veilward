using UnityEngine;
using UnityEngine.UI;

namespace Veilward.Presentation
{
    // Векторная рамка сохраняет толщину контура при изменении размера карточки.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class EvolutionFrame : MaskableGraphic
    {
        public bool DoubleBorder { get; set; }
        public Color32 Border { get; set; } = new Color32(223, 175, 104, 255);

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            Fill(mesh, rect, DoubleBorder ? 10 : 6, Border);
            Fill(mesh, Inset(rect, 1), DoubleBorder ? 9 : 5, color);
            if (DoubleBorder)
            {
                Fill(mesh, Inset(rect, 4), 8, new Color32(153, 113, 69, 255));
                Fill(mesh, Inset(rect, 4.65f), 7, color);
            }
        }

        private static Rect Inset(Rect rect, float amount) => Rect.MinMaxRect(rect.xMin + amount,
            rect.yMin + amount, rect.xMax - amount, rect.yMax - amount);

        private static void Fill(VertexHelper mesh, Rect r, float cut, Color32 tint)
        {
            var start = mesh.currentVertCount;
            Color32 top = Color.Lerp(tint, Color.white, .045f);
            mesh.AddVert(new Vector2(r.xMin + cut, r.yMin), tint, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMin, r.yMin + cut), tint, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMin, r.yMax - cut), top, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMin + cut, r.yMax), top, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax - cut, r.yMax), top, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax, r.yMax - cut), top, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax, r.yMin + cut), tint, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax - cut, r.yMin), tint, Vector2.zero);
            for (int i = 1; i < 7; i++) mesh.AddTriangle(start, start + i, start + i + 1);
        }
    }
}
