using UnityEngine;

namespace Veilward.Presentation
{
    public sealed class InkStormView : MonoBehaviour
    {
        private const float RecoilDuration = .24f;
        private const float SurgeDuration = .34f;
        private const float CarpIdlePeriod = 2.4f;
        private const float CrestIdlePeriod = 3.1f;

        [SerializeField] private Transform billboard;
        [SerializeField] private Transform crest;
        [SerializeField] private Transform carp;
        [SerializeField] private Transform muzzle;

        private Vector3 _billboardRest;
        private Vector3 _crestRest;
        private Vector3 _crestRestScale = Vector3.one;
        private Vector3 _carpRest;
        private float _clock;
        private float _carpIdle;
        private float _crestIdle;
        private float _recoil;
        private float _surge;
        private float _facing = 1f;
        private bool _capturedRest;

        public Transform Muzzle => muzzle;
        public Transform Crest => crest;
        public Transform Carp => carp;
        internal float Clock => _clock;
        internal float RecoilRemaining => _recoil;
        internal float SurgeRemaining => _surge;

        internal void Face(Camera camera)
        {
            CaptureRest();
            InkTowerAlignment.AlignBillboard(transform, billboard, _billboardRest, camera);
        }

        internal void Aim(Vector3 target)
        {
            if (billboard == null || carp == null) return;
            var side = Vector3.Dot(target - transform.position, billboard.right);
            if (Mathf.Abs(side) < .05f) return;
            _facing = Mathf.Sign(side);
            carp.localScale = new Vector3(_facing, 1f, 1f);
        }

        internal void Recoil()
        {
            _recoil = RecoilDuration;
            _surge = SurgeDuration;
        }

        internal void Advance(float delta)
        {
            if (delta <= 0f) return;
            CaptureRest();
            _clock += delta;
            _carpIdle = Mathf.Repeat(_carpIdle + delta, CarpIdlePeriod);
            _crestIdle = Mathf.Repeat(_crestIdle + delta, CrestIdlePeriod);
            _recoil = Mathf.Max(0f, _recoil - delta);
            _surge = Mathf.Max(0f, _surge - delta);

            var carpAngle = _carpIdle * (2f * Mathf.PI / CarpIdlePeriod);
            var carpWave = Mathf.Sin(carpAngle);
            var carpDrift = Mathf.Cos(carpAngle);
            var cast = Mathf.Sin(_recoil / RecoilDuration * Mathf.PI);
            if (carp != null)
            {
                carp.localPosition = _carpRest + new Vector3(
                    _facing * (.014f * carpDrift + .082f * cast),
                    .028f * carpWave + .022f * cast,
                    0f);
                carp.localRotation = Quaternion.Euler(0f, 0f, -_facing * (3.0f * carpWave + 12.0f * cast));
            }

            var crestPhase = _crestIdle * (2f * Mathf.PI / CrestIdlePeriod) + 1.15f;
            var crestLift = Mathf.Sin(crestPhase);
            var crestSway = Mathf.Cos(crestPhase);
            var surgeProgress = 1f - _surge / SurgeDuration;
            var surgeDecay = _surge > 0f ? 1f - surgeProgress : 0f;
            var surgePulse = Mathf.Sin(surgeProgress * Mathf.PI) * surgeDecay;
            var surgeWhip = Mathf.Sin(surgeProgress * Mathf.PI * 2f) * surgeDecay;
            if (crest != null)
            {
                crest.localPosition = _crestRest + new Vector3(
                    .020f * crestSway + _facing * .028f * surgePulse,
                    .024f * crestLift + .046f * surgePulse,
                    0f);
                crest.localRotation = Quaternion.Euler(0f, 0f, 4.2f * crestSway - _facing * 11.0f * surgeWhip);
                crest.localScale = new Vector3(
                    _crestRestScale.x * (1f + .028f * crestSway + .12f * surgePulse),
                    _crestRestScale.y * (1f + .032f * crestLift + .12f * surgePulse),
                    _crestRestScale.z);
            }
        }

        private void CaptureRest()
        {
            if (_capturedRest) return;
            if (billboard != null) _billboardRest = billboard.localPosition;
            if (crest != null)
            {
                _crestRest = crest.localPosition;
                _crestRestScale = crest.localScale;
            }
            if (carp != null) _carpRest = carp.localPosition;
            _capturedRest = true;
        }
    }
}
