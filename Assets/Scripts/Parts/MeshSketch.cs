using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>What a piece is made of. All of them are in one stack of pictures, see ItemPictures.cs.</summary>
    public enum Surface { Metal, Plastic, Circuit, Wood, Steel, Copper, Gold, Rubber, Carbon, Paint, Tech, TechLight, Plate, Scuffed, Fabric, Food }

    /// <summary>
    /// Collects simple shapes (boxes, cylinders, ...) and glues them into ONE mesh.
    /// One mesh per part is much faster to draw than ten separate GameObjects.
    /// </summary>
    public class MeshSketch
    {
        // Edges of real things are never sharp. A thin round edge catches the light.
        const float LargestEdge = 0.004f, EdgeShare = 0.2f, WornEdge = 1.35f;

        readonly List<Vector3> vertices = new();
        readonly List<Vector3> normals = new();
        readonly List<Vector3> uvs = new();
        readonly List<Color> colors = new();
        readonly List<int> triangles = new();

        // Where the next shape goes. Set by Place().
        Vector3 position, scale;
        Quaternion rotation;
        Color color;
        Surface surface;
        Vector2 start; // where in the picture this piece begins, so that not all pieces look the same
        int pieces;

        /// <summary>Makes everything that is drawn from now on larger or smaller.</summary>
        public float Zoom { get; set; } = 1;

        /// <summary>"glow" is for LEDs: 1 shines as bright as it can.</summary>
        public void Place(Vector3 position, Quaternion rotation, Vector3 scale, Color color, Surface surface, float glow = 0)
        {
            this.position = position * Zoom;
            this.rotation = rotation;
            this.scale = scale * Zoom;
            if (surface == Surface.Gold) color = Color.Lerp(color, new Color(1, 0.7f, 0.32f), 0.75f); // pure yellow looks green on metal
            this.color = color.linear; // Unity converts the colors of materials by itself, but not those of a mesh
            this.color.a = 1 - glow;
            this.surface = surface;
            pieces++;
            start = new Vector2(pieces * 0.377f % 1, pieces * 0.619f % 1);
        }

        /// <summary>How many meters one picture covers.</summary>
        static float Meters(Surface surface) => surface switch
        {
            Surface.Carbon => 0.06f,
            Surface.Fabric or Surface.Circuit or Surface.Food => 0.12f,
            Surface.Tech or Surface.TechLight or Surface.Plate or Surface.Rubber => 0.15f,
            Surface.Wood or Surface.Steel => 0.3f,
            _ => 0.22f
        };

        // The third number says which picture of the stack.
        Vector3 InPicture(Vector2 meters)
        {
            var place = start + meters / Meters(surface);
            return new Vector3(place.x, place.y, (int)surface);
        }

        public void Box(Vector3 size)
        {
            Vector3 half = size / 2, real = Vector3.Scale(half, scale) * 2;
            float edge = Mathf.Min(LargestEdge, Mathf.Min(Mathf.Abs(real.x), Mathf.Min(Mathf.Abs(real.y), Mathf.Abs(real.z))) * EdgeShare);
            var inner = new Vector3(half.x - edge / Mathf.Abs(scale.x), half.y - edge / Mathf.Abs(scale.y), half.z - edge / Mathf.Abs(scale.z));
            for (int axis = 0; axis < 3; axis++)
                for (int sign = -1; sign <= 1; sign += 2)
                    Face(axis, sign, half, inner);

            var flat = color;
            color = new Color(Mathf.Min(1, color.r * WornEdge), Mathf.Min(1, color.g * WornEdge), Mathf.Min(1, color.b * WornEdge), color.a);
            for (int axis = 0; axis < 3; axis++)
                for (int corner = 0; corner < 4; corner++)
                    Edge(axis, (corner & 1) * 2 - 1, (corner & 2) - 1, half, inner);
            for (int corner = 0; corner < 8; corner++)
            {
                var side = new Vector3((corner & 1) * 2 - 1, (corner & 2) - 1, (corner & 4) / 2 - 1);
                int first = vertices.Count;
                for (int axis = 0; axis < 3; axis++)
                {
                    var point = Vector3.Scale(inner, side);
                    var normal = Vector3.zero;
                    point[axis] = half[axis] * side[axis];
                    normal[axis] = side[axis];
                    Vertex(point, normal, InPicture(Vector2.one * (axis * 0.002f)));
                }
                Triangle(first, first + 1, first + 2);
            }
            color = flat;
        }

        // One flat side of a box. "axis" is the direction it looks to: 0 = x, 1 = y, 2 = z.
        void Face(int axis, int sign, Vector3 half, Vector3 inner)
        {
            int a = (axis + 1) % 3, b = (axis + 2) % 3, first = vertices.Count;
            var normal = Vector3.zero;
            normal[axis] = sign;
            foreach (var (i, j) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
            {
                Vector3 point = default;
                (point[axis], point[a], point[b]) = (half[axis] * sign, inner[a] * i, inner[b] * j);
                Vertex(point, normal, InPicture(new Vector2(point[a] * scale[a], point[b] * scale[b])));
            }
            Quad(first, first + 1, first + 2, first + 3);
        }

        // The round edge between two sides, along one axis.
        void Edge(int axis, int signA, int signB, Vector3 half, Vector3 inner)
        {
            int a = (axis + 1) % 3, b = (axis + 2) % 3, first = vertices.Count;
            foreach (var (end, onA) in new[] { (-1, true), (1, true), (1, false), (-1, false) })
            {
                Vector3 point = default, normal = default;
                point[axis] = inner[axis] * end;
                point[a] = (onA ? half[a] : inner[a]) * signA;
                point[b] = (onA ? inner[b] : half[b]) * signB;
                normal[onA ? a : b] = onA ? signA : signB;
                Vertex(point, normal, InPicture(new Vector2(point[axis] * scale[axis], onA ? 0 : 0.004f)));
            }
            Quad(first, first + 1, first + 2, first + 3);
        }

        /// <summary>A cylinder; with radiusTop = 0 it is a cone.</summary>
        public void Cylinder(float radiusTop, float radiusBottom, float height, int segments)
        {
            if (segments > 8) segments = Mathf.Max(segments, 20); // fewer only for things that should have corners, like a nut
            float h = height / 2, wide = Mathf.Abs(scale.x), high = Mathf.Abs(scale.y);
            float smallest = Mathf.Min(height * high, Mathf.Max(radiusTop, radiusBottom) * wide * 2);
            float edge = Mathf.Min(LargestEdge, smallest * EdgeShare), up = edge / high;
            float top = Mathf.Max(0, radiusTop - edge / wide), bottom = Mathf.Max(0, radiusBottom - edge / wide);
            if (radiusTop <= 0) up = 0; // the tip of a cone stays sharp
            Vector2 slope = new Vector2(height, radiusBottom - radiusTop).normalized;
            Spin(segments, (new Vector2(bottom, -h), Vector2.down), (new Vector2(radiusBottom, -h + edge / high), slope),
                (new Vector2(radiusTop, h - up), slope), (new Vector2(top, h), Vector2.up));
            Spin(segments, (new Vector2(0, h), Vector2.up), (new Vector2(top, h), Vector2.up));
            Spin(segments, (new Vector2(0, -h), Vector2.down), (new Vector2(bottom, -h), Vector2.down));
        }

        public void Sphere(float radius) => Arc(0, radius, -90, 90, 10, 20);

        /// <summary>A crystal: a very rough sphere with 4 sides and 2 halves.</summary>
        public void Octahedron(float radius) => Arc(0, radius, -90, 90, 2, 4);

        /// <summary>A ring lying flat around the Y axis.</summary>
        /// <summary>A closed tube along a line of points. Every point gives "corners + 1" corners of the mesh, in this order.</summary>
        public void Loop(System.Collections.Generic.IReadOnlyList<Vector3> line, float radius, int corners)
        {
            int first = vertices.Count, count = line.Count;
            float walked = 0;
            for (int i = 0; i < count; i++)
            {
                var along = (line[(i + 1) % count] - line[(i + count - 1) % count]).normalized;
                var side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                var up = Vector3.Cross(side, along);
                walked += (line[i] - line[(i + count - 1) % count]).magnitude;
                for (int c = 0; c <= corners; c++)
                {
                    float angle = c * Mathf.PI * 2 / corners;
                    var way = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    Vertex(line[i] + way * radius, way, InPicture(new Vector2(walked, angle * radius)));
                }
            }
            for (int i = 0; i < count; i++)
                for (int c = 0; c < corners; c++)
                {
                    int a = first + i * (corners + 1) + c, b = first + (i + 1) % count * (corners + 1) + c;
                    Quad(a, a + 1, b + 1, b);
                }
        }

        public void Torus(float radius, float tube, int segments = 28) => Arc(radius, tube, 0, 360, 10, segments);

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
            int start = vertices.Count, n = outline.Length;
            // How far each point of the outline is from its start, and how wide the shape is.
            var along = new float[n];
            float widest = 0;
            for (int i = 0; i < n; i++)
            {
                widest = Mathf.Max(widest, outline[i].point.x * scale.x);
                if (i > 0) along[i] = along[i - 1] + Vector2.Scale(outline[i].point - outline[i - 1].point, scale).magnitude;
            }
            bool flat = outline[0].normal.x == 0 && n == 2; // the round end of a cylinder
            var size = flat ? Vector2.one * widest * 2 : new Vector2(widest * Mathf.PI * 2, along[n - 1]);

            for (int s = 0; s <= segments; s++)
            {
                float turn = s / (float)segments, angle = turn * Mathf.PI * 2;
                var direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                for (int i = 0; i < n; i++)
                {
                    var (point, normal) = outline[i];
                    // Look at a round end from above. Unroll everything else like the label of a can.
                    var place = flat ? new Vector2(direction.x, direction.z) * point.x * scale.x
                                     : new Vector2((turn - 0.5f) * size.x, along[i] - size.y / 2);
                    Vertex(direction * point.x + Vector3.up * point.y, direction * normal.x + Vector3.up * normal.y, InPicture(place));
                }
            }
            for (int s = 0; s < segments; s++)
                for (int i = 0; i < n - 1; i++)
                {
                    int a = start + s * n + i;
                    Quad(a, a + 1, a + n + 1, a + n);
                }
        }

        void Vertex(Vector3 point, Vector3 normal, Vector3 uv)
        {
            vertices.Add(position + rotation * Vector3.Scale(point, scale));
            var unscaled = new Vector3(normal.x / scale.x, normal.y / scale.y, normal.z / scale.z);
            normals.Add((rotation * unscaled).normalized);
            uvs.Add(uv);
            colors.Add(color);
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

        /// <summary>How many points there are so far.</summary>
        public int Count => vertices.Count;

        /// <summary>Moves all points from this one on.</summary>
        public void Shift(int first, Vector3 way)
        {
            for (int i = first; i < vertices.Count; i++) vertices[i] += way;
        }

        /// <param name="keep">True if you still want to change the mesh afterwards</param>
        public Mesh Build(string name, bool keep = false)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents(); // the bumps need to know which way the picture runs
            mesh.RecalculateBounds();
            if (!keep) mesh.UploadMeshData(true); // true = free the copy in normal memory, the graphics card has it now
            return mesh;
        }
    }
}
