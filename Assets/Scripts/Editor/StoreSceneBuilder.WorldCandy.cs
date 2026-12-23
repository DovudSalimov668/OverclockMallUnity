using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Floor 6: everything is sweet, and the jelly throws you into the air.
    public static partial class StoreSceneBuilder
    {
        static readonly string[] sweets = { "#ff5fa2", "#ffd23f", "#6fe3c1", "#8f7bff", "#ff8a3d", "#5fc8ff" };
        static string Sweet => sweets[dice.Next(sweets.Length)];

        static void Candy(FloorTheme theme)
        {
            var cream = materials.Plain("#fff4e6", 0.4f);
            foreach (int side in new[] { -1, 1 })
            {
                float a = side * 17.5f, b = side * 34.9f;
                mesher.Add(materials.Plain("#a8f0cf", 0.25f), At(-66, 0.004f, Mathf.Min(a, b)), At(66, 0.02f, Mathf.Max(a, b)), only: s => s == Vector3.up);
                for (int i = 0; i < 34; i++) Lollipop(Roll(-64, 64), side * (i % 3 == 0 ? Roll(18, 19.5f) : Roll(29.5f, 34)), Roll(1.6f, 3.6f));
                for (float x = -60; x <= 60; x += 15) CandyCane(x, side * 17.8f, x % 2 == 0 ? 1 : -1);
                for (int i = 0; i < 60; i++) Gumdrop(Roll(-64, 64), side * Roll(18.2f, 34), Roll(0.2f, 0.6f));
                for (float x = -45; x <= 45; x += 30) CakeHouse(x, side * 26.5f, side, cream);
                for (float x = -60; x <= 60; x += 15)
                {
                    JellyPad(x + (x % 2 == 0 ? 0 : 1), side * 24);
                    if (Mathf.Abs(x) < 50) Donut(x, side * 22, Roll(2.5f, 3.3f));
                }
                ChocolateRiver(side * 32);
            }
            // Jelly in the hall too, where nothing hangs above it.
            foreach (var (x, z) in new[] { (-34f, 9f), (24f, 9f), (-34f, -9f), (24f, -9f), (0f, 12.8f), (0f, -12.8f) }) JellyPad(x, z);
            LootStands(theme, cream);
        }

        static void Lollipop(float x, float z, float height)
        {
            float size = Roll(0.45f, 0.85f);
            string one = Sweet, two = Sweet;
            var turn = Quaternion.Euler(90, Roll(-40, 40), 0);
            var middle = At(x, Mathf.Min(height, 4.4f - size), z);
            mesher.Pole(materials.Plain("#ffffff", 0.6f), At(x, 0, z), middle, 0.05f, -1, 7);
            // Rings inside each other look like a rolled lollipop.
            for (int i = 4; i >= 1; i--)
            {
                float r = size * i / 4;
                mesher.Turned(materials.Plain(i % 2 == 0 ? one : i == 1 ? two : "#ffffff", 0.85f), middle - turn * Vector3.up * (0.07f + (4 - i) * 0.012f), turn, 20, (0, 0), (r * 0.94f, 0), (r, 0.05f), (r, 0.09f + (4 - i) * 0.024f), (r * 0.94f, 0.14f + (4 - i) * 0.024f), (0, 0.14f + (4 - i) * 0.024f));
            }
            SolidPost(At(x, 0, z), 0.15f, height);
        }

        static void CandyCane(float x, float z, int side)
        {
            Material red = materials.Plain("#ff2f5a", 0.85f), white = materials.Plain("#ffffff", 0.85f);
            Vector3 last = At(x, 0, z);
            for (int i = 1; i <= 26; i++)
            {
                float t = i / 26f;
                float up = Mathf.Min(1, t / 0.65f) * 3.1f, bend = Mathf.Max(0, t - 0.65f) / 0.35f * Mathf.PI;
                var next = At(x + side * (0.65f - Mathf.Cos(bend) * 0.65f), up + Mathf.Sin(bend) * 0.65f, z);
                mesher.Pole(i % 2 == 0 ? red : white, last, next, 0.14f, -1, 9);
                last = next;
            }
            SolidPost(At(x, 0, z), 0.2f, 3);
        }

        static void Gumdrop(float x, float z, float size) =>
            mesher.Turned(materials.Plain(Sweet, 0.75f), At(x, 0, z), Quaternion.identity, 12, (size, 0), (size * 0.95f, size * 0.3f), (size * 0.7f, size * 0.95f), (size * 0.35f, size * 1.25f), (0, size * 1.32f));

        static void Donut(float x, float z, float high)
        {
            var turn = Quaternion.Euler(90 + Roll(-25, 25), Roll(0, 180), 0);
            mesher.Ring(materials.Plain("#d99a4e", 0.3f), At(x, high, z), turn, 0.55f, 0.26f);
            mesher.Ring(materials.Plain(Sweet, 0.85f), At(x, high, z) + turn * Vector3.up * 0.05f, turn, 0.55f, 0.245f, 1.05f);
            mesher.Pole(materials.Plain("#ffffff", 0.5f), At(x, high + 0.5f, z), At(x, 4.7f, z), 0.012f, -1, 4);
        }

        static void JellyPad(float x, float z)
        {
            string color = Sweet;
            mesher.Turned(materials.Shine(color, 1.1f), At(x, 0, z), Quaternion.identity, 24, (1.35f, 0), (1.38f, 0.08f), (1.25f, 0.17f), (1, 0.2f), (0, 0.22f));
            mesher.Ring(materials.Plain("#ffffff", 0.8f), At(x, 0.03f, z), Quaternion.identity, 1.42f, 0.06f);
            pads.Add(At(x, 0.1f, z));
        }

        // Layers of cake with a door, cream between them and a cherry on top.
        static void CakeHouse(float x, float z, int side, Material cream)
        {
            string[] layers = { "#8a4a2a", "#ffc2dc", "#8a4a2a" };
            for (int i = 0; i < 3; i++)
            {
                float r = 3.2f - i * 0.75f, y = i * 1.05f;
                mesher.Turned(materials.Plain(layers[i], 0.25f), At(x, y, z), Quaternion.identity, 28, (r, 0), (r, 0.9f));
                mesher.Turned(cream, At(x, y + 0.86f, z), Quaternion.identity, 28, (r + 0.02f, 0), (r + 0.12f, 0.08f), (r, 0.2f), (0, 0.2f));
                for (int k = 0; k < 18 - i * 4; k++)
                {
                    float angle = k * Mathf.PI * 2 / (18 - i * 4);
                    mesher.Ball(k % 2 == 0 ? cream : materials.Plain(Sweet, 0.8f), At(x + Mathf.Cos(angle) * r * 0.97f, y + 1.08f, z + Mathf.Sin(angle) * r * 0.97f), 0.17f, 1, 8);
                }
                SolidPost(At(x, y, z), r * 0.98f, 1.05f);
            }
            mesher.Ball(materials.Plain("#e0122f", 0.95f), At(x, 3.5f, z), 0.4f, 1, 16);
            mesher.Pole(materials.Plain("#3f8f3a", 0.4f), At(x, 3.8f, z), At(x + 0.25f, 4.4f, z), 0.03f, -1, 5);
            // The parts lie on the first layer: jump up there.
            for (int i = 0; i < 4; i++) Treasure(i % 2 == 0 ? "pc" : "arcade", x + Mathf.Cos(i * 1.57f) * 2.75f, 1.08f, z + Mathf.Sin(i * 1.57f) * 2.75f);
        }

        static void ChocolateRiver(float z)
        {
            mesher.Add(materials.Plain("#5a2c14", 0.95f), At(-66, 0.03f, z - 1.3f), At(66, 0.06f, z + 1.3f), only: s => s == Vector3.up);
            for (float x = -65; x < 66; x += 1.1f)
                foreach (int side in new[] { -1, 1 }) mesher.Ball(materials.Plain("#fff4e6", 0.5f), At(x, 0.05f, z + side * 1.4f), 0.42f, 0.5f, 8);
        }
    }
}
