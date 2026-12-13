using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Veilward.Domain;
using Veilward.Presentation;

namespace Veilward.Tests.EditMode
{
    public sealed class FlameProjectileTests
    {
        private GameObject _root;
        private FlameProjectilePool _pool;
        private MeshRenderer _renderer;
        private Mesh _mesh;
        private Vector3? _body;
        private int _samples;
        private readonly AttackEvent _attack = new AttackEvent(new TowerId(3), new EnemyId(7),
            new PathPosition(2, 0), 15, 10, false);

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Flame test");
            _body = new Vector3(2, .8f, 0);
            _samples = 0;
            _pool = new FlameProjectilePool(_root.transform, _root.AddComponent<Camera>(), Resolve);
            _renderer = _root.GetComponentInChildren<MeshRenderer>();
            _mesh = _renderer.GetComponent<MeshFilter>().sharedMesh;
        }

        private (Vector3, Vector3)? Resolve(AttackEvent attack, float duration)
        {
            _samples++;
            if (attack.TargetEnemyId != _attack.TargetEnemyId || duration != .2f || !_body.HasValue) return null;
            return (_body.Value, Vector3.right * .2f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Assert.That(_mesh == null, Is.True);
        }

        [Test]
        public void InkAtlas_AlphaMipsAndCompression()
        {
            var material = _renderer.sharedMaterial;
            Assert.That(material, Is.SameAs(Resources.Load<Material>("MAT_FlameProjectile")));
            Assert.That(material.shader.name, Is.EqualTo("Veilward/InkBattleSprite"));
            Assert.That(material.GetFloat("_DepthWrite"), Is.Zero);
            var atlas = (Texture2D)material.GetTexture("_MainTex");
            Assert.That((atlas.width, atlas.height), Is.EqualTo((512, 512)));
            Assert.That(atlas.isReadable, Is.False);
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(atlas));
            Assert.That(importer.alphaIsTransparency && importer.DoesSourceTextureHaveAlpha(), Is.True);
            Assert.That(importer.mipmapEnabled && importer.sRGBTexture, Is.True);
            Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Trilinear));
            foreach (var platform in new[] { "iPhone", "Android" })
            {
                var mobile = importer.GetPlatformTextureSettings(platform);
                Assert.That(mobile.overridden, Is.True);
                Assert.That(mobile.format, Is.EqualTo(TextureImporterFormat.ASTC_4x4));
            }
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void DistinctRows_FourPhases_SparksAndLocalFlash(int level)
        {
            _pool.Play(_attack, level, Vector3.zero);
            _pool.FlushMesh();
            var shot = _pool.GetView(0);
            Assert.That(_renderer.enabled, Is.True);
            Assert.That(shot.TrailVisible, Is.False);
            var flash = new Vector2(.75f, 0);
            Assert.That(_mesh.uv[12], Is.EqualTo(flash));
            float row = 1 - .25f * level;
            for (int i = 0; i < 4; i++)
            {
                if (i > 0) _pool.Advance(.2f / (3 + level));
                _pool.FlushMesh();
                var uv = _mesh.uv.Where((_, j) => j % 4 == 0).ToArray();
                Assert.That(uv, Does.Contain(new Vector2(.25f * i, row)));
                Assert.That(uv, Does.Contain(Vector2.zero), "Слой ядра");
                if (i == 0) continue;
                Assert.That(shot.TrailVisible, Is.True);
                Assert.That(Vector3.Distance(shot.HeadPosition, shot.TailEnd), Is.LessThanOrEqualTo(.48001f));
                Assert.That(uv.Count(v => v == new Vector2(.5f, .125f)), Is.EqualTo(level + 2));
            }
            _pool.Advance(.2f - shot.Age);
            _pool.FlushMesh();
            Assert.That(shot.ImpactVisible, Is.True);
            Assert.That(shot.TrailVisible, Is.False);
            Assert.That(_mesh.vertexCount, Is.EqualTo(4 * (6 + 2 * level)));
            var vertices = _mesh.vertices;
            Assert.That(Vector3.Distance(vertices[vertices.Length - 4], vertices[vertices.Length - 3]),
                Is.EqualTo(.43f + .1f * level).Within(.0001f));
            var firstAlpha = _mesh.colors32[0].a;
            _pool.Advance(.1f);
            _pool.FlushMesh();
            Assert.That(_mesh.colors32[0].a, Is.LessThan(firstAlpha));
            Assert.That(_mesh.vertexCount, Is.EqualTo(4 * (5 + 2 * level)));
            _pool.Advance(2f / 30);
            Assert.That(_renderer.enabled, Is.False);
            Assert.That(shot.Remaining, Is.Zero);
            Assert.That(_mesh.vertexCount, Is.Zero);
        }

        [Test]
        public void TurnAndLoss_PreservePastAndLockLastCenterUntilReuse()
        {
            _pool.Play(_attack, 3, Vector3.zero);
            var view = _pool.GetView(0);
            _pool.Advance(.1f);
            var halfway = view.HeadPosition;
            Assert.That(Vector3.Distance(halfway, new Vector3(1.1f, .5f, 0)), Is.LessThan(.0001f));
            var last = new Vector3(2, .96f, .22f);
            _body = last;
            _pool.Advance(.025f);
            Assert.That(Vector3.Distance(view.EmberOrigin(12), halfway), Is.LessThan(.0001f));
            _body = null;
            _pool.Advance(.025f);
            var queries = _samples;
            _body = Vector3.left;
            _pool.Advance(.05f);
            Assert.That(view.HeadPosition, Is.EqualTo(last));
            _pool.Advance(.1f);
            Assert.That(_samples, Is.EqualTo(queries));
            Assert.That(view.Target, Is.EqualTo(last));
            _pool.Clear();
            _pool.Play(_attack, 1, Vector3.up);
            Assert.That(view.EmberOrigin(12), Is.EqualTo(Vector3.up));
            _pool.Advance(.2f);
            Assert.That(view.HeadPosition, Is.EqualTo(Vector3.left));
        }

        [Test]
        public void FlushMesh_UsesFinalStateAndDiscardsClearedOrExpiredShots()
        {
            var batch = _renderer.GetComponent<FlameProjectileBatch>();
            for (int i = 0; i < 8; i++) _pool.Play(_attack, 3, Vector3.zero);
            _pool.Advance(.1f);
            _pool.Advance(.1f);
            Assert.That(batch.UploadCount, Is.Zero);
            Assert.That(_mesh.vertexCount, Is.Zero);
            _pool.FlushMesh();
            Assert.That(batch.UploadCount, Is.EqualTo(1));
            Assert.That(_mesh.vertexCount, Is.EqualTo(8 * 12 * 4));
            _pool.Advance(0);
            _pool.FlushMesh();
            Assert.That(batch.UploadCount, Is.EqualTo(1));

            _pool.Play(_attack, 1, Vector3.one);
            _pool.Clear();
            Assert.That(_renderer.enabled, Is.False);
            Assert.That(_mesh.vertexCount, Is.Zero);
            _pool.FlushMesh();
            Assert.That(batch.UploadCount, Is.EqualTo(1));
            _pool.Play(_attack, 2, Vector3.one);
            _pool.Advance(FlameShot.Lifetime);
            _pool.FlushMesh();
            Assert.That(batch.UploadCount, Is.EqualTo(1));
            Assert.That(_mesh.vertexCount, Is.Zero);
            Assert.That(_renderer.enabled, Is.False);
        }

        [Test]
        public void EightL3ShotsFit_600ShotsReuseMeshAndAllocateNothing()
        {
            void Volley()
            {
                for (int i = 0; i < 8; i++) _pool.Play(_attack, 3, Vector3.zero);
            }
            void Series()
            {
                Volley();
                _pool.FlushMesh();
                for (int i = 0; i < 13; i++)
                {
                    _pool.Advance(1f / 30);
                    _pool.FlushMesh();
                }
            }
            var material = _renderer.sharedMaterial;
            Volley();
            _pool.Advance(.2f);
            _pool.FlushMesh();
            Assert.That(_mesh.triangles.Length / 3, Is.EqualTo(192));
            _pool.Clear();
            var batch = _renderer.GetComponent<FlameProjectileBatch>();
            for (int i = 0; i < 10; i++) Series();
            int uploads = batch.UploadCount;
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 75; i++) Series();
            long bytes = System.GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(bytes, Is.Zero);
            Assert.That(batch.UploadCount - uploads, Is.EqualTo(75 * 11), "Вылет и десять видимых шагов на залп");
            Assert.That(_root.GetComponentsInChildren<Renderer>(true).Single(), Is.SameAs(_renderer));
            Assert.That(_renderer.sharedMaterial, Is.SameAs(material));
            Assert.That(_renderer.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(_mesh));
        }
    }
}
