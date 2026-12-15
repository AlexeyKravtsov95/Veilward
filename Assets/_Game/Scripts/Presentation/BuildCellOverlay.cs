using System.Collections.Generic;
using UnityEngine;
using Veilward.Domain;

namespace Veilward.Presentation
{
    // Один mesh для доступных клеток и один для выбранной. Оба лежат на плоскости острова.
    public sealed class BuildCellOverlay : MonoBehaviour
    {
        public const float IslandSurfaceY = -.065f;
        public const float MarkY = IslandSurfaceY + .006f;
        public const float FootprintHalfExtent = .48f;

        [SerializeField] private MeshFilter availableMarks;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private readonly List<Vector3> _vertices = new List<Vector3>(96 * 4);
        private readonly List<int> _indices = new List<int>(96 * 6);
        private Mesh _selectedMesh;
        private Mesh _availableMesh;
        private BattleGrid _shownGrid;
        private GridCoordinate? _shownCell;
        private MeshRenderer _corners;
        private float _cellSize;
        private bool[] _shownAvailability;

        internal int AvailableMarkCount { get; private set; }

        internal void Show(BattleGrid grid, GridCoordinate? selected, bool showAvailable)
        {
            var map = grid.Map;
            var center = selected.HasValue ? map.GetCellCenter(selected.Value) : default;
            transform.position = new Vector3(center.X, MarkY, center.Y);
            if (_selectedMesh == null || _cellSize != map.CellSize)
                SetUpMeshes(map.CellSize);

            _corners.enabled = selected.HasValue;
            availableMarks.gameObject.SetActive(showAvailable);
            if (!showAvailable)
            {
                HideAvailable();
                return;
            }

            var count = map.Width * map.Height;
            if (_shownAvailability == null || _shownAvailability.Length != count)
                _shownAvailability = new bool[count];

            var changed = _shownGrid != grid || _shownCell != selected;
            var index = 0;
            for (var y = map.Origin.Y; y < map.Origin.Y + map.Height; y++)
            for (var x = map.Origin.X; x < map.Origin.X + map.Width; x++)
            {
                var cell = new GridCoordinate(x, y);
                var available = cell != selected && grid.GetState(cell) == GridCellState.Available;
                changed |= available != _shownAvailability[index];
                _shownAvailability[index++] = available;
            }
            if (!changed) return;

            _shownGrid = grid;
            _shownCell = selected;
            _vertices.Clear();
            _indices.Clear();
            AvailableMarkCount = 0;
            index = 0;
            for (var y = map.Origin.Y; y < map.Origin.Y + map.Height; y++)
            for (var x = map.Origin.X; x < map.Origin.X + map.Width; x++)
            {
                if (!_shownAvailability[index++]) continue;
                var point = map.GetCellCenter(new GridCoordinate(x, y));
                var dx = point.X - center.X;
                var dz = point.Y - center.Y;
                AddQuad(dx - .105f * _cellSize, dz - .033f * _cellSize,
                        dx + .105f * _cellSize, dz + .033f * _cellSize);
                AvailableMarkCount++;
            }
            Upload(_availableMesh);
        }

        private void SetUpMeshes(float size)
        {
            _cellSize = size;
            var selected = GetComponent<MeshFilter>();
            if (_selectedMesh == null)
            {
                _selectedMesh = new Mesh { name = "Selected cell corners" };
                _availableMesh = new Mesh { name = "Available cell strokes" };
                _availableMesh.MarkDynamic();
                selected.sharedMesh = _selectedMesh;
                availableMarks.sharedMesh = _availableMesh;
                _corners = GetComponent<MeshRenderer>();
                SetColor(_corners, new Color32(255, 213, 134, 255));
                SetColor(availableMarks.GetComponent<MeshRenderer>(), new Color32(245, 220, 159, 255));
            }

            _vertices.Clear();
            _indices.Clear();
            var outer = FootprintHalfExtent * size;
            var inner = outer - .028f * size;
            var end = outer - .205f * size;
            for (var x = -1; x <= 1; x += 2)
            for (var z = -1; z <= 1; z += 2)
            {
                AddQuad(x * end, z * inner, x * outer, z * outer);
                AddQuad(x * inner, z * end, x * outer, z * inner);
            }
            Upload(_selectedMesh);
        }

        private void AddQuad(float x0, float z0, float x1, float z1)
        {
            var left = Mathf.Min(x0, x1);
            var right = Mathf.Max(x0, x1);
            var near = Mathf.Min(z0, z1);
            var far = Mathf.Max(z0, z1);
            var start = _vertices.Count;
            _vertices.Add(new Vector3(left, 0, near));
            _vertices.Add(new Vector3(left, 0, far));
            _vertices.Add(new Vector3(right, 0, far));
            _vertices.Add(new Vector3(right, 0, near));
            _indices.Add(start);
            _indices.Add(start + 1);
            _indices.Add(start + 2);
            _indices.Add(start);
            _indices.Add(start + 2);
            _indices.Add(start + 3);
        }

        private void Upload(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(_vertices);
            mesh.SetTriangles(_indices, 0);
        }

        private static void SetColor(MeshRenderer renderer, Color color)
        {
            var properties = new MaterialPropertyBlock();
            properties.SetColor(BaseColor, color);
            renderer.SetPropertyBlock(properties);
        }

        private void OnDisable() => HideAvailable();

        internal void HideAvailable()
        {
            _shownGrid = null;
            AvailableMarkCount = 0;
            if (availableMarks != null) availableMarks.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (UnityEngine.Application.isPlaying)
            {
                Destroy(_selectedMesh);
                Destroy(_availableMesh);
            }
            else
            {
                DestroyImmediate(_selectedMesh);
                DestroyImmediate(_availableMesh);
            }
        }
    }
}
