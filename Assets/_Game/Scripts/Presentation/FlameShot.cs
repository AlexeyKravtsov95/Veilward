using UnityEngine;
using Veilward.Domain;

namespace Veilward.Presentation
{
    // Только данные слота Battle. Старый FlameStrikeView остаётся у ArtReference.
    public sealed class FlameShot
    {
        public const float FlightDuration = FlameStrikeView.FlightDuration;
        public const float Lifetime = FlameStrikeView.Lifetime;
        internal const float MaxTrail = .48f;
        private const int Samples = 24;
        private readonly Vector3[] _path = new Vector3[Samples + 1];
        private ProjectileTracking _tracking;
        private int _last;

        public Vector3 Source { get; private set; }
        public Vector3 Target => _tracking.Center;
        internal Vector3 Aim => _tracking.Aim;
        public Vector3 HeadPosition { get; private set; }
        public Vector3 TailEnd { get; private set; }
        public EnemyId TargetEnemyId { get; private set; }
        public bool WasLethal { get; private set; }
        public float Remaining { get; private set; }
        internal float Age { get; private set; }
        public bool IsFlying => Remaining > 0 && Age + .000001f < FlightDuration;
        public bool ImpactVisible => Remaining > 0 && !IsFlying;
        public bool TrailVisible => IsFlying && (HeadPosition - TailEnd).sqrMagnitude > .0004f;

        internal void Begin(Vector3 source, Vector3 fallback, AttackEvent attack, ProjectileTargetResolver resolve)
        {
            _tracking.Begin(fallback, resolve?.Invoke(attack, FlightDuration));
            TargetEnemyId = attack.TargetEnemyId;
            WasLethal = attack.WasLethal;
            _last = 0;
            _path[0] = Source = HeadPosition = TailEnd = source;
            Age = 0;
            Remaining = Lifetime;
        }

        internal void Advance(float seconds, AttackEvent attack, ProjectileTargetResolver resolve)
        {
            var previous = Age;
            bool moving = IsFlying;
            Age += seconds;
            if (Age + .000001f >= Lifetime) { Clear(); return; }
            Remaining = Lifetime - Age;
            if (!moving) return;

            var sample = _tracking.Active ? resolve?.Invoke(attack, FlightDuration) : null;
            _tracking.Advance(sample, seconds, FlightDuration - previous);
            if (!IsFlying) { HeadPosition = TailEnd = Target; return; }

            float from = previous / FlightDuration, to = Age / FlightDuration;
            var start = HeadPosition - Lift(from);
            var end = Vector3.Lerp(Source, Aim, to);
            // Фиксируем пройденные отрезки один раз, включая длинные кадры на ×2.
            while (_last + 1 <= to * Samples)
            {
                float t = ++_last / (float)Samples;
                _path[_last] = Vector3.Lerp(start, end, (t - from) / (to - from)) + Lift(t);
            }
            HeadPosition = end + Lift(to);
            TailEnd = Behind(MaxTrail);
        }

        private static Vector3 Lift(float t) => Vector3.up * (.10f * Mathf.Sin(Mathf.PI * t));

        // Искра отделяется в уже пройденной точке, независимо от следующей поправки наведения.
        internal Vector3 EmberOrigin(int sample) => _path[Mathf.Clamp(sample, 0, _last)];
        internal float SampleTime => Age * (Samples / FlightDuration);

        internal Vector3 Behind(float distance)
        {
            var point = HeadPosition;
            for (int i = _last; i >= 0; i--)
            {
                var delta = _path[i] - point;
                float length = delta.magnitude;
                if (length > 0 && length >= distance) return point + delta * (distance / length);
                point = _path[i];
                distance -= length;
            }
            return Source;
        }

        internal void Clear()
        {
            _tracking = default;
            _last = 0;
            _path[0] = Source = HeadPosition = TailEnd = Vector3.zero;
            TargetEnemyId = default;
            WasLethal = false;
            Age = Remaining = 0;
        }
    }
}
