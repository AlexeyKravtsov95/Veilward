using UnityEngine;
using Veilward.Domain;

namespace Veilward.Presentation
{
    public enum BasicShotKind { None, Tide, Gale, Stone }

    // Общий малый бюджет новых basic shots; FLAME сохраняет свой принятый pool.
    public sealed class BasicProjectilePool
    {
        public const int Capacity = 12;
        private readonly BasicStrikeView[] _views = new BasicStrikeView[Capacity];
        private readonly AttackEvent[] _events = new AttackEvent[Capacity];
        private readonly int[] _levels = new int[Capacity];
        private readonly long[] _order = new long[Capacity];
        private readonly StoneProjectileBatch _stones;
        private readonly TideProjectileBatch _tides;
        private readonly GaleProjectileBatch _gales;
        private bool _tideDirty, _galeDirty;
        private readonly ProjectileTargetResolver _resolve;
        private long _sequence;
        public BasicStrikeView GetView(int index) => _views[index];
        public AttackEvent GetEvent(int index) => _events[index];
        public int GetLevel(int index) => _levels[index];

        public BasicProjectilePool(Transform parent, Camera camera)
            : this(parent, camera, null) { }

        internal BasicProjectilePool(Transform parent, Camera camera, ProjectileTargetResolver resolve)
        {
            _resolve = resolve;
            for (var i = 0; i < Capacity; i++) _views[i] = new BasicStrikeView();
            _stones = StoneProjectileBatch.Create(parent, camera);
            _tides = TideProjectileBatch.Create(parent, camera);
            _gales = GaleProjectileBatch.Create(parent, camera);
        }

        public static BasicShotKind KindFor(TowerDefinitionId id)
        {
            switch (id.Value)
            { case "tide": return BasicShotKind.Tide; case "gale": return BasicShotKind.Gale;
                case "stone": return BasicShotKind.Stone; default: return BasicShotKind.None; }
        }

        public void Play(BasicShotKind kind, AttackEvent attack, int level, Vector3 source, Vector3? impact = null)
        {
            if (kind == BasicShotKind.None) return;
            var slot = 0;
            for (var i = 0; i < Capacity; i++)
            {
                if (_views[i].Remaining <= 0) { slot = i; break; }
                if (_order[i] < _order[slot]) slot = i;
            }
            var previous = _views[slot].Kind;
            _tideDirty |= kind == BasicShotKind.Tide || previous == BasicShotKind.Tide;
            _galeDirty |= kind == BasicShotKind.Gale || previous == BasicShotKind.Gale;
            _events[slot] = attack; _levels[slot] = level; _order[slot] = ++_sequence;
            var launchTarget = impact ?? new Vector3(attack.TargetPosition.X, .6f, attack.TargetPosition.Y);
            _views[slot].Play(kind, source, launchTarget, attack, _resolve);
            if (kind == BasicShotKind.Stone || previous == BasicShotKind.Stone) _stones.Render(_views, _levels);
        }

        public void Advance(float seconds)
        {
            if (seconds <= 0) return;
            bool changed = false, tideAlive = false, galeAlive = false;
            for (var i = 0; i < Capacity; i++)
            {
                var view = _views[i];
                changed |= view.Kind == BasicShotKind.Stone;
                _tideDirty |= view.Kind == BasicShotKind.Tide;
                _galeDirty |= view.Kind == BasicShotKind.Gale;
                view.Advance(seconds, _events[i], _resolve);
                tideAlive |= view.Kind == BasicShotKind.Tide;
                galeAlive |= view.Kind == BasicShotKind.Gale;
                if (view.Remaining <= 0) ClearMetadata(i);
            }
            if (changed) _stones.Render(_views, _levels);
            if (_galeDirty && !galeAlive)
            {
                _gales.Hide();
                _galeDirty = false;
            }
            if (_tideDirty && !tideAlive)
            {
                _tides.Hide();
                _tideDirty = false;
            }
        }

        // Залп, вытеснения и все подшаги кадра сводятся к одной записи перед отрисовкой.
        internal void FlushTideMesh()
        {
            if (!_tideDirty) return;
            _tides.Render(_views, _levels);
            _tideDirty = false;
        }

        internal void FlushGaleMesh()
        {
            if (!_galeDirty) return;
            _gales.Render(_views, _levels);
            _galeDirty = false;
        }

        private void ClearMetadata(int i) { _events[i] = default; _levels[i] = 0; _order[i] = 0; }
        public void Clear()
        {
            _sequence = 0;
            _stones.Hide();
            _galeDirty = false;
            _gales.Hide();
            _tideDirty = false;
            _tides.Hide();
            for (var i = 0; i < Capacity; i++) { _views[i].Clear(); ClearMetadata(i); }
        }
    }
}
