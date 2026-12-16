using UnityEngine;

namespace Veilward.Presentation
{
    public sealed class InkEnemyView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer occluded;
        [SerializeField] private Sprite[] stride;
        [SerializeField] private float[] groundOffsets;
        [SerializeField] private bool warden;
        [SerializeField] private bool flying;
        [SerializeField, Min(.1f)] private float cyclesPerSecond = 3.5f;
        private static readonly int Tint = Shader.PropertyToID("_Tint");
        private MaterialPropertyBlock _approachProperties;
        internal bool HeartApproachVisible { get; private set; }
        internal SpriteRenderer Body => body;
        internal SpriteRenderer FlyingBody => flying ? body : null;
        private float _facing = 1f;
        private float _side = 1f;
        private float _portalEmergence = 1f;

        internal void SetHeartApproachVisible(bool visible)
        {
            if (occluded == null || visible == HeartApproachVisible) return;
            HeartApproachVisible = visible;
            // Меняем только существующий stencil-проход, обычный силуэт сохраняет палитру.
            if (visible)
            {
                _approachProperties ??= new MaterialPropertyBlock();
                _approachProperties.SetColor(Tint, new Color(.78f, .98f, .90f, .87f));
            }
            occluded.SetPropertyBlock(visible ? _approachProperties : null);
        }

        private void OnDisable()
        {
            SetHeartApproachVisible(false);
        }

        internal void SetPortalEmergence(float normalized)
        {
            _portalEmergence = Mathf.Clamp01(normalized);
        }

        internal void Face(Camera camera, Vector3 tangent)
        {
            if (camera == null) return;
            transform.rotation = camera.transform.rotation;
            var side = Vector3.Dot(tangent, camera.transform.right);
            if (!flying && tangent.sqrMagnitude > .000001f) _side = side / tangent.magnitude;
            if (Mathf.Abs(side) > .001f) _facing = Mathf.Sign(side);
        }

        internal void Sample(float clock, bool moving, float hit, float tail, bool dead)
        {
            var stridePhase = Mathf.Repeat(clock * cyclesPerSecond, 1f);
            var swing = Mathf.Sin(2f * Mathf.PI * stridePhase);
            float lift = 0f, offset = 0f, stretch = 1f;
            float lean = moving ? _side * (warden ? 1f : 2f) * swing : Mathf.Sin(clock * 3f);
            var opacity = 1f;
            if (flying)
            {
                lift = moving ? .09f * swing : .023f * Mathf.Sin(clock * 4f);
                lean = moving ? _facing * (-9f + 6f * swing) : 2f * Mathf.Sin(clock * 3f);
                offset = moving ? .025f * swing : 0f;
            }
            else if (tail < 0f)
            {
                // Шаг и дыхание меняют высоту плеч, опора не подпрыгивает вместе с ними.
                stretch += moving ? .018f * Mathf.Abs(swing) : .01f * Mathf.Sin(clock * 4f);
            }

            if (tail >= 0f)
            {
                lift = dead ? .18f * Mathf.Sin(Mathf.PI * tail) - .16f * tail : .34f * tail;
                lean = _facing * (dead ? 58f : -22f) * tail;
                offset = _facing * (dead ? -.24f : .21f) * tail;
                opacity = 1f - Mathf.SmoothStep(0f, 1f, tail);
            }
            else if (hit > 0f)
            {
                if (flying)
                {
                    offset -= _facing * .16f * hit;
                    lift += .07f * hit;
                    lean += _facing * 17f * hit;
                }
                else lean += _side * 8f * hit;
            }

            var frame = moving && tail < 0f ? Mathf.Min((int)(stridePhase * stride.Length), stride.Length - 1) : 0;
            var image = stride[frame];
            if (body.sprite != image) body.sprite = occluded.sprite = image;
            var tint = Color.Lerp(Color.white, new Color(1f, .52f, .36f), hit * .68f);
            var emergeScale = 1f;
            if (_portalEmergence < 0.999f && tail < 0f)
            {
                var emerge = Mathf.SmoothStep(0f, 1f, _portalEmergence);
                tint = Color.Lerp(new Color(0.24f, 0.12f, 0.42f, 1f), tint, emerge);
                opacity *= emerge;
                emergeScale = Mathf.Lerp(0.80f, 1f, emerge);
            }
            tint.a = opacity;
            body.color = occluded.color = tint;
            var pose = body.transform;
            var rotation = Quaternion.Euler(0f, 0f, lean);
            var scale = new Vector3(_facing * emergeScale, emergeScale * stretch, 1f);
            var translation = new Vector3(offset, lift, 0f);
            // Поворот и появление из портала вокруг основания рисунка, включая stencil-копию.
            if (!flying) translation -= rotation * (Vector3.up * (groundOffsets[frame] * scale.y));
            pose.SetLocalPositionAndRotation(translation, rotation);
            pose.localScale = scale;
        }
    }
}
