using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Floor 8: a ceiling full of stars, planets you can walk around, a rocket and a moon with craters.
    public static partial class StoreSceneBuilder
    {
        static void Space(FloorTheme theme)
        {
            Material moon = materials.ForLevel("Moon dust", "ConcreteOld", 4, "#b9bcc8", 0.1f), hull = materials.Plain("#e6e9f2", 0.75f, 0.3f);
            // Stars on the ceiling and on the walls: tiny lights.
            string[] shine = { "#ffffff", "#bcd0ff", "#ffe6b8", "#ff9ad8" };
            for (int i = 0; i < 1500; i++)
            {
                bool isUp = i % 4 != 0;
                float size = Roll(0.02f, 0.07f);
                float x = Roll(-69, 69), z = isUp ? Roll(-34.5f, 34.5f) : (dice.Next(2) * 2 - 1) * 34.93f;
                if (isUp && x > -30 && x < 18 && Mathf.Abs(z) < 8) continue; // the atrium has no ceiling
                mesher.Add(materials.Shine(shine[dice.Next(4)], 1.8f), At(x, isUp ? 4.68f : Roll(0.3f, 4.5f), z), new(size, isUp ? 0.01f : size, isUp ? size : 0.01f), Quaternion.identity, only: s => isUp ? s.y < 0 : s.z != 0);
            }
            foreach (int side in new[] { -1, 1 })
            {
                float a = side * 17.5f, b = side * 34.9f;
                mesher.Add(moon, At(-66, 0.004f, Mathf.Min(a, b)), At(66, 0.03f, Mathf.Max(a, b)), only: s => s == Vector3.up);
                for (int i = 0; i < 22; i++) Crater(moon, Roll(-63, 63), side * Roll(19.5f, 32), Roll(0.7f, 2.3f));
                for (int i = 0; i < 26; i++) Rock(moon, Roll(-64, 64), side * Roll(18.5f, 34), Roll(0.2f, 0.7f));
                foreach (float x in new[] { -52f, 14f }) Dome(theme, hull, x + side * 3, side * 27);
            }
            Rocket(hull, -20, 26);
            Rocket(hull, 44, -26);
            Rover(hull, 28, 24);
            Rover(hull, -34, -24);

            // Planets: color, size, x, z, and maybe a ring.
            Planet("#e8843c", "#c4572a", 1.5f, -36, 20, null);
            Planet("#4f8dff", "#3fbf6a", 1.3f, 8, 21.5f, null);
            Planet("#e8c98a", "#b98f52", 1.35f, 34, 28, "#f2dfb4");
            Planet("#8a5cff", "#ff6ad0", 1.4f, -10, -23, "#7af0ff");
            Planet("#58e0c8", "#2a8fa8", 1.2f, 24, -20.5f, null);
            Planet("#ff5a4a", "#7a1f1a", 1.6f, -58, -21, null);
            LootStands(theme, hull);
        }

        static void Crater(Material moon, float x, float z, float size) =>
            mesher.Turned(moon, At(x, 0, z), Quaternion.identity, 20, (size * 1.25f, 0.02f), (size, 0.16f * size), (size * 0.86f, 0.17f * size), (size * 0.6f, 0.04f), (0, 0.035f));

        static void Rock(Material moon, float x, float z, float size) => mesher.Ball(moon, At(x, size * 0.2f, z), size, Roll(0.5f, 0.9f), 6);

        // A greenhouse on the moon. Inside, parts float over a table.
        static void Dome(FloorTheme theme, Material hull, float x, float z)
        {
            const float r = 3.6f;
            var glass = materials.Glass;
            var profile = new (float, float)[8];
            for (int i = 0; i < 8; i++) profile[i] = (Mathf.Cos(i * Mathf.PI / 14) * r, 0.5f + Mathf.Sin(i * Mathf.PI / 14) * r);
            mesher.Turned(glass, At(x, 0, z), Quaternion.identity, 24, profile);
            mesher.Ring(hull, At(x, 0.5f, z), Quaternion.identity, r, 0.12f, 1, 32);
            for (int i = 0; i < 6; i++)
                for (int k = 0; k < 7; k++)
                {
                    var way = Quaternion.Euler(0, i * 60, 0) * Vector3.forward;
                    mesher.Pole(hull, At(x, profile[k].Item2, z) + way * profile[k].Item1, At(x, profile[k + 1].Item2, z) + way * profile[k + 1].Item1, 0.05f, -1, 6);
                }
            float front = z > 0 ? -1 : 1;
            for (int i = 0; i < 20; i++)
            {
                var way = Quaternion.Euler(0, i * 18, 0) * Vector3.forward;
                if (Vector3.Angle(way, Vector3.forward * front) < 24) continue; // the way in
                Vector3 place = At(x, 0.25f, z) + way * r;
                mesher.Add(hull, place, new(1.16f, 0.5f, 0.14f), Quaternion.Euler(0, i * 18, 0));
                SolidPost(place - Vector3.up * 0.25f, 0.45f, 2.6f);
            }
            LootStand(theme, x, z, hull);
            LootStand(theme, x, z - front * 2.1f, hull);
        }

        static void Rocket(Material hull, float x, float z)
        {
            var red = materials.Plain("#ff3d4d", 0.7f, 0.2f);
            mesher.Turned(hull, At(x, 0.6f, z), Quaternion.identity, 20, (0.55f, 0), (0.95f, 0.5f), (1.05f, 1.4f), (0.95f, 2.4f), (0.62f, 3.1f));
            mesher.Turned(red, At(x, 3.7f, z), Quaternion.identity, 20, (0.62f, 0), (0.32f, 0.55f), (0, 0.9f));
            mesher.Turned(materials.Dark, At(x, 0.2f, z), Quaternion.identity, 16, (0.62f, 0), (0.36f, 0.42f));
            mesher.Turned(materials.Shine("#ffb03d", 1.8f), At(x, 0.21f, z), Quaternion.identity, 14, (0, 0), (0.5f, 0), (0.3f, 0.35f));
            for (int i = 0; i < 4; i++)
            {
                var turn = Quaternion.Euler(0, i * 90 + 45, 0);
                mesher.Add(red, At(x, 0.75f, z) + turn * Vector3.forward * 1.15f, new(0.09f, 1.5f, 0.75f), turn * Quaternion.Euler(-14, 0, 0));
            }
            mesher.Ring(materials.Shine("#6fd4ff", 1.6f), At(x, 2.3f, z - Mathf.Sign(z) * 0.97f), Quaternion.Euler(90, 0, 0), 0.27f, 0.05f);
            mesher.Turned(materials.Plain("#0c1c3a", 0.95f), At(x, 2.3f, z - Mathf.Sign(z) * 0.99f), Quaternion.Euler(90 * -Mathf.Sign(z), 0, 0), 16, (0.26f, 0), (0, 0.03f));
            SolidPost(At(x, 0, z), 1.25f, 4.4f);
            for (int i = 0; i < 3; i++) Treasure("drones", x + (i - 1) * 0.9f, 0.05f, z - Mathf.Sign(z) * 2.2f);
        }

        static void Rover(Material hull, float x, float z)
        {
            foreach (float dx in new[] { -1.1f, 0, 1.1f })
                foreach (int side in new[] { -1, 1 })
                    mesher.Turned(materials.PlasticDark, At(x + dx, 0.38f, z + side * 0.85f - 0.14f), Quaternion.Euler(90, 0, 0), 14, (0, 0), (0.38f, 0), (0.38f, 0.28f), (0, 0.28f));
            mesher.Add(hull, At(x - 1.4f, 0.6f, z - 0.65f), At(x + 1.4f, 0.95f, z + 0.65f));
            mesher.Add(materials.Plain("#1b2f7a", 0.9f, 0.4f), At(x - 1.5f, 1.35f, z - 0.9f), At(x + 0.3f, 1.4f, z + 0.9f));
            mesher.Pole(materials.Metal, At(x - 0.6f, 0.95f, z), At(x - 0.6f, 1.36f, z), 0.05f);
            mesher.Pole(materials.Metal, At(x + 1.1f, 0.95f, z), At(x + 1.1f, 1.9f, z), 0.04f);
            mesher.Turned(hull, At(x + 1.1f, 1.9f, z), Quaternion.Euler(0, 0, -50), 16, (0, 0), (0.25f, 0.06f), (0.45f, 0.2f), (0.42f, 0.2f), (0, 0.05f));
            Solid(At(x - 1.5f, 0, z - 1), At(x + 1.5f, 1.4f, z + 1));
        }

        static void Planet(string color, string color2, float size, float x, float z, string ring)
        {
            var planet = OwnMesh("Planet", m =>
            {
                m.Ball(materials.Plain(color, 0.45f), Vector3.zero, size, 1, 28);
                for (int i = 0; i < 9; i++) // spots, like land or storms
                {
                    var way = Quaternion.Euler(Roll(-70, 70), Roll(0, 360), 0) * Vector3.forward;
                    float r = size * Roll(0.25f, 0.5f);
                    m.Turned(materials.Plain(color2, 0.35f), way * size * 0.99f, Quaternion.FromToRotation(Vector3.up, way), 14, (r, -r * r / size * 0.5f), (r * 0.6f, 0.012f), (0, size * 0.025f));
                }
                if (ring != null) m.Ring(materials.Shine(ring, 1.1f), Vector3.zero, Quaternion.Euler(16, 0, 10), size * 1.6f, size * 0.24f, 0.05f, 40);
            });
            Drift(8, planet, At(x, 2.5f, z), new(0, 0.12f, 0), Roll(0.8f, 1.6f), false);
        }
    }
}
