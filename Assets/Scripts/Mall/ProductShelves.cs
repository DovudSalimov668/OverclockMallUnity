using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall
{
    /// <summary>
    /// Fills the shelves of the mall with products when the game starts. You can't take them; they
    /// make the shops look full. The places where real parts lie stay free. Every shop gets one mesh.
    /// </summary>
    public class ProductShelves : MonoBehaviour
    {
        [Serializable]
        public struct Board
        {
            public float x0, x1, y, z; // z is where the shelf's back wall is
            public int outward;        // 1 or -1: which way you look at it
            public int shop, zone;
        }

        // A row of the picture with products, and how large one box is in meters.
        readonly struct Kind
        {
            public readonly int row;
            public readonly float width, height, depth;
            public Kind(int row, float width, float height, float depth) => (this.row, this.width, this.height, this.depth) = (row, width, height, depth);
        }

        [SerializeField] Material material;
        [SerializeField] Transform lootSpots;
        [SerializeField] Board[] boards = { };
        [SerializeField, Range(0, 1), Tooltip("How full the shelves are")] float fill = 0.86f;

        readonly Kind[] kinds =
        {
            new(0, 0.34f, 0.30f, 0.24f), new(1, 0.12f, 0.21f, 0.2f), new(2, 0.46f, 0.37f, 0.27f), new(3, 0.085f, 0.15f, 0.2f),
            new(4, 0.19f, 0.31f, 0.2f), new(5, 0.16f, 0.25f, 0.12f), new(6, 0.25f, 0.36f, 0.25f), new(7, 0.28f, 0.28f, 0.22f)
        };

        // Which products a kind of shop sells. The order is the one of Zones.
        public static string[] Zones => new[] { "pc", "mobile", "solar", "appliances", "repair", "arcade", "audio", "drones", "supermarket", "foodcourt" };
        readonly int[][] sells =
        {
            new[] { 0, 0, 2, 1 }, new[] { 1, 1, 1, 5 }, new[] { 2, 5, 0 }, new[] { 2, 2, 6 }, new[] { 5, 5, 2 },
            new[] { 7, 7, 0 }, new[] { 6, 6, 1 }, new[] { 7, 5, 2 }, new[] { 3, 4, 3, 4 }, new[] { 3, 4 }
        };

        readonly List<Vector3> points = new(), normals = new();
        readonly List<Vector2> uvs = new();
        readonly List<Color32> colors = new();
        readonly List<int> triangles = new();
        readonly Dictionary<(int, int), List<Vector3>> taken = new();
        System.Random random;

        public Board[] Boards { get => boards; set => boards = value; }

        // A few shops per frame, so the game starts without a pause.
        IEnumerator Start()
        {
            random = new System.Random(7); // the same number every time, so the shops always look the same
            foreach (Transform spot in lootSpots)
            {
                var key = Place(spot.position.y, spot.position.z);
                if (!taken.TryGetValue(key, out var list)) taken[key] = list = new List<Vector3>();
                list.Add(spot.position);
            }
            int from = 0;
            while (from < boards.Length)
            {
                int to = from;
                while (to < boards.Length && boards[to].shop == boards[from].shop) FillBoard(boards[to++]);
                if (points.Count > 0) MakeMesh($"Products {boards[from].shop}");
                from = to;
                yield return null;
            }
            taken.Clear();
        }

        // Sorts the places by height and depth, so that we only have to look at a few of them.
        static (int, int) Place(float y, float z) => (Mathf.RoundToInt(y * 10), Mathf.RoundToInt(z));

        void FillBoard(Board board)
        {
            float x = board.x0 + 0.06f + (float)random.NextDouble() * 0.15f;
            var choice = sells[board.zone];
            while (true)
            {
                var kind = kinds[choice[random.Next(choice.Length)]];
                int count = Mathf.Max(1, Mathf.RoundToInt((0.35f + (float)random.NextDouble() * 0.5f) / kind.width));
                float end = x + count * kind.width;
                if (end > board.x1 - 0.05f) return;
                if (LootBetween(board, x - 0.24f, end + 0.24f, out float after)) { x = Mathf.Max(x + 0.1f, after + 0.26f); continue; }
                if (random.NextDouble() < fill) AddRow(board, kind, x, count);
                x = end + 0.03f + (float)random.NextDouble() * 0.06f;
            }
        }

        bool LootBetween(Board board, float x0, float x1, out float where)
        {
            where = 0;
            float middle = board.z + board.outward * 0.24f; // parts lie in the middle of a board
            var (y, z) = Place(board.y, board.z);
            for (int near = z - 1; near <= z + 1; near++)
            {
                if (!taken.TryGetValue((y, near), out var list)) continue;
                foreach (var spot in list)
                    if (spot.x > x0 && spot.x < x1 && Mathf.Abs(spot.z - middle) < 0.2f) { where = spot.x; return true; }
            }
            return false;
        }

        // The same product several times next to each other. That is one long box with a repeating picture.
        void AddRow(Board board, Kind kind, float x, int count)
        {
            float width = count * kind.width, front = board.z + board.outward * kind.depth, top = board.y + kind.height;
            Color32 color = Color.HSVToRGB((float)random.NextDouble(), 0.25f + 0.5f * (float)random.NextDouble(), 0.75f + 0.25f * (float)random.NextDouble());
            float u0 = random.Next(4) / 4f, v0 = (kind.row + 0.01f) / 8f, v1 = (kind.row + 0.99f) / 8f;
            var outward = Vector3.forward * board.outward;
            // Seen from the front, the left side is where x is smaller if you look along +z.
            float left = board.outward < 0 ? x : x + width, right = board.outward < 0 ? x + width : x;

            // u stays inside the same product: all boxes of a row are alike.
            for (int i = 0; i < count; i++)
            {
                float a = Mathf.Lerp(left, right, i / (float)count), b = Mathf.Lerp(left, right, (i + 0.97f) / count);
                Side(new(a, board.y, front), new(a, top, front), new(b, top, front), new(b, board.y, front), outward, color, u0, u0 + 0.25f, v0, v1);
            }
            Color32 dim = Color.Lerp(Color.black, color, 0.75f);
            float plain = v0 + 0.012f; // a part of the picture without print
            Side(new(left, top, front), new(left, top, board.z), new(right, top, board.z), new(right, top, front), Vector3.up, dim, u0 + 0.01f, u0 + 0.02f, plain, plain + 0.001f);
            var leftWay = Vector3.right * board.outward;
            Side(new(left, board.y, board.z), new(left, top, board.z), new(left, top, front), new(left, board.y, front), leftWay, dim, u0 + 0.01f, u0 + 0.02f, plain, plain + 0.001f);
            Side(new(right, board.y, front), new(right, top, front), new(right, top, board.z), new(right, board.y, board.z), -leftWay, dim, u0 + 0.01f, u0 + 0.02f, plain, plain + 0.001f);
        }

        void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Color32 color, float u0, float u1, float v0, float v1)
        {
            int first = points.Count;
            points.Add(a); points.Add(b); points.Add(c); points.Add(d);
            uvs.Add(new(u0, v0)); uvs.Add(new(u0, v1)); uvs.Add(new(u1, v1)); uvs.Add(new(u1, v0));
            for (int i = 0; i < 4; i++) { normals.Add(normal); colors.Add(color); }
            triangles.Add(first); triangles.Add(first + 1); triangles.Add(first + 2);
            triangles.Add(first); triangles.Add(first + 2); triangles.Add(first + 3);
        }

        void MakeMesh(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.UploadMeshData(true); // the graphics card has it now, so free our copy

            var shop = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = gameObject.layer };
            shop.transform.SetParent(transform);
            shop.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = shop.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            points.Clear(); normals.Clear(); uvs.Clear(); colors.Clear(); triangles.Clear();
        }
    }
}
