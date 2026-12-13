using UnityEngine;

namespace Veilward.Presentation
{
    // Одинаковая привязка к основанию, разная инерция духа над ним.
    public sealed class InkHybridView : MonoBehaviour
    {
        [SerializeField] private Transform billboard;
        [SerializeField] private Transform spirit;
        [SerializeField] private Transform muzzle;
        [SerializeField] private bool heavy;
        private Vector3 _rest;
        private float _phase, _cast, _facing = 1;
        public Transform Muzzle => muzzle;

        internal void Face(Camera camera)
        {
            _rest = spirit.localPosition;
            InkTowerAlignment.AlignBillboard(transform, billboard, billboard.localPosition, camera);
        }

        internal void Shoot(Vector3 target)
        {
            var side = Vector3.Dot(target - transform.position, billboard.right);
            if (Mathf.Abs(side) > .05f) _facing = Mathf.Sign(side);
            spirit.localScale = new Vector3(_facing, 1, 1);
            _cast = 1;
        }

        internal void Advance(float dt)
        {
            if (dt <= 0) return;
            _phase = Mathf.Repeat(_phase + dt * (heavy ? 2 : 3.2f), Mathf.PI * 2);
            _cast = Mathf.Max(0, _cast - dt / (heavy ? .38f : .23f));
            var pulse = Mathf.Sin(_cast * Mathf.PI);
            var sway = Mathf.Sin(_phase);
            var lift = heavy ? .012f * sway - .06f * pulse : .036f * sway + .03f * pulse;
            var lunge = heavy ? .025f * pulse : .09f * pulse + .024f * Mathf.Cos(_phase);
            spirit.localPosition = _rest + new Vector3(_facing * lunge, lift, 0);
            spirit.localRotation = Quaternion.Euler(0, 0, _facing * (heavy ? -3 * pulse : 5 * sway - 11 * pulse));
        }
    }
}
