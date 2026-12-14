using System.Collections.Generic;
using UnityEngine;

namespace Swade
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class GridController : MonoBehaviour
    {
        [SerializeField] private MeshFilter meshFilter;
        [SerializeField] private MeshRenderer gridRenderer;
        [SerializeField, Range(.005f,.15f)] private float lineWidth = .032f;
        [SerializeField, Min(0)] private float lineHeight = .055f;
        [SerializeField] private Color lineColor = new Color(.08f,.06f,.05f,.48f);

        [SerializeField, Tooltip("Использовать готовую сетку из Mesh Filter при совпадении размеров. Снимите флажок для настройки линий в Grid Controller.")]
        private bool preferSceneMesh = true;

        private Mesh sceneMesh;
        private Mesh runtimeGrid;
        private int columns;
        private int rows;

        private void Awake()
        {
            sceneMesh = meshFilter.sharedMesh;
        }

        internal void Apply(Board settings)
        {
            transform.localScale = new Vector3(settings.cellSize, 1, settings.cellSize);
            gridRenderer.enabled = settings.grid;
            if (!settings.grid || (columns == settings.width && rows == settings.height)) return;

            columns = settings.width;
            rows = settings.height;
            if (preferSceneMesh && sceneMesh)
            {
                Vector3 size = sceneMesh.bounds.size;
                if (Mathf.RoundToInt(size.x) == columns && Mathf.RoundToInt(size.z) == rows)
                {
                    meshFilter.sharedMesh = sceneMesh;
                    return;
                }
            }
            if (!runtimeGrid)
                runtimeGrid = new Mesh { name = "Сетка текущей кампании" };
            meshFilter.sharedMesh = runtimeGrid;

            int segments = columns + rows + 2;
            var vertices = new List<Vector3>(segments * 4);
            var triangles = new List<int>(segments * 6);
            float left = -columns * .5f;
            float bottom = -rows * .5f;
            for (int column = 0; column <= columns; column++)
                AddStrip(vertices, triangles, left + column - lineWidth / 2, bottom, lineWidth, rows);
            for (int row = 0; row <= rows; row++)
                AddStrip(vertices, triangles, left, bottom + row - lineWidth / 2, columns, lineWidth);

            runtimeGrid.Clear();
            runtimeGrid.SetVertices(vertices);
            runtimeGrid.SetTriangles(triangles, 0);
            var colors = new Color[vertices.Count];
            System.Array.Fill(colors, lineColor);
            runtimeGrid.colors = colors;
        }

        private void AddStrip(List<Vector3> vertices, List<int> indices, float x, float z, float width, float depth)
        {
            int first = vertices.Count;
            vertices.Add(new Vector3(x, lineHeight, z));
            vertices.Add(new Vector3(x, lineHeight, z + depth));
            vertices.Add(new Vector3(x + width, lineHeight, z + depth));
            vertices.Add(new Vector3(x + width, lineHeight, z));
            indices.Add(first);
            indices.Add(first + 1);
            indices.Add(first + 2);
            indices.Add(first);
            indices.Add(first + 2);
            indices.Add(first + 3);
        }

        private void OnDestroy()
        {
            if (runtimeGrid) Destroy(runtimeGrid);
        }
    }
}
