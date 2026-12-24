using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall.EditorTools
{
    // Furniture with things on it. A shelf and its goods become one mesh, so a full shelf costs hardly more than an empty one.
    public static partial class StoreSceneBuilder
    {
        // How high the goods are, in meters. Their real sizes, except for a few that are too large in the files.
        static float GoodsHeight(string name) => name switch
        {
            "boombox" => 0.26f, "classic_laptop" => 0.32f, "gaming_console" => 0.1f, "Megaphone_01" => 0.3f, "marble_bust_01" => 0.4f,
            "horse_statue_01" => 0.24f, "katana_stand_01" => 0.24f, "Drill_01" => 0.19f, "drill_press_01" => 0.9f, "bench_vice_01" => 0.29f,
            "cardboard_box_01" => 0.3f, "plastic_crate_02" => 0.25f, "ammo_box" => 0.18f, "long_life_food" => 0.24f, "medical_box" => 0.1f,
            "propane_tank" => 0.42f, "vintage_microwave" => 0.34f, "television_02" => 0.41f, "Television_01" => 0.4f, "rubber_duck_toy" => 0.24f,
            "metal_tool_chest" => 0.42f, "garden_gnome" => 0.4f, "potted_plant_04" => 0.27f, _ => 0.25f
        };

        /// <summary>Puts goods on the boards. One entry per board: its height, and the names from left to right.</summary>
        static KitModel Filled(string name, float height, params (float board, string goods)[] boards)
        {
            var shelf = Real(name, height);
            if (shelf == null) return null;
            string key = $"filled {name} {string.Join("|", boards.Select(b => b.goods))}";
            if (kitModels.TryGetValue(key, out var done)) return done;

            var parts = new List<(KitModel kit, Matrix4x4 place)> { (shelf, Matrix4x4.identity) };
            int number = 0;
            foreach (var (board, goods) in boards)
            {
                var things = goods.Split(',').Select(g => Real(g, GoodsHeight(g))).Where(k => k != null).ToList();
                float room = shelf.size.x - 0.1f;
                while (things.Count > 0 && things.Sum(t => t.size.x) > room) things.RemoveAt(things.Count - 1); // the rest doesn't fit
                float gap = (room - things.Sum(t => t.size.x)) / (things.Count + 1), x = -room / 2;
                foreach (var thing in things)
                {
                    x += gap + thing.size.x / 2;
                    float turn = (number++ * 37 % 21) - 10; // nobody puts things down perfectly straight
                    parts.Add((thing, Matrix4x4.TRS(new(x, board, 0), Quaternion.Euler(0, turn, 0), Vector3.one)));
                    x += thing.size.x / 2;
                }
            }
            return kitModels[key] = Joined("Full " + name, parts, shelf.size);
        }

        // One mesh out of many, with one group of triangles per material.
        static KitModel Joined(string name, List<(KitModel kit, Matrix4x4 place)> parts, Vector3 size)
        {
            var groups = parts.SelectMany(p => p.kit.looks.Select((look, i) => (look, i, p.kit, p.place))).GroupBy(p => p.look).ToList();
            var pieces = groups.Select(g =>
            {
                var piece = new Mesh { indexFormat = IndexFormat.UInt32 };
                piece.CombineMeshes(g.Select(p => new CombineInstance { mesh = WithoutLods(p.kit.mesh), subMeshIndex = p.i, transform = p.place }).ToArray());
                return piece;
            }).ToList();
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(pieces.Select(p => new CombineInstance { mesh = p, transform = Matrix4x4.identity }).ToArray(), false);
            foreach (var piece in pieces) Object.DestroyImmediate(piece);
            foreach (var plain in plainMeshes.Values) Object.DestroyImmediate(plain);
            plainMeshes.Clear();
            Simplify(mesh);
            AssetDatabase.AddObjectToAsset(mesh, MallMeshPath);
            return new() { mesh = mesh, looks = groups.Select(g => g.Key).ToArray(), size = size };
        }

        static readonly Dictionary<Mesh, Mesh> plainMeshes = new();

        // Meshes with simpler versions inside can't be glued together, so this takes only the full one.
        static Mesh WithoutLods(Mesh mesh)
        {
            if (mesh.lodCount <= 1) return mesh;
            if (!plainMeshes.TryGetValue(mesh, out var plain)) plain = plainMeshes[mesh] = AtLod(mesh, 0);
            return plain;
        }

        static Mesh AtLod(Mesh mesh, int lod)
        {
            var points = mesh.vertices;
            var directions = mesh.normals;
            var tangents = mesh.tangents;
            var uv = mesh.uv;
            var used = new Dictionary<int, int>(); // only the corners that this version needs
            var order = new List<int>();
            int Corner(int i)
            {
                if (!used.TryGetValue(i, out int now)) { used[i] = now = order.Count; order.Add(i); }
                return now;
            }
            var parts = Enumerable.Range(0, mesh.subMeshCount).Select(part =>
            {
                // A small part, like a pane of glass, may have nothing left. Unity crashes on such a mesh, so take an earlier version of it.
                int from = lod;
                while (from > 0 && mesh.GetLod(part, from).indexCount == 0) from--;
                var corners = mesh.GetIndices(part, from, true);
                var kept = new List<int>();
                for (int i = 0; i + 2 < corners.Length; i += 3)
                    if (corners[i] != corners[i + 1] && corners[i + 1] != corners[i + 2] && corners[i] != corners[i + 2])
                        for (int k = 0; k < 3; k++) kept.Add(Corner(corners[i + k]));
                return kept.ToArray();
            }).ToArray();
            var result = new Mesh { name = mesh.name, indexFormat = IndexFormat.UInt32, vertices = order.Select(i => points[i]).ToArray() };
            if (directions.Length > 0) result.normals = order.Select(i => directions[i]).ToArray();
            if (tangents.Length > 0) result.tangents = order.Select(i => tangents[i]).ToArray();
            if (uv.Length > 0) result.uv = order.Select(i => uv[i]).ToArray();
            result.subMeshCount = parts.Length;
            for (int part = 0; part < parts.Length; part++) result.SetTriangles(parts[part], part);
            result.RecalculateBounds();
            return result;
        }

        // Some files have 100,000 triangles for a thing as large as a shoe box. Nobody sees those.
        static Mesh Lighter(Mesh mesh)
        {
            var size = mesh.bounds.size;
            int limit = (int)Mathf.Clamp(Mathf.Max(size.x, size.y, size.z) * 8000, 2500, 20000);
            if (mesh.triangles.Length / 3 <= limit) return mesh;
            MeshLodUtility.GenerateMeshLods(mesh, 8);
            int lod = 0;
            while (lod < mesh.lodCount - 1 && Enumerable.Range(0, mesh.subMeshCount).Sum(part => (long)mesh.GetLod(part, lod).indexCount) / 3 > limit) lod++;
            var light = AtLod(mesh, lod);
            Object.DestroyImmediate(mesh);
            return light;
        }
    }
}
