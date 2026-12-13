using UnityEngine;
using UnityEngine.Rendering;

namespace Veilward.Presentation
{
    // Один прозрачный проход для всех Tide. Время и владение слотами остаются у BasicProjectilePool.
    [ExecuteAlways]
    internal sealed class TideProjectileBatch : MonoBehaviour
    {
        private const int Bead = 12, Curl = 13, Ripple = 14, Splash = 15;
        private const int MaxQuads = BasicProjectilePool.Capacity * 9; // L3 — до шести брызг, рябь, веер и капля.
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

        internal static TideProjectileBatch Create(Transform parent, Camera camera)
        {
            var go = new GameObject("Tide Projectiles");
            go.transform.SetParent(parent, false);
            var batch = go.AddComponent<TideProjectileBatch>();
            batch._camera = camera.transform;
            batch._renderer = go.AddComponent<MeshRenderer>();
            batch._renderer.sharedMaterial = Resources.Load<Material>("MAT_TideProjectile");
            batch._renderer.shadowCastingMode = ShadowCastingMode.Off;
            batch._renderer.receiveShadows = false;
            batch._renderer.enabled = false;
            batch._mesh = new Mesh { name = "Tide Projectiles" };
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

        internal void Render(BasicStrikeView[] shots, int[] levels)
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
                if (shot.Kind != BasicShotKind.Tide) continue;
                int level = Mathf.Clamp(levels[i], 1, 3);
                if (shot.IsFlying) Flight(shot, level);
                else Impact(shot, level);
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

        private float Bearing(BasicStrikeView shot)
        {
            // На повороте всплеск продолжает последнее движение головы, а не исходный луч к цели.
            var direction = shot.LastSample < 2 ? shot.Aim - shot.Source
                : shot.HeadPosition - shot.TideSample(shot.LastSample - 2);
            return Mathf.Atan2(Vector3.Dot(direction, _up), Vector3.Dot(direction, _right));
        }

        private void Flight(BasicStrikeView shot, int level)
        {
            var head = shot.HeadPosition;
            float t = shot.Age / shot.FlightDuration;
            float angle = Bearing(shot);
            var forward = _right * Mathf.Cos(angle) + _up * Mathf.Sin(angle);
            var side = _up * Mathf.Cos(angle) - _right * Mathf.Sin(angle);

            // Капля остаётся в узле пройденного пути. Поперечный разлёт и падение зависят от её возраста.
            float clock = t * BasicStrikeView.TrailSegments;
            int count = level + 2;
            int interval = level == 1 ? 3 : 2;
            for (int i = 0; i < count; i++)
            {
                int birth = shot.LastSample / interval - i;
                int sample = birth * interval;
                if (sample < 0) continue;
                float age = (clock - sample) / (count * interval);
                var origin = shot.TideSample(sample);
                float fade = (1 - age * age) * Mathf.Clamp01((.86f - (head - origin).magnitude) * 5);
                float spread = (birth % 2 == 0 ? 1 : -1) * (.085f + .15f * age);
                var point = origin + side * spread - _up * (.08f * age * age);
                float size = .115f + .065f * fade;
                Stamp(Bead, point, size, size, angle + spread * 3, fade);
            }

            // Четыре последовательные фазы без обратной прокрутки. Нос остаётся на оси движения.
            float phase = Mathf.Min(3, t * 3.75f);
            int index = Mathf.FloorToInt(phase);
            int tile = (level - 1) * 4 + index;
            float blend = Mathf.SmoothStep(0, 1, phase - index);
            float swell = Mathf.Sin(2 * Mathf.PI * t);
            float width = (.60f + .061f * level) * (.62f + .38f * Mathf.Min(1, 5 * t));
            float height = width * (1.14f + .10f * swell);
            var center = head - forward * (.21f * width);
            Stamp(tile, center, width, height, angle, 1 - blend * blend);
            if (index < 3) Stamp(tile + 1, center, width, height, angle, blend);
            if (t < .3f) Stamp(Curl, shot.Source, .46f, .43f, angle - .35f, 1 - t / .3f);
        }

        private void Impact(BasicStrikeView shot, int level)
        {
            float t = Mathf.Clamp01((shot.Age - shot.FlightDuration) / (shot.Lifetime - shot.FlightDuration));
            float fade = 1 - t, spread = 1 - fade * fade;
            float angle = Bearing(shot);
            var target = shot.Target;
            // Рябь лежит в плоскости рисунка на корпусе. У Летуна нет проекции на дорогу.
            float width = .44f + .36f * spread;
            Stamp(Ripple, target, width, width * .85f, 0, 1 - 1.52f * t);
            for (int i = 0; i < level + 3; i++)
            {
                float a = angle - 1.42f + 2.84f * i / (level + 2);
                var axis = _right * Mathf.Cos(a) + _up * Mathf.Sin(a);
                float distance = .08f + (.22f + .057f * (i % 3)) * spread;
                var point = target + axis * distance - _up * (.14f * t * t);
                float size = .105f + .08f * fade;
                Stamp(Bead, point, size, size, a, 1 - t * t);
            }
            float fan = (.43f + .061f * level) * (1 + .21f * spread);
            Stamp(Splash, target, fan, fan, angle + Mathf.PI, fade * fade);
            Stamp(Bead, target, .22f * fade, .24f * fade, angle, 1 - 2 * t);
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

            float u = tile % 4 * .25f, bottom = (3 - tile / 4) * .25f;
            float top = bottom + .25f;
            _uv[v] = new Vector2(u, bottom);
            _uv[v + 1] = new Vector2(u, top);
            _uv[v + 2] = new Vector2(u + .25f, bottom);
            _uv[v + 3] = new Vector2(u + .25f, top);
            _colors[v] = _colors[v + 1] = _colors[v + 2] = _colors[v + 3] =
                new Color32(255, 255, 255, (byte)(255 * alpha));
        }
    }
}
