using System.Collections.Generic;
using System.Linq;
using OverclockMall.Campus;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Furniture, doors and trees of the campus.
    public static partial class StoreSceneBuilder
    {
        // White parts have alpha 1: they take the color of the single thing.
        static Mesh BlockMesh(string name, IEnumerable<CampusFile.Block> blocks)
        {
            var parts = new List<CombineInstance>();
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            foreach (var block in blocks)
            {
                var mesh = Object.Instantiate(cube);
                Color color = PartCatalog.ParseColor(block.color);
                color.a = block.color == "#ffffff" ? 1 : 0;
                mesh.colors = Enumerable.Repeat(color, mesh.vertexCount).ToArray();
                parts.Add(new() { mesh = mesh, transform = Matrix4x4.TRS(new(block.at[0], block.at[1], block.at[2]), Quaternion.identity, new(block.size[0], block.size[1], block.size[2])) });
            }
            var whole = new Mesh { name = "Campus " + name };
            whole.CombineMeshes(parts.ToArray());
            foreach (var part in parts) Object.DestroyImmediate(part.mesh);
            return SaveCampusMesh(whole);
        }

        static CampusThings BuildCampusThings()
        {
            var things = CampusHolder("Things").gameObject.AddComponent<CampusThings>();
            var meshes = campusFile.kinds.ToDictionary(k => k.Key, k => BlockMesh(k.Key, k.Value));
            var material = materials.ForCampus("thing");
            var batches = campusFile.things.Select(t => new CampusThings.Batch
            {
                zone = t.zone, mesh = meshes[t.type], material = material, sizes = new Vector3[0],
                places = Enumerable.Range(0, t.colors.Length).Select(i => new Vector4(t.at[i * 4], t.at[i * 4 + 1], t.at[i * 4 + 2], t.at[i * 4 + 3])).ToArray(),
                colors = t.colors.Select(c => (Color32)PartCatalog.ParseColor(c)).ToArray(),
                hasShadow = t.zone == "ext" || t.type is not ("chair" or "seat")
            }).ToList();
            AddCampusTrees(batches);
            things.Batches = batches.ToArray();
            return things;
        }

        static void BuildCampusDoors()
        {
            var doors = CampusHolder("Doors").gameObject.AddComponent<CampusDoors>();
            CampusFile.Block Part(float x, float y, float w, float h, float d, string color) => new() { at = new[] { x, y, 0 }, size = new[] { w, h, d }, color = color };
            var leaf = BlockMesh("door", new[] { Part(0.5f, 0.5f, 1, 1, 0.045f, "#b98a56"), Part(0.9f, 0.446f, 0.12f, 0.012f, 0.12f, "#d5d9dc"), Part(0.5f, 0.66f, 0.3f, 0.32f, 0.05f, "#31404c") });
            Set(doors, "leaf", leaf);
            Set(doors, "material", materials.ForCampus("thing"));
            var sound = Loudspeaker("Door Sound", doors.transform);
            sound.clip = Real("steel_door", Clip("click_001"));
            (sound.spatialBlend, sound.volume, sound.maxDistance) = (1, 0.5f, 18);
            Set(doors, "sound", sound);
            doors.Doors = campusFile.doors.Select(d => new CampusDoors.Door
            {
                hinge = new(d.at[0], d.at[1] + 0.01f, d.at[2]), middle = new(d.mid[0], d.at[1], d.mid[1]),
                turn = d.turn, width = d.w - 0.05f, height = d.h, swing = d.dir
            }).ToArray();
        }

        // Leaves are small cards that look away from the middle of the tree.
        static Mesh LeafMesh(string name, int count, Vector4[] balls, float size)
        {
            var dice = new System.Random(3);
            float Next() => (float)dice.NextDouble();
            var (points, normals, uvs, colors, triangles) = (new List<Vector3>(), new List<Vector3>(), new List<Vector2>(), new List<Color>(), new List<int>());
            for (int i = 0; i < count; i++)
            {
                var ball = balls[i % balls.Length];
                float around = Next() * Mathf.PI * 2, down = Mathf.Acos(1 - 2 * Next());
                var way = new Vector3(Mathf.Sin(down) * Mathf.Cos(around), Mathf.Cos(down), Mathf.Sin(down) * Mathf.Sin(around));
                Vector3 middle = (Vector3)ball + way * (ball.w * (0.62f + 0.42f * Next()));
                float half = size * (0.75f + Next() * 0.5f), shade = 0.8f + 0.2f * Mathf.Clamp01((middle.y - ball.y) / ball.w * 0.5f + 0.6f);
                var turn = Quaternion.LookRotation(way + new Vector3(Next() - 0.5f, Next() * 0.7f, Next() - 0.5f) * 1.1f);
                int first = points.Count;
                foreach (var (x, y) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                {
                    points.Add(middle + turn * new Vector3(x * half, y * half, 0));
                    normals.Add((way + Vector3.up * 0.55f).normalized); // light falls softly on the whole crown
                    uvs.Add(new((x + 1) / 2f, (y + 1) / 2f));
                    colors.Add(new(shade, shade, shade, 1));
                }
                triangles.AddRange(new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
            }
            var mesh = new Mesh { name = "Campus " + name };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            return SaveCampusMesh(mesh);
        }

        static Mesh TrunkMesh()
        {
            var draw = new BoxMesher("Trunk");
            void Branch(Vector3 from, Vector3 to, float thick) => draw.Pole(materials.Wood, from, to, thick, -1, 8);
            Branch(new(0, -0.1f, 0), new(0.05f, 3.2f, 0), 0.13f);
            Branch(new(0.05f, 3, 0), new(0, 5.6f, 0.1f), 0.08f);
            foreach (var end in new[] { new Vector3(1.2f, 4.4f, 0.5f), new(-1.1f, 4.5f, -0.6f), new(0.2f, 4.2f, -1.2f), new(-0.3f, 4.3f, 1.2f) }) Branch(new(0.04f, 2.6f, 0), end, 0.05f);
            Mesh trunk = null;
            var holder = new GameObject("Trunk");
            draw.Build(holder.transform, mesh => trunk = mesh);
            Object.DestroyImmediate(holder);
            trunk.colors = Enumerable.Repeat((Color)new Color32(107, 81, 64, 0), trunk.vertexCount).ToArray();
            trunk.name = "Campus trunk";
            return SaveCampusMesh(trunk);
        }

        static void AddCampusTrees(List<CampusThings.Batch> batches)
        {
            var crown = LeafMesh("crown", 150, new Vector4[] { new(0, 5.2f, 0, 1.7f), new(1.2f, 4.4f, 0.5f, 1.3f), new(-1.1f, 4.5f, -0.6f, 1.35f), new(0.2f, 4.1f, -1.2f, 1.2f), new(-0.3f, 4.2f, 1.2f, 1.25f), new(0, 6.3f, 0.1f, 1.1f) }, 0.62f);
            var bush = LeafMesh("bush", 46, new Vector4[] { new(0, 0.55f, 0, 0.62f), new(0.45f, 0.42f, 0.2f, 0.45f), new(-0.4f, 0.42f, -0.2f, 0.45f) }, 0.3f);
            var trunk = TrunkMesh();
            Material leaves = materials.ForCampus("leaf"), bark = materials.ForCampus("thing");
            // Trees that stand close together are drawn together, so the ones behind you cost nothing.
            foreach (var group in campusFile.trees.GroupBy(t => (Mathf.Floor(t[0] / 64), Mathf.Floor(t[1] / 64), t[2] > 0)))
            {
                CampusThings.Batch Batch(Mesh mesh, Material material, System.Func<float[], Color> color) => new()
                {
                    zone = "ext", mesh = mesh, material = material, hasShadow = true,
                    places = group.Select(t => new Vector4(t[0], 0, t[1], t[3] * 2292)).ToArray(),
                    sizes = group.Select(t => { float s = Mathf.Abs(t[2]) * (t[2] < 0 ? 1.15f : 1); return new Vector3(s, s * (0.9f + t[3] * 0.25f), s); }).ToArray(),
                    colors = group.Select(t => (Color32)color(t)).ToArray()
                };
                batches.Add(Batch(group.Key.Item3 ? crown : bush, leaves, t => t[3] > 0.9f ? Color.HSVToRGB(0.03f, 0.6f, 0.6f) : Color.HSVToRGB(0.24f + 0.05f * Mathf.Sin(t[3] * 50), 0.6f, 0.62f + 0.1f * Mathf.Sin(t[3] * 33))));
                if (group.Key.Item3) batches.Add(Batch(trunk, bark, _ => Color.white));
            }
        }
    }
}
