using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Floor 7: frozen lakes, igloos, snowmen and crystals that shine from the inside.
    public static partial class StoreSceneBuilder
    {
        static void Ice(FloorTheme theme)
        {
            Material snow = materials.Plain("#f4fbff", 0.25f), ice = materials.Plain("#9fdcf5", 0.97f, 0.1f);
            foreach (int side in new[] { -1, 1 })
            {
                float a = side * 17.5f, b = side * 34.9f;
                mesher.Add(snow, At(-66, 0.004f, Mathf.Min(a, b)), At(66, 0.02f, Mathf.Max(a, b)), only: s => s == Vector3.up);
                // A lake in the snow, round at both ends.
                foreach (float x in new[] { -33f, 33f }) mesher.Turned(ice, At(x, 0, side * 25), Quaternion.identity, 40, (6.6f, 0.02f), (6.6f, 0.035f), (0, 0.035f));
                for (float x = -58; x <= 60; x += 23.2f) Igloo(x, side * 28.5f, side, snow);
                for (int i = 0; i < 9; i++) Snowman(-52 + i * 13 + Roll(-2, 2), side * Roll(19, 21), snow);
                for (int i = 0; i < 26; i++) Crystals(theme, Roll(-64, 64), side * Roll(31.5f, 34), Roll(0.8f, 2.4f));
                for (int i = 0; i < 34; i++) mesher.Ball(snow, At(Roll(-65, 65), -0.05f, side * Roll(18.5f, 34)), Roll(0.5f, 1.4f), 0.35f, 10);
                for (int i = 0; i < 18; i++) FirTree(Roll(-64, 64), side * Roll(30.5f, 33.5f), Roll(2.2f, 3.9f), snow);
                // Icicles along the edge of the hall.
                for (float x = -65; x < 66; x += 0.55f)
                {
                    float length = Roll(0.2f, 0.95f);
                    mesher.Turned(materials.Plain("#d6f4ff", 0.95f), At(x, 4.7f, side * (13.4f + Roll(-0.1f, 0.1f))), Quaternion.Euler(180, 0, 0), 6, (0.09f, 0), (0.05f, length * 0.5f), (0, length));
                }
            }
            LootStands(theme, ice);
        }

        static void Igloo(float x, float z, int side, Material snow)
        {
            const float r = 2.9f;
            var block = materials.Plain("#dff3fc", 0.45f);
            // Rows of blocks; the door looks toward the hall.
            for (int row = 0; row < 7; row++)
            {
                float a = row * Mathf.PI / 2 / 7, b = (row + 1) * Mathf.PI / 2 / 7;
                int count = Mathf.Max(5, 18 - row * 2);
                for (int i = 0; i < count; i++)
                {
                    float turn = (i + row * 0.5f) * 360f / count;
                    var way = Quaternion.Euler(0, turn, 0) * Vector3.forward;
                    if (row < 4 && Vector3.Angle(way, Vector3.back * side) < 24) continue;
                    float middle = (a + b) / 2;
                    var place = At(x, Mathf.Sin(middle) * r, z) + way * Mathf.Cos(middle) * r;
                    float wide = Mathf.PI * 2 * Mathf.Cos(middle) * r / count;
                    mesher.Add((i + row) % 3 == 0 ? snow : block, place, new(wide * 0.97f, r * (b - a) * 1.02f, 0.35f), Quaternion.Euler(0, turn, 0) * Quaternion.Euler(-middle * Mathf.Rad2Deg, 0, 0));
                }
            }
            mesher.Ball(materials.Shine("#ffd9a0", 1.3f), At(x, 2.3f, z), 0.16f, 1, 10);
            // Solid all around, except the door.
            for (int i = 0; i < 14; i++)
            {
                var way = Quaternion.Euler(0, i * 360f / 14, 0) * Vector3.forward;
                if (Vector3.Angle(way, Vector3.back * side) < 26) continue;
                SolidPost(At(x, 0, z) + way * r * 0.97f, 0.6f, 1.7f);
            }
            for (int i = 0; i < 3; i++) Treasure(i == 0 ? "solar" : i == 1 ? "drones" : "audio", x + (i - 1) * 0.8f, 0.05f, z + side * 1.1f);
        }

        static void Snowman(float x, float z, Material snow)
        {
            float size = Roll(0.8f, 1.2f);
            Material coal = materials.Plain("#15161c", 0.4f);
            var turn = Quaternion.Euler(0, Roll(0, 360), 0);
            Vector3 foot = At(x, 0, z), ahead = turn * Vector3.forward;
            mesher.Ball(snow, foot + Vector3.up * 0.42f * size, 0.52f * size);
            mesher.Ball(snow, foot + Vector3.up * 1.12f * size, 0.37f * size);
            mesher.Ball(snow, foot + Vector3.up * 1.64f * size, 0.26f * size);
            Vector3 head = foot + Vector3.up * 1.66f * size;
            mesher.Pole(materials.Plain("#ff7a1f", 0.4f), head + ahead * 0.2f * size, head + ahead * 0.55f * size, 0.06f * size, 0.005f, 7);
            foreach (int s in new[] { -1, 1 })
            {
                mesher.Ball(coal, head + (ahead * 0.22f + turn * Vector3.right * s * 0.09f + Vector3.up * 0.08f) * size, 0.035f * size, 1, 6);
                Vector3 shoulder = foot + (Vector3.up * 1.2f + turn * Vector3.right * s * 0.33f) * size;
                mesher.Pole(materials.WoodDark, shoulder, shoulder + (turn * Vector3.right * s * 0.55f + Vector3.up * 0.3f) * size, 0.03f, 0.012f, 5);
            }
            for (int i = 0; i < 3; i++) mesher.Ball(coal, foot + (Vector3.up * (0.95f + i * 0.15f) + ahead * 0.36f) * size, 0.03f * size, 1, 6);
            mesher.Ring(materials.Plain(Sweet, 0.2f), foot + Vector3.up * 1.42f * size, Quaternion.identity, 0.24f * size, 0.06f * size, 1, 14);
            mesher.Turned(coal, foot + Vector3.up * 1.84f * size, Quaternion.identity, 14, (0.3f * size, 0), (0.3f * size, 0.03f), (0.19f * size, 0.03f), (0.19f * size, 0.32f * size), (0, 0.32f * size));
            SolidPost(foot, 0.5f * size, 1.8f * size);
        }

        static void Crystals(FloorTheme theme, float x, float z, float height)
        {
            var body = dice.Next(2) == 0 ? materials.Shine("#6fd4ff", 0.9f) : materials.Plain("#c8f1ff", 0.98f, 0.2f);
            for (int i = 0; i < 5; i++)
            {
                var lean = Quaternion.Euler(Roll(-28, 28), Roll(0, 360), Roll(-28, 28));
                float high = height * (i == 0 ? 1 : Roll(0.35f, 0.75f)), r = high * 0.13f;
                mesher.Turned(body, At(x + (i == 0 ? 0 : Roll(-0.4f, 0.4f)), -0.05f, z + (i == 0 ? 0 : Roll(-0.4f, 0.4f))), i == 0 ? Quaternion.identity : lean, 6, (r * 0.8f, 0), (r, high * 0.7f), (0, high));
            }
            SolidPost(At(x, 0, z), 0.4f, height);
        }

        static void FirTree(float x, float z, float height, Material snow)
        {
            mesher.Pole(materials.WoodDark, At(x, 0, z), At(x, height * 0.3f, z), 0.12f, -1, 7);
            for (int i = 0; i < 4; i++)
            {
                float y = height * (0.16f + i * 0.2f), r = height * 0.3f * (1 - i * 0.2f), h = height * 0.36f;
                mesher.Turned(materials.Plain("#2f7a68", 0.2f), At(x, y, z), Quaternion.identity, 10, (0, h * 0.12f), (r, 0), (0, h));
                mesher.Turned(snow, At(x, y + h * 0.42f, z), Quaternion.identity, 10, (r * 0.66f, 0), (0, h * 0.64f));
            }
            SolidPost(At(x, 0, z), 0.3f, height);
        }
    }
}
