using UnityEngine;
using Veilward.Domain;

namespace Veilward.Presentation
{
    // Та же ось каменной кладки, что у BattleEnvironmentBuilder. Дистанция в Domain остаётся на ломаной.
    internal static class EnemyRoad
    {
        internal const float SurfaceY = BuildCellOverlay.IslandSurfaceY + .012f;
        internal const float Radius = .74f;

        internal static PathPosition Project(PathDefinition path, PathPosition position)
        {
            var points = path.Points;
            for (int i = 1; i < points.Count - 1; i++)
            {
                var corner = points[i];
                var delta = new Vector2(position.X - corner.X, position.Y - corner.Y);
                if (delta.sqrMagnitude >= Radius * Radius) continue;

                var previous = points[i - 1];
                var next = points[i + 1];
                var incoming = new Vector2(corner.X - previous.X, corner.Y - previous.Y).normalized;
                var outgoing = new Vector2(next.X - corner.X, next.Y - corner.Y).normalized;
                if (Mathf.Abs(Vector2.Dot(incoming, outgoing)) > .001f) continue;

                // На входе и выходе производная по длине равна 1. В середине дуги
                // поглощаем разницу между длиной четверти окружности и двумя радиусами.
                float u = Vector2.Dot(delta, incoming + outgoing) / Radius;
                float angle = (1 + u) * Mathf.PI / 4 + (.5f - Mathf.PI / 8) * u * (u * u - 1);
                var offset = Radius * (incoming * (Mathf.Sin(angle) - 1) + outgoing * (1 - Mathf.Cos(angle)));
                return new PathPosition(corner.X + offset.x, corner.Y + offset.y);
            }
            return position;
        }
    }
}
