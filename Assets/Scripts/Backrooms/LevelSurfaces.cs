using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverclockMall.Backrooms
{
    /// <summary>
    /// Every photo of a surface in this game that fits on a floor, a wall or a ceiling, for the random levels. The materials
    /// lie in a Resources folder, so Unity only loads the few that a level needs. "Overclock Mall > Make Level Surfaces" makes them.
    /// </summary>
    public static class LevelSurfaces
    {
        public const string Folder = "LevelSurfaces/";

        [Flags] public enum Use { Floor = 1, Wall = 2, Ceiling = 4 }

        public class Surface
        {
            public string name;
            public float size, shine, light; // meters of one picture, how smooth it is without a mask, how bright the photo is (0 to 1)
            public Use use;
        }

        const Use F = Use.Floor, W = Use.Wall, C = Use.Ceiling;

        public static readonly Surface[] All =
        {
            New("anti_skid_tiles", 2.4f, 0.44f, F), New("cracked_concrete", 3, 0.42f, F | W), New("damaged_concrete_floor", 3, 0.38f, F | C), New("decrepit_wallpaper", 2.9f, 0.7f, W),
            New("dirty_carpet", 1.6f, 0.35f, F), New("metal_grate_rusty", 1.4f, 0.35f, F | C), New("quatrefoil_jacquard_fabric", 1, 0.16f, W), New("rubber_tiles", 2.4f, 0.2f, F),
            New("worn_tile_floor", 2.4f, 0.33f, F | W),
            New("Asphalt", 3, 0.13f, F), New("Bricks", 2.4f, 0.44f, W | F), New("Carbon", 0.6f, 0.14f, W | C, 0.4f), New("Cardboard", 1.2f, 0.61f, W | C), New("Carpet", 1.2f, 0.73f, F),
            New("Ceiling", 3.6f, 1, C), New("Circuit", 1.6f, 0.22f, W | C, 0.4f), New("ConcreteOld", 3.2f, 0.55f, W | C), New("ConcreteSmooth", 4, 0.77f, F | W | C), New("Copper", 1.6f, 0.5f, W | C, 0.5f),
            New("Corrugated", 2, 0.65f, W | C), New("Fabric", 0.6f, 0.55f, F | W), New("Floor", 4, 0.93f, F), New("Forest", 3, 0.58f, F), New("Gold", 1.6f, 0.64f, W, 0.5f),
            New("Grass", 2.4f, 0.29f, F | W), New("Lava", 3, 0.37f, F), New("MallTiles", 5, 0.6f, F), New("Marble", 2.8f, 0.28f, F | W, 0.7f), New("Metal", 1.6f, 0.6f, W | C, 0.4f),
            New("PaintWorn", 2, 0.46f, W | C), New("Parquet", 2.4f, 0.51f, F), New("Planks", 2.4f, 0.22f, F | W | C), New("Plaster", 3, 0.8f, W | C), New("Plate", 2, 0.43f, F | W, 0.4f),
            New("Powder", 1.5f, 0.5f, C | W), New("Rock", 4, 0.25f, F | W | C), New("Rubber", 1, 0.13f, F), New("Scuffed", 1.6f, 0.11f, W, 0.4f), New("Shutter", 2, 0.51f, W),
            New("Snow", 3, 0.84f, F | W | C), New("Steel", 1.6f, 0.37f, W | C, 0.5f), New("Tech", 2, 0.22f, F | W | C, 0.4f), New("TechLight", 2, 0.71f, F | W | C, 0.4f),
            New("TilesBlue", 1.6f, 0.6f, F | W, 0.7f), New("TilesWhite", 1.6f, 1, F | W | C, 0.7f), New("Wall", 3, 0.8f, W), New("WoodDark", 1.2f, 0.11f, W | C, 0.3f), New("WoodLight", 1.2f, 0.59f, F | W, 0.3f),
            New("Wood", 1.2f, 0.23f, F | W, 0.3f),
        };

        static Surface New(string name, float size, float light, Use use, float shine = 0.2f) => new() { name = name, size = size, light = light, use = use, shine = shine };

        public static List<Surface> For(Use use) => All.Where(s => (s.use & use) != 0).ToList();

        /// <summary>A copy of the material with its own color. "bright" is how light the surface looks in the end, 0 to 1.</summary>
        public static Material Make(Surface surface, Color tint, float bright)
        {
            var usual = Resources.Load<Material>(Folder + surface.name);
            if (usual == null) return null;
            float gain = Mathf.Clamp(bright / surface.light, 0.35f, 2.4f);
            var color = tint * gain;
            color.a = 1;
            return new Material(usual) { name = surface.name, color = color };
        }
    }
}
