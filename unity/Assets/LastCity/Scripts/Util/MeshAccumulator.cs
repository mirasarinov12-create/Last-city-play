using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Собирает многоугольники в один меш.
    /// Нужен, чтобы город из сотен объектов превратился в несколько мешей
    /// и не нагружал телефон десятками вызовов отрисовки.
    /// </summary>
    public class MeshAccumulator
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<int> _triangles = new List<int>();

        public int QuadCount => _triangles.Count / 6;

        /// <summary>Добавляет прямоугольник по четырём углам (порядок — против часовой стрелки).</summary>
        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            int i = _vertices.Count;
            _vertices.Add(a); _vertices.Add(b); _vertices.Add(c); _vertices.Add(d);
            for (int k = 0; k < 4; k++) _normals.Add(normal);
            _uvs.Add(new Vector2(0f, 0f));
            _uvs.Add(new Vector2(1f, 0f));
            _uvs.Add(new Vector2(1f, 1f));
            _uvs.Add(new Vector2(0f, 1f));
            _triangles.Add(i); _triangles.Add(i + 1); _triangles.Add(i + 2);
            _triangles.Add(i); _triangles.Add(i + 2); _triangles.Add(i + 3);
        }

        /// <summary>Добавляет прямоугольник по центру, размеру и повороту.</summary>
        public void AddBox(Vector3 center, Vector3 size, Quaternion rotation)
        {
            Vector3 h = size * 0.5f;
            Vector3 rx = rotation * Vector3.right;
            Vector3 ry = rotation * Vector3.up;
            Vector3 rz = rotation * Vector3.forward;

            Vector3 p000 = center - rx * h.x - ry * h.y - rz * h.z;
            Vector3 p100 = center + rx * h.x - ry * h.y - rz * h.z;
            Vector3 p110 = center + rx * h.x + ry * h.y - rz * h.z;
            Vector3 p010 = center - rx * h.x + ry * h.y - rz * h.z;
            Vector3 p001 = center - rx * h.x - ry * h.y + rz * h.z;
            Vector3 p101 = center + rx * h.x - ry * h.y + rz * h.z;
            Vector3 p111 = center + rx * h.x + ry * h.y + rz * h.z;
            Vector3 p011 = center - rx * h.x + ry * h.y + rz * h.z;

            AddQuad(p001, p101, p111, p011, rz);
            AddQuad(p100, p000, p010, p110, -rz);
            AddQuad(p101, p100, p110, p111, rx);
            AddQuad(p000, p001, p011, p010, -rx);
            AddQuad(p010, p011, p111, p110, ry);
            AddQuad(p000, p100, p101, p001, -ry);
        }

        /// <summary>Добавляет вертикальный прямоугольник на плоскости XZ (смотрит вверх).</summary>
        public void AddHorizontalQuad(Vector3 center, float width, float depth, float uvScale = 1f)
        {
            float hw = width * 0.5f;
            float hd = depth * 0.5f;
            AddQuad(
                center + new Vector3(-hw, 0f, -hd),
                center + new Vector3(hw, 0f, -hd),
                center + new Vector3(hw, 0f, hd),
                center + new Vector3(-hw, 0f, hd),
                Vector3.up);
            if (uvScale <= 0f) return;
        }

        /// <summary>Добавляет окно (плоскость на стене здания).</summary>
        public void AddWindow(Vector3 center, Vector3 right, Vector3 up, float width, float height)
        {
            Vector3 hw = right.normalized * (width * 0.5f);
            Vector3 hh = up.normalized * (height * 0.5f);
            Vector3 normal = Vector3.Cross(right, up).normalized;
            AddQuad(center - hw - hh, center + hw - hh, center + hw + hh, center - hw + hh, normal);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (_vertices.Count == 0)
            {
                mesh.RecalculateBounds();
                return mesh;
            }
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
