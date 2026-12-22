using System;
using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Builds the 3D models of parts and fused items from part_shapes.json (exported from the browser
    /// game's itemModels.ts). Every kind of part is built once and then reused.
    /// </summary>
    public class PartModels
    {
        [Serializable] class Piece
        {
            public string kind;
            public Vector3 size, pos, rot, scale;
            public string color;
            public int segments;
        }
        [Serializable] class Shape { public string name; public Piece[] pieces; }
        [Serializable] class ShapeList { public Shape[] shapes; }

        const int PaletteSize = 16; // 16 x 16 pixels = room for 256 colors

        readonly Dictionary<string, Shape> shapes = new();
        readonly Dictionary<string, Mesh> meshes = new();
        readonly Dictionary<string, int> colorCells = new();
        readonly Texture2D palette;

        /// <summary>One material for all parts. Its texture is a palette: one pixel per color.</summary>
        public Material Material { get; }

        public PartModels(string shapesJson, Material template)
        {
            foreach (var shape in JsonUtility.FromJson<ShapeList>(shapesJson).shapes)
                shapes[shape.name] = shape;

            palette = new Texture2D(PaletteSize, PaletteSize, TextureFormat.RGBA32, false)
            {
                name = "Part colors",
                filterMode = FilterMode.Point // don't blend neighboring colors
            };
            Material = new Material(template) { name = "Parts", mainTexture = palette };
        }

        public Mesh GetMesh(Item item)
        {
            var model = item.Model;
            if (meshes.TryGetValue(item.Id, out var mesh)) return mesh;

            if (!shapes.TryGetValue(model.shape, out var shape)) shape = shapes["box"];
            float size = model.size > 0 ? model.size : 1;
            var sketch = new MeshSketch();
            foreach (var piece in shape.pieces)
            {
                string color = piece.color switch
                {
                    "base" => model.color,
                    "accent" => model.accent,
                    _ => piece.color
                };
                // Three.js and Unity disagree about which way Z points, so Z is mirrored here.
                var position = new Vector3(piece.pos.x, piece.pos.y, -piece.pos.z) * size;
                var rotation = Quaternion.AngleAxis(-piece.rot.x * Mathf.Rad2Deg, Vector3.right)
                             * Quaternion.AngleAxis(-piece.rot.y * Mathf.Rad2Deg, Vector3.up)
                             * Quaternion.AngleAxis(piece.rot.z * Mathf.Rad2Deg, Vector3.forward);
                // A Three.js ring stands upright, ours lies flat.
                if (piece.kind == "torus") rotation *= Quaternion.AngleAxis(90, Vector3.right);

                sketch.Place(position, rotation, piece.scale * size, ColorUv(color));
                switch (piece.kind)
                {
                    case "box": sketch.Box(piece.size); break;
                    case "cyl": sketch.Cylinder(piece.size.x, piece.size.y, piece.size.z, piece.segments); break;
                    case "sphere": sketch.Sphere(piece.size.x); break;
                    case "octa": sketch.Octahedron(piece.size.x); break;
                    case "torus": sketch.Torus(piece.size.x, piece.size.y); break;
                }
            }
            palette.Apply(false);
            return meshes[item.Id] = sketch.Build(item.Id);
        }

        // The place of a color in the palette texture. New colors get the next free pixel.
        Vector2 ColorUv(string hex)
        {
            if (!colorCells.TryGetValue(hex, out int cell))
            {
                cell = colorCells.Count % (PaletteSize * PaletteSize);
                colorCells[hex] = cell;
                palette.SetPixel(cell % PaletteSize, cell / PaletteSize, PartCatalog.ParseColor(hex));
            }
            return new Vector2(cell % PaletteSize + 0.5f, cell / PaletteSize + 0.5f) / PaletteSize;
        }

        /// <summary>Things made with "new" at runtime must be destroyed by hand in Unity.</summary>
        public void Dispose()
        {
            foreach (var mesh in meshes.Values) UnityEngine.Object.Destroy(mesh);
            UnityEngine.Object.Destroy(palette);
            UnityEngine.Object.Destroy(Material);
        }
    }
}
