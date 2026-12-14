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
                default: throw new ArgumentOutOfRangeException(nameof(texture));
            }
        }

        public bool Dry(float x, float z) => Dry(new Vector3(x, BuildCellOverlay.IslandSurfaceY, z));

        public bool Dry(Vector3 world)
        {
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
