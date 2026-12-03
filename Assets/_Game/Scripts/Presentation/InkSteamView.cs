using UnityEngine;

namespace Veilward.Presentation
{
    public sealed class InkSteamView : MonoBehaviour
    {
        private const float RecoilDuration = .26f;
        private const float PlumeBurstDuration = .36f;
        private const float SpiritIdlePeriod = 2.7f;
        private const float PlumeIdlePeriod = 3.2f;

        [SerializeField] private Transform billboard;
        [SerializeField] private Transform plume;
        [SerializeField] private Transform spirit;
        [SerializeField] private Transform muzzle;

        private Vector3 _billboardRest;
        private Vector3 _plumeRest;
        private Vector3 _plumeRestScale = Vector3.one;
        private Vector3 _spiritRest;
        private float _clock;
        private float _spiritIdle;
        private float _plumeIdle;
        private float _recoil;
        private float _plumeBurst;
        private float _facing = 1f;
        private bool _capturedRest;

        public Transform Muzzle => muzzle;
        public Transform Plume => plume;
        public Transform Spirit => spirit;
        internal float Clock => _clock;
        internal float RecoilRemaining => _recoil;
        internal float PlumeBurstRemaining => _plumeBurst;

        internal void Face(Camera camera)
        {
            CaptureRest();
            InkTowerAlignment.AlignBillboard(transform, billboard, _billboardRest, camera);
        }

        internal void Aim(Vector3 target)
        {
            if (billboard == null || spirit == null) return;
            var side = Vector3.Dot(target - transform.position, billboard.right);
            if (Mathf.Abs(side) < .05f) return;
            _facing = Mathf.Sign(side);
            spirit.localScale = new Vector3(_facing, 1f, 1f);
        }

        internal void Recoil()
        {
            _recoil = RecoilDuration;
            _plumeBurst = PlumeBurstDuration;
        }

        internal void Advance(float delta)
        {
            if (delta <= 0f) return;
            CaptureRest();
            _clock += delta;
            _spiritIdle = Mathf.Repeat(_spiritIdle + delta, SpiritIdlePeriod);
            _plumeIdle = Mathf.Repeat(_plumeIdle + delta, PlumeIdlePeriod);
            _recoil = Mathf.Max(0f, _recoil - delta);
            _plumeBurst = Mathf.Max(0f, _plumeBurst - delta);

            var spiritBreath = Mathf.Sin(_spiritIdle * (2f * Mathf.PI / SpiritIdlePeriod));
            var cast = Mathf.Sin(_recoil / RecoilDuration * Mathf.PI);
            if (spirit != null)
            {
                spirit.localPosition = _spiritRest + new Vector3(
                    _facing * .072f * cast,
                    .020f * spiritBreath + .018f * cast,
                    0f);
                spirit.localRotation = Quaternion.Euler(0f, 0f, -_facing * (2.0f * spiritBreath + 11.5f * cast));
            }

            var plumePhase = _plumeIdle * (2f * Mathf.PI / PlumeIdlePeriod) + .85f;
            var plumeLift = Mathf.Sin(plumePhase);
            var plumeSway = Mathf.Cos(plumePhase);
            var burstProgress = 1f - _plumeBurst / PlumeBurstDuration;
            var burstDecay = _plumeBurst > 0f ? 1f - burstProgress : 0f;
            var burstPulse = Mathf.Sin(burstProgress * Mathf.PI) * burstDecay;
            var burstBillow = Mathf.Sin(burstProgress * Mathf.PI * 2f) * burstDecay;
            if (plume != null)
            {
                plume.localPosition = _plumeRest + new Vector3(
                    .018f * plumeSway + _facing * .026f * burstPulse,
                    .026f * plumeLift + .062f * burstPulse,
                    0f);
                plume.localRotation = Quaternion.Euler(0f, 0f, 3.2f * plumeSway - _facing * 9.5f * burstBillow);
                plume.localScale = new Vector3(
                    _plumeRestScale.x * (1f + .030f * plumeSway + .11f * burstPulse),
                    _plumeRestScale.y * (1f + .036f * plumeLift + .14f * burstPulse),
                    _plumeRestScale.z);
            }
        }

        private void CaptureRest()
        {
            if (_capturedRest) return;
            if (billboard != null) _billboardRest = billboard.localPosition;
            if (plume != null)
            {
                _plumeRest = plume.localPosition;
                _plumeRestScale = plume.localScale;
            }
            if (spirit != null) _spiritRest = spirit.localPosition;
            _capturedRest = true;
        }
    }
}
