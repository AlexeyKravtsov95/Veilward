using UnityEngine;

namespace Veilward.Presentation
{
    public sealed class InkTideView : MonoBehaviour
    {
        private const float RecoilDuration = .28f;
        private const float RingDuration = .42f;
        private const float SpiritIdlePeriod = 2.6f;
        private const float BellIdlePeriod = 3.2f;

        [SerializeField] private Transform billboard;
        [SerializeField] private Transform bell;
        [SerializeField] private Transform spirit;
        [SerializeField] private Transform muzzle;

        private Vector3 _billboardRest;
        private Vector3 _bellRest;
        private Vector3 _spiritRest;
        private float _spiritIdle;
        private float _bellIdle;
        private float _recoil;
        private float _ring;
        private float _facing = 1f;
        private bool _capturedRest;

        public Transform Muzzle => muzzle;
        public Transform Bell => bell;
        public Transform Spirit => spirit;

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
            _ring = RingDuration;
        }

        internal void Advance(float delta)
        {
            if (delta <= 0f) return;
            CaptureRest();
            _spiritIdle = Mathf.Repeat(_spiritIdle + delta, SpiritIdlePeriod);
            _bellIdle = Mathf.Repeat(_bellIdle + delta, BellIdlePeriod);
            _recoil = Mathf.Max(0f, _recoil - delta);
            _ring = Mathf.Max(0f, _ring - delta);

            var spiritBreath = Mathf.Sin(_spiritIdle * (2f * Mathf.PI / SpiritIdlePeriod));
            var strike = Mathf.Sin(_recoil / RecoilDuration * Mathf.PI);
            if (spirit != null)
            {
                spirit.localPosition = _spiritRest + new Vector3(_facing * .07f * strike, .026f * spiritBreath + .045f * strike, 0f);
                spirit.localRotation = Quaternion.Euler(0f, 0f, -_facing * (2.6f * spiritBreath + 11f * strike));
            }

            var bellSway = Mathf.Sin(_bellIdle * (2f * Mathf.PI / BellIdlePeriod) + .7f);
            var ringProgress = 1f - _ring / RingDuration;
            var ringDecay = _ring > 0f ? 1f - ringProgress : 0f;
            var bellToll = Mathf.Sin(ringProgress * Mathf.PI * 2.5f) * ringDecay;
            if (bell != null)
            {
                bell.localPosition = _bellRest + new Vector3(0f, .012f * strike, 0f);
                bell.localRotation = Quaternion.Euler(0f, 0f, 3.6f * bellSway - _facing * 18f * bellToll);
            }
        }

        private void CaptureRest()
        {
            if (_capturedRest) return;
            if (billboard != null) _billboardRest = billboard.localPosition;
            if (bell != null) _bellRest = bell.localPosition;
            if (spirit != null) _spiritRest = spirit.localPosition;
            _capturedRest = true;
        }
    }
}
