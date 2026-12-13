using UnityEngine;
using Veilward.Domain;

namespace Veilward.Presentation
{
    public sealed class AbilityEffectView : MonoBehaviour
    {
        internal const int CastCapacity = 4;
        internal const int HitCapacity = 28;
        private const float CastLifetime = .28f;
        internal const float HitDelay = .125f;
        private const float HitLifetime = .16f;
        private MaterialPropertyBlock _color;
        private LineRenderer _outline;
        private LineRenderer _mark;
        private float _age;
        private float _lifetime;
        private PathPosition? _pendingHitSound;
        private PathPosition _visualPosition;

        public float RemainingSeconds => Mathf.Max(0, _lifetime - _age);
        public AbilityCastEvent Cast { get; private set; }
        public DamageResolvedEvent? Hit { get; private set; }
        public PathPosition CapturedPosition => Hit?.TargetPosition ?? Cast.Center;
        public long CastSequence => Cast.CastSequence;
        public int HitIndex => Hit?.HitIndex ?? -1;

        internal void Initialize(Material material, bool castSlot)
        {
            _color = new MaterialPropertyBlock();
            if (castSlot) _outline = HybridEffectGeometry.CreateLine(transform, material, "Seal boundary");
            _mark = HybridEffectGeometry.CreateLine(transform, material, castSlot ? "Seal mark" : "Seal hit spark");
            Clear();
        }

        internal void Play(AbilityCastEvent cast, DamageResolvedEvent? hit = null, PathPosition? hitSound = null,
            PathPosition? impact = null)
        {
            Clear();
            Cast = cast;
            Hit = hit;
            _visualPosition = impact ?? CapturedPosition;
            _lifetime = hit.HasValue ? HitDelay + HitLifetime : CastLifetime;
            _pendingHitSound = hitSound;
            if (!hit.HasValue) Draw();
            gameObject.SetActive(true);
        }

        internal PathPosition? Advance(float seconds)
        {
            if (RemainingSeconds <= 0 || seconds <= 0) return null;
            var before = _age;
            _age += seconds;
            PathPosition? sound = null;
            if (before < HitDelay && _age >= HitDelay)
            {
                // Даже длинный кадр показывает искру целиком в момент запуска звука.
                if (Hit.HasValue) _age = HitDelay;
                sound = _pendingHitSound;
                _pendingHitSound = null;
            }
            if (RemainingSeconds <= 0) Clear();
            else if (!Hit.HasValue || _age >= HitDelay) Draw();
            return sound;
        }

        private void Draw()
        {
            var point = _visualPosition;
            if (Hit.HasValue)
            {
                var age = (_age - HitDelay) / HitLifetime;
                var center = new Vector3(point.X, .30f + .06f * age, point.Y);
                var size = .14f + .11f * age;
                var color = Hit.Value.WasLethal ? new Color(1f, .77f, .46f) : AbilitySealGeometry.Ivory;
                HybridEffectGeometry.Style(_mark, 5, .065f * (1 - age), color, _color);
                _mark.SetPosition(0, center + new Vector3(-size, 0, -.10f));
                _mark.SetPosition(1, center + new Vector3(-.045f, .07f, -.07f));
                _mark.SetPosition(2, center + new Vector3(0, .22f, 0));
                _mark.SetPosition(3, center + new Vector3(.045f, .07f, -.07f));
                _mark.SetPosition(4, center + new Vector3(size, 0, -.10f));
                return;
            }

            var progress = _age / CastLifetime;
            var expansion = 1 - (1 - progress) * (1 - progress);
            var fade = (1 - progress) * (1 - progress);
            var ground = new Vector3(point.X, .24f, point.Y);
            AbilitySealGeometry.Boundary(_outline, ground, Cast.Radius * Mathf.Lerp(.16f, 1, expansion),
                .077f * fade, AbilitySealGeometry.Ivory, _color);
            AbilitySealGeometry.Boundary(_mark, ground, Cast.Radius * Mathf.Lerp(.08f, .88f, expansion),
                .054f * fade, AbilitySealGeometry.Jade, _color);
        }

        internal void Clear()
        {
            _age = _lifetime = 0;
            _pendingHitSound = null;
            Cast = default;
            Hit = null;
            _color?.Clear();
            if (_outline != null) HybridEffectGeometry.Clear(_outline);
            if (_mark != null) HybridEffectGeometry.Clear(_mark);
            gameObject.SetActive(false);
        }
    }

    internal static class AbilitySealGeometry
    {
        internal static readonly Color Jade = new Color(.40f, .92f, .84f);
        internal static readonly Color Ivory = new Color(.94f, 1f, .87f);
        private static readonly Vector3[] Circle = CreateCircle();

        internal static void Boundary(LineRenderer line, Vector3 center, float radius, float width,
            Color tint, MaterialPropertyBlock color)
        {
            HybridEffectGeometry.Style(line, Circle.Length, width, tint, color);
            line.endWidth = width;
            line.loop = true;
            for (var i = 0; i < Circle.Length; i++) line.SetPosition(i, center + Circle[i] * radius);
        }

        private static Vector3[] CreateCircle()
        {
            var vertices = new Vector3[64];
            for (var i = 0; i < vertices.Length; i++)
            {
                var angle = i * (2 * Mathf.PI / vertices.Length);
                vertices[i] = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            }
            return vertices;
        }

        internal static void Glyph(LineRenderer line, Vector3 center, float radius, int quadrant,
            MaterialPropertyBlock color)
        {
            var direction = Circle[quadrant * 16 + 8];
            var right = new Vector3(-direction.z, 0, direction.x);
            var root = center + direction * radius * .88f;
            HybridEffectGeometry.Style(line, 5, .033f, Jade, color);
            line.endWidth = line.startWidth;
            line.SetPosition(0, root - right * (radius * .13f));
            line.SetPosition(1, root - direction * (radius * .04f) - right * (radius * .055f));
            line.SetPosition(2, center + direction * radius);
            line.SetPosition(3, root - direction * (radius * .04f) + right * (radius * .055f));
            line.SetPosition(4, root + right * (radius * .13f));
        }

        internal static void Cross(LineRenderer line, Vector3 center, float size, Color tint, MaterialPropertyBlock color)
        {
            HybridEffectGeometry.Style(line, 5, .042f, tint, color);
            line.endWidth = line.startWidth;
            line.loop = false;
            var diagonal = new Vector3(size, 0, size);
            var opposite = new Vector3(-size, 0, size);
            line.SetPosition(0, center + diagonal);
            line.SetPosition(1, center - diagonal);
            line.SetPosition(2, center);
            line.SetPosition(3, center + opposite);
            line.SetPosition(4, center - opposite);
        }
    }
}
