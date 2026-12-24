using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Every kind of shop has furniture and goods that fit to what it sells.
    public static partial class StoreSceneBuilder
    {
        static KitModel ToolShelf(string low, string middle, string high, string top) =>
            Filled("steel_frame_shelves_01", 2.14f, (0.14f, low), (0.64f, middle), (1.14f, high), (1.66f, top));

        static KitModel MetalRack(string low, string middle, string top) => Filled("worn_metal_rack", 1.9f, (0.44f, low), (0.92f, middle), (1.42f, top));

        static KitModel WoodShelf(string low, string middle, string top) => Filled("wooden_display_shelves_01", 1.56f, (0.42f, low), (0.78f, middle), (1.16f, top));

        static KitModel WallOfDrawers(string middle, string top) => Filled("steel_frame_shelves_03", 2.31f, (1.32f, middle), (1.76f, top));

        static KitModel OfficeDesk(string goods) => Filled("metal_office_desk", 0.79f, (0.785f, goods));

        /// <summary>What stands along the side walls of a shop, or null when only the simple models fit.</summary>
        static KitModel RealForShop(string zone, int number) => zone switch
        {
            "repair" => (number % 5) switch
            {
                0 => WallOfDrawers("Drill_01,metal_tool_chest,ammo_box,Drill_01", "cardboard_box_01,plastic_crate_02,cardboard_box_01"),
                1 => Filled("tool_cart", 0.96f, (0.9f, "bench_vice_01,Drill_01,ammo_box")),
                2 => OfficeDesk("bench_vice_01,drill_press_01,Drill_01"),
                3 => MetalRack("propane_tank,ammo_box", "plastic_crate_02,Drill_01", "medical_box,ammo_box"),
                _ => Filled("industrial_storage_cart", 1.38f, (0.2f, "cardboard_box_01,plastic_crate_02"), (0.78f, "metal_tool_chest,ammo_box"))
            },
            "solar" => (number % 5) switch
            {
                0 => Real("portable_generator", 0.7f),
                1 => MetalRack("propane_tank,propane_tank", "ammo_box,ammo_box,ammo_box", "plastic_crate_02"),
                2 => Real("utility_box_02", 1.12f),
                3 => Filled("industrial_storage_cart", 1.38f, (0.2f, "propane_tank,propane_tank"), (0.78f, "cardboard_box_01,cardboard_box_01")),
                _ => ToolShelf("propane_tank,propane_tank", "cardboard_box_01,ammo_box", "plastic_crate_02,ammo_box", "cardboard_box_01")
            },
            "drones" => (number % 4) switch
            {
                0 => ToolShelf("plastic_crate_02,plastic_crate_02", "cardboard_box_01,gaming_console", "cardboard_box_01,cardboard_box_01", "plastic_crate_02"),
                1 => WoodShelf("gaming_console,gaming_console", "Megaphone_01,rubber_duck_toy", "gaming_console,horse_statue_01"),
                2 => Real("hand_truck", 1.4f),
                _ => MetalRack("cardboard_box_01,cardboard_box_01", "plastic_crate_02", "cardboard_box_01")
            },
            "audio" => (number % 5) switch
            {
                0 => WoodShelf("boombox,boombox", "Megaphone_01,horse_statue_01", "boombox,marble_bust_01"),
                1 => Real("sofa_03", 1.12f),
                2 => WoodShelf("boombox,Megaphone_01", "boombox,katana_stand_01", "potted_plant_04,boombox"),
                3 => Real("mid_century_lounge_chair", 1.17f),
                _ => Real("planter_box_01", 0.42f)
            },
            "appliances" => (number % 5) switch
            {
                0 => Real("electric_stove", 0.86f),
                1 => MetalRack("vintage_microwave", "vintage_microwave", "television_02,television_02"),
                2 => Real("electric_stove", 0.86f),
                3 => ToolShelf("vintage_microwave", "Television_01", "television_02,television_02", "vintage_microwave"),
                _ => null // a freezer
            },
            "mobile" => (number % 3) switch
            {
                0 => WoodShelf("classic_laptop,gaming_console", "gaming_console,classic_laptop", "classic_laptop,classic_laptop"),
                1 => OfficeDesk("classic_laptop,gaming_console,classic_laptop"),
                _ => null // a machine with toys
            },
            "supermarket" => (number % 5) switch
            {
                2 => MetalRack("plastic_crate_02", "long_life_food", "cardboard_box_01,cardboard_box_01"),
                4 => WoodShelf("long_life_food", "long_life_food", "long_life_food"),
                1 => MetalRack("long_life_food", "long_life_food", "long_life_food"),
                3 => ToolShelf("cardboard_box_01,plastic_crate_02", "long_life_food,long_life_food", "long_life_food", "cardboard_box_01,cardboard_box_01"),
                _ => null // a freezer
            },
            _ => null
        };

        // Corners to sit down in the halls: a coffee cart with small tables, or a sofa with armchairs. Everything looks to the middle of the hall.
        static void FurnishCorners(int floor, float y, int side)
        {
            float turn = side > 0 ? 180 : 0;
            float cart = side * (floor % 2 == 0 ? 1 : -1) * 26;
            if (Prop(Real("CoffeeCart_01", 1.72f), new(cart, y, side * 12.9f), turn))
                foreach (float x in new[] { -2.6f, 2.6f })
                {
                    if (!Prop(Real("coffee_table_round_01", 0.49f), new(cart + x, y, side * 12.6f), 0)) continue;
                    Prop(Real("croissant", 0.06f), new(cart + x - 0.2f, y + 0.49f, side * 12.5f), 30, false, true);
                    Prop(Real("strawberry_chocolate_cake", 0.08f), new(cart + x + 0.2f, y + 0.49f, side * 12.7f), 0, false, true);
                    foreach (float seat in new[] { -1, 1 }) Prop(Real("bar_chair_round_01", 0.75f), new(cart + x + seat * 0.95f, y, side * 12.6f), seat * 90);
                }
            foreach (float x in new[] { -46f, 46f })
            {
                Prop(Real("mid_century_lounge_chair", 1.17f), new(x - 1.4f, y, side * 12.6f), turn);
                Prop(Real("coffee_table_round_01", 0.49f), new(x, y, side * 12.6f), 0);
                Prop(Real("mid_century_lounge_chair", 1.17f), new(x + 1.4f, y, side * 12.6f), turn);
            }
        }

        // One of a kind: things to find when you look around.
        static void HideCuriosities()
        {
            float Floor(int number) => number * plan.floorHeight + Skin;
            // Old stone at both ends of the halls on the ground floor, marble heads on the desks upstairs
            foreach (int side in new[] { -1, 1 })
                foreach (float x in new[] { -66f, 66f })
                    Prop(Real("gothic_statue", 1.74f), new(x, Floor(0), side * 9), x > 0 ? -90 : 90);

            // Floor 4 is the jungle, floor 9 the roof with the pools
            foreach (var (x, z) in new[] { (-52f, -20f), (-20f, 21.5f), (17f, -21f), (44f, 20.5f) })
                Prop(Real("garden_gnome", 0.6f), new(x, Floor(4), z), z > 0 ? 180 : 0, false);
            Prop(Real("treasure_chest", 0.62f), new(-6, Floor(4), 31.5f), 180);
            Prop(Real("treasure_chest", 0.62f), new(60, Floor(9), -29), -90);
            foreach (int side in new[] { -1, 1 })
                foreach (var (x, z, turn) in new[] { (-40f, 24.6f, 40f), (-33f, 27.2f, 200f), (22.5f, 25f, 110f), (31f, 27f, -60f) })
                    Prop(Real("rubber_duck_toy", 0.5f), new(x, Floor(9) + 0.16f, side * z), turn, false, true); // they swim, so a part is under water
        }
    }
}
