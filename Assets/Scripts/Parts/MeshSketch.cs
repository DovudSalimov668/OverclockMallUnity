using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Collects simple shapes (boxes, cylinders, ...) and glues them into ONE mesh.
    /// One mesh per part is much faster to draw than ten separate GameObjects.
    /// </summary>
    public class MeshSketch
    {
        readonly List<Vector3> vertices = new();
        readonly List<Vector3> normals = new();
        readonly List<Vector2> uvs = new();
        readonly List<int> triangles = new();

        // Where the next shape goes. Set by Place().
        Vector3 position, scale;
        Quaternion rotation;
        Vector2 uv;

        public void Place(Vector3 position, Quaternion rotation, Vector3 scale, Vector2 uv)
        {
            this.position = position;
            this.rotation = rotation;
            this.scale = scale;
            this.uv = uv;
        }

        public void Box(Vector3 size)
        {
            Vector3 h = size / 2;
            Side(Vector3.right, Vector3.up, Vector3.forward, h);
            Side(Vector3.up, Vector3.forward, Vector3.right, h);
            Side(Vector3.forward, Vector3.right, Vector3.up, h);
        }

        // Two opposite faces of a box: n points out of them, a and b lie in them.
        void Side(Vector3 n, Vector3 a, Vector3 b, Vector3 half)
        {
            for (int sign = -1; sign <= 1; sign += 2)
            {
                int start = vertices.Count;
                Vertex(Vector3.Scale(n * sign - a - b, half), n * sign);
                Vertex(Vector3.Scale(n * sign + a - b, half), n * sign);
                Vertex(Vector3.Scale(n * sign + a + b, half), n * sign);
                Vertex(Vector3.Scale(n * sign - a + b, half), n * sign);
                Quad(start, start + 1, start + 2, start + 3);
            }
        }

        /// <summary>A cylinder; with radiusTop = 0 it is a cone.</summary>
        public void Cylinder(float radiusTop, float radiusBottom, float height, int segments)
        {
            float h = height / 2;
            Vector2 slope = new Vector2(height, radiusBottom - radiusTop).normalized;
            Spin(segments, (new Vector2(radiusBottom, -h), slope), (new Vector2(radiusTop, h), slope));
            Spin(segments, (new Vector2(0, h), Vector2.up), (new Vector2(radiusTop, h), Vector2.up));
            Spin(segments, (new Vector2(0, -h), Vector2.down), (new Vector2(radiusBottom, -h), Vector2.down));
        }

        public void Sphere(float radius) => Arc(0, radius, -90, 90, 8, 14);

        /// <summary>A crystal: a very rough sphere with 4 sides and 2 halves.</summary>
        public void Octahedron(float radius) => Arc(0, radius, -90, 90, 2, 4);

        /// <summary>A ring lying flat around the Y axis.</summary>
        public void Torus(float radius, float tube) => Arc(radius, tube, 0, 360, 8, 20);

        void Arc(float center, float radius, float fromDegrees, float toDegrees, int steps, int segments)
        {
            var profile = new (Vector2, Vector2)[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.Lerp(fromDegrees, toDegrees, i / (float)steps) * Mathf.Deg2Rad;
                var outward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                profile[i] = (new Vector2(center, 0) + outward * radius, outward);
            }
            Spin(segments, profile);
        }

        // Like a potter's wheel: turns an outline (x = distance from the axis, y = height) around Y.
        void Spin(int segments, params (Vector2 point, Vector2 normal)[] outline)
        {
            int start = vertices.Count;
            for (int s = 0; s <= segments; s++)
            {
                float angle = s / (float)segments * Mathf.PI * 2;
                var direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                foreach (var (point, normal) in outline)
                    Vertex(direction * point.x + Vector3.up * point.y, direction * normal.x + Vector3.up * normal.y);
            }
            int n = outline.Length;
            for (int s = 0; s < segments; s++)
                for (int i = 0; i < n - 1; i++)
                {
                    int a = start + s * n + i;
                    Quad(a, a + 1, a + n + 1, a + n);
                }
        }

        void Vertex(Vector3 point, Vector3 normal)
        {
            vertices.Add(position + rotation * Vector3.Scale(point, scale));
            var unscaled = new Vector3(normal.x / scale.x, normal.y / scale.y, normal.z / scale.z);
            normals.Add((rotation * unscaled).normalized);
            uvs.Add(uv);
        }

        void Quad(int a, int b, int c, int d)
        {
            Triangle(a, b, c);
            Triangle(a, c, d);
        }

        void Triangle(int a, int b, int c)
        {
            Vector3 face = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
            if (face.sqrMagnitude < 1e-16f) return; // no area, for example at the tip of a cone
            // Unity only draws the front of a triangle. If it faces inward, turn it around.
            bool inward = Vector3.Dot(face, normals[a] + normals[b] + normals[c]) < 0;
            triangles.Add(a);
            triangles.Add(inward ? c : b);
            triangles.Add(inward ? b : c);
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true); // true = free the copy in normal memory, the graphics card has it now
            return mesh;
        }
    }
}
