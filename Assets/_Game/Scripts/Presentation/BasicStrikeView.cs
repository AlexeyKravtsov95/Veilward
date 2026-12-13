using UnityEngine;
using Veilward.Domain;

namespace Veilward.Presentation
{
    // Состояние одного слота. Геометрию каждого семейства собирает его общий меш.
    public sealed class BasicStrikeView
    {
        private Vector3 _galeSide;
        private float _age;
        internal const int TrailSegments = 32;
        private readonly Vector3[] _trail = new Vector3[TrailSegments + 1];
        private ProjectileTracking _tracking;
        internal Vector3 Aim => _tracking.Aim;
        internal Vector3 LaunchTarget { get; private set; }
        public BasicShotKind Kind { get; private set; }
        public Vector3 Source { get; private set; }
        public Vector3 Target => _tracking.Center;
        public Vector3 HeadPosition { get; private set; }
        public float Remaining { get; private set; }
        public float FlightDuration => Kind == BasicShotKind.Tide ? .20f : Kind == BasicShotKind.Gale ? .14f : .24f;
        public float Lifetime => FlightDuration + (Kind == BasicShotKind.Gale ? .14f : .16f);
        public bool IsFlying => Remaining > 0 && _age + .000001f < FlightDuration;
        public bool ImpactVisible => Remaining > 0 && !IsFlying;
        internal float Age => _age;

        private Vector3 ArcOffset(float t)
        {
            if (Kind == BasicShotKind.Gale) return _galeSide * (.17f * Mathf.Sin(t * Mathf.PI));
            if (Kind == BasicShotKind.Stone) return Vector3.up * (.35f * Mathf.Sin(t * Mathf.PI));
            return Vector3.zero;
        }

        // Только записанные узлы. При переиспользовании слота старые точки за головой недоступны.
        internal Vector3 PathSample(int index)
        {
            int k = Mathf.Clamp(index, 0, LastSample);
            return _trail[k] + ArcOffset(k / (float)TrailSegments);
        }

        internal int LastSample => Mathf.Min(TrailSegments, Mathf.FloorToInt(_age / FlightDuration * TrailSegments));

        internal Vector3 TrailPosition(float t)
        {
            var index = t * TrailSegments;
            int k = Mathf.FloorToInt(index);
            return Vector3.Lerp(_trail[k], _trail[k + 1], index - k) + ArcOffset(t);
        }

        private void AdvanceTracked(float previousAge)
        {
            if (previousAge + .000001f >= FlightDuration) return;
            var from = previousAge / FlightDuration;
            var to = IsFlying ? _age / FlightDuration : 1f;
            var start = HeadPosition - ArcOffset(from);
            var end = IsFlying ? Vector3.Lerp(Source, Aim, to) : Target;
            // Записываем путь без дуги. Поздняя поправка цели не сдвигает уже пройденные узлы.
            for (int k = Mathf.FloorToInt(from * TrailSegments) + 1; k <= to * TrailSegments; k++)
                _trail[k] = Vector3.Lerp(start, end, (k / (float)TrailSegments - from) / (to - from));
            HeadPosition = IsFlying ? end + ArcOffset(to) : Target;
        }

        public void Play(BasicShotKind kind, Vector3 source, Vector3 target)
            => Play(kind, source, target, default, null);

        internal void Play(BasicShotKind kind, Vector3 source, Vector3 target, AttackEvent attack, ProjectileTargetResolver resolve)
        {
            Clear(); Kind = kind; Source = source; LaunchTarget = target;
            Remaining = Lifetime;
            _tracking.Begin(target, resolve?.Invoke(attack, FlightDuration));
            _trail[0] = HeadPosition = source;
            if (kind == BasicShotKind.Gale)
            {
                // Сторона взмаха фиксируется на вылете, даже если цель затем проходит поворот.
                _galeSide = Vector3.Cross(Target - source, Vector3.up).normalized;
                if (_galeSide.sqrMagnitude < .01f) _galeSide = Vector3.right;
            }
        }

        public void Advance(float seconds) => Advance(seconds, default, null);

        internal void Advance(float seconds, AttackEvent attack, ProjectileTargetResolver resolve)
        {
            if (Remaining <= 0 || seconds <= 0) return;
            if (IsFlying)
            {
                var sample = _tracking.Active ? resolve?.Invoke(attack, FlightDuration) : null;
                _tracking.Advance(sample, seconds, FlightDuration - _age);
            }
            float previousAge = _age;
            _age += seconds; Remaining = Mathf.Max(0, Lifetime - _age);
            if (_age + .000001f >= Lifetime) Clear();
            else AdvanceTracked(previousAge);
        }

        public void Clear()
        {
            Remaining = 0; _age = 0; Kind = BasicShotKind.None;
            _tracking = default;
            LaunchTarget = Source = HeadPosition = _galeSide = Vector3.zero;
        }
    }
}
