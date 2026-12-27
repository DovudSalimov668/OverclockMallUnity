using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall.Backrooms
{
    /// <summary>
    /// The levels from 10 on. Nobody wrote them down: noise mixes their shape, light and surfaces. The same number always
    /// gives the same look, but the maze itself is new every time.
    /// </summary>
    public static class RandomLevels
    {
        /// <summary>The deepest level that is ready.</summary>
        public const int Last = 20;

        static readonly Decor[] decors = { Decor.Crates, Decor.Machines, Decor.Office, Decor.Hotel, Decor.Servers, Decor.Shops, Decor.Pipes, Decor.Pools, Decor.None };
        static readonly string[] places = { "STORAGE", "ENGINE", "ARCHIVE", "GUEST HOUSE", "DATA VAULT", "MARKET", "PIPES", "BATHS", "HALLS" };
        static readonly string[] moods = { "SILENT", "SUNKEN", "FORGOTTEN", "HOLLOW", "FROZEN", "CROOKED", "SLEEPING", "BURIED", "LAST", "WRONG" };
        static readonly MonsterKind[] kinds = { MonsterKind.Shadow, MonsterKind.Hound, MonsterKind.Guest, MonsterKind.Statue, MonsterKind.Smiler };

        public static LevelLook Make(int number)
        {
            // Smooth noise: neighbours on this line are alike, but every property has its own line.
            float Noise(int line) => Mathf.Clamp01((Mathf.PerlinNoise(number * 0.73f + 0.31f, line * 7.7f + 0.17f) - 0.2f) / 0.6f);
            T Pick<T>(IReadOnlyList<T> all, int line) => all[Mathf.Min(all.Count - 1, (int)(Mathf.Repeat(Noise(line) * 5 + number * 0.618f, 1) * all.Count))];

            float hue = Mathf.Repeat(Noise(1) + number * 0.618f, 1), deep = Mathf.InverseLerp(10, 100, number);
            var lamp = Color.HSVToRGB(hue, 0.15f + 0.45f * Noise(2), 1);
            Color Tint(float turn, float strength) => Color.HSVToRGB(Mathf.Repeat(hue + turn, 1), strength, 1);
            int decor = (int)(Mathf.Repeat(Noise(3) * 5 + number * 0.618f, 1) * decors.Length);

            LevelSurfaces.Surface last = null;
            Material Surface(LevelSurfaces.Use use, int line, float turn, float bright)
            {
                var all = LevelSurfaces.For(use);
                var chosen = Pick(all, line);
                if (chosen == last) chosen = all[(all.IndexOf(chosen) + all.Count / 2) % all.Count]; // two areas should not look the same
                last = chosen;
                return LevelSurfaces.Make(chosen, Tint(turn, 0.1f + 0.2f * Noise(line + 1)), bright);
            }
            var walls = new[] { Surface(LevelSurfaces.Use.Wall, 20, 0, 0.55f), Surface(LevelSurfaces.Use.Wall, 24, 0.08f, 0.45f) };
            var floors = new[] { Surface(LevelSurfaces.Use.Floor, 30, 0, 0.42f), Surface(LevelSurfaces.Use.Floor, 34, 0.5f, 0.36f) };

            var roofs = LevelSurfaces.For(LevelSurfaces.Use.Ceiling); // they take turns, so all of them are used

            return new LevelLook
            {
                number = number.ToString(), title = $"THE {Pick(moods, 5)} {places[decor]}", warning = "NOBODY HAS MAPPED THIS LEVEL",
                width = 12 + (int)(4 * Noise(6)), depth = 12 + (int)(4 * Noise(7)), open = 0.25f + 0.35f * Noise(8), height = 2.7f + 1.7f * Noise(9),
                wall = walls[0], walls = walls, floor = floors[0], floors = floors, ceiling = LevelSurfaces.Make(roofs[(number * 5 + 4) % roofs.Count], Tint(0.04f, 0.1f + 0.2f * Noise(41)), 0.45f),
                lampColor = lamp, lampBrightness = 5 + 2 * Noise(10), ambient = lamp * 0.27f, fog = lamp * 0.09f, fogDensity = 0.028f + 0.02f * Noise(11),
                lampsOn = 0.9f - 0.35f * Noise(12) - 0.1f * deep, flicker = 0.1f + 0.3f * Noise(13),
                decor = decors[decor], monster = Pick(kinds, 14), monsters = 1 + (int)(1.5f * Noise(15) + 1.5f * deep), monsterSpeed = 5.3f + 0.8f * deep,
                fuses = 3 + (int)(2 * deep), humPitch = 0.6f + Noise(16)
            };
        }

        /// <summary>The materials were made for this level only.</summary>
        public static void Forget(LevelLook look)
        {
            if (look?.walls == null) return;
            foreach (var material in look.walls) Object.Destroy(material);
            foreach (var material in look.floors) Object.Destroy(material);
            Object.Destroy(look.ceiling);
            Resources.UnloadUnusedAssets(); // their photos too
        }
    }
}
