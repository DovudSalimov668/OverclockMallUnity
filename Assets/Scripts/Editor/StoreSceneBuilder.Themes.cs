using System.Linq;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Paints every floor in the colors of its theme.
    public static partial class StoreSceneBuilder
    {
        const int TowerFloors = 10;
        static FloorTheme[] themes;

        static FloorTheme ThemeAt(float y) => FloorTheme.Of(themes, plan.FloorOf(y));

        // Lamps, signs and shelves get their colors from the theme. Everything else is painted while it is drawn.
        static void PaintPlan()
        {
            foreach (var box in plan.Boxes)
            {
                // The lamps hang under the slab of the next floor.
                var theme = ThemeAt(box.material == "light" ? box.min.y - 1 : box.min.y);
                if (box.material == "light") box.color = theme.lamp;
                else if (box.material == "shelf" && box.kind is "shelf" or "decor") box.color = Darker(Mathf.RoundToInt(box.Center.x / 9) % 2 == 0 ? theme.shopColor : theme.shopColor2);
            }
            for (int i = 0; i < plan.signs.Count; i++) plan.signs[i].color = i % 2 == 0 ? ThemeAt(plan.signs[i].y).neon : ThemeAt(plan.signs[i].y).neon2;
            foreach (var sign in plan.wayfinding)
            {
                if (!sign.text.StartsWith("▲ ")) continue;
                int goal = sign.text.Contains("GROUND") ? 0 : int.Parse(sign.text.Split(' ').Last());
                var theme = FloorTheme.Of(themes, goal);
                (sign.text, sign.color) = ($"▲ {(goal == 0 ? "G" : goal)}  {theme.name}", theme.neon);
            }
        }

        static string Darker(string color) => "#" + ColorUtility.ToHtmlStringRGB(PartCatalog.ParseColor(color) * 0.55f);

        static Material Painted(MallPlan.Box box)
        {
            var theme = ThemeAt(box.min.y);
            if (theme.floor == -2 && box.kind is "slab" or "wall") return box.kind == "slab" ? yellow.floor : yellow.wall;
            return (box.kind, box.material) switch
            {
                ("slab", _) => materials.ThemeFloor(theme),
                ("wall" or "pillar" or "stairs", _) => materials.ThemeWall(theme),
                ("storefront", "dark") => materials.Plain(Darker(theme.wallColor), 0.6f),
                ("storefront", "metal") => materials.Plain(theme.neon2, 0.75f, 0.6f),
                ("shaft" or "escalator", "dark" or "metal") => materials.Plain("#1b1f2b", 0.75f, 0.6f),
                ("planter", "concrete") => materials.ThemeWall(theme),
                _ => null
            };
        }

        // The hall of every floor: painted walls, and lines of light on the floor and around the atrium.
        static void DressHalls()
        {
            float half = plan.width / 2, deep = plan.depth / 2;
            for (int floor = 0; floor < plan.floors; floor++)
            {
                var theme = FloorTheme.Of(themes, floor);
                bool isRoof = floor == plan.floors - 1;
                float y = floor * plan.floorHeight;
                LineWalls(materials.ThemeWall(theme), new() { minX = -half, maxX = half, minZ = -deep, maxZ = deep }, 0.012f, y, isRoof ? y + 1.15f : y + plan.floorHeight - 0.3f, true, true);

                Material glow = materials.Shine(theme.neon), glow2 = materials.Shine(theme.neon2);
                foreach (int side in new[] { -1, 1 })
                {
                    float z = side * 13.6f;
                    mesher.Add(glow, new(-half, y + 0.004f, z - 0.05f), new(half, y + 0.009f, z + 0.05f), only: s => s == Vector3.up);
                    mesher.Add(glow2, new(-half, y + 0.004f, z - side * 0.3f - 0.02f), new(half, y + 0.009f, z - side * 0.3f + 0.02f), only: s => s == Vector3.up);
                }
                if (floor == 0) continue;
                // The edge of the slab around the atrium shines, so you see a tower of colors when you look up.
                var hole = plan.atrium;
                foreach (float at in new[] { -0.08f, -0.26f })
                {
                    var line = at > -0.1f ? glow : glow2;
                    float low = y + at - 0.04f, high = y + at + 0.04f;
                    mesher.Add(line, new(hole.minX, low, hole.minZ), new(hole.maxX, high, hole.minZ + 0.03f));
                    mesher.Add(line, new(hole.minX, low, hole.maxZ - 0.03f), new(hole.maxX, high, hole.maxZ));
                    mesher.Add(line, new(hole.minX, low, hole.minZ), new(hole.minX + 0.03f, high, hole.maxZ));
                    mesher.Add(line, new(hole.maxX - 0.03f, low, hole.minZ), new(hole.maxX, high, hole.maxZ));
                }
            }
        }
    }
}
