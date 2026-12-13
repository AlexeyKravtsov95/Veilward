using UnityEngine;
using UnityEngine.Rendering;

namespace Veilward.Presentation
{
    // Один прозрачный проход для всех Gale. Время и владение слотами остаются у BasicProjectilePool.
    [ExecuteAlways]
    internal sealed class GaleProjectileBatch : MonoBehaviour
    {
        private const int Feather = 12, Curl = 13, Leaf = 14, Burst = 15;
        private const int MaxQuads = BasicProjectilePool.Capacity * 7; // До четырёх перьев, двух фаз взмаха и импульса Muzzle.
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

        internal static GaleProjectileBatch Create(Transform parent, Camera camera)
        {
            var go = new GameObject("Gale Projectiles");
            go.transform.SetParent(parent, false);
            var batch = go.AddComponent<GaleProjectileBatch>();
            batch._camera = camera.transform;
            batch._renderer = go.AddComponent<MeshRenderer>();
            batch._renderer.sharedMaterial = Resources.Load<Material>("MAT_GaleProjectile");
            batch._renderer.shadowCastingMode = ShadowCastingMode.Off;
            batch._renderer.receiveShadows = false;
            batch._renderer.enabled = false;
            batch._mesh = new Mesh { name = "Gale Projectiles" };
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
                if (shot.Kind != BasicShotKind.Gale) continue;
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
            // На повороте порыв продолжает последнее движение головы.
            var direction = shot.LastSample < 2 ? shot.Aim - shot.Source
                : shot.HeadPosition - shot.PathSample(shot.LastSample - 2);
            return Mathf.Atan2(Vector3.Dot(direction, _up), Vector3.Dot(direction, _right));
        }

        private void Flight(BasicStrikeView shot, int level)
        {
            float t = shot.Age / shot.FlightDuration;
            float angle = Bearing(shot);
            var forward = _right * Mathf.Cos(angle) + _up * Mathf.Sin(angle);
            var side = _up * Mathf.Cos(angle) - _right * Mathf.Sin(angle);
            var head = shot.HeadPosition;
            float clock = t * BasicStrikeView.TrailSegments;

            // Раз в три узла отделяется перо. Его точка вылета лежит на уже пройденной боковой дуге.
            for (int i = 0; i <= level; i++)
            {
                int birth = shot.LastSample / 3 - i;
                if (birth < 0) break;
                int sample = birth * 3;
                var origin = shot.PathSample(sample);
                float age = (clock - sample) / (3 * (level + 1));
                float fade = (1 - age * age) * Mathf.Clamp01((.89f - (head - origin).magnitude) * 5);
                float sign = birth % 2 == 0 ? 1 : -1;
                float drift = sign * (.07f + .17f * Mathf.Sin(age * 2));
                bool gold = level == 3 && birth % 3 == 1;
                float size = (gold ? .15f : .23f) * (.7f + .3f * fade);
                Stamp(gold ? Leaf : Feather, origin + side * drift, size, size * (.65f + .35f * age),
                    angle - .45f + sign * (age * 2.4f - .4f), fade);
            }

            // Уложить взмах в 140 мс. Перекрёстное затухание оставляет видимым передний край.
            float phase = Mathf.Min(3, t * 4.1f);
            int index = Mathf.FloorToInt(phase);
            int tile = (level - 1) * 4 + index;
            float blend = Mathf.SmoothStep(0, 1, phase - index);
            float beat = Mathf.Sin(t * Mathf.PI);
            float width = (.65f + .062f * level) * (.63f + .37f * Mathf.Min(1, t * 5));
            float height = width * (1.08f + .18f * beat);
            float bank = angle + .22f * Mathf.Sin(t * 2 * Mathf.PI);
            var center = head - forward * (.17f * width);
            Stamp(tile, center, width, height, bank, 1 - blend * blend);
            if (index < 3) Stamp(tile + 1, center, width, height, bank, blend);
            if (t < .4f) Stamp(Curl, shot.Source, .46f, .52f, angle + t * 3, 1 - t / .4f);
        }

        private void Impact(BasicStrikeView shot, int level)
        {
            float t = Mathf.Clamp01((shot.Age - shot.FlightDuration) / (shot.Lifetime - shot.FlightDuration));
            float fade = 1 - t, spread = 1 - fade * fade;
            float angle = Bearing(shot);
            var target = shot.Target;
            // Веер раскрывается в плоскости корпуса. Оба крыла расходятся поперёк полёта.
            for (int i = 0; i < level + 2; i++)
            {
                float sign = i % 2 == 0 ? 1 : -1;
                float a = angle + sign * (.46f + .41f * (i / 2) + .42f * spread);
                var axis = _right * Mathf.Cos(a) + _up * Mathf.Sin(a);
                float distance = .08f + (.22f + .052f * (i % 3)) * spread;
                bool gold = level == 3 && i == 4;
                float size = gold ? .17f : .18f + .085f * fade;
                Stamp(gold ? Leaf : Feather, target + axis * distance, size, size,
                    a - .56f + sign * t * 2, 1 - t * t);
            }
            float fan = (.48f + .055f * level) * (1 + .3f * spread);
            Stamp(Curl, target, fan, fan * .82f, angle + spread * 2, 1 - 1.5f * t);
            Stamp(Burst, target, fan, fan, angle, fade * fade);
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
