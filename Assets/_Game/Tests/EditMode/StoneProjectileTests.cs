using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Veilward.Domain;
using Veilward.Presentation;

namespace Veilward.Tests.EditMode
{
    public sealed class StoneProjectileTests
    {
        private GameObject _root;
        private BasicProjectilePool _pool;
        private MeshRenderer _renderer;
        private Mesh _mesh;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Stone test");
            var camera = _root.AddComponent<Camera>();
            camera.transform.rotation = Quaternion.Euler(30, 15, 0);
            _pool = new BasicProjectilePool(_root.transform, Resources.Load<Material>("MAT_StoneProjectile"), camera);
            _renderer = _root.GetComponentInChildren<StoneProjectileBatch>().GetComponent<MeshRenderer>();
            _mesh = _renderer.GetComponent<MeshFilter>().sharedMesh;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Assert.That(_mesh == null, Is.True);
        }

        private void Fire(int level, BasicShotKind kind = BasicShotKind.Stone) =>
            _pool.Play(kind, new AttackEvent(new TowerId(1), new EnemyId(2), new PathPosition(2, 1),
                10, 5, false), level, new Vector3(-1, .9f, 0));

        [Test]
        public void SharedInkAtlas_AlphaNoReadbackAndMobileCompression()
        {
            var material = _renderer.sharedMaterial;
            Assert.That(material, Is.SameAs(Resources.Load<Material>("MAT_StoneProjectile")));
            Assert.That(material.shader.name, Is.EqualTo("Veilward/InkBattleSprite"));
            Assert.That(material.GetFloat("_DepthWrite"), Is.Zero);
            var atlas = (Texture2D)material.GetTexture("_MainTex");
            Assert.That((atlas.width, atlas.height), Is.EqualTo((384, 256)));
            Assert.That(atlas.isReadable, Is.False);
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(atlas));
            Assert.That(importer.alphaIsTransparency && importer.DoesSourceTextureHaveAlpha(), Is.True);
            Assert.That(importer.mipmapEnabled, Is.True);
            foreach (var platform in new[] { "iPhone", "Android" })
            {
                var mobile = importer.GetPlatformTextureSettings(platform);
                Assert.That(mobile.overridden, Is.True);
                Assert.That(mobile.format, Is.EqualTo(TextureImporterFormat.ASTC_4x4));
            }
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void Stone_UsesLevelTileRotatesShedsChipsAndFadesLocally(int level)
        {
            Fire(level);
            Assert.That(_renderer.enabled, Is.True);
            var view = _pool.GetView(0);
            Assert.That(_mesh.vertexCount, Is.EqualTo(8), "stone and muzzle");
            var initial = _mesh.vertices;
            var tile = new Vector2((level - 1) / 3f, .5f);
            Assert.That(_mesh.uv[0], Is.EqualTo(tile));
            _pool.Advance(.12f);
            Assert.That(_mesh.vertexCount, Is.EqualTo(20), "three chips, dust and stone");
            Assert.That(_mesh.uv[16], Is.EqualTo(tile));
            var mid = _mesh.vertices;
            Assert.That(Vector3.Angle(initial[1] - initial[0], mid[17] - mid[16]), Is.InRange(40, 55));
            var center = _renderer.transform.TransformPoint((mid[16] + mid[19]) / 2);
            Assert.That(Vector3.Distance(center, view.HeadPosition), Is.LessThan(.0001f));
            Assert.That(_root.GetComponentsInChildren<LineRenderer>().All(l => !l.enabled), Is.True);
            _pool.Advance(.12f);
            Assert.That(view.ImpactVisible, Is.True);
            Assert.That(_mesh.vertexCount, Is.EqualTo((4 + level) * 4));
            var dust = _mesh.colors32[0].a;
            _pool.Advance(.1f);
            Assert.That(_mesh.colors32[0].a, Is.LessThan(dust));
            Assert.That(_mesh.vertexCount, Is.EqualTo((3 + level) * 4), "flash ended");
            foreach (var vertex in _mesh.vertices)
                Assert.That(Vector3.Distance(_renderer.transform.TransformPoint(vertex), view.Target), Is.LessThan(.9f));
            _pool.Advance(.06f);
            Assert.That(_renderer.enabled || view.ImpactVisible, Is.False);
        }

        [Test]
        public void FullBatch_OverflowReplacementAndResetLeaveNoStoneBehind()
        {
            for (int i = 0; i < BasicProjectilePool.Capacity; i++) Fire(3);
            _pool.Advance(.24f);
            Assert.That(_mesh.triangles.Length / 3, Is.EqualTo(168));
            for (int i = 0; i < BasicProjectilePool.Capacity; i++) Fire(1, BasicShotKind.Gale);
            Assert.That(_renderer.enabled, Is.False);
            Assert.That(_root.GetComponentsInChildren<LineRenderer>().Count(r => r.enabled), Is.EqualTo(24));
            Fire(2);
            Assert.That(_renderer.enabled, Is.True);
            _pool.Clear();
            Assert.That(_renderer.enabled, Is.False);
            Assert.That(_root.GetComponentsInChildren<LineRenderer>().All(r => !r.enabled), Is.True);
        }

        [Test]
        public void Slowdown_PreservesVisitedArcAndConvergesWithoutReversing()
        {
            var point = new Vector3(2, .8f, 1);
            var lead = .6f;
            var camera = _root.GetComponent<Camera>();
            var pool = new BasicProjectilePool(_root.transform, _renderer.sharedMaterial, camera,
                (a, duration) => (point, Vector3.right * lead));
            pool.Play(BasicShotKind.Stone, new AttackEvent(new TowerId(1), new EnemyId(2),
                new PathPosition(2, 1), 10, 5, false), 1, Vector3.zero);
            var shot = pool.GetView(0);
            Vector3 previous = Vector3.zero, halfway = Vector3.zero;
            for (var i = 1; i <= 32; i++)
            {
                float dx = i <= 16 ? .6f / 32 : .12f / 32;
                point.x += dx;
                lead = (32 - i) * dx;
                pool.Advance(.24f / 32);
                Assert.That(shot.HeadPosition.x - previous.x, Is.InRange(.05f, .09f), "step " + i);
                previous = shot.HeadPosition;
                if (i == 16) halfway = previous;
                if (i == 22)
                    Assert.That(Vector3.Distance(shot.TrailPosition(.5f), halfway), Is.LessThan(.0001f));
            }
            Assert.That(Vector3.Distance(halfway, new Vector3(1.3f, .75f, .5f)), Is.LessThan(.0001f));
            Assert.That(shot.HeadPosition, Is.EqualTo(point));
            var frozen = point;
            point += Vector3.right;
            pool.Advance(.1f);
            Assert.That(shot.Target, Is.EqualTo(frozen));
            Assert.That(shot.HeadPosition, Is.EqualTo(frozen));
        }

        [Test]
        public void LostTarget_NeverReacquiredUntilSlotReused()
        {
            Vector3? point = Vector3.one;
            int samples = 0;
            (Vector3, Vector3)? Resolve(AttackEvent attack, float duration)
            {
                samples++;
                Assert.That(attack.TargetEnemyId, Is.EqualTo(new EnemyId(2)));
                return point.HasValue ? (point.Value, Vector3.right * .4f) : null;
            }
            var pool = new BasicProjectilePool(_root.transform, _renderer.sharedMaterial, _root.GetComponent<Camera>(), Resolve);
            var attack = new AttackEvent(new TowerId(1), new EnemyId(2), new PathPosition(2, 1), 10, 5, false);
            pool.Play(BasicShotKind.Stone, attack, 2, Vector3.zero);
            var last = Vector3.one + Vector3.right * .2f;
            point = last;
            pool.Advance(.12f);
            point = null;
            pool.Advance(.02f);
            point = Vector3.right * 5;
            pool.Advance(.1f);
            Assert.That(pool.GetView(0).HeadPosition, Is.EqualTo(last));
            Assert.That(samples, Is.EqualTo(3));
            pool.Clear();
            Assert.That(pool.GetView(0).Target, Is.EqualTo(Vector3.zero));
            pool.Play(BasicShotKind.Stone, attack, 1, Vector3.up);
            pool.Advance(.24f);
            Assert.That(pool.GetView(0).HeadPosition, Is.EqualTo(point.Value));
            pool.Clear();
            pool.Play(BasicShotKind.Tide, attack, 1, Vector3.zero);
            pool.Advance(.2f);
            Assert.That(pool.GetView(0).Target, Is.EqualTo(point.Value));
            Assert.That(samples, Is.EqualTo(7));
            pool.Clear();
            pool.Play(BasicShotKind.Gale, attack, 1, Vector3.zero);
            pool.Advance(.14f);
            Assert.That(pool.GetView(0).Target, Is.EqualTo(new Vector3(2, .6f, 1)));
            Assert.That(samples, Is.EqualTo(7));
        }

        [Test]
        public void WarmedSeries_NoManagedAllocationsOrReplacement()
        {
            var material = _renderer.sharedMaterial;
            void Cycle()
            {
                Fire(1); Fire(2); Fire(3);
                for (int i = 0; i < 13; i++) _pool.Advance(1f / 30);
            }
            for (int i = 0; i < 10; i++) Cycle();
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++) Cycle();
            long bytes = System.GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(bytes, Is.Zero);
            Assert.That(_root.GetComponentsInChildren<StoneProjectileBatch>().Single().GetComponent<MeshRenderer>(), Is.SameAs(_renderer));
            Assert.That(_renderer.sharedMaterial, Is.SameAs(material));
            Assert.That(_renderer.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(_mesh));
        }
    }
}
