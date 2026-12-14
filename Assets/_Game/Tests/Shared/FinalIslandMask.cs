using System;
using UnityEngine;
using Veilward.Presentation;

namespace Veilward.Tests.Shared
{
    // Консервативная граница сухого камня в пикселях исходного рисунка от левого верхнего угла.
    // Всё за ней (включая непрозрачную воду, подпорную стену и декор) исключено.
    public sealed class FinalIslandMask
    {
        private readonly Transform _plane;
        private readonly Transform _rift;
        private readonly Vector3 _forward;
        private readonly Vector2 _size;
        private readonly Vector2[] _outline;
        public string Sha256 { get; }

        public FinalIslandMask(Transform plane, Camera camera, string texture)
        {
            _plane = plane;
            _forward = camera.transform.forward;
            var material = plane.GetComponent<MeshRenderer>().sharedMaterial;
            if (material.mainTexture.name != texture || material.mainTextureOffset != Vector2.zero ||
                material.mainTextureScale != Vector2.one || Vector3.Dot(_forward, plane.forward) < .99999f)
                throw new InvalidOperationException($"Invalid projection for {texture}");
            switch (texture)
            {
                case "ArchiveLand":
                    Sha256 = "450ebe27871b6595e8136924b4db62561a563a1bdd088897f0f5d8ba025a534b";
                    _size = new Vector2(1672, 941);
                    // Северные полки, восточная стена, затопленный южный срез, западный зал.
                    _outline = new Vector2[] { new(274,300), new(420,277), new(1460,224), new(1510,252),
                        new(1504,532), new(1392,562), new(1290,588), new(1096,582), new(908,610),
                        new(690,605), new(555,590), new(327,622), new(152,561), new(170,416), new(267,352) };
                    break;
                case "CrimsonLand":
                    Sha256 = "594a29bbd61a2b479cf0e68d2ea9c294133aac1fd78a8849be1db0bb2111bf1f";
                    _size = new Vector2(1672, 941);
                    // Уступ за зубцами и передний парапет, включая верхние грани контрфорсов.
                    _outline = new Vector2[] { new(177,281), new(360,248), new(1150,226), new(1470,230),
                        new(1520,316), new(1480,510), new(1392,531), new(1200,536), new(944,550),
                        new(625,566), new(422,595), new(337,563), new(162,552), new(153,426) };
                    break;
                case "SealLand":
                    _rift = plane.parent.Find("Sanctuary Backdrop/Backdrop Sky");
                    var sky = _rift.GetComponent<MeshRenderer>().sharedMaterial;
                    if (sky.mainTexture.name != "SealSky" || sky.mainTextureOffset != Vector2.zero ||
                        sky.mainTextureScale != Vector2.one || Vector3.Dot(_forward, _rift.forward) < .99999f)
                        throw new InvalidOperationException("Invalid projection for SealSky");
                    Sha256 = "570936241d43a69c62464051cf8be33f4899c6d926b38bb640d1809668accb8b";
                    _size = new Vector2(1672, 941);
                    // Колоннада и разрыв в задней стене, золотая кайма и трещина у переднего края.
                    _outline = new Vector2[] { new(177,372), new(324,308), new(533,291), new(831,290),
                        new(1150,279), new(1366,276), new(1466,323), new(1520,519), new(1440,589),
                        new(1136,607), new(818,608), new(267,612), new(125,548) };
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(texture));
            }
        }

        public bool Dry(float x, float z) => Dry(new Vector3(x, BuildCellOverlay.IslandSurfaceY, z));

        public bool Dry(Vector3 world)
        {
            // Нижний край небесного разрыва на отдельном слое SealSky. Проекция идёт вдоль нормали.
            if (_rift != null)
            {
                var sky = _rift.InverseTransformPoint(world);
                float u = .5f + sky.x;
                if (u >= .4f && u <= .95f && .5f - sky.y <= Mathf.Lerp(.51f, .20f, (u - .4f) / .42f))
                    return false;
            }
            var normal = _plane.forward;
            var distance = Vector3.Dot(_plane.position - world, normal) / Vector3.Dot(_forward, normal);
            if (distance <= 0f) return false;
            var p = _plane.InverseTransformPoint(world + _forward * distance);
            var pixel = Vector2.Scale(new Vector2(.5f + p.x, .5f - p.y), _size);
            bool inside = false;
            var a = _outline[_outline.Length - 1];
            foreach (var b in _outline)
            {
                if ((a.y > pixel.y) != (b.y > pixel.y) &&
                    pixel.x < (b.x - a.x) * (pixel.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
                a = b;
            }
            return inside;
        }
    }
}
