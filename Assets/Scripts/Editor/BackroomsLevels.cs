using OverclockMall.Backrooms;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    /// <summary>The ten levels. Change the numbers here, then choose Overclock Mall > Rebuild Backrooms Scene.</summary>
    public static class BackroomsLevels
    {
        static Color C(string color) => PartCatalog.ParseColor(color);

        public static LevelLook[] All(StoreMaterials m)
        {
            var concrete = m.ForLevel("Concrete", "Wall", 3, "#7d8084");
            var concreteFloor = m.ForLevel("Concrete floor", "damaged_concrete_floor", 3, "#d6dae0");
            var crackedFloor = m.ForLevel("Cracked floor", "cracked_concrete", 3, "#8d9098");
            var tiles = m.ForLevel("Pool tiles", "TilesWhite", 1.6f, "#e9fbfa");
            var poolFloor = m.ForLevel("Pool floor", "TilesBlue", 1.6f, "#d8f4f4");
            var oldCeiling = m.ForLevel("Old ceiling", "Ceiling", 3.6f, "#cfc79a");
            return new[]
            {
                new LevelLook { number = "0", title = "THE YELLOW ROOMS", warning = "FIND 3 FUSES.  THEN FIND THE EXIT",
                    width = 13, depth = 13, open = 0.42f, height = 2.9f,
                    wall = m.ForLevel("Yellow wall", "decrepit_wallpaper", 2.9f, "#e6cd62"), floor = m.ForLevel("Yellow carpet", "Carpet", 1.2f, "#a39a55"), ceiling = oldCeiling,
                    lampColor = C("#fff0b0"), lampBrightness = 5, ambient = C("#4d451f"), fog = C("#5c5226"), fogDensity = 0.028f, lampsOn = 0.92f, flicker = 0.1f,
                    decor = Decor.None, monster = MonsterKind.Shadow, monsterSpeed = 5.1f, fuses = 3 },
                new LevelLook { number = "1", title = "THE WAREHOUSE", warning = "IT HEARS YOU WHEN YOU RUN",
                    width = 14, depth = 14, open = 0.5f, height = 4.2f, wall = concrete, floor = concreteFloor, ceiling = concrete,
                    lampColor = C("#dfeaff"), lampBrightness = 7, ambient = C("#2b313a"), fog = C("#16191e"), fogDensity = 0.035f, lampsOn = 0.65f, flicker = 0.25f,
                    decor = Decor.Crates, monster = MonsterKind.Guest, monsterSpeed = 5.4f, fuses = 3, humPitch = 0.8f },
                new LevelLook { number = "2", title = "THE BOILER TUNNELS", warning = "IT IS FASTER THAN YOU.  BREAK ITS LINE OF SIGHT",
                    width = 15, depth = 15, open = 0.2f, height = 2.5f, wall = m.ForLevel("Rusty wall", "Metal", 1.6f, "#8a4a2c", 0.4f), floor = m.ForLevel("Tunnel floor", "metal_grate_rusty", 1.4f, "#b8a498"), ceiling = concrete,
                    lampColor = C("#ff8a3c"), lampBrightness = 5, ambient = C("#401e12"), fog = C("#2e130a"), fogDensity = 0.055f, lampsOn = 0.6f, flicker = 0.3f,
                    decor = Decor.Pipes, monster = MonsterKind.Hound, monsterSpeed = 6.1f, fuses = 3, humPitch = 0.6f },
                new LevelLook { number = "3", title = "THE POWER STATION", warning = "THE LAMPS ARE NOT YOUR FRIENDS",
                    width = 14, depth = 14, open = 0.35f, height = 3.4f, wall = m.ForLevel("Station wall", "Powder", 0.8f, "#3b4652"), floor = m.ForLevel("Station floor", "anti_skid_tiles", 2.4f, "#8fa3b4"), ceiling = concrete,
                    lampColor = C("#8fd8ff"), lampBrightness = 6, ambient = C("#1f2d3a"), fog = C("#0c151c"), fogDensity = 0.042f, lampsOn = 0.55f, flicker = 0.6f,
                    decor = Decor.Machines, monster = MonsterKind.Shadow, monsters = 2, monsterSpeed = 5.3f, fuses = 4, humPitch = 1.4f },
                new LevelLook { number = "4", title = "THE EMPTY OFFICE", warning = "DO NOT BLINK.  DO NOT LOOK AWAY",
                    width = 14, depth = 13, open = 0.55f, height = 2.9f, wall = m.ForLevel("Office wall", "Wall", 3, "#a9b0a8"), floor = m.ForLevel("Office carpet", "dirty_carpet", 1.6f, "#b9cbe0"), ceiling = m.ForLevel("Office ceiling", "Ceiling", 3.6f, "#b9bfc0"),
                    lampColor = C("#e9f5e4"), lampBrightness = 5, ambient = C("#384042"), fog = C("#1d2324"), fogDensity = 0.034f, lampsOn = 0.6f, flicker = 0.25f,
                    decor = Decor.Office, monster = MonsterKind.Statue, monsters = 3, monsterSpeed = 8, fuses = 4 },
                new LevelLook { number = "5", title = "THE ENDLESS HOTEL", warning = "ALL ROOMS ARE TAKEN",
                    width = 15, depth = 14, open = 0.22f, height = 3.1f, wall = m.ForLevel("Hotel wall", "quatrefoil_jacquard_fabric", 1, "#c8a0a0"), floor = m.ForLevel("Hotel carpet", "Carpet", 1.2f, "#4e161e"), ceiling = m.ForLevel("Hotel ceiling", "WoodDark", 1.2f, "#8a6a52", 0.3f),
                    lampColor = C("#ffbe78"), lampBrightness = 4, ambient = C("#361a18"), fog = C("#1d0b0c"), fogDensity = 0.045f, lampsOn = 0.6f, flicker = 0.2f,
                    decor = Decor.Hotel, monster = MonsterKind.Guest, monsters = 2, monsterSpeed = 5.6f, fuses = 4, humPitch = 0.7f },
                new LevelLook { number = "6", title = "NO LIGHT", warning = "IT SMILES WHEN IT SEES YOUR LIGHT",
                    width = 13, depth = 13, open = 0.4f, height = 3, wall = concrete, floor = crackedFloor, ceiling = concrete,
                    lampColor = C("#9db2ff"), lampBrightness = 3, ambient = C("#050608"), fog = C("#010102"), fogDensity = 0.07f, lampsOn = 0.03f, flicker = 1,
                    decor = Decor.Crates, monster = MonsterKind.Smiler, monsters = 2, monsterSpeed = 5.2f, fuses = 4, humPitch = 0.5f },
                new LevelLook { number = "7", title = "THE POOLS", warning = "THE WATER IS WARM.  STAY OUT OF IT",
                    width = 13, depth = 13, open = 0.6f, height = 4.4f, wall = tiles, floor = poolFloor, ceiling = tiles,
                    lampColor = C("#d8fffb"), lampBrightness = 8, ambient = C("#4a6664"), fog = C("#7fb3ae"), fogDensity = 0.026f, lampsOn = 0.9f, flicker = 0.05f,
                    decor = Decor.Pools, monster = MonsterKind.Statue, monsters = 2, monsterSpeed = 8.5f, fuses = 4, humPitch = 1.2f },
                new LevelLook { number = "8", title = "THE SERVER GRAVE", warning = "YOUR FILES ARE STILL HERE.  SO IS IT",
                    width = 15, depth = 15, open = 0.38f, height = 3.2f, wall = m.ForLevel("Server wall", "Carbon", 0.6f, "#4a5260", 0.4f), floor = m.ForLevel("Server floor", "rubber_tiles", 2.4f, "#c8d8d0"), ceiling = m.ForLevel("Server ceiling", "Powder", 0.8f, "#2a3038"),
                    lampColor = C("#58ff9a"), lampBrightness = 5, ambient = C("#122c1e"), fog = C("#04100a"), fogDensity = 0.045f, lampsOn = 0.5f, flicker = 0.4f,
                    decor = Decor.Servers, monster = MonsterKind.Hound, monsters = 2, monsterSpeed = 6.2f, fuses = 5, humPitch = 1.7f },
                new LevelLook { number = "!", title = "RUN", warning = "DO NOT LOOK BACK",
                    width = 5, depth = 34, open = 0.62f, height = 3, wall = m.ForLevel("Red wall", "Wall", 3, "#8c3a36"), floor = m.ForLevel("Red floor", "worn_tile_floor", 2.4f, "#d0a8a4"), ceiling = concrete,
                    lampColor = C("#ff2a20"), lampBrightness = 8, ambient = C("#2a0606"), fog = C("#260404"), fogDensity = 0.03f, lampsOn = 0.95f, flicker = 0.55f,
                    decor = Decor.Shops, monster = MonsterKind.Shadow, monsterSpeed = 5.9f, fuses = 0, humPitch = 2, isChase = true }
            };
        }
    }
}
