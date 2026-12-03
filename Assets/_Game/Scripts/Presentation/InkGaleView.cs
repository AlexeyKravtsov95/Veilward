using UnityEngine;

namespace Veilward.Presentation
{
    public sealed class InkGaleView : MonoBehaviour
    {
        private const float RecoilDuration = .20f;
        private const float GustFlareDuration = .30f;
        private const float SpiritIdlePeriod = 2.5f;
        private const float TalismanIdlePeriod = 2.1f;

        [SerializeField] private Transform billboard;
        [SerializeField] private Transform talisman;
        [SerializeField] private Transform spirit;
        [SerializeField] private Transform muzzle;

        private Vector3 _billboardRest;
        private Vector3 _talismanRest;
        private Vector3 _spiritRest;
        private float _clock;
        private float _spiritIdle;
        private float _talismanIdle;
        private float _recoil;
        private float _gustFlare;
        private float _facing = 1f;
        private bool _capturedRest;

        public Transform Muzzle => muzzle;
        public Transform Talisman => talisman;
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
            _gustFlare = GustFlareDuration;
        }

        internal void Advance(float delta)
        {
            if (delta <= 0f) return;
            CaptureRest();
            _clock += delta;
            _spiritIdle = Mathf.Repeat(_spiritIdle + delta, SpiritIdlePeriod);
            _talismanIdle = Mathf.Repeat(_talismanIdle + delta, TalismanIdlePeriod);
            _recoil = Mathf.Max(0f, _recoil - delta);
            _gustFlare = Mathf.Max(0f, _gustFlare - delta);

            var spiritBreath = Mathf.Sin(_spiritIdle * (2f * Mathf.PI / SpiritIdlePeriod));
            var flick = Mathf.Sin(_recoil / RecoilDuration * Mathf.PI);
            if (spirit != null)
            {
                spirit.localPosition = _spiritRest + new Vector3(_facing * .075f * flick, .028f * spiritBreath + .040f * flick, 0f);
                spirit.localRotation = Quaternion.Euler(0f, 0f, -_facing * (2.4f * spiritBreath + 12f * flick));
            }

            var talismanPhase = _talismanIdle * (2f * Mathf.PI / TalismanIdlePeriod) + .9f;
            var talismanHover = Mathf.Sin(talismanPhase);
            var talismanTilt = Mathf.Cos(talismanPhase);
            var flareProgress = 1f - _gustFlare / GustFlareDuration;
            var flareDecay = _gustFlare > 0f ? 1f - flareProgress : 0f;
            var flareKick = Mathf.Sin(flareProgress * Mathf.PI * 2.5f) * flareDecay;
            if (talisman != null)
            {
                talisman.localPosition = _talismanRest + new Vector3(.018f * talismanTilt + _facing * .035f * flareDecay, .042f * talismanHover + .030f * flareDecay, 0f);
                talisman.localRotation = Quaternion.Euler(0f, 0f, 5.2f * talismanTilt - _facing * 20f * flareKick);
            }
        }

        private void CaptureRest()
        {
            if (_capturedRest) return;
            if (billboard != null) _billboardRest = billboard.localPosition;
            if (talisman != null) _talismanRest = talisman.localPosition;
            if (spirit != null) _spiritRest = spirit.localPosition;
            _capturedRest = true;
        }
    }
}
