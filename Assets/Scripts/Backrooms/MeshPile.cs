using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall.Backrooms
{
    /// <summary>
    /// Collects boxes and tubes and makes one mesh per material out of them. A level has thousands of
    /// boxes, but the graphics card only gets a few large pieces, which is much faster.
    /// </summary>
    public class MeshPile
    {
        class Part
        {
            public readonly List<Vector3> Places = new(), Normals = new();
            public readonly List<Vector2> Pictures = new();
            public readonly List<int> Corners = new();
        }

        readonly Dictionary<(Material material, bool solid), Part> parts = new();

        Part Of(Material material, bool solid)
        {
            if (!parts.TryGetValue((material, solid), out var part)) parts[(material, solid)] = part = new Part();
            return part;
        }

        /// <summary>One flat side. The picture is measured in meters, so it looks the same everywhere.</summary>
        void Side(Part part, Vector3 corner, Vector3 right, Vector3 up)
        {
            int first = part.Places.Count;
            var normal = Vector3.Cross(up, right).normalized;
            Vector2 start = Mathf.Abs(normal.y) > 0.5f ? new(corner.x, corner.z) : new(Mathf.Abs(normal.x) > 0.5f ? corner.z : corner.x, corner.y);
            float wide = Vector3.Dot(right, Vector3.one) < 0 ? -right.magnitude : right.magnitude;
            Vector2 a = Mathf.Abs(normal.y) > 0.5f ? new(right.x, right.z) : new(wide, 0), b = Mathf.Abs(normal.y) > 0.5f ? new(up.x, up.z) : new(0, up.magnitude);
            part.Places.AddRange(new[] { corner, corner + up, corner + up + right, corner + right });
            part.Pictures.AddRange(new[] { start, start + b, start + a + b, start + a });
            for (int i = 0; i < 4; i++) part.Normals.Add(normal);
            part.Corners.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }

        public void Box(Material material, Vector3 min, Vector3 max, bool solid = true)
        {
            var part = Of(material, solid);
            Vector3 s = max - min, x = new(s.x, 0, 0), y = new(0, s.y, 0), z = new(0, 0, s.z);
            Side(part, min, x, y); // south
            Side(part, max - y, -x, y); // north
            Side(part, min + z, -z, y); // west
            Side(part, min + x, z, y); // east
            Side(part, min + y, x, z); // top
            Side(part, min + z, x, -z); // bottom
        }

        /// <summary>A box with its middle on "place", turned around the vertical axis.</summary>
        public void Turned(Material material, Vector3 place, Quaternion turn, Vector3 middle, Vector3 size, bool solid = true)
        {
            var part = Of(material, solid);
            Vector3 x = turn * new Vector3(size.x, 0, 0), y = new(0, size.y, 0), z = turn * new Vector3(0, 0, size.z);
            Vector3 min = place + turn * middle - (x + y + z) / 2;
            Side(part, min, x, y);
            Side(part, min + x + z, -x, y);
            Side(part, min + z, -z, y);
            Side(part, min + x, z, y);
            Side(part, min + y, x, z);
            Side(part, min + z, x, -z);
        }

        /// <summary>A pipe from one point to another.</summary>
        public void Tube(Material material, Vector3 from, Vector3 to, float radius, int sides = 10, bool solid = false)
        {
            var part = Of(material, solid);
            var turn = Quaternion.LookRotation(to - from);
            float length = (to - from).magnitude;
            int first = part.Places.Count;
            for (int i = 0; i <= sides; i++)
            {
                float angle = i * Mathf.PI * 2 / sides;
                var normal = turn * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle));
                part.Places.Add(from + normal * radius);
                part.Places.Add(to + normal * radius);
                part.Normals.Add(normal);
                part.Normals.Add(normal);
                part.Pictures.Add(new(angle * radius, 0));
                part.Pictures.Add(new(angle * radius, length));
                if (i == sides) break;
                int n = first + i * 2;
                part.Corners.AddRange(new[] { n, n + 2, n + 1, n + 2, n + 3, n + 1 });
            }
        }

        public void Finish(Transform parent)
        {
            foreach (var ((material, solid), part) in parts)
            {
                var mesh = new Mesh { name = material.name, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(part.Places);
                mesh.SetNormals(part.Normals);
                mesh.SetUVs(0, part.Pictures);
                mesh.SetTriangles(part.Corners, 0);
                mesh.RecalculateTangents();
                var piece = new GameObject(material.name + (solid ? "" : " (no wall)"), typeof(MeshFilter), typeof(MeshRenderer));
                piece.transform.SetParent(parent, false);
                piece.GetComponent<MeshFilter>().sharedMesh = mesh;
                piece.GetComponent<MeshRenderer>().sharedMaterial = material;
                if (solid) piece.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
            parts.Clear();
        }
    }
}
