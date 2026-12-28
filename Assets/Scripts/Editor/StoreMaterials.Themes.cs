using UnityEngine;

namespace OverclockMall.EditorTools
{
    // The surfaces of the themed floors.
    public partial class StoreMaterials
    {
        // The wall pictures from ambientCG are 4 x 2 m or square; bricks and tiles have their own size.
        static (float width, float height) SizeOf(string picture) => picture switch
        {
            "Plaster" => (4, 2), "Bricks" => (2.4f, 1.2f), "ConcreteSmooth" => (6, 3), "ConcreteOld" => (3.2f, 3.2f),
            "TilesBlue" => (1.2f, 1.2f), "TilesWhite" => (1.6f, 1.6f), "Tech" => (2, 2), "Plate" => (2, 2), "Marble" => (2.8f, 2.8f), "MallTiles" => (5, 5),
            "Ceiling" => (2.4f, 2.4f), "Powder" => (1.5f, 1.5f), "Rock" => (4, 4), "Snow" => (3, 3), _ => (2.4f, 2.4f)
        };

        Material Themed(FloorTheme theme, string part, string picture, string color, float shine)
        {
            var (width, height) = SizeOf(picture);
            var material = Covered($"Theme {theme.floor} {part}", picture, width, height, color, shine);
            // The pictures are grey and make every color dark. This gives it back.
            material.color = PartCatalog.ParseColor(color) * (picture is "Tech" or "Plate" or "Wood" or "TilesBlue" ? 1.9f : 1.35f);
            return material;
        }

        public Material ThemeFloor(FloorTheme t) => Themed(t, "floor", t.floorPicture, t.floorColor, 0.95f);
        public Material ThemeWall(FloorTheme t) => Themed(t, "wall", t.wallPicture, t.wallColor, 0.6f);
        public Material ThemeShop(FloorTheme t, int number) => Themed(t, "shop " + number % 2, t.shopPicture, number % 2 == 0 ? t.shopColor : t.shopColor2, 0.6f);
        // Every world has its own ceiling: panels in the shops, rock, planks, steel.
        public Material ThemeCeiling(FloorTheme t) => Themed(t, "ceiling", t.floor switch
        {
            1 => "Rock", 2 or 4 or 9 => "Planks", 3 => "Tech", 5 => "TilesBlue", 6 => "Plaster", 7 => "Snow", 8 => "Plate", -1 => "Corrugated", _ => "Ceiling"
        }, t.ceilingColor, 0.4f);

        /// <summary>A line of light. "strength" over 1 makes it glow.</summary>
        public Material Shine(string color, float strength = 2.2f) => strength == 2.2f ? ForMall("neon", color) : Tint($"Glow {strength:0.0}", RobotCalm, color, strength);

        /// <summary>One plain color, for things that need no picture.</summary>
        public Material Plain(string color, float shine = 0.5f, float metal = 0)
        {
            System.IO.Directory.CreateDirectory(Folder + "/Mall");
            var material = Lit($"Mall/Plain {color.TrimStart('#')} {Mathf.RoundToInt(shine * 10)}{Mathf.RoundToInt(metal * 10)}", color, shine, metal);
            // Nothing real is perfectly smooth: metal has scratches, and paint and stone have grain. Only polished things stay smooth.
            if (shine < 0.8f) Grain(material, metal > 0.25f ? "Scuffed" : "Powder", metal > 0.25f ? 1.1f : 0.7f, metal > 0.25f ? 0.5f : 0.35f);
            return material;
        }
    }
}
