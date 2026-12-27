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

        // The browser game only stores colors. These are the ones of real materials;
        // everything else is plastic.
        const string Steels = "#c0c6cc #b9c0c8 #c9ced6 #d0d4da #9aa3ad #8a8f98 #8d93a6 #7d858e #8a94a6";
        const string DarkMetals = "#5a5f66 #4a5058 #3c4148", Coppers = "#b87333 #e0a54a", Golds = "#d9b44a #d4a017 #ffc93f #ffd700";
        const string Circuits = "#1d5e3a #2a6b3a #1f7a3a";
        const string Woods = "#5a4630 #3b2f27 #b98352";
        const string Blacks = "#16181d #1b1f2a #22262e #101216 #2b2f36";
        // Shapes of things you can eat. They have no screws, and they aren't made of plastic.
        const string Foods = " bread samsa bowl skewer block crystal ";
        // Weapons and what you wear get stronger materials than the small parts on the shelves.
        const string Armors = " helmet chestplate vest shield greaves jetpack arm rucksack batterypack ";

        readonly Dictionary<string, Shape> shapes = new();
        readonly Dictionary<string, Mesh> meshes = new();

        /// <summary>One material for all parts. The colors are stored in the meshes.</summary>
        public Material Material { get; }

        public PartModels(string shapesJson, Material material)
        {
            Material = material;
            foreach (var shape in JsonUtility.FromJson<ShapeList>(shapesJson).shapes)
                shapes[shape.name] = shape;
        }

        /// <summary>A weapon that is no item, for people who only carry it.</summary>
        public Mesh GetWeapon(string shape)
        {
            string key = "carried " + shape;
            if (meshes.TryGetValue(key, out var mesh)) return mesh;
            var sketch = new MeshSketch();
            DetailedModels.Find(shape)?.Invoke(new ModelKit(sketch, new Color(0.13f, 0.14f, 0.16f), new Color(1, 0.55f, 0.15f)));
            return meshes[key] = sketch.Build(key);
        }

        /// <summary>A real model has its own photos. Everything else shares one material.</summary>
        public Material MaterialOf(Item item) => RealWeapons.Material(item.Model.shape) is { } own ? own : Material;

        public Mesh GetMesh(Item item)
        {
            var model = item.Model;
            if (RealWeapons.Mesh(model.shape) is { } real) return real;
            if (meshes.TryGetValue(item.Id, out var mesh)) return mesh;

            if (!shapes.TryGetValue(model.shape, out var shape)) shape = shapes["box"];
            float size = model.size > 0 ? model.size : 1;
            var sketch = new MeshSketch();
            var detailed = DetailedModels.Find(shape.name);
            if (detailed != null)
            {
                detailed(new ModelKit(sketch, PartCatalog.ParseColor(model.color), PartCatalog.ParseColor(model.accent)));
                return meshes[item.Id] = sketch.Build(item.Id);
            }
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

                sketch.Place(position, rotation, piece.scale * size,
                    PartCatalog.ParseColor(color), SurfaceOf(shape.name, piece.color, color));
                switch (piece.kind)
                {
                    case "box": sketch.Box(piece.size); break;
                    case "cyl": sketch.Cylinder(piece.size.x, piece.size.y, piece.size.z, piece.segments); break;
                    case "sphere": sketch.Sphere(piece.size.x); break;
                    case "octa": sketch.Octahedron(piece.size.x); break;
                    case "torus": sketch.Torus(piece.size.x, piece.size.y); break;
                }
            }
            sketch.Zoom = size;
            DetailedModels.Extras(shape.name)?.Invoke(new ModelKit(sketch, PartCatalog.ParseColor(model.color), PartCatalog.ParseColor(model.accent)));
            return meshes[item.Id] = sketch.Build(item.Id);
        }

        static Surface SurfaceOf(string shape, string role, string color)
        {
            if (Foods.Contains($" {shape} ") && !Steels.Contains(color)) return Surface.Food;
            if (Circuits.Contains(color) || shape == "board" && role == "base") return Surface.Circuit;
            if (Steels.Contains(color)) return Surface.Steel;
            if (DarkMetals.Contains(color)) return Surface.Metal;
            if (Coppers.Contains(color)) return Surface.Copper;
            if (Golds.Contains(color)) return Surface.Gold;
            if (Woods.Contains(color)) return Surface.Wood;
            if (Blacks.Contains(color)) return Armors.Contains($" {shape} ") ? Surface.Rubber : Surface.Scuffed;
            return role == "base" && Armors.Contains($" {shape} ") ? Surface.Paint : Surface.Plastic;
        }

        /// <summary>Things made with "new" at runtime must be destroyed by hand in Unity.</summary>
        public void Dispose()
        {
            foreach (var mesh in meshes.Values) UnityEngine.Object.Destroy(mesh);
        }
    }
}
