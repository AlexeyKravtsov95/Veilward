using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Veilward.Domain;
using Veilward.Presentation;

namespace Veilward.Tests.EditMode
{
    public sealed class GaleProjectileTests
    {
        private GameObject _root;
        private BasicProjectilePool _pool;
        private GaleProjectileBatch _batch;
        private MeshRenderer _renderer;
        private Mesh _mesh;
        private Vector3? _center;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Gale test");
            _center = Vector3.right * 3;
            _pool = new BasicProjectilePool(_root.transform, _root.AddComponent<Camera>(), Resolve);
            _batch = _root.GetComponentsInChildren<GaleProjectileBatch>().Single();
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

        private void Fire(int id, BasicShotKind kind = BasicShotKind.Gale, int level = 3) =>
            _pool.Play(kind, new AttackEvent(new TowerId(id), new EnemyId(id), new PathPosition(1, 0),
                id, 10, false), level, Vector3.zero);

        private void Frame(float seconds)
        {
            _pool.Advance(seconds);
            _pool.FlushGaleMesh();
        }

        [Test]
        public void SharedAtlas_TransparentInk_NoReadbackOrDepthWrites()
        {
            var material = _renderer.sharedMaterial;
            Assert.That(material, Is.SameAs(Resources.Load<Material>("MAT_GaleProjectile")));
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
        public void FourPhases_FeathersAndLocalBurst(int level)
        {
            Fire(1, level: level);
            var shot = _pool.GetView(0);
            for (int phase = 0; phase < 4; phase++)
            {
                Frame(phase == 0 ? 0 : .035f);
                Assert.That(_renderer.enabled && shot.IsFlying, Is.True);
                var uv = _mesh.uv;
                var tiles = uv.Where((_, i) => i % 4 == 0).ToArray();
                CollectionAssert.Contains(tiles, new Vector2(.25f * phase, 1 - .25f * level));
                Assert.That(_root.GetComponentsInChildren<LineRenderer>().All(l => !l.enabled && l.positionCount == 0), Is.True);
                var vertices = _mesh.vertices;
                Assert.That(tiles.Any(v => v == Vector2.zero || v == new Vector2(.5f, 0)), Is.True);
                Assert.That(tiles.Contains(new Vector2(.25f, 0)), Is.EqualTo(shot.Age < .056f));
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
            Assert.That(_mesh.vertexCount, Is.EqualTo(4 * (level + 4)));
            CollectionAssert.Contains(_mesh.uv, new Vector2(.75f, 0));
            var target = shot.Target;
            _center = Vector3.up;
            Frame(.10f);
            Assert.That(shot.HeadPosition, Is.EqualTo(target));
            Assert.That(_mesh.vertexCount, Is.EqualTo(4 * (level + 3)));
            Assert.That(_mesh.colors32.All(c => c.a < 160), Is.True);
            Frame(.04f);
            Assert.That(_renderer.enabled || shot.ImpactVisible, Is.False);
            Assert.That(_mesh.vertexCount, Is.Zero);
        }

        [Test]
        public void TurnAndTargetLoss_KeepRecordedPathAndNeverReacquire()
        {
            Fire(1);
            Frame(.07f);
            var shot = _pool.GetView(0);
            var middle = shot.HeadPosition;
            Assert.That(middle.z, Is.EqualTo(.17f).Within(.00001f));
            var last = new Vector3(3, .15f, 0);
            _center = last;
            Frame(.02f);
            Assert.That(shot.PathSample(16), Is.EqualTo(middle));
            _center = null;
            Frame(.02f);
            _center = Vector3.up * 5;
            Frame(.03f);
            Assert.That(shot.PathSample(16), Is.EqualTo(middle));
            Assert.That(shot.HeadPosition, Is.EqualTo(last));
            Assert.That(_pool.GetEvent(0).TargetEnemyId, Is.EqualTo(new EnemyId(1)));
        }

        [Test]
        public void OldestSlot_CyclesThroughEveryFamilyWithoutResidualGeometry()
        {
            var stone = _root.GetComponentInChildren<StoneProjectileBatch>().GetComponent<MeshRenderer>();
            var tide = _root.GetComponentInChildren<TideProjectileBatch>().GetComponent<MeshRenderer>();
            var slot = _pool.GetView(0);
            int next = 1;
            foreach (var family in new[] { BasicShotKind.Gale, BasicShotKind.Tide, BasicShotKind.Stone,
                BasicShotKind.Gale, BasicShotKind.Stone, BasicShotKind.Tide, BasicShotKind.Gale })
            {
                _center = Vector3.right * next;
                Fire(next++, family);
                Frame(0);
                _pool.FlushTideMesh();
                Assert.That(_pool.GetView(0), Is.SameAs(slot));
                Assert.That(_pool.GetEvent(0).TargetEnemyId.Value, Is.EqualTo(next - 1));
                Assert.That(slot.Target, Is.EqualTo(_center.Value));
                Assert.That(slot.PathSample(16), Is.EqualTo(Vector3.zero));
                bool anyGale = Enumerable.Range(0, BasicProjectilePool.Capacity).Any(i => _pool.GetView(i).Kind == BasicShotKind.Gale);
                Assert.That(_renderer.enabled, Is.EqualTo(anyGale));
                Assert.That(_mesh.vertexCount > 0, Is.EqualTo(anyGale));
                Assert.That(_root.GetComponentsInChildren<LineRenderer>(), Is.Empty);
                // Переполнить ровно остальные одиннадцать слотов тем же семейством.
                for (int i = 1; i < BasicProjectilePool.Capacity; i++) Fire(next++, family);
                Frame(.035f);
                _pool.FlushTideMesh();
                Assert.That(stone.enabled, Is.EqualTo(family == BasicShotKind.Stone));
                Assert.That(tide.enabled, Is.EqualTo(family == BasicShotKind.Tide));
                Assert.That(_renderer.enabled, Is.EqualTo(family == BasicShotKind.Gale));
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
                _pool.Advance(.035f);
                _pool.Advance(.035f);
                _pool.FlushGaleMesh();
            }
            Volley();
            Assert.That(_batch.UploadCount, Is.EqualTo(1));
            Frame(0);
            Frame(0);
            Assert.That(_batch.UploadCount, Is.EqualTo(1));
            Frame(.07f);
            Assert.That(_mesh.triangles.Length / 3, Is.EqualTo(168));
            Assert.That(_root.GetComponentsInChildren<Renderer>().Count(r => r.enabled), Is.EqualTo(1));
            var material = _renderer.sharedMaterial;
            void Cycle() { Volley(); Frame(.07f); Frame(.14f); }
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
