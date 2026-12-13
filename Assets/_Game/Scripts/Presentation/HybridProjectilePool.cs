using UnityEngine;
using UnityEngine.Rendering;
using Veilward.Domain;

namespace Veilward.Presentation
{
    public enum HybridShotKind { None, Steam, Storm, Wildfire, Magma }

    public sealed class HybridProjectilePool
    {
        public const int Capacity = 8;
        private readonly HybridStrikeView[] _views = new HybridStrikeView[Capacity];
        private long _sequence;

        public HybridProjectilePool(Transform parent, Material material) : this(parent, material, null) { }

        internal HybridProjectilePool(Transform parent, Material material, ProjectileTargetResolver resolve,
            EnemyCenterResolver center = null)
        {
            for (var i = 0; i < Capacity; i++)
                _views[i] = new HybridStrikeView(parent, material, i, resolve, center);
        }

        public HybridStrikeView GetView(int index) => _views[index];

        public static HybridShotKind KindFor(TowerDefinitionId definition)
        {
            switch (definition.Value)
            {
                case "steam": return HybridShotKind.Steam;
                case "storm": return HybridShotKind.Storm;
                case "wildfire": return HybridShotKind.Wildfire;
                case "magma": return HybridShotKind.Magma;
                default: return HybridShotKind.None;
            }
        }

        public void Play(HybridShotKind kind, AttackEvent attack, int level, Vector3 source, Vector3? impact = null,
            Vector3? first = null, Vector3? second = null)
        {
            if (kind == HybridShotKind.None) return;
            // Сначала свободный slot, затем самый ранний запуск среди активных.
            var slot = 0;
            for (var i = 0; i < Capacity; i++)
            {
                if (_views[i].Remaining <= 0) { slot = i; break; }
                if (_views[i].Order < _views[slot].Order) slot = i;
            }
            _views[slot].Play(kind, attack, level, source, ++_sequence, impact, first, second);
        }

        public void Advance(float delta)
        {
            foreach (var view in _views) view.Advance(delta);
        }

        public void Clear()
        {
            _sequence = 0;
            foreach (var view in _views) view.Clear();
        }
    }

    public sealed class HybridStrikeView
    {
        public const int RendererCount = 4;
        private readonly LineRenderer[] _lines = new LineRenderer[RendererCount];
        private readonly MaterialPropertyBlock _color = new MaterialPropertyBlock();
        private Vector3 _forward;
        private Vector3 _side;
        private float _age;
        private ProjectileTracking _tracking;
        private readonly ProjectileTargetResolver _resolve;
        private readonly EnemyCenterResolver _center;
        private ProjectileContact _first, _second;
        internal const float SteamFlight = .22f, StormFlight = .14f;

        public HybridShotKind Kind { get; private set; }
        public AttackEvent Event { get; private set; }
        public int Level { get; private set; }
        public Vector3 Source { get; private set; }
        public Vector3 Target { get; private set; }
        public Vector3 HeadPosition { get; private set; }
        public float Remaining { get; private set; }
        public float FlightDuration => Kind switch
        {
            HybridShotKind.Steam => SteamFlight,
            HybridShotKind.Magma => .29f,
            HybridShotKind.Wildfire => .20f,
            _ => StormFlight
        };
        private float ImpactDuration => Kind == HybridShotKind.Steam ? .18f : .16f;
        public bool IsFlying => Remaining > 0 && _age < FlightDuration;
        internal long Order { get; private set; }

        internal HybridStrikeView(Transform parent, Material material, int index, ProjectileTargetResolver resolve,
            EnemyCenterResolver center)
        {
            _center = center;
            _resolve = resolve;
            var root = new GameObject("Hybrid Projectile Pool " + index).transform;
            root.SetParent(parent, false);
            for (var i = 0; i < RendererCount; i++)
                _lines[i] = HybridEffectGeometry.CreateLine(root, material, "Hybrid stroke " + i);
        }

        internal void Play(HybridShotKind kind, AttackEvent attack, int level, Vector3 source, long order, Vector3? impact,
            Vector3? first, Vector3? second)
        {
            Clear();
            Kind = kind;
            Event = attack;
            Level = level;
            Source = source;
            Target = impact ?? new Vector3(attack.TargetPosition.X, .60f, attack.TargetPosition.Y);
            if (attack.FirstSpread.Present)
                _first = new ProjectileContact(attack.FirstSpread.Id, first, _center);
            if (attack.SecondSpread.Present)
                _second = new ProjectileContact(attack.SecondSpread.Id, second, _center);
            _tracking.Begin(Target, _resolve?.Invoke(attack, FlightDuration));
            _forward = (Target - Source).normalized;
            _side = HybridEffectGeometry.Side(_forward);
            Order = order;
            Remaining = FlightDuration + ImpactDuration;
            Draw();
        }

        internal void Advance(float delta)
        {
            if (Remaining <= 0 || delta <= 0) return;
            if (IsFlying)
            {
                _tracking.Advance(_tracking.Active ? _resolve(Event, FlightDuration) : null, delta, FlightDuration - _age);
                Target = _tracking.Aim;
            }
            if (Kind == HybridShotKind.Wildfire)
            {
                _first.Follow(_center);
                _second.Follow(_center);
            }
            _age += delta;
            Remaining = FlightDuration + ImpactDuration - _age;
            if (Remaining <= 0) Clear();
            else Draw();
        }

        private void Draw()
        {
            var travel = Mathf.Clamp01(_age / FlightDuration);
            var impact = Mathf.Clamp01((_age - FlightDuration) / ImpactDuration);
            HeadPosition = Vector3.Lerp(Source, Target, travel);
            switch (Kind)
            {
                case HybridShotKind.Steam: DrawSteam(travel, impact); break;
                case HybridShotKind.Storm: DrawStorm(travel, impact); break;
                case HybridShotKind.Wildfire: DrawWildfire(travel, impact); break;
                case HybridShotKind.Magma: DrawMagma(travel, impact); break;
            }
        }

        private void DrawSteam(float travel, float impact)
        {
            HeadPosition += Vector3.up * (.24f * Mathf.Sin(Mathf.PI * travel));
            var fade = 1 - impact;
            for (var i = 0; i < 3; i++)
            {
                var spread = i - 1;
                var center = HeadPosition - _forward * (.23f * i * fade * Mathf.Min(1, travel * 4))
                    + _side * (spread * (.10f + .37f * impact))
                    + Vector3.up * (.08f * i + .20f * impact);
                var tint = i == 1 ? new Color(.96f, .99f, 1f) : new Color(.52f, .77f, .81f);
                HybridEffectGeometry.Style(_lines[i], 12, (.095f - i * .018f) * fade, tint, _color);
                HybridEffectGeometry.Curl(_lines[i], center, _side, Vector3.up, .11f + .06f * travel + .24f * impact,
                    i * 2.2f + _age * 12, 5.3f);
            }

            if (IsFlying && travel < .4f)
            {
                HybridEffectGeometry.Style(_lines[3], 10, .048f * (1 - travel / .4f), new Color(.75f, .94f, .95f), _color);
                HybridEffectGeometry.Curl(_lines[3], Source, _side, Vector3.up, .14f + .24f * travel, -.7f, 4.9f);
            }
            else HybridEffectGeometry.Clear(_lines[3]);
        }

        private void DrawStorm(float travel, float impact)
        {
            var blue = EnemyStatusView.StormColor;
            var white = new Color(.82f, .96f, 1);
            var fade = 1 - impact;
            if (IsFlying)
            {
                var tail = travel == 0 ? Source - _forward * .13f
                    : Vector3.MoveTowards(HeadPosition, Source - _forward * .13f, .82f);
                HybridEffectGeometry.Style(_lines[0], 9, .071f, blue, _color);
                HybridEffectGeometry.Bolt(_lines[0], tail, HeadPosition, _age * 95, .19f);
                HybridEffectGeometry.Style(_lines[1], 5, .039f, white, _color);
                HybridEffectGeometry.Bolt(_lines[1], Vector3.Lerp(tail, HeadPosition, .45f),
                    HeadPosition + _side * .22f + Vector3.up * .09f, _age * 91 + 1, .09f);
                HybridEffectGeometry.Style(_lines[2], 5, .026f, blue, _color);
                HybridEffectGeometry.Bolt(_lines[2], Vector3.Lerp(tail, HeadPosition, .30f),
                    HeadPosition - _side * .24f, _age * 99 + 3, .11f);
                HybridEffectGeometry.Style(_lines[3], 12, .095f, Color.white, _color);
                HybridEffectGeometry.Curl(_lines[3], HeadPosition, _side, Vector3.up, .10f, _age * 24, 6.28f);
                return;
            }

            for (var i = 0; i < RendererCount; i++)
            {
                var angle = i * Mathf.PI / 2 + .5f;
                // Искры расходятся вокруг границ силуэта в плоскости поля.
                var direction = Vector3.right * Mathf.Cos(angle) + Vector3.forward * Mathf.Sin(angle);
                var from = Target + direction * (.23f + .17f * impact) + Vector3.up * .06f;
                var to = from + direction * (.36f - .14f * impact) + Vector3.up * (.16f + .11f * impact);
                HybridEffectGeometry.Style(_lines[i], 5, .072f * fade, i % 2 == 0 ? white : blue, _color);
                HybridEffectGeometry.Bolt(_lines[i], from, to, i * 2, .09f);
            }
        }

        private static readonly Color Ember = new Color(1f, .29f, .055f);
        private static readonly Color Honey = new Color(1f, .84f, .33f);

        private void DrawWildfire(float travel, float impact)
        {
            var fade = 1 - impact;
            HeadPosition += (_side * .19f + Vector3.up * .25f) * Mathf.Sin(travel * Mathf.PI);
            if (IsFlying)
            {
                for (int i = 0; i < 3; i++)
                {
                    var line = _lines[i];
                    var tint = i == 0 ? Ember : i == 1 ? Honey : new Color(.23f, .95f, .78f);
                    HybridEffectGeometry.Style(line, 12, i == 0 ? .135f : .046f, tint, _color);
                    for (int j = 0; j < 12; j++)
                    {
                        var t = j / 11f;
                        var offset = Mathf.Sin(7 * t + travel * 5 + i) * t;
                        line.SetPosition(j, Vector3.MoveTowards(HeadPosition, Source, t * 1.12f)
                            + _side * (.2f * offset) + Vector3.up * (.07f * i * t));
                    }
                }
                return;
            }
            HybridEffectGeometry.Style(_lines[0], 14, .09f * fade, Honey, _color);
            HybridEffectGeometry.Curl(_lines[0], Target, _side, Vector3.up, .13f + .26f * impact, impact * 4, 5);
            Branch(_lines[1], _first.Point, impact);
            Branch(_lines[2], _second.Point, impact);
        }

        private void Branch(LineRenderer line, Vector3? point, float impact)
        {
            if (!point.HasValue) { HybridEffectGeometry.Clear(line); return; }
            HybridEffectGeometry.Style(line, 11, .10f * (1 - impact), Ember, _color);
            for (int i = 0; i <= 10; i++)
            {
                var t = i * .1f * Mathf.Min(1, impact * 3);
                line.SetPosition(i, Vector3.Lerp(Target, point.Value, t) + Vector3.up * (.27f * Mathf.Sin(Mathf.PI * t)));
            }
        }

        private void DrawMagma(float travel, float impact)
        {
            HeadPosition += Vector3.up * (.72f * 4 * travel * (1 - travel));
            if (IsFlying)
            {
                for (int i = 0; i < 3; i++)
                {
                    var radius = .14f - .04f * i + .012f * Level;
                    var tint = i == 0 ? new Color(.32f, .13f, .12f) : i == 1 ? Ember : Honey;
                    HybridEffectGeometry.Style(_lines[i], 8, .13f - .02f * i, tint, _color);
                    HybridEffectGeometry.Curl(_lines[i], HeadPosition, _side, Vector3.up, radius, travel * 9 + i, 6.28f);
                }
                HybridEffectGeometry.Style(_lines[3], 2, .13f, Ember, _color);
                _lines[3].SetPosition(0, HeadPosition);
                _lines[3].SetPosition(1, HeadPosition - _forward * .36f + Vector3.up * (travel - .5f) * .55f);
                return;
            }
            for (int i = 0; i < RendererCount; i++)
            {
                var direction = Quaternion.Euler(0, 90 * i + 25, 0) * Vector3.forward;
                var origin = Target - Vector3.up * .25f;
                HybridEffectGeometry.Style(_lines[i], 6, .11f * (1 - impact), i % 2 == 0 ? Ember : Honey, _color);
                HybridEffectGeometry.Bolt(_lines[i], origin, origin + direction * (.24f + .42f * impact), i, .12f);
            }
        }

        internal void Clear()
        {
            _tracking = default;
            _first = _second = default;
            Kind = HybridShotKind.None;
            Event = default;
            Level = 0;
            Order = 0;
            Source = Target = HeadPosition = _forward = _side = default;
            _age = Remaining = 0;
            _color.Clear();
            foreach (var line in _lines) HybridEffectGeometry.Clear(line);
        }
    }

    internal static class HybridEffectGeometry
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        internal static LineRenderer CreateLine(Transform parent, Material material, string label)
        {
            var line = new GameObject(label).AddComponent<LineRenderer>();
            line.transform.SetParent(parent, false);
            line.useWorldSpace = true;
            line.sharedMaterial = material;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            Clear(line);
            return line;
        }

        internal static void Style(LineRenderer line, int count, float width, Color tint, MaterialPropertyBlock color)
        {
            line.positionCount = count;
            line.startWidth = width;
            line.endWidth = width * .52f;
            color.SetColor(BaseColor, tint);
            color.SetColor(ColorId, tint);
            line.SetPropertyBlock(color);
            line.enabled = true;
        }

        internal static Vector3 Side(Vector3 direction)
        {
            var side = Vector3.Cross(direction, Vector3.up).normalized;
            return side.sqrMagnitude > 0 ? side : Vector3.right;
        }

        internal static void Bolt(LineRenderer line, Vector3 from, Vector3 to, float phase, float amplitude)
        {
            var side = Side(to - from);
            var last = line.positionCount - 1;
            line.SetPosition(0, from);
            for (var i = 1; i < last; i++)
            {
                var t = i / (float)last;
                var jitter = Mathf.Sin(i * 7.1f + phase) * amplitude * Mathf.Sin(t * Mathf.PI);
                line.SetPosition(i, Vector3.Lerp(from, to, t) + side * jitter + Vector3.up * (.38f * jitter));
            }
            line.SetPosition(last, to);
        }

        internal static void Curl(LineRenderer line, Vector3 center, Vector3 right, Vector3 up, float radius, float angle, float sweep)
        {
            var last = line.positionCount - 1;
            for (var i = 0; i <= last; i++)
            {
                var t = i / (float)last;
                var a = angle + sweep * t;
                var r = radius * Mathf.Lerp(.53f, 1, t);
                line.SetPosition(i, center + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * r);
            }
        }

        internal static void Clear(LineRenderer line)
        {
            line.enabled = false;
            line.positionCount = 0;
            line.startWidth = line.endWidth = 0;
            line.SetPropertyBlock(null);
        }
    }
}
