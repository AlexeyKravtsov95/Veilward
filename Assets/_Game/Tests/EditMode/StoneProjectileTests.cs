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
            _renderer = _root.GetComponentInChildren<MeshRenderer>();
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
            Assert.That(_root.GetComponentsInChildren<MeshRenderer>().Single(), Is.SameAs(_renderer));
            Assert.That(_renderer.sharedMaterial, Is.SameAs(material));
            Assert.That(_renderer.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(_mesh));
        }
    }
}
