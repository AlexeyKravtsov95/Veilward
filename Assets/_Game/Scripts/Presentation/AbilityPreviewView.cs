using UnityEngine;
using Veilward.Domain;

namespace Veilward.Presentation
{
    [RequireComponent(typeof(LineRenderer))]
    public sealed class AbilityPreviewView : MonoBehaviour
    {
        [SerializeField] private Material centerOverlayMaterial;
        private LineRenderer _line;
        private LineRenderer _markBorder;
        private LineRenderer _mark;
        private readonly LineRenderer[] _glyphs = new LineRenderer[4];
        private MaterialPropertyBlock _color;

        internal void Initialize()
        {
            if (_line != null) return;
            _color = new MaterialPropertyBlock();
            _line = GetComponent<LineRenderer>();
            _line.useWorldSpace = true;
            _markBorder = HybridEffectGeometry.CreateLine(transform, centerOverlayMaterial, "Seal center border");
            _mark = HybridEffectGeometry.CreateLine(transform, centerOverlayMaterial, "Seal center");
            _mark.sortingOrder = _markBorder.sortingOrder + 1;
            for (var i = 0; i < _glyphs.Length; i++)
                _glyphs[i] = HybridEffectGeometry.CreateLine(transform, _line.sharedMaterial, "Seal glyph");
            Clear();
        }

        public void Show(PathPosition center, float radius, bool valid)
        {
            Initialize();
            if (float.IsNaN(center.X) || float.IsInfinity(center.X) || float.IsNaN(center.Y) || float.IsInfinity(center.Y))
            {
                Clear();
                return;
            }

            var tint = valid ? AbilitySealGeometry.Jade : Color.red;
            var ground = new Vector3(center.X, .20f, center.Y);
            AbilitySealGeometry.Boundary(_line, ground, radius, .038f, tint, _color);
            if (valid)
            {
                var size = radius * .10f;
                AbilitySealGeometry.Boundary(_markBorder, ground, size, .080f, new Color(.06f, .18f, .16f), _color);
                AbilitySealGeometry.Boundary(_mark, ground, size, .038f, AbilitySealGeometry.Ivory, _color);
            }
            else
            {
                HybridEffectGeometry.Clear(_markBorder);
                AbilitySealGeometry.Cross(_mark, ground, radius * .11f, tint, _color);
            }
            for (var i = 0; i < _glyphs.Length; i++)
            {
                if (valid) AbilitySealGeometry.Glyph(_glyphs[i], ground, radius, i, _color);
                else HybridEffectGeometry.Clear(_glyphs[i]);
            }
            gameObject.SetActive(true);
        }

        public void Clear()
        {
            if (_line != null) HybridEffectGeometry.Clear(_line);
            if (_markBorder != null) HybridEffectGeometry.Clear(_markBorder);
            if (_mark != null) HybridEffectGeometry.Clear(_mark);
            foreach (var glyph in _glyphs)
                if (glyph != null) HybridEffectGeometry.Clear(glyph);
            _color?.Clear();
            gameObject.SetActive(false);
        }
    }
}
