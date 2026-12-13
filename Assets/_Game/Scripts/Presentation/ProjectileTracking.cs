using UnityEngine;
using Veilward.Domain;

namespace Veilward.Presentation
{
    internal delegate (Vector3 Center, Vector3 Lead)? ProjectileTargetResolver(AttackEvent attack, float flight);

    internal delegate Vector3? EnemyCenterResolver(EnemyId id);

    // Для уже выбранной цели сохраняем последний центр даже после исчезновения модели.
    internal struct ProjectileContact
    {
        private EnemyId _id;
        public Vector3? Point { get; private set; }

        internal ProjectileContact(EnemyId id, Vector3? fallback, EnemyCenterResolver resolve)
        {
            _id = id;
            Point = fallback;
            Follow(resolve);
        }

        internal void Follow(EnemyCenterResolver resolve)
        {
            if (_id.Value <= 0 || resolve == null) return;
            var center = resolve(_id);
            if (center.HasValue) Point = center;
            else _id = default;
        }
    }

    // Состояние одного слота. Семейство задаёт свою дугу и графику поверх Aim.
    internal struct ProjectileTracking
    {
        public Vector3 Center { get; private set; }
        public Vector3 Aim { get; private set; }
        public bool Active { get; private set; }

        public void Begin(Vector3 fallback, (Vector3 Center, Vector3 Lead)? sample)
        {
            Active = sample.HasValue;
            Center = sample?.Center ?? fallback;
            Aim = Center + (sample?.Lead ?? Vector3.zero);
        }

        public void Advance((Vector3 Center, Vector3 Lead)? sample, float seconds, float remaining)
        {
            if (Active && sample.HasValue) Center = sample.Value.Center;
            else Active = false;

            // При потере цели снимаем упреждение, сохраняя последний центр.
            // Вес старого прогноза убывает с квадратом оставшегося времени.
            if (seconds + .000001f >= remaining)
            {
                Aim = Center;
                Active = false;
                return;
            }
            var estimate = Active ? Center + sample.Value.Lead : Center;
            var ratio = 1 - seconds / remaining;
            Aim = Vector3.Lerp(estimate, Aim, ratio * ratio);
        }
    }
}
