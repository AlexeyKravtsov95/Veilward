using UnityEngine;
using UnityEngine.Rendering;

namespace Veilward.Presentation
{
    // Один прозрачный проход для всех Stone. Время и владение слотами остаются у BasicProjectilePool.
    [ExecuteAlways]
    internal sealed class StoneProjectileBatch : MonoBehaviour
    {
        private const int Chip = 3, Dust = 4, Flash = 5;
        private const int MaxQuads = BasicProjectilePool.Capacity * 7; // Пять сколов, пыль и блик.
        private readonly Vector3[] _vertices = new Vector3[MaxQuads * 4];
        private readonly Vector2[] _uv = new Vector2[MaxQuads * 4];
        private readonly Color32[] _colors = new Color32[MaxQuads * 4];
        private readonly int[] _indices = new int[MaxQuads * 6];
        private MeshRenderer _renderer;
        private Mesh _mesh;
        private Transform _camera;
        private int _count;
        private Vector3 _right, _up;
        private Matrix4x4 _toLocal;

        internal static StoneProjectileBatch Create(Transform parent, Camera camera)
        {
            var go = new GameObject("Stone Projectiles");
            go.transform.SetParent(parent, false);
            var batch = go.AddComponent<StoneProjectileBatch>();
            batch._camera = camera.transform;
            batch._renderer = go.AddComponent<MeshRenderer>();
            batch._renderer.sharedMaterial = Resources.Load<Material>("MAT_StoneProjectile");
            batch._renderer.shadowCastingMode = ShadowCastingMode.Off;
            batch._renderer.receiveShadows = false;
            batch._renderer.enabled = false;
            batch._mesh = new Mesh { name = "Stone Projectiles" };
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

        internal void Hide() => _renderer.enabled = false;

        internal void Render(BasicStrikeView[] shots, int[] levels)
        {
            _count = 0;
            _right = _camera.right;
            _up = _camera.up;
            _toLocal = transform.worldToLocalMatrix;
            for (int i = 0; i < shots.Length; i++)
            {
                var shot = shots[i];
                if (shot.Kind != BasicShotKind.Stone) continue;
                int level = Mathf.Clamp(levels[i], 1, 3);
                if (shot.IsFlying) Flight(shot, level);
                else Impact(shot.Target, level, (shot.Age - shot.FlightDuration) / (shot.Lifetime - shot.FlightDuration));
            }
            if (_count == 0) { Hide(); return; }
            _mesh.Clear();
            _mesh.SetVertices(_vertices, 0, _count * 4);
            _mesh.SetUVs(0, _uv, 0, _count * 4);
            _mesh.SetColors(_colors, 0, _count * 4);
            _mesh.SetTriangles(_indices, 0, _count * 6, 0);
            _renderer.enabled = true;
        }

        private void Flight(BasicStrikeView shot, int level)
        {
            float t = shot.Age / shot.FlightDuration;
            float sign = Mathf.Sign(Vector3.Dot(shot.LaunchTarget - shot.Source, _right));

            // Крошка отстаёт по той же дуге и осыпается вниз в плоскости камеры.
            for (int i = 0; i < 3; i++)
            {
                float lag = .105f + .08f * i;
                if (t < lag) continue;
                var point = shot.TrailPosition(t - lag) - _up * (.034f + i * i * .033f);
                if (i == 1) Stamp(Dust, point, .42f, -.5f, .57f);
                Stamp(Chip, point + _up * (.066f * Mathf.Sin(14 * t + 3 * i)),
                    .215f - .039f * i, 5 * t + i, 1 - i * .14f);
            }
            Stamp(level - 1, shot.HeadPosition, .49f + .022f * (level - 1), sign * (.15f - 1.65f * t), 1, sign);
            if (t < .30f) Stamp(Flash, shot.Source, .71f, -.35f, .92f * (1 - t / .30f));
        }

        private void Impact(Vector3 target, int level, float t)
        {
            float weight = 1 + .12f * (level - 1);
            float fade = 1 - Mathf.Clamp01(t);
            Stamp(Dust, target - _up * (.10f * t), (.47f + .44f * t) * weight, -.2f * t, fade * .93f);
            for (int i = 0; i < 2 + level; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * (.39f - .048f * i);
                float y = .14f + .205f * (i % 3);
                var offset = _right * (x * (.26f + .85f * t)) + _up * (y * t - .61f * t * t + .036f * i);
                Stamp(Chip, target + weight * offset, (.29f - .027f * i) * (.76f + .24f * fade),
                    i * 2.4f + 3.8f * t, Mathf.Min(1, 1.9f * fade));
            }
            if (t < .55f) Stamp(Flash, target, (.58f + .23f * t) * weight, .17f, 1 - t / .55f);
        }

        private void Stamp(int tile, Vector3 point, float size, float angle, float alpha, float facing = 1)
        {
            int v = _count++ * 4;
            float c = Mathf.Cos(angle) * size * .5f, s = Mathf.Sin(angle) * size * .5f;
            var x = _toLocal.MultiplyVector(_right * c + _up * s) * facing;
            var y = _toLocal.MultiplyVector(_up * c - _right * s);
            var center = _toLocal.MultiplyPoint3x4(point);
            _vertices[v] = center - x - y;
            _vertices[v + 1] = center - x + y;
            _vertices[v + 2] = center + x - y;
            _vertices[v + 3] = center + x + y;
            // Верхний ряд атласа — три уровня, нижний — скол, пыль и янтарный блик.
            float u = tile % 3 / 3f, bottom = tile < 3 ? .5f : 0;
            // Малый скол занимает только центр своего квадрата. Отсекаем прозрачные поля.
            float inset = tile == Chip ? .25f : 0;
            u += inset / 3;
            bottom += inset / 2;
            float width = (1 - 2 * inset) / 3, height = .5f - inset;
            _uv[v] = new Vector2(u, bottom);
            _uv[v + 1] = new Vector2(u, bottom + height);
            _uv[v + 2] = new Vector2(u + width, bottom);
            _uv[v + 3] = new Vector2(u + width, bottom + height);
            _colors[v] = _colors[v + 1] = _colors[v + 2] = _colors[v + 3] =
                new Color32(255, 255, 255, (byte)(255 * alpha));
        }
    }
}
