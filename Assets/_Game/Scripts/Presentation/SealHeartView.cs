using UnityEngine;
using Veilward.Domain;

namespace Veilward.Presentation
{
    // Визуальная презентация Сердца Печати: спокойное свечение в покое и короткий импульс при потере HP базы.
    public sealed class SealHeartView : MonoBehaviour
    {
        public const float IdleCycleSeconds = 3.2f;
        public const float LeakPulseDuration = 0.55f;

        [SerializeField] private Transform billboard;
        [SerializeField] private Transform crystal;
        [SerializeField] private SpriteRenderer crystalNormal;
        [SerializeField] private SpriteRenderer crystalDamaged;
        [SerializeField] private Transform runeRing;
        [SerializeField] private SpriteRenderer runeRingNormal;
        [SerializeField] private SpriteRenderer runeRingNormalFront;
        [SerializeField] private SpriteRenderer runeRingDamaged;
        [SerializeField] private SpriteRenderer idleGlow;
        [SerializeField] private Transform shockRing;
        [SerializeField] private SpriteRenderer shockRingRenderer;
        [SerializeField] private Transform voidWisps;
        [SerializeField] private SpriteRenderer voidWispsRenderer;

        private Vector3 _crystalBasePos;
        private Vector3 _ringBaseScale;
        private Vector3 _shockBaseScale;
        private Vector3 _wispsBasePos;
        private bool _capturedDefaults;
        private float _idleTime;
        private float _leakRemaining;
        private int _leakPulseCount;
        private LineRenderer _approachOutline;
        private LineRenderer _approachStroke;
        private bool _approachLeaking;
        private MaterialPropertyBlock _approachColor;
        private static readonly Color ApproachIdle = new Color(.56f, .89f, .82f);
        private static readonly Color ApproachLeak = new Color(1f, .44f, .32f);
        internal bool IsApproachLeaking => _approachLeaking;

        public float IdleTime => _idleTime;
        public float LeakPulseRemaining => _leakRemaining;
        public bool IsLeakPulseActive => _leakRemaining > 0f;
        public int LeakPulseCount => _leakPulseCount;
        public Transform BillboardTransform => billboard;
        public Transform CrystalTransform => crystal;

        private void Awake()
        {
            CaptureDefaults();
            ApplyVisualState();
        }

        internal void InitializeApproach(Camera camera, Material material, PathPosition from, PathPosition to)
        {
            var start = new Vector3(from.X, .04f, from.Y);
            var tip = new Vector3(to.X, .04f, to.Y);
            var side = HybridEffectGeometry.Side(tip - start) * .31f;
            _approachOutline = HybridEffectGeometry.CreateLine(transform, material, "Heart approach outline");
            _approachStroke = HybridEffectGeometry.CreateLine(transform, material, "Heart approach signal");
            _approachColor = new MaterialPropertyBlock();
            SetApproachGeometry(_approachOutline, camera, start, tip, side, 12, .110f,
                new Color(.08f, .14f, .16f), _approachColor);
            SetApproachGeometry(_approachStroke, camera, start, tip, side, 13, .060f, ApproachIdle, _approachColor);
        }

        private static void SetApproachGeometry(LineRenderer line, Camera camera, Vector3 start, Vector3 tip,
            Vector3 side, int order, float width, Color tint, MaterialPropertyBlock color)
        {
            // Отмечаем последнее звено дороги поверх силуэтов, сохраняя его экранную проекцию.
            var depth = camera.nearClipPlane + .07f - order * .002f;
            line.sortingOrder = order;
            HybridEffectGeometry.Style(line, 3, width, tint, color);
            line.endWidth = width;
            line.SetPosition(0, ProjectApproach(camera, start + side, depth));
            line.SetPosition(1, ProjectApproach(camera, tip, depth));
            line.SetPosition(2, ProjectApproach(camera, start - side, depth));
        }

        private static Vector3 ProjectApproach(Camera camera, Vector3 position, float depth)
        {
            var point = camera.WorldToViewportPoint(position);
            point.z = depth;
            return camera.ViewportToWorldPoint(point);
        }

        public void Face(Camera camera)
        {
            CaptureDefaults();
            if (billboard != null && camera != null)
            {
                billboard.rotation = camera.transform.rotation;
            }
        }

        public void TriggerLeakPulse()
        {
            CaptureDefaults();
            _leakRemaining = LeakPulseDuration;
            _leakPulseCount++;
            ApplyVisualState();
        }

        public void Advance(float activeDelta)
        {
            if (activeDelta <= 0f) return;
            CaptureDefaults();
            _idleTime = Mathf.Repeat(_idleTime + activeDelta, IdleCycleSeconds);
            if (_leakRemaining > 0f)
            {
                _leakRemaining = Mathf.Max(0f, _leakRemaining - activeDelta);
            }
            ApplyVisualState();
        }

        public void ResetVisuals()
        {
            CaptureDefaults();
            _idleTime = 0f;
            _leakRemaining = 0f;
            _leakPulseCount = 0;
            ApplyVisualState();
        }

        private void CaptureDefaults()
        {
            if (_capturedDefaults) return;
            _capturedDefaults = true;
            if (crystal != null) _crystalBasePos = crystal.localPosition;
            if (runeRing != null) _ringBaseScale = runeRing.localScale;
            if (shockRing != null) _shockBaseScale = shockRing.localScale;
            if (voidWisps != null) _wispsBasePos = voidWisps.localPosition;
        }

        private void ApplyVisualState()
        {
            var breath = Mathf.Sin(_idleTime * (2f * Mathf.PI / IdleCycleSeconds));
            var pulsing = _leakRemaining > 0f;
            if (_approachStroke != null && _approachLeaking != pulsing)
            {
                _approachLeaking = pulsing;
                HybridEffectGeometry.Style(_approachStroke, 3, .060f,
                    pulsing ? ApproachLeak : ApproachIdle, _approachColor);
                _approachStroke.endWidth = _approachStroke.startWidth;
            }
            var t = pulsing ? Mathf.Clamp01(1f - _leakRemaining / LeakPulseDuration) : 0f;
            var envelope = pulsing ? (1f - t) * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t * 7f)) : 0f;

            if (crystal != null)
            {
                var shakeX = pulsing ? Mathf.Sin(t * Mathf.PI * 5f) * 0.045f * (1f - t) : 0f;
                var bobY = 0.042f * breath + (pulsing ? 0.025f * envelope : 0f);
                crystal.localPosition = _crystalBasePos + new Vector3(shakeX, bobY, 0f);
            }

            if (crystalNormal != null)
            {
                crystalNormal.color = pulsing
                    ? Color.Lerp(Color.white, new Color(1f, 0.72f, 0.65f, 1f), envelope)
                    : Color.white;
            }

            if (crystalDamaged != null)
            {
                crystalDamaged.enabled = pulsing;
                if (pulsing)
                {
                    crystalDamaged.color = new Color(1f, 1f, 1f, envelope * 0.96f);
                }
            }

            if (runeRing != null)
            {
                var ringScale = 1f + 0.028f * breath + (pulsing ? 0.12f * envelope : 0f);
                runeRing.localScale = _ringBaseScale * ringScale;
                runeRing.localRotation = Quaternion.Euler(0f, 0f, pulsing ? Mathf.Sin(t * Mathf.PI * 4f) * 5.5f * (1f - t) : 1.8f * breath);
            }

            if (runeRingNormal != null)
            {
                var glowAlpha = 0.88f + 0.12f * (0.5f + 0.5f * breath);
                var ringColor = pulsing
                    ? new Color(1f, 0.68f, 0.54f, glowAlpha * (1f - 0.55f * envelope))
                    : new Color(1f, 1f, 1f, glowAlpha);
                runeRingNormal.color = ringColor;
                if (runeRingNormalFront != null)
                {
                    runeRingNormalFront.color = ringColor;
                }
            }

            if (runeRingDamaged != null)
            {
                runeRingDamaged.enabled = pulsing;
                if (pulsing)
                {
                    runeRingDamaged.color = new Color(1f, 1f, 1f, envelope * 0.95f);
                }
            }

            if (idleGlow != null)
            {
                var baseAlpha = 0.58f + 0.22f * (0.5f + 0.5f * breath);
                idleGlow.color = pulsing
                    ? Color.Lerp(new Color(0.75f, 0.96f, 0.85f, baseAlpha), new Color(1f, 0.34f, 0.28f, 0.90f), envelope)
                    : new Color(0.86f, 0.98f, 0.82f, baseAlpha);
            }

            if (shockRing != null && shockRingRenderer != null)
            {
                shockRingRenderer.enabled = pulsing;
                if (pulsing)
                {
                    var expand = Mathf.Lerp(0.55f, 1.32f, Mathf.SmoothStep(0f, 1f, t));
                    shockRing.localScale = _shockBaseScale * expand;
                    shockRingRenderer.color = new Color(1f, 0.42f, 0.32f, (1f - t) * 0.82f);
                }
                else
                {
                    shockRing.localScale = _shockBaseScale;
                }
            }

            if (voidWisps != null && voidWispsRenderer != null)
            {
                voidWispsRenderer.enabled = pulsing;
                if (pulsing)
                {
                    voidWisps.localPosition = _wispsBasePos + new Vector3(0f, 0.06f * t, 0f);
                    voidWispsRenderer.color = new Color(0.68f, 0.48f, 0.92f, envelope * 0.82f);
                }
                else
                {
                    voidWisps.localPosition = _wispsBasePos;
                }
            }
        }
    }
}
