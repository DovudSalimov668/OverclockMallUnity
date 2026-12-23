using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall.EditorTools
{
    /// <summary>
    /// Glues many boxes with the same look together into a few big meshes. 6,000 single boxes would
    /// keep the processor busy. A mesh is only as large as one part of a floor, so Unity can still
    /// skip everything that is behind you.
    /// </summary>
    [NoAutoStaticsCleanup] // the list of sides never changes
    public partial class BoxMesher
    {
        const float CellX = 28, CellZ = 17.5f;

        class Part
        {
            public readonly List<Vector3> points = new(), normals = new();
            public readonly List<Vector2> uvs = new();
            public readonly List<Color> colors = new();
            public readonly List<int> triangles = new();
        }

        readonly Dictionary<(string cell, Material material), Part> parts = new();
        readonly string whole;

        /// <summary>"whole" is the name of a thing that shouldn't be cut into cells.</summary>
        public BoxMesher(string whole = null) => this.whole = whole;

        // Every side: where it looks, and the two directions along it.
        static readonly (Vector3 normal, Vector3 right, Vector3 up)[] sides =
        {
            (Vector3.up, Vector3.right, Vector3.forward), (Vector3.down, Vector3.right, Vector3.back),
            (Vector3.back, Vector3.right, Vector3.up), (Vector3.forward, Vector3.left, Vector3.up),
            (Vector3.left, Vector3.back, Vector3.up), (Vector3.right, Vector3.forward, Vector3.up)
        };

        /// <summary>"only" picks single sides: the floor and the ceiling of a slab look different.</summary>
        public void Add(Material material, Vector3 min, Vector3 max, Color? color = null, System.Func<Vector3, bool> only = null) =>
            Add(material, (min + max) / 2, max - min, Quaternion.identity, color, only);

        public void Add(Material material, Vector3 center, Vector3 size, Quaternion turn, Color? color = null, System.Func<Vector3, bool> only = null)
        {
            if (!float.IsFinite((center + size + turn * size).sqrMagnitude)) throw new System.ArgumentException($"A box of {material.name} has no real place or size: {center}, {size}, {turn}");
            var part = PartFor(material, center, size);
            Vector3 half = size / 2;
            foreach (var (normal, right, up) in sides)
            {
                if (only != null && !only(normal)) continue;
                Vector3 middle = Vector3.Scale(normal, half), r = Vector3.Scale(right, half), u = Vector3.Scale(up, half);
                int first = part.points.Count;
                foreach (var corner in new[] { middle - r - u, middle - r + u, middle + r + u, middle + r - u })
                {
                    Vector3 point = center + turn * corner;
                    part.points.Add(point);
                    part.normals.Add(turn * normal);
                    // The place in the world decides, so tiles run on from one box to the next.
                    part.uvs.Add(StoreSceneBuilder.UvInMeters(turn == Quaternion.identity ? point : corner, normal));
                    part.colors.Add(color ?? Color.white);
                }
                part.triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
        }

        // Very large boxes, like floors, belong to no cell.
        Part PartFor(Material material, Vector3 center, Vector3 size)
        {
            string floor = $"{Mathf.FloorToInt((center.y + 0.4f) / 5)}";
            string cell = whole ?? (size.x > CellX || size.z > CellX ? floor + " large"
                : $"{floor} {Mathf.FloorToInt(center.x / CellX)} {Mathf.FloorToInt(center.z / CellZ)}");
            if (!parts.TryGetValue((cell, material), out var part)) parts[(cell, material)] = part = new Part();
            return part;
        }

        /// <summary>Makes the objects. "save" gets every mesh, so it can be stored in a file.</summary>
        public int Build(Transform parent, System.Action<Mesh> save)
        {
            foreach (var ((cell, material), part) in parts.OrderBy(p => p.Key.cell, System.StringComparer.Ordinal))
            {
                var mesh = new Mesh { name = $"{cell} {material.name}", indexFormat = part.points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(part.points);
                mesh.SetNormals(part.normals);
                mesh.SetUVs(0, part.uvs);
                if (part.colors.Any(c => c != Color.white)) mesh.SetColors(part.colors);
                mesh.SetTriangles(part.triangles, 0);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                save(mesh);

                var piece = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer)) { isStatic = whole == null };
                piece.transform.SetParent(parent, false);
                piece.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = piece.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            return parts.Count;
        }
    }
}
