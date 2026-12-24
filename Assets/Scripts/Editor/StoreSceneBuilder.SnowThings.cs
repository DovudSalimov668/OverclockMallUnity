using System.Collections.Generic;
using System.Linq;
using OverclockMall.Snow;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Everything that stands on the mountain: trees and rocks beside the run, jumps, gates and rows of coins.
    public static partial class StoreSceneBuilder
    {
        const float SnowPiece = 120;

        // One mesher for every 120 m of the mountain, so Unity can leave out what is behind you.
        static readonly Dictionary<int, BoxMesher> snowPieces = new();

        static BoxMesher SnowMesher(float z)
        {
            int number = Mathf.FloorToInt(z / SnowPiece);
            if (!snowPieces.TryGetValue(number, out var piece)) snowPieces[number] = piece = new BoxMesher($"Things {number}");
            return piece;
        }

        static Vector3 OnSnow(float x, float z, float up = 0) => new(x, SnowSlope.Height(x, z) + up, z);

        static void FinishSnowPieces(Transform mountain)
        {
            foreach (var piece in snowPieces.Values) piece.Build(mountain, SaveSnowMesh);
            snowPieces.Clear();
        }

        /// <summary>Plants the forest. Returns what you can hit: x, radius, z.</summary>
        static Vector3[] PlantForest()
        {
            var random = new System.Random(77);
            float Between(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var solid = new List<Vector3>();
            for (float z = -45; z < SnowSlope.VillageStart - 20; z += 2.1f)
                foreach (int side in new[] { -1, 1 })
                {
                    // Close to the run there are few trees, higher up a thick forest.
                    float t = (float)random.NextDouble(), out_ = 3 + 58 * Mathf.Pow(t, 0.8f), at = z + Between(-1, 1);
                    float x = SnowSlope.Center(at) + side * (SnowSlope.HalfWidth(at) + out_);
                    if (random.NextDouble() < 0.09)
                    {
                        float size = Between(0.6f, 1.6f);
                        SnowRock(x, at, size, random.Next(360));
                        solid.Add(new(x, size * 0.8f, at));
                        continue;
                    }
                    SnowTree(x, at, Between(5, 11), random.Next(3));
                    solid.Add(new(x, 0.4f, at));
                }
            // A few single trees stand on the run itself, away from jumps and gates.
            foreach (var (z, side) in new[] { (210f, 12f), (335, -11), (350, 10), (455, 4), (470, -12), (600, 11), (870, -9), (950, 9), (1075, -5), (1185, 9), (1200, -9) })
            {
                float x = SnowSlope.Center(z) + side;
                SnowTree(x, z, 6.5f, 1);
                solid.Add(new(x, 0.4f, z));
            }
            return solid.OrderBy(s => s.z).ToArray();
        }

        static void SnowTree(float x, float z, float height, int kind)
        {
            var draw = SnowMesher(z);
            Vector3 foot = OnSnow(x, z, -0.3f);
            var green = materials.Plain(new[] { "#1f4a45", "#26564a", "#1c3f45" }[kind], 0.15f);
            var snow = materials.Plain("#eaf0ff", 0.3f);
            var turn = Quaternion.Euler(0, x * 40, 0);
            draw.Turned(materials.Plain("#4a3428", 0.1f), foot, turn, 6, (0.2f, 0), (0.12f, height * 0.3f));
            const int layers = 5;
            for (int i = 0; i < layers; i++)
            {
                float t = i / (float)layers, r = height * 0.24f * (1 - t * 0.82f), h = height * 0.32f;
                Vector3 at = foot + Vector3.up * (height * (0.14f + t * 0.7f));
                draw.Turned(green, at, turn, 8, (0, h * 0.2f), (r, 0), (r * 0.4f, h * 0.5f), (0, h));
                draw.Turned(snow, at + Vector3.up * (h * 0.06f), turn, 8, (r * 0.86f, h * 0.04f), (r * 0.42f, h * 0.5f), (0, h * 1.02f));
            }
        }

        static void SnowRock(float x, float z, float size, float angle)
        {
            var draw = SnowMesher(z);
            Vector3 foot = OnSnow(x, z, -size * 0.35f);
            var turn = Quaternion.Euler(9, angle, 7);
            draw.Turned(materials.Plain("#5a5a70", 0.15f), foot, turn, 7, (size, 0), (size * 0.95f, size * 0.6f), (size * 0.6f, size * 1.15f), (0, size * 1.3f));
            draw.Turned(materials.Plain("#eaf0ff", 0.3f), foot + Vector3.up * (size * 0.06f), turn, 7, (size * 0.8f, size * 0.95f), (size * 0.55f, size * 1.2f), (0, size * 1.36f));
        }

        // The top follows SnowSlope.OnRamp exactly, or the board would float over it.
        static void BuildSnowRamps(Transform mountain)
        {
            var snow = SnowMaterial();
            var paint = materials.Shine("#ff4f8a", 1.6f);
            var wall = materials.Plain("#c9d8f5", 0.5f);
            foreach (var ramp in SnowSlope.Ramps())
            {
                const int steps = 14, across = 6;
                float left = SnowSlope.Center(ramp.z) + ramp.side - ramp.width / 2;
                float Top(float x, float z) => SnowSlope.Height(x, z) + SnowSlope.OnRamp(ramp, x, z) + 0.02f;
                List<Vector3> points = new(), wallPoints = new();
                List<Vector2> uvs = new();
                List<int> triangles = new(), wallTriangles = new();
                for (int i = 0; i <= steps; i++)
                    for (int k = 0; k <= across; k++)
                    {
                        float x = left + 0.001f + (ramp.width - 0.002f) * k / across, z = ramp.z - ramp.length + ramp.length * 0.9999f * i / steps;
                        points.Add(new(x, Top(x, z), z));
                        uvs.Add(new Vector2(x, z) / 7);
                        if (i == steps || k == across) continue;
                        int a = i * (across + 1) + k, b = a + across + 1;
                        triangles.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                    }
                // The two sides and the front below the edge.
                void Wall(Vector3 a, Vector3 b)
                {
                    int first = wallPoints.Count;
                    Vector3 Down(Vector3 p) => OnSnow(p.x, p.z, -0.5f);
                    wallPoints.AddRange(new[] { Down(a), a, b, Down(b) });
                    wallTriangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                }
                int row = across + 1;
                for (int i = 0; i < steps; i++)
                {
                    Wall(points[(i + 1) * row], points[i * row]);
                    Wall(points[i * row + across], points[(i + 1) * row + across]);
                }
                for (int k = 0; k < across; k++) Wall(points[steps * row + k + 1], points[steps * row + k]);
                SnowPart(mountain, $"Jump {ramp.z}", snow, points, uvs, triangles);
                SnowPart(mountain, $"Jump sides {ramp.z}", wall, wallPoints, null, wallTriangles);
                // A bright line on the edge and two flags, so you see the jump early.
                var draw = SnowMesher(ramp.z);
                Vector3 start = points[steps * row], end = points[steps * row + across];
                draw.Pole(paint, start, end, 0.05f, -1, 6);
                foreach (var corner in new[] { points[0], points[across] })
                {
                    draw.Pole(materials.Plain("#22222c"), corner - Vector3.up * 0.3f, corner + Vector3.up * 2.2f, 0.035f, -1, 6);
                    draw.Add(paint, corner + new Vector3(0.36f, 1.95f, 0), new Vector3(0.7f, 0.42f, 0.03f), Quaternion.identity);
                }
            }
        }

        static void SnowPart(Transform parent, string name, Material material, List<Vector3> points, List<Vector2> uvs, List<int> triangles)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            if (uvs != null) mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            if (uvs != null) mesh.RecalculateTangents();
            SaveSnowMesh(mesh);
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { isStatic = true };
            part.transform.SetParent(parent, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
