using UnityEngine;
using UnityEngine.Rendering;

namespace Veilward.Presentation
{
    // Один прозрачный проход для всех Flame. Время и владение слотами остаются у FlameProjectilePool.
    [ExecuteAlways]
    internal sealed class FlameProjectileBatch : MonoBehaviour
    {
        private const int Core = 12, Tongue = 13, Ember = 14, Flash = 15, Glow = 16;
        private const int MaxQuads = FlameProjectilePool.Capacity * 12; // L3 при контакте — ореол, пять языков, пять искр и вспышка.
        private readonly Vector3[] _vertices = new Vector3[MaxQuads * 4];
        private readonly Vector2[] _uv = new Vector2[MaxQuads * 4];
        private readonly Color32[] _colors = new Color32[MaxQuads * 4];
        private readonly int[] _indices = new int[MaxQuads * 6];
        private MeshRenderer _renderer;
        private Mesh _mesh;
        private Transform _camera;
        private int _count;
#if UNITY_EDITOR
        internal int UploadCount { get; private set; }
#endif
        private Vector3 _right, _up, _localRight, _localUp;
        private Matrix4x4 _toLocal;

        internal static FlameProjectileBatch Create(Transform parent, Camera camera)
        {
            var go = new GameObject("Flame Projectiles");
            go.transform.SetParent(parent, false);
            var batch = go.AddComponent<FlameProjectileBatch>();
            batch._camera = camera.transform;
            batch._renderer = go.AddComponent<MeshRenderer>();
            batch._renderer.sharedMaterial = Resources.Load<Material>("MAT_FlameProjectile");
            batch._renderer.shadowCastingMode = ShadowCastingMode.Off;
            batch._renderer.receiveShadows = false;
            batch._renderer.enabled = false;
            batch._mesh = new Mesh { name = "Flame Projectiles" };
            batch._mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = batch._mesh;
            for (int i = 0; i < MaxQuads; i++)
            {
                int j = i * 6, v = i * 4;
                batch._indices[j] = v;
                batch._indices[j + 1] = batch._indices[j + 3] = v + 1;
                batch._indices[j + 2] = batch._indices[j + 5] = v + 2;
                batch._indices[j + 4] = v + 3;
            }
            return batch;
        }

        private void OnDestroy()
        {
            if (UnityEngine.Application.isPlaying) Destroy(_mesh);
            else DestroyImmediate(_mesh);
        }

        internal void Hide()
        {
            _renderer.enabled = false;
            _mesh.Clear();
        }

        internal void Render(FlameShot[] shots, int[] levels)
        {
            _count = 0;
            _right = _camera.right;
            _up = _camera.up;
            _toLocal = transform.worldToLocalMatrix;
            _localRight = _toLocal.MultiplyVector(_right);
            _localUp = _toLocal.MultiplyVector(_up);
            for (int i = 0; i < shots.Length; i++)
            {
                var shot = shots[i];
                if (shot.Remaining <= 0) continue;
                int level = Mathf.Clamp(levels[i], 1, 3);
                if (shot.IsFlying) Flight(shot, level);
                else Impact(shot.Target, level, (shot.Age - FlameShot.FlightDuration) / (FlameShot.Lifetime - FlameShot.FlightDuration));
            }
            if (_count == 0) { Hide(); return; }
            _mesh.Clear();
            _mesh.SetVertices(_vertices, 0, _count * 4);
            _mesh.SetUVs(0, _uv, 0, _count * 4);
            _mesh.SetColors(_colors, 0, _count * 4);
            _mesh.SetTriangles(_indices, 0, _count * 6, 0);
#if UNITY_EDITOR
            // Одна полная запись геометрии в Mesh. Пустая очистка не отправляет вершин.
            UploadCount++;
#endif
            _renderer.enabled = true;
        }

        private void Flight(FlameShot shot, int level)
        {
            var head = shot.HeadPosition;
            var direction = shot.TrailVisible ? head - shot.Behind(.15f) : shot.Aim - head;
            float angle = Mathf.Atan2(Vector3.Dot(direction, _up), Vector3.Dot(direction, _right));
            var forward = _right * Mathf.Cos(angle) + _up * Mathf.Sin(angle);
            var side = _up * Mathf.Cos(angle) - _right * Mathf.Sin(angle);
            float t = shot.Age / FlameShot.FlightDuration;
            float pulse = Mathf.Sin((7 + level * 2) * t + .7f);
            float size = (.57f + .045f * level) * (.65f + .35f * Mathf.Min(1, 5 * t));
            Stamp(Glow, head, size * 1.4f, size * 1.15f, angle, .38f + .06f * pulse);
            if (shot.TrailVisible)
            {
                var tail = shot.TailEnd;
                var span = head - tail;
                float length = new Vector2(Vector3.Dot(span, _right), Vector3.Dot(span, _up)).magnitude;
                float trailAngle = Mathf.Atan2(Vector3.Dot(span, _up), Vector3.Dot(span, _right));
                Stamp(Tongue, (tail + head) * .5f, length, length * (.42f + .14f * pulse), trailAngle - .25f, .84f);

                // Последние 3–5 угольков отделяются вдоль пройденного пути и быстро гаснут.
                int count = level + 2;
                for (int i = 0; i < count; i++)
                {
                    float age = Mathf.Repeat(shot.SampleTime + i, count);
                    int born = Mathf.RoundToInt(shot.SampleTime - age);
                    if (born < 0) continue;
                    float fade = 1 - age / count;
                    var point = shot.EmberOrigin(born) + side * ((born % 2 == 0 ? 1 : -1) * (.13f + .033f * age))
                        + _up * (.013f * age);
                    Stamp(Ember, point, .12f + .05f * fade, .12f + .05f * fade, angle + born, fade);
                }
            }

            // Центр белой части мастер-листа лежит на 74% ширины ячейки.
            var pivot = head - forward * (.24f * size);
            float phase = t * (3 + level);
            int index = Mathf.FloorToInt(phase), row = 4 * (level - 1);
            float blend = phase - index;
            float height = size * (1.22f + .06f * pulse);
            Stamp(row + index % 4, pivot, size, height, angle, 1 - blend * blend);
            Stamp(row + (index + 1) % 4, pivot, size, height, angle, blend);
            float core = (.24f + .045f * level) * (1 + pulse * .10f);
            Stamp(Core, head - forward * .04f, core, core, angle - .12f, .58f + .13f * level);
            if (t < 1f / 3) Stamp(Flash, shot.Source, .46f, .46f, -.3f, 1 - 3 * t);
        }

        private void Impact(Vector3 target, int level, float t)
        {
            t = Mathf.Clamp01(t);
            float fade = 1 - t, spread = 1 - fade * fade;
            float size = .43f + .1f * level;
            Stamp(Glow, target, size * 1.4f, size * 1.4f, 0, .58f * fade);
            for (int i = 0; i < level + 2; i++)
            {
                float angle = .05f + 3.04f * i / (level + 1);
                var axis = _right * Mathf.Cos(angle) + _up * Mathf.Sin(angle);
                var tip = target + axis * (.078f + .26f * spread);
                Stamp(Tongue, tip, .40f * (1 - t * t), .33f * (1 - t * t), angle - .42f + t, 1 - t * t);
                var spark = tip + _up * (.23f * t + .055f * (i % 2));
                Stamp(Ember, spark, .18f, .17f, angle + .5f * t, 1 - t * t);
            }
            if (t < .56f)
                Stamp(Flash, target, size, size, -.14f + .35f * t, 1 - t / .56f);
        }

        private void Stamp(int tile, Vector3 point, float width, float height, float angle, float alpha)
        {
            if (alpha < .005f) return;
            int v = _count++ * 4;
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            var x = (_localRight * c + _localUp * s) * (.5f * width);
            var y = (_localUp * c - _localRight * s) * (.5f * height);
            var center = _toLocal.MultiplyPoint3x4(point);
            _vertices[v] = center - x - y;
            _vertices[v + 1] = center - x + y;
            _vertices[v + 2] = center + x - y;
            _vertices[v + 3] = center + x + y;

            int cell = tile == Glow ? Ember : tile;
            float u = cell % 4 * .25f, bottom = (3 - cell / 4) * .25f;
            float top = bottom + .25f;
            if (tile == Ember) bottom += .125f;
            if (tile == Glow) top -= .125f;
            _uv[v] = new Vector2(u, bottom);
            _uv[v + 1] = new Vector2(u, top);
            _uv[v + 2] = new Vector2(u + .25f, bottom);
            _uv[v + 3] = new Vector2(u + .25f, top);
            _colors[v] = _colors[v + 1] = _colors[v + 2] = _colors[v + 3] =
                new Color32(255, 255, 255, (byte)(255 * alpha));
        }
    }
}
