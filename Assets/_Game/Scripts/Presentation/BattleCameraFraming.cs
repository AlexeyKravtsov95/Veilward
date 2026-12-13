using UnityEngine;

namespace Veilward.Presentation
{
    // Адаптивный ортографический масштаб боевой камеры для широких телефонов и узких планшетов.
    [DefaultExecutionOrder(-120)]
    [RequireComponent(typeof(Camera))]
    public sealed class BattleCameraFraming : MonoBehaviour
    {
        public const float DefaultOrthoSize = 5.45f;
        public const float DefaultReferenceMinAspect = 1.65f;

        [SerializeField] private float baseOrthoSize = DefaultOrthoSize;
        [SerializeField] private float referenceMinAspect = DefaultReferenceMinAspect;

        private Camera _camera;
        private (Transform Plane, Vector3 Scale)[] _backdrop;
        private float _appliedAspect = -1f;

        public float BaseOrthoSize => baseOrthoSize;
        public float ReferenceMinAspect => referenceMinAspect;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            ApplyCurrentAspect();
        }

        private void OnEnable()
        {
            if (_camera == null) _camera = GetComponent<Camera>();
            ApplyCurrentAspect();
        }

        private void Update()
        {
            ApplyCurrentAspect();
        }

        public static float ComputeOrthoSize(float aspect, float baseSize, float minAspect)
        {
            if (!float.IsFinite(baseSize) || baseSize <= 0.1f) baseSize = DefaultOrthoSize;
            if (!float.IsFinite(aspect) || aspect <= 0.01f) return baseSize;
            if (!float.IsFinite(minAspect) || minAspect <= 0.01f) return baseSize;
            return aspect < minAspect ? baseSize * (minAspect / aspect) : baseSize;
        }

        public float ComputeOrthoSize(float aspect) => ComputeOrthoSize(aspect, baseOrthoSize, referenceMinAspect);

        public void ApplyForAspect(float aspect)
        {
            if (_camera == null) _camera = GetComponent<Camera>();
            if (_camera == null || !_camera.orthographic) return;
            _camera.orthographicSize = _camera.rect.width < 1f
                ? ComputeOrthoSize(aspect, baseOrthoSize, Mathf.Min(1.48f, referenceMinAspect))
                : ComputeOrthoSize(aspect);
            _appliedAspect = aspect;
            if (_backdrop == null) return;
            // После сужения viewport края неба, облаков и тумана должны оставаться за границами кадра.
            foreach (var (plane, original) in _backdrop)
            {
                if (plane == null) continue;
                var offset = Mathf.Abs(Vector3.Dot(plane.position - transform.position, transform.up));
                var height = 2f * (_camera.orthographicSize + offset + .02f);
                var scale = _camera.rect.width < 1f ? Mathf.Max(1f, height / original.y) : 1f;
                plane.localScale = new Vector3(original.x * scale, original.y * scale, original.z);
            }
        }

        internal void SetBackdrop(GameObject environment)
        {
            if (environment == null) return;
            var root = environment.transform.Find("Sanctuary Backdrop");
            var planes = root != null
                ? new[] { root.Find("Backdrop Sky"), root.Find("Backdrop Clouds Mid"), root.Find("Backdrop Mist Near") }
                : new[] { environment.transform.Find("Twilight Sky") };
            _backdrop = new (Transform, Vector3)[planes.Length];
            for (int i = 0; i < planes.Length; i++)
                if (planes[i] != null) _backdrop[i] = (planes[i], planes[i].localScale);
        }

        internal void ReserveRight(float fraction)
        {
            _camera.rect = new Rect(0, 0, 1 - Mathf.Clamp(fraction, 0, .48f), 1);
            ApplyCurrentAspect();
        }

        public void ApplyCurrentAspect()
        {
            if (_camera == null) _camera = GetComponent<Camera>();
            if (_camera == null || !_camera.orthographic) return;
            var aspect = _camera.aspect;
            if (!float.IsFinite(aspect) || aspect <= 0.01f) return;
            if (Mathf.Approximately(aspect, _appliedAspect)) return;
            ApplyForAspect(aspect);
        }
    }
}
