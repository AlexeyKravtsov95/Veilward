using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Veilward.Presentation
{
    public sealed class EnemyHealthBarView : MonoBehaviour
    {
        private const float Width = 0.9f;
        [SerializeField] private Transform barRoot;
        [SerializeField] private Transform fill;
        private Vector3 _origin;
        private bool _initialized;
        private LineRenderer _leader;
        private MaterialPropertyBlock _leaderColor;
        private bool _ownerStyle;
        internal Vector3 LeaderHeadPosition => _leader.GetPosition(0);
        public float NormalizedHealth { get; private set; }
        public Vector3 AnchorPosition => transform.TransformPoint(_origin);
        public Vector3 BarPosition => barRoot.position;
        public bool LeaderVisible => _leader != null && _leader.enabled;

        public void SetNormalizedHealth(float normalizedHealth)
        {
            if (fill == null) throw new InvalidOperationException("Enemy health bar fill reference is required.");
            var ratio = Mathf.Clamp01(normalizedHealth);
            NormalizedHealth = ratio;
            fill.localScale = new Vector3(Width * ratio, 0.1f, 1f);
            fill.localPosition = new Vector3(-Width * (1f - ratio) * 0.5f, 0f, -0.01f);
        }

        public void Face(Camera camera)
        {
            if (barRoot == null) throw new InvalidOperationException("Enemy health bar root reference is required.");
            if (!_initialized)
            {
                // Сохраняем anchor в системе enemy, независимо от вложенности prefab.
                _origin = transform.InverseTransformPoint(barRoot.position);
                _initialized = true;
                var go = new GameObject("HP anchor link"); go.transform.SetParent(transform, false);
                _leader = go.AddComponent<LineRenderer>();
                _leader.sharedMaterial = barRoot.GetComponentInChildren<MeshRenderer>().sharedMaterial;
                _leader.positionCount = 2; _leader.useWorldSpace = true;
                _leader.startWidth = _leader.endWidth = .018f;
                _leader.shadowCastingMode = ShadowCastingMode.Off; _leader.receiveShadows = false;
            }
            barRoot.position = AnchorPosition;
            if (_leader != null) _leader.enabled = false;
            if (camera != null) barRoot.rotation = camera.transform.rotation;
        }

        public Rect ScreenBounds(Camera camera)
        {
            var center = camera.WorldToScreenPoint(barRoot.position);
            var half = barRoot.TransformVector(new Vector3(Width * .5f, .05f, 0));
            var corner = camera.WorldToScreenPoint(barRoot.position + half);
            var size = (Vector2)(corner - center) * 2;
            return new Rect((Vector2)center - size * .5f, size);
        }

        internal static bool HasNearbyAnchor(IReadOnlyList<Rect> anchors, int index)
        {
            var anchor = anchors[index];
            for (var other = 0; other < anchors.Count; other++)
            {
                if (other == index || anchors[other].width <= 0f) continue;
                var neighbor = anchors[other];
                var width = (anchor.width + neighbor.width) * .5f;
                var delta = anchor.center - neighbor.center;
                if (Mathf.Abs(delta.x) < width && Mathf.Abs(delta.y) < width * 1.65f)
                    return true;
            }
            return false;
        }

        // Вызывается в стабильном EnemyId order после Face, с reused frame-local buffer.
        public void Layout(Camera camera, List<Rect> occupied, bool showOwner = false)
        {
            if (camera == null || !gameObject.activeInHierarchy) return;
            var rect = ScreenBounds(camera);
            var padding = 3f * camera.pixelHeight / 900f;
            var liftTotal = 0f;
            for (var pass = 0; pass < occupied.Count; pass++)
            {
                var lift = 0f;
                for (var i = 0; i < occupied.Count; i++)
                {
                    var padded = occupied[i]; padded.xMin -= padding; padded.xMax += padding;
                    padded.yMin -= padding; padded.yMax += padding;
                    if (rect.Overlaps(padded)) lift = Mathf.Max(lift, padded.yMax - rect.yMin);
                }
                if (lift <= 0) break;
                rect.y += lift; liftTotal += lift;
            }
            occupied.Add(rect);
            var displaced = liftTotal > .01f;
            if (displaced)
            {
                var point = camera.WorldToScreenPoint(barRoot.position);
                barRoot.position = camera.ScreenToWorldPoint(point + Vector3.up * liftTotal);
            }
            if (!showOwner && !displaced) return;

            var up = camera.transform.up;
            var forward = camera.transform.forward;
            var barFoot = barRoot.position - up * .065f;
            if (showOwner)
            {
                if (!_ownerStyle)
                {
                    _leaderColor ??= new MaterialPropertyBlock();
                    HybridEffectGeometry.Style(_leader, 2, .034f, new Color(1f, .92f, .70f), _leaderColor);
                    _leader.endWidth = _leader.startWidth;
                    _leader.sortingOrder = 20;
                }
                // Проекция остаётся у головы этой Тени, даже если соседний силуэт перекрывает её.
                _leader.SetPosition(0, InFrontOfBattle(camera, AnchorPosition - up * .24f));
                _leader.SetPosition(1, InFrontOfBattle(camera, barFoot));
            }
            else
            {
                if (_ownerStyle)
                {
                    _leader.SetPropertyBlock(null);
                    _leader.startWidth = _leader.endWidth = .018f;
                    _leader.sortingOrder = 0;
                }
                _leader.SetPosition(0, AnchorPosition - forward * .025f);
                _leader.SetPosition(1, barFoot - forward * .025f);
            }
            _ownerStyle = showOwner;
            _leader.enabled = true;
        }

        private static Vector3 InFrontOfBattle(Camera camera, Vector3 position)
        {
            var point = camera.WorldToViewportPoint(position);
            point.z = camera.nearClipPlane + .04f;
            return camera.ViewportToWorldPoint(point);
        }

        private void OnDisable()
        {
            if (_initialized && barRoot != null) barRoot.position = AnchorPosition;
            if (_leader != null) _leader.enabled = false;
        }
    }
}
