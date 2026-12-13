using UnityEngine;
using Veilward.Domain;

namespace Veilward.Presentation
{
    // Ограничивает только картинку: damage/rewards уже разрешены Domain, очереди нет.
    public sealed class FlameProjectilePool
    {
        public const int Capacity = 8;
        private readonly FlameShot[] _views = new FlameShot[Capacity];
        private readonly AttackEvent[] _events = new AttackEvent[Capacity];
        private readonly int[] _levels = new int[Capacity];
        private readonly long[] _order = new long[Capacity];
        private readonly FlameProjectileBatch _batch;
        private readonly ProjectileTargetResolver _resolve;
        private long _sequence;
        private bool _meshDirty;
        public FlameShot GetView(int index) => _views[index];
        public AttackEvent GetEvent(int index) => _events[index];
        public int GetLevel(int index) => _levels[index];

        internal FlameProjectilePool(Transform parent, Camera camera, ProjectileTargetResolver resolve)
        {
            _resolve = resolve;
            _batch = FlameProjectileBatch.Create(parent, camera);
            for (var i = 0; i < Capacity; i++) _views[i] = new FlameShot();
        }

        public void Play(AttackEvent attack, int level, Vector3 source, Vector3? impact = null)
        {
            var slot = 0;
            for (var i = 0; i < Capacity; i++)
            {
                if (_views[i].Remaining <= 0) { slot = i; break; }
                // Consumption order различает несколько shots в одном render frame.
                if (_order[i] < _order[slot]) slot = i;
            }
            _events[slot] = attack; _levels[slot] = level; _order[slot] = ++_sequence;
            _views[slot].Begin(source, impact ?? new Vector3(attack.TargetPosition.X, .6f, attack.TargetPosition.Y),
                attack, _resolve);
            _meshDirty = true;
        }

        public void Advance(float seconds)
        {
            if (seconds <= 0) return;
            bool changed = false, alive = false;
            for (var i = 0; i < Capacity; i++)
            {
                if (_views[i].Remaining <= 0) continue;
                changed = true;
                _views[i].Advance(seconds, _events[i], _resolve);
                if (_views[i].Remaining <= 0) ClearMetadata(i);
                else alive = true;
            }
            if (!changed) return;
            _meshDirty = alive;
            if (!alive) _batch.Hide();
        }

        // Один вызов из LateUpdate после всех тиков, остатка времени и команд этого кадра.
        internal void FlushMesh()
        {
            if (!_meshDirty) return;
            _batch.Render(_views, _levels);
            _meshDirty = false;
        }

        private void ClearMetadata(int index)
        { _events[index] = default; _levels[index] = 0; _order[index] = 0; }

        public void Clear()
        {
            _sequence = 0;
            _meshDirty = false;
            _batch.Hide();
            for (var i = 0; i < Capacity; i++) { _views[i].Clear(); ClearMetadata(i); }
        }
    }
}
