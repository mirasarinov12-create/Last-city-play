using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Простые процедурные меши: коробка, цилиндр, конус, плоскость.
    /// Весь город строится кодом — никаких внешних 3D-файлов.
    /// </summary>
    public static class ProcGeometry
    {
        /// <summary>Коробка с правильными нормалями (24 вершины, 12 треугольников).</summary>
        public static Mesh Box(Vector3 size)
        {
            Vector3 h = size * 0.5f;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            AddQuad(vertices, normals, uvs, triangles,
                new Vector3(-h.x, -h.y, h.z), new Vector3(h.x, -h.y, h.z),
                new Vector3(h.x, h.y, h.z), new Vector3(-h.x, h.y, h.z), Vector3.back);
            AddQuad(vertices, normals, uvs, triangles,
                new Vector3(h.x, -h.y, -h.z), new Vector3(-h.x, -h.y, -h.z),
                new Vector3(-h.x, h.y, -h.z), new Vector3(h.x, h.y, -h.z), Vector3.forward);
            AddQuad(vertices, normals, uvs, triangles,
                new Vector3(h.x, -h.y, h.z), new Vector3(h.x, -h.y, -h.z),
                new Vector3(h.x, h.y, -h.z), new Vector3(h.x, h.y, h.z), Vector3.right);
            AddQuad(vertices, normals, uvs, triangles,
                new Vector3(-h.x, -h.y, -h.z), new Vector3(-h.x, -h.y, h.z),
                new Vector3(-h.x, h.y, h.z), new Vector3(-h.x, h.y, -h.z), Vector3.left);
            AddQuad(vertices, normals, uvs, triangles,
                new Vector3(-h.x, h.y, h.z), new Vector3(h.x, h.y, h.z),
                new Vector3(h.x, h.y, -h.z), new Vector3(-h.x, h.y, -h.z), Vector3.up);
            AddQuad(vertices, normals, uvs, triangles,
                new Vector3(-h.x, -h.y, -h.z), new Vector3(h.x, -h.y, -h.z),
                new Vector3(h.x, -h.y, h.z), new Vector3(-h.x, -h.y, h.z), Vector3.down);

            var mesh = new Mesh { name = "ProcBox" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Цилиндр с заданным числом граней (мало граней = стилизованный вид).</summary>
        public static Mesh Cylinder(float radius, float height, int sides = 12, bool caps = true)
        {
            sides = Mathf.Max(3, sides);
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            float halfH = height * 0.5f;
            float step = Mathf.PI * 2f / sides;

            for (int i = 0; i < sides; i++)
            {
                float a0 = i * step;
                float a1 = (i + 1) * step;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, -halfH, Mathf.Sin(a0) * radius);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, -halfH, Mathf.Sin(a1) * radius);
                Vector3 p2 = new Vector3(Mathf.Cos(a1) * radius, halfH, Mathf.Sin(a1) * radius);
                Vector3 p3 = new Vector3(Mathf.Cos(a0) * radius, halfH, Mathf.Sin(a0) * radius);
                Vector3 n0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 n1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));

                int baseIndex = vertices.Count;
                vertices.Add(p0); normals.Add(n0); uvs.Add(new Vector2(i / (float)sides, 0f));
                vertices.Add(p1); normals.Add(n1); uvs.Add(new Vector2((i + 1) / (float)sides, 0f));
                vertices.Add(p2); normals.Add(n1); uvs.Add(new Vector2((i + 1) / (float)sides, 1f));
                vertices.Add(p3); normals.Add(n0); uvs.Add(new Vector2(i / (float)sides, 1f));

                triangles.Add(baseIndex); triangles.Add(baseIndex + 2); triangles.Add(baseIndex + 1);
                triangles.Add(baseIndex); triangles.Add(baseIndex + 3); triangles.Add(baseIndex + 2);
            }

            if (caps)
            {
                AddDisc(vertices, normals, uvs, triangles, radius, halfH, sides, Vector3.up);
                AddDisc(vertices, normals, uvs, triangles, radius, -halfH, sides, Vector3.down);
            }

            var mesh = new Mesh { name = "ProcCylinder" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Конус (крыши, колпаки, деревья).</summary>
        public static Mesh Cone(float radius, float height, int sides = 8)
        {
            sides = Mathf.Max(3, sides);
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            float step = Mathf.PI * 2f / sides;
            Vector3 apex = new Vector3(0f, height * 0.5f, 0f);
            Vector3 baseCenter = new Vector3(0f, -height * 0.5f, 0f);

            for (int i = 0; i < sides; i++)
            {
                float a0 = i * step;
                float a1 = (i + 1) * step;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, -height * 0.5f, Mathf.Sin(a0) * radius);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, -height * 0.5f, Mathf.Sin(a1) * radius);
                Vector3 n = Vector3.Cross(p1 - p0, apex - p0).normalized;

                int baseIndex = vertices.Count;
                vertices.Add(p0); normals.Add(n); uvs.Add(new Vector2(0f, 0f));
                vertices.Add(p1); normals.Add(n); uvs.Add(new Vector2(1f, 0f));
                vertices.Add(apex); normals.Add(n); uvs.Add(new Vector2(0.5f, 1f));
                triangles.Add(baseIndex); triangles.Add(baseIndex + 1); triangles.Add(baseIndex + 2);
            }

            AddDisc(vertices, normals, uvs, triangles, radius, -height * 0.5f, sides, Vector3.down);

            var mesh = new Mesh { name = "ProcCone" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Плоскость в XY, смотрит в +Z.</summary>
        public static Mesh Quad(float width, float height)
        {
            float hw = width * 0.5f;
            float hh = height * 0.5f;
            var mesh = new Mesh { name = "ProcQuad" };
            mesh.SetVertices(new List<Vector3>
            {
                new Vector3(-hw, -hh, 0f), new Vector3(hw, -hh, 0f),
                new Vector3(hw, hh, 0f), new Vector3(-hw, hh, 0f)
            });
            mesh.SetNormals(new List<Vector3> { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
            mesh.SetUVs(0, new List<Vector2>
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f)
            });
            mesh.SetTriangles(new List<int> { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Низкополигональная сфера. Мало граней — стилизованный вид и дёшево для телефона.
        /// </summary>
        public static Mesh Sphere(float radius, int segments = 12, int rings = 7)
        {
            segments = Mathf.Max(4, segments);
            rings = Mathf.Max(3, rings);

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            for (int ring = 0; ring <= rings; ring++)
            {
                float v = (float)ring / rings;
                float phi = v * Mathf.PI;

                for (int segment = 0; segment <= segments; segment++)
                {
                    float u = (float)segment / segments;
                    float theta = u * Mathf.PI * 2f;

                    Vector3 normal = new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(theta),
                        Mathf.Cos(phi),
                        Mathf.Sin(phi) * Mathf.Sin(theta));

                    vertices.Add(normal * radius);
                    normals.Add(normal);
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = segments + 1;
            for (int ring = 0; ring < rings; ring++)
            {
                for (int segment = 0; segment < segments; segment++)
                {
                    int p00 = ring * stride + segment;
                    int p10 = p00 + 1;
                    int p01 = p00 + stride;
                    int p11 = p01 + 1;

                    triangles.Add(p00);
                    triangles.Add(p10);
                    triangles.Add(p11);

                    triangles.Add(p00);
                    triangles.Add(p11);
                    triangles.Add(p01);
                }
            }

            var mesh = new Mesh { name = "ProcSphere" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Создаёт объект с мешем и материалом. Коллайдер не добавляется.</summary>
        public static GameObject Create(Mesh mesh, Material material, string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);

            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

            return go;
        }

        /// <summary>Создаёт объект с мешем, материалом и простым коллайдером по размеру.</summary>
        public static GameObject CreateSolid(Mesh mesh, Material material, string name, Transform parent = null, bool boxCollider = true)
        {
            GameObject go = Create(mesh, material, name, parent);
            if (boxCollider)
            {
                var collider = go.AddComponent<BoxCollider>();
                collider.size = mesh.bounds.size;
                collider.center = mesh.bounds.center;
            }
            return go;
        }

        private static void AddDisc(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs,
                                    List<int> triangles, float radius, float y, int sides, Vector3 normal)
        {
            int centerIndex = vertices.Count;
            vertices.Add(new Vector3(0f, y, 0f));
            normals.Add(normal);
            uvs.Add(new Vector2(0.5f, 0.5f));

            float step = Mathf.PI * 2f / sides;
            for (int i = 0; i <= sides; i++)
            {
                float a = i * step;
                vertices.Add(new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius));
                normals.Add(normal);
                uvs.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
            }

            for (int i = 0; i < sides; i++)
            {
                if (normal.y > 0f)
                {
                    triangles.Add(centerIndex); triangles.Add(centerIndex + 1 + i); triangles.Add(centerIndex + 2 + i);
                }
                else
                {
                    triangles.Add(centerIndex); triangles.Add(centerIndex + 2 + i); triangles.Add(centerIndex + 1 + i);
                }
            }
        }

        private static void AddQuad(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs,
                                    List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            for (int k = 0; k < 4; k++) normals.Add(normal);
            uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(1f, 1f)); uvs.Add(new Vector2(0f, 1f));
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
            triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
        }
    }
}
