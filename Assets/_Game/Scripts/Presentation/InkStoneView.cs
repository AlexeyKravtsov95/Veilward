using UnityEngine;

namespace Veilward.Presentation
{
    public sealed class InkStoneView : MonoBehaviour
    {
        private const float RecoilDuration = .28f;
        private const float SealShiftDuration = .38f;
        private const float SpiritIdlePeriod = 3.0f;
        private const float SealIdlePeriod = 3.4f;

        [SerializeField] private Transform billboard;
        [SerializeField] private Transform seal;
        [SerializeField] private Transform spirit;
        [SerializeField] private Transform muzzle;

        private Vector3 _billboardRest;
        private Vector3 _sealRest;
        private Vector3 _spiritRest;
        private float _clock;
        private float _spiritIdle;
        private float _sealIdle;
        private float _recoil;
        private float _sealShift;
        private float _facing = 1f;
        private bool _capturedRest;

        public Transform Muzzle => muzzle;
        public Transform Seal => seal;
        public Transform Spirit => spirit;
        internal float Clock => _clock;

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
            _sealShift = SealShiftDuration;
        }

        internal void Advance(float delta)
        {
            if (delta <= 0f) return;
            CaptureRest();
            _clock += delta;
            _spiritIdle = Mathf.Repeat(_spiritIdle + delta, SpiritIdlePeriod);
            _sealIdle = Mathf.Repeat(_sealIdle + delta, SealIdlePeriod);
            _recoil = Mathf.Max(0f, _recoil - delta);
            _sealShift = Mathf.Max(0f, _sealShift - delta);

            var spiritBreath = Mathf.Sin(_spiritIdle * (2f * Mathf.PI / SpiritIdlePeriod));
            var slam = Mathf.Sin(_recoil / RecoilDuration * Mathf.PI);
            if (spirit != null)
            {
                spirit.localPosition = _spiritRest + new Vector3(
                    _facing * .078f * slam,
                    .016f * spiritBreath - .022f * slam,
                    0f);
                spirit.localRotation = Quaternion.Euler(0f, 0f, -_facing * (1.7f * spiritBreath + 13f * slam));
            }

            var sealPhase = _sealIdle * (2f * Mathf.PI / SealIdlePeriod) + 1.1f;
            var sealHover = Mathf.Sin(sealPhase);
            var sealTilt = Mathf.Cos(sealPhase);
            var shiftProgress = 1f - _sealShift / SealShiftDuration;
            var shiftDecay = _sealShift > 0f ? 1f - shiftProgress : 0f;
            var seismicKick = Mathf.Sin(shiftProgress * Mathf.PI * 2.5f) * shiftDecay;
            if (seal != null)
            {
                seal.localPosition = _sealRest + new Vector3(
                    .010f * sealTilt + _facing * .028f * shiftDecay,
                    .024f * sealHover + .046f * shiftDecay,
                    0f);
                seal.localRotation = Quaternion.Euler(0f, 0f, 2.6f * sealTilt - _facing * 12f * seismicKick);
            }
        }

        private void CaptureRest()
        {
            if (_capturedRest) return;
            if (billboard != null) _billboardRest = billboard.localPosition;
            if (seal != null) _sealRest = seal.localPosition;
            if (spirit != null) _spiritRest = spirit.localPosition;
            _capturedRest = true;
        }
    }
}
