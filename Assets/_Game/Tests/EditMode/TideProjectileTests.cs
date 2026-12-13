using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Veilward.Domain;
using Veilward.Presentation;

namespace Veilward.Tests.EditMode
{
    public sealed class TideProjectileTests
    {
        private GameObject _root;
        private BasicProjectilePool _pool;
        private TideProjectileBatch _batch;
        private MeshRenderer _renderer;
        private Mesh _mesh;
        private Vector3? _center;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Tide test");
            _center = Vector3.right * 3;
            _pool = new BasicProjectilePool(_root.transform, _root.AddComponent<Camera>(), Resolve);
            _batch = _root.GetComponentsInChildren<TideProjectileBatch>().Single();
            _renderer = _batch.GetComponent<MeshRenderer>();
            _mesh = _batch.GetComponent<MeshFilter>().sharedMesh;
        }

        private (Vector3, Vector3)? Resolve(AttackEvent attack, float duration) =>
            _center.HasValue ? (_center.Value, Vector3.right * .24f) : null;

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Assert.That(_mesh == null, Is.True);
        }

        private void Fire(int id, BasicShotKind kind = BasicShotKind.Tide, int level = 3) =>
            _pool.Play(kind, new AttackEvent(new TowerId(id), new EnemyId(id), new PathPosition(1, 0),
                id, 10, false), level, Vector3.zero);

        private void Frame(float seconds)
        {
            _pool.Advance(seconds);
            _pool.FlushTideMesh();
            _pool.FlushGaleMesh();
        }

        [Test]
        public void SharedAtlas_TransparentInk_NoReadbackOrDepthWrites()
        {
            var material = _renderer.sharedMaterial;
            Assert.That(material, Is.SameAs(Resources.Load<Material>("MAT_TideProjectile")));
            Assert.That(material.shader.name, Is.EqualTo("Veilward/InkBattleSprite"));
            Assert.That(material.GetFloat("_DepthWrite"), Is.Zero);
            var atlas = (Texture2D)material.mainTexture;
            Assert.That((atlas.width, atlas.height), Is.EqualTo((512, 512)));
            Assert.That(atlas.isReadable, Is.False);
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(atlas));
            Assert.That(importer.alphaIsTransparency && importer.DoesSourceTextureHaveAlpha(), Is.True);
            Assert.That(importer.sRGBTexture && importer.mipmapEnabled, Is.True);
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
        public void FourPhases_DropletsAndLocalSplash(int level)
        {
            Fire(1, level: level);
            var shot = _pool.GetView(0);
            for (int phase = 0; phase < 4; phase++)
            {
                Frame(phase == 0 ? 0 : .055f);
                Assert.That(_renderer.enabled && shot.IsFlying, Is.True);
                var uv = _mesh.uv;
                var tiles = uv.Where((_, i) => i % 4 == 0).ToArray();
                CollectionAssert.Contains(tiles, new Vector2(.25f * phase, 1 - .25f * level));
                Assert.That(_root.GetComponentsInChildren<LineRenderer>().All(l => !l.enabled && l.positionCount == 0), Is.True);
                var vertices = _mesh.vertices;
                CollectionAssert.Contains(tiles, Vector2.zero);
                Assert.That(tiles.Contains(new Vector2(.25f, 0)), Is.EqualTo(shot.Age < .06f));
                for (int i = 0; i < tiles.Length; i++)
                {
                    var center = (vertices[4 * i] + vertices[4 * i + 3]) / 2;
                    if (tiles[i] == new Vector2(.25f, 0))
                        Assert.That(Vector3.Distance(center, shot.Source), Is.LessThan(.0001f));
                    else
                        Assert.That(Vector3.Distance(center, shot.HeadPosition), Is.LessThan(.94f));
                }
            }
            Frame(.035f);
            Assert.That(shot.ImpactVisible, Is.True);
            Assert.That(_mesh.vertexCount, Is.EqualTo(4 * (level + 6)));
            CollectionAssert.Contains(_mesh.uv, new Vector2(.50f, 0));
            var target = shot.Target;
            _center = Vector3.up;
            Frame(.11f);
            Assert.That(shot.HeadPosition, Is.EqualTo(target));
            CollectionAssert.DoesNotContain(_mesh.uv, new Vector2(.50f, 0));
            Assert.That(_mesh.colors32.All(c => c.a < 160), Is.True);
            Frame(.05f);
            Assert.That(_renderer.enabled || shot.ImpactVisible, Is.False);
            Assert.That(_mesh.vertexCount, Is.Zero);
        }

        [Test]
        public void TurnAndTargetLoss_KeepRecordedPathAndNeverReacquire()
        {
            Fire(1);
            Frame(.10f);
            var shot = _pool.GetView(0);
            var middle = shot.HeadPosition;
            var last = new Vector3(3, .15f, 0);
            _center = last;
            Frame(.025f);
            Assert.That(shot.PathSample(16), Is.EqualTo(middle));
            _center = null;
            Frame(.025f);
            _center = Vector3.up * 5;
            Frame(.05f);
            Assert.That(shot.PathSample(16), Is.EqualTo(middle));
            Assert.That(shot.HeadPosition, Is.EqualTo(last));
            Assert.That(_pool.GetEvent(0).TargetEnemyId, Is.EqualTo(new EnemyId(1)));
        }

        [Test]
        public void OldestSlot_TideStoneGaleTide_ReplacesGeometryAndHistory()
        {
            var stone = _root.GetComponentInChildren<StoneProjectileBatch>().GetComponent<MeshRenderer>();
            var gale = _root.GetComponentInChildren<GaleProjectileBatch>().GetComponent<MeshRenderer>();
            var slot = _pool.GetView(0);
            int next = 1;
            foreach (var family in new[] { BasicShotKind.Tide, BasicShotKind.Stone, BasicShotKind.Gale, BasicShotKind.Tide })
            {
                _center = Vector3.right * next;
                Fire(next++, family);
                Frame(0);
                Assert.That(_pool.GetView(0), Is.SameAs(slot));
                Assert.That(_pool.GetEvent(0).TargetEnemyId.Value, Is.EqualTo(next - 1));
                Assert.That(_renderer.enabled, Is.EqualTo(family == BasicShotKind.Tide));
                Assert.That(_mesh.vertexCount > 0, Is.EqualTo(family == BasicShotKind.Tide));
                Assert.That(stone.enabled, Is.EqualTo(family == BasicShotKind.Stone));
                // У остальных 11 слотов могут оставаться активные Gale.
                bool anyGale = Enumerable.Range(0, BasicProjectilePool.Capacity)
                    .Any(i => _pool.GetView(i).Kind == BasicShotKind.Gale);
                Assert.That(gale.enabled, Is.EqualTo(anyGale));
                if (family == BasicShotKind.Tide)
                {
                    Assert.That(slot.Target, Is.EqualTo(_center.Value));
                    Assert.That(slot.PathSample(16), Is.EqualTo(Vector3.zero));
                    Assert.That(_root.GetComponentsInChildren<LineRenderer>(), Is.Empty);
                }
                for (int i = 1; i < BasicProjectilePool.Capacity; i++) Fire(next++, BasicShotKind.Gale);
                Frame(.035f);
            }
            _pool.Clear();
            Fire(next);
            int uploads = _batch.UploadCount;
            _pool.Clear();
            Frame(0);
            Assert.That(_batch.UploadCount, Is.EqualTo(uploads));
            Assert.That(_mesh.vertexCount, Is.Zero);
            Assert.That(_root.GetComponentsInChildren<Renderer>().Any(r => r.enabled), Is.False);
        }

        [Test]
        public void SaturatedVolley_OneUploadAfterSubsteps_NoPausedWritesOrManagedAllocations()
        {
            void Volley()
            {
                for (int i = 1; i <= BasicProjectilePool.Capacity; i++) Fire(i);
                _pool.Advance(.05f);
                _pool.Advance(.05f);
                _pool.FlushTideMesh();
            }
            Volley();
            Assert.That(_batch.UploadCount, Is.EqualTo(1));
            Frame(0);
            Frame(0);
            Assert.That(_batch.UploadCount, Is.EqualTo(1));
            Frame(.10f);
            Assert.That(_mesh.triangles.Length / 3, Is.EqualTo(216));
            Assert.That(_root.GetComponentsInChildren<Renderer>().Count(r => r.enabled), Is.EqualTo(1));
            var material = _renderer.sharedMaterial;
            void Cycle() { Volley(); Frame(.10f); Frame(.16f); }
            for (int i = 0; i < 10; i++) Cycle();
            long start = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) Cycle();
            long bytes = System.GC.GetAllocatedBytesForCurrentThread() - start;
            Assert.That(bytes, Is.Zero);
            Assert.That(_renderer.sharedMaterial, Is.SameAs(material));
            Assert.That(_batch.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(_mesh));
            Assert.That(_renderer.enabled, Is.False);
        }
    }
}
