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
        internal Vector3 LeaderBarPosition => _leader.GetPosition(1);

        internal readonly struct ScreenLink
        {
            public readonly EnemyHealthBarView Owner;
            public readonly Vector2 Head;
            public readonly Vector2 Foot;

            public ScreenLink(EnemyHealthBarView owner, Vector2 head, Vector2 foot)
            {
                Owner = owner;
                Head = head;
                Foot = foot;
            }
        }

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
        public void Layout(Camera camera, List<Rect> occupied) => Layout(camera, occupied, false);

        internal void Layout(Camera camera, List<Rect> occupied, bool showOwner,
            List<ScreenLink> links = null, Rect? bounds = null)
        {
            if (camera == null || !gameObject.activeInHierarchy) return;
            var rect = bounds ?? ScreenBounds(camera);
            var originalCenter = rect.center;
            var padding = 3f * camera.pixelHeight / 900f;
            var head = showOwner
                ? (Vector2)camera.WorldToScreenPoint(AnchorPosition - camera.transform.up * .24f)
                : default;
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
            if (showOwner && (liftTotal > .01f || CrossesBar(head, BarFoot(rect), occupied) || BlocksLink(rect, links)))
                rect = OwnerLane(camera.pixelRect, rect, originalCenter, head, occupied, links, padding);
            var ownerLinkClear = showOwner && !CrossesBar(head, BarFoot(rect), occupied);
            // У края экрана безопасный боковой слот может отсутствовать. Сохраняем читаемой саму полосу.
            for (var index = (links?.Count ?? 0) - 1; index >= 0; index--)
            {
                var link = links[index];
                if (!CrossesRect(link.Head, link.Foot, rect)) continue;
                link.Owner._leader.enabled = false;
                links.RemoveAt(index);
            }
            occupied.Add(rect);

            var offset = rect.center - originalCenter;
            var displaced = offset.sqrMagnitude > .0001f;
            if (displaced)
            {
                var point = camera.WorldToScreenPoint(barRoot.position);
                barRoot.position = camera.ScreenToWorldPoint(point + (Vector3)offset);
            }
            if (showOwner ? !ownerLinkClear : !displaced) return;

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
                links?.Add(new ScreenLink(this, head, BarFoot(rect)));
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

        // Если вертикальная цепочка перекрывает чужую полосу, ищем ближайший свободный боковой слот.
        private static Rect OwnerLane(Rect viewport, Rect fallback, Vector2 originalCenter, Vector2 head,
            List<Rect> occupied, List<ScreenLink> links, float padding)
        {
            var best = fallback;
            var distance = float.PositiveInfinity;
            foreach (var other in occupied)
            {
                var candidate = fallback;
                candidate.center = originalCenter;
                candidate.x = other.xMin - padding - candidate.width - 1f;
                TryOwnerLane(viewport, candidate, originalCenter.x, head, occupied, links, padding, ref best, ref distance);
                candidate.x = other.xMax + padding + 1f;
                TryOwnerLane(viewport, candidate, originalCenter.x, head, occupied, links, padding, ref best, ref distance);
            }
            return best;
        }

        private static void TryOwnerLane(Rect viewport, Rect candidate, float originX, Vector2 head,
            List<Rect> occupied, List<ScreenLink> links, float padding, ref Rect best, ref float bestDistance)
        {
            var distance = Mathf.Abs(candidate.center.x - originX);
            if (distance >= bestDistance || candidate.xMin < viewport.xMin || candidate.xMax > viewport.xMax)
                return;
            foreach (var other in occupied)
            {
                var padded = Rect.MinMaxRect(other.xMin - padding, other.yMin - padding,
                    other.xMax + padding, other.yMax + padding);
                if (candidate.Overlaps(padded)) return;
            }
            if (BlocksLink(candidate, links) || CrossesBar(head, BarFoot(candidate), occupied)) return;
            best = candidate;
            bestDistance = distance;
        }

        private static Vector2 BarFoot(Rect bar) => new Vector2(bar.center.x, bar.yMin - bar.height * .15f);

        private static bool BlocksLink(Rect bar, List<ScreenLink> links)
        {
            if (links == null) return false;
            foreach (var link in links)
                if (CrossesRect(link.Head, link.Foot, bar)) return true;
            return false;
        }

        private static bool CrossesBar(Vector2 head, Vector2 foot, List<Rect> occupied)
        {
            foreach (var bar in occupied)
                if (CrossesRect(head, foot, bar)) return true;
            return false;
        }

        private static bool CrossesRect(Vector2 head, Vector2 foot, Rect bar)
        {
            var height = foot.y - head.y;
            if (height <= 0f || bar.yMax <= head.y || bar.yMin >= foot.y) return false;
            var entryX = Mathf.Lerp(head.x, foot.x, (bar.yMin - head.y) / height);
            var exitX = Mathf.Lerp(head.x, foot.x, (bar.yMax - head.y) / height);
            return Mathf.Max(entryX, exitX) > bar.xMin && Mathf.Min(entryX, exitX) < bar.xMax;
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
