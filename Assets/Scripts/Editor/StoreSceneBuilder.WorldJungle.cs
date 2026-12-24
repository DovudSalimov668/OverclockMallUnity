using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Floor 4: giant trees that hold up the ceiling, a river with bridges, and mushrooms that glow.
    public static partial class StoreSceneBuilder
    {
        static void Jungle(FloorTheme theme)
        {
            Material moss = materials.ForestGround, bark = materials.ForLevel("Jungle bark", "Wood", 1.2f, "#a07a4a", 0.2f);
            foreach (int side in new[] { -1, 1 })
            {
                // Moss instead of planks beside the hall.
                float near = side * 17.5f, far = side * 34.9f;
                mesher.Add(moss, At(-66, 0.004f, Mathf.Min(near, far)), At(66, 0.02f, Mathf.Max(near, far)), only: s => s == Vector3.up);
                for (float x = -59; x < 62; x += 13.5f)
                {
                    GiantTree(x + Roll(-2, 2), side * Roll(29.5f, 31), Roll(0.9f, 1.3f), bark);
                    if (x < 55) GiantTree(x + 6.7f + Roll(-1, 1), side * Roll(19.5f, 20.5f), Roll(0.55f, 0.8f), bark);
                }
                for (int i = 0; i < 26; i++) Mushroom(Roll(-64, 64), side * Roll(18, 33.5f), Roll(0.25f, 0.9f), i % 3 == 0 ? "#ff5ad0" : i % 3 == 1 ? "#4dffd0" : "#ffe14d");
                for (int i = 0; i < 44; i++) mesher.Ball(moss, At(Roll(-65, 65), -0.04f, side * (i % 2 == 0 ? Roll(18.8f, 21) : Roll(29, 33.5f))), Roll(0.8f, 1.8f), 0.18f, 16);
                for (int i = 0; i < 90; i++) Fern(Roll(-65, 65), side * Roll(18, 34), Roll(0.5f, 1.1f));
            }
            River(25);
            River(-25);
            // Vines hang from the edge of the ceiling above the hall.
            for (float x = -64; x < 65; x += 1.7f)
                foreach (int side in new[] { -1, 1 })
                {
                    float z = side * Roll(12.6f, 13.4f), low = Roll(3.0f, 4.1f);
                    mesher.Pole(materials.Plain(x % 2 > 1 ? "#4fae3f" : "#2f7f34", 0.3f), At(x, 4.7f, z), At(x + Roll(-0.2f, 0.2f), low, z), 0.03f, 0.015f, 5);
                    mesher.Ball(materials.Plain("#6fd04f", 0.3f), At(x, low, z), 0.09f, 1.6f, 6);
                }
            LootStands(theme, bark);
        }

        static void GiantTree(float x, float z, float radius, Material bark)
        {
            float turn = Roll(0, 360);
            mesher.Turned(bark, At(x, 0, z), Quaternion.Euler(0, turn, 0), 11, (radius * 2.1f, 0), (radius * 1.45f, 0.25f), (radius * 1.1f, 0.8f), (radius * 0.9f, 1.8f), (radius * 0.85f, 3), (radius * 1.2f, 4), (radius * 1.9f, 4.7f));
            for (int i = 0; i < 6; i++) // roots
            {
                float angle = (turn + i * 60) * Mathf.Deg2Rad;
                var way = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                mesher.Pole(bark, At(x, 0.7f, z) + way * radius * 0.8f, At(x, -0.1f, z) + way * radius * 3, radius * 0.35f, 0.08f, 7);
            }
            string[] greens = { "#2f8a35", "#48ad3e", "#6cc84a", "#257a40" };
            for (int i = 0; i < 9; i++) // the crown spreads under the ceiling
            {
                float angle = i * 0.698f, far = radius * Roll(1.5f, 3.4f);
                mesher.Ball(materials.Plain(greens[dice.Next(4)], 0.2f), At(x + Mathf.Cos(angle) * far, Roll(3.7f, 4.35f), z + Mathf.Sin(angle) * far), radius * Roll(1, 1.5f), 0.5f, 9);
            }
            SolidPost(At(x, 0, z), radius * 1.3f, 4.6f);
        }

        static void Mushroom(float x, float z, float height, string color)
        {
            if (Mathf.Abs(Mathf.Abs(z) - 25) < 3.4f) return; // the river
            float cap = height * 0.62f;
            mesher.Turned(materials.Plain("#efe6d0", 0.4f), At(x, 0, z), Quaternion.identity, 8, (height * 0.16f, 0), (height * 0.1f, height * 0.4f), (height * 0.13f, height * 0.9f));
            mesher.Turned(materials.Shine(color, 1.15f), At(x, height * 0.75f, z), Quaternion.identity, 12, (height * 0.1f, 0.02f), (cap, 0), (cap * 0.95f, cap * 0.25f), (cap * 0.65f, cap * 0.55f), (0, cap * 0.72f));
        }

        static void Fern(float x, float z, float size)
        {
            if (Mathf.Abs(Mathf.Abs(z) - 25) < 3.2f) return;
            var green = materials.Plain(dice.Next(2) == 0 ? "#4fb548" : "#2f8f3f", 0.25f);
            for (int i = 0; i < 6; i++)
            {
                var turn = Quaternion.Euler(0, i * 60 + x * 50, 0);
                mesher.Pole(green, At(x, 0, z), At(x, size * 0.75f, z) + turn * Vector3.forward * size * 0.6f, 0.05f * size, 0.01f, 4);
            }
        }

        // The water lies on the floor between two banks of stones. Bridges lead over it.
        static void River(float z)
        {
            mesher.Add(materials.ForMall("water", "#3fc8b0"), At(-66, 0.05f, z - 2.4f), At(66, 0.09f, z + 2.4f), only: s => s == Vector3.up);
            mesher.Add(materials.Plain("#145a50", 0.6f), At(-66, 0.02f, z - 2.4f), At(66, 0.04f, z + 2.4f), only: s => s == Vector3.up);
            for (float x = -65; x < 66; x += 0.8f)
                foreach (int side in new[] { -1, 1 })
                    mesher.Ball(materials.Plain(dice.Next(2) == 0 ? "#7f8a80" : "#9aa392", 0.3f), At(x + Roll(-0.2f, 0.2f), 0.05f, z + side * (2.5f + Roll(-0.15f, 0.2f))), Roll(0.28f, 0.5f), 0.5f, 7);
            for (float x = -50; x <= 50; x += 25) Bridge(x, z);
        }

        static void Bridge(float x, float z)
        {
            const int boards = 16;
            for (int i = 0; i < boards; i++)
            {
                float t = (i + 0.5f) / boards * 2 - 1; // from one bank to the other
                float high = 0.42f * (1 - t * t) + 0.03f;
                mesher.Add(materials.Wood, At(x, high, z + t * 3.4f), new Vector3(2.2f, 0.07f, 0.38f), Quaternion.Euler(-t * -14 * -1, 0, 0));
                Solid(At(x - 1.1f, 0, z + t * 3.4f - 0.215f), At(x + 1.1f, high + 0.035f, z + t * 3.4f + 0.215f));
                if (i % 3 != 0) continue;
                foreach (int side in new[] { -1, 1 }) mesher.Pole(materials.WoodDark, At(x + side * 1.05f, high, z + t * 3.4f), At(x + side * 1.05f, high + 0.95f, z + t * 3.4f), 0.05f, -1, 7);
            }
            foreach (int side in new[] { -1, 1 })
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 6f / 16 - 0.94f, b = Mathf.Min((i + 1) * 6f / 16 - 0.94f, 0.94f);
                    if (a >= b) break;
                    mesher.Pole(materials.WoodLight, At(x + side * 1.05f, 0.42f * (1 - a * a) + 0.95f, z + a * 3.4f), At(x + side * 1.05f, 0.42f * (1 - b * b) + 0.95f, z + b * 3.4f), 0.045f, -1, 7);
                }
        }
    }
}
