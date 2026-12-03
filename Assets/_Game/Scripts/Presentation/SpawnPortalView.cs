using UnityEngine;

namespace Veilward.Presentation
{
    // Презентация дымчато-фиолетового портала Разлома в проёме входных торий:
    // спокойная дымка в подготовке, вспышка активации при старте волны и проявление силуэта Тени при выходе врага.
    // Не изменяет Domain-тайминги и движение юнитов; полностью останавливается на паузе.
    public sealed class SpawnPortalView : MonoBehaviour
    {
        public const float IdleCycleSeconds = 2.8f;
        public const float WaveActivationDuration = 0.85f;
        public const float EnemySurgeDuration = 0.55f;

        [SerializeField] private Transform billboard;
        [SerializeField] private SpriteRenderer portalVeil;
        [SerializeField] private SpriteRenderer portalFlare;
        [SerializeField] private Transform silhouetteTransform;
        [SerializeField] private SpriteRenderer shadeSilhouette;

        private Vector3 _veilBaseScale = Vector3.one;
        private Vector3 _flareBaseScale = Vector3.one;
        private Vector3 _silhouetteBasePos;
        private Vector3 _silhouetteBaseScale = Vector3.one;
        private bool _capturedDefaults;

        private float _idleTime;
        private float _waveActivationRemaining;
        private float _enemySurgeRemaining;
        private bool _waveActive;
        private bool _lastSpawnWasBoss;
        private int _spawnPulseCount;

        public float IdleTime => _idleTime;
        public float WaveActivationRemaining => _waveActivationRemaining;
        public float EnemySurgeRemaining => _enemySurgeRemaining;
        public bool IsWaveActive => _waveActive;
        public bool IsSurgeActive => _waveActivationRemaining > 0f || _enemySurgeRemaining > 0f;
        public int SpawnPulseCount => _spawnPulseCount;
        public Transform BillboardTransform => billboard;

        private void Awake()
        {
            CaptureDefaults();
            ApplyVisualState();
        }

        public void Face(Camera camera)
        {
            CaptureDefaults();
            if (billboard != null && camera != null)
            {
                billboard.rotation = camera.transform.rotation;
            }
        }

        public void SetWaveActive(bool active)
        {
            CaptureDefaults();
            if (_waveActive == active) return;
            _waveActive = active;
            ApplyVisualState();
        }

        public void TriggerWaveActivation()
        {
            CaptureDefaults();
            _waveActive = true;
            _waveActivationRemaining = WaveActivationDuration;
            ApplyVisualState();
        }

        public void TriggerEnemySpawn(bool isBoss = false)
        {
            CaptureDefaults();
            _waveActive = true;
            _lastSpawnWasBoss = isBoss;
            _enemySurgeRemaining = EnemySurgeDuration;
            _spawnPulseCount++;
            ApplyVisualState();
        }

        public void Advance(float activeDelta)
        {
            if (activeDelta <= 0f) return;
            CaptureDefaults();
            _idleTime = Mathf.Repeat(_idleTime + activeDelta, IdleCycleSeconds);
            if (_waveActivationRemaining > 0f)
            {
                _waveActivationRemaining = Mathf.Max(0f, _waveActivationRemaining - activeDelta);
            }
            if (_enemySurgeRemaining > 0f)
            {
                _enemySurgeRemaining = Mathf.Max(0f, _enemySurgeRemaining - activeDelta);
            }
            ApplyVisualState();
        }

        public void ResetVisuals()
        {
            CaptureDefaults();
            _idleTime = 0f;
            _waveActivationRemaining = 0f;
            _enemySurgeRemaining = 0f;
            _waveActive = false;
            _lastSpawnWasBoss = false;
            _spawnPulseCount = 0;
            ApplyVisualState();
        }

        private void CaptureDefaults()
        {
            if (_capturedDefaults) return;
            _capturedDefaults = true;
            if (portalVeil != null) _veilBaseScale = portalVeil.transform.localScale;
            if (portalFlare != null) _flareBaseScale = portalFlare.transform.localScale;
            if (silhouetteTransform != null)
            {
                _silhouetteBasePos = silhouetteTransform.localPosition;
                _silhouetteBaseScale = silhouetteTransform.localScale;
            }
        }

        private void ApplyVisualState()
        {
            var breath = Mathf.Sin(_idleTime * (2f * Mathf.PI / IdleCycleSeconds));
            var breath01 = 0.5f + 0.5f * breath;

            var actT = _waveActivationRemaining > 0f ? Mathf.Clamp01(1f - _waveActivationRemaining / WaveActivationDuration) : 0f;
            var actEnv = _waveActivationRemaining > 0f
                ? (1f - actT) * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, actT * 6f))
                : 0f;

            var surgeT = _enemySurgeRemaining > 0f ? Mathf.Clamp01(1f - _enemySurgeRemaining / EnemySurgeDuration) : 0f;
            var surgeEnv = _enemySurgeRemaining > 0f
                ? (1f - surgeT) * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, surgeT * 5.5f))
                : 0f;

            var combinedFlare = Mathf.Clamp01(Mathf.Max(actEnv, surgeEnv * 0.92f));

            if (portalVeil != null)
            {
                portalVeil.enabled = true;
                var baseAlpha = _waveActive ? 0.80f + 0.10f * breath01 : 0.62f + 0.12f * breath01;
                var veilAlpha = Mathf.Clamp01(baseAlpha + 0.18f * combinedFlare);
                var tint = Color.Lerp(
                    new Color(0.84f, 0.72f, 0.96f, veilAlpha),
                    new Color(1f, 0.86f, 1f, veilAlpha),
                    combinedFlare);
                portalVeil.color = tint;
                portalVeil.transform.localScale = new Vector3(
                    _veilBaseScale.x * (1f + 0.020f * breath),
                    _veilBaseScale.y * (1f + 0.025f * -breath + 0.03f * combinedFlare),
                    _veilBaseScale.z);
            }

            if (portalFlare != null)
            {
                var flareAlpha = (_waveActive ? 0.24f + 0.12f * breath01 : 0.08f + 0.06f * breath01) + 0.86f * combinedFlare;
                portalFlare.enabled = flareAlpha > 0.01f;
                var flareColor = _lastSpawnWasBoss && surgeEnv > 0.05f
                    ? new Color(1f, 0.56f, 0.92f, Mathf.Clamp01(flareAlpha))
                    : new Color(0.92f, 0.72f, 1f, Mathf.Clamp01(flareAlpha));
                portalFlare.color = flareColor;
                portalFlare.transform.localScale = _flareBaseScale * (1f + 0.06f * combinedFlare + 0.02f * breath);
            }

            if (shadeSilhouette != null && silhouetteTransform != null)
            {
                // Силуэт Тени проступает в завесе при старте волны и при каждом появлении врага,
                // мягко смещаясь вперёд к порогу и передавая движение реальному InkEnemyView.
                var silEnv = Mathf.Max(surgeEnv, actEnv * 0.78f);
                var silProgress = _enemySurgeRemaining > 0f ? surgeT : actT;
                shadeSilhouette.enabled = silEnv > 0.02f;
                if (shadeSilhouette.enabled)
                {
                    var stepForward = Mathf.SmoothStep(0f, 1f, silProgress);
                    silhouetteTransform.localPosition = _silhouetteBasePos + new Vector3(0.08f * stepForward, 0.015f * Mathf.Sin(silProgress * Mathf.PI), 0f);
                    var scaleBoost = (_lastSpawnWasBoss && _enemySurgeRemaining > 0f ? 1.12f : 1.0f) * (0.90f + 0.14f * stepForward);
                    silhouetteTransform.localScale = _silhouetteBaseScale * scaleBoost;
                    shadeSilhouette.color = new Color(1f, 1f, 1f, Mathf.Clamp01(silEnv * 0.96f));
                }
                else
                {
                    silhouetteTransform.localPosition = _silhouetteBasePos;
                    silhouetteTransform.localScale = _silhouetteBaseScale;
                }
            }
        }
    }
}
