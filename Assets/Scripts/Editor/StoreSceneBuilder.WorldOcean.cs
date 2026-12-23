using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Floor 5: the sea behind glass, and tunnels right through it.
    public static partial class StoreSceneBuilder
    {
        const float Tube = 2.2f, TubeEnd = 45, SeaFront = 17.5f, TubeMiddle = 25;

        static void Ocean(FloorTheme theme)
        {
            var sand = materials.Plain("#e8d9a0", 0.15f);
            foreach (int side in new[] { -1, 1 })
            {
                float a = side * SeaFront, b = side * 34.9f;
                mesher.Add(sand, At(-66, 0.004f, Mathf.Min(a, b)), At(66, 0.03f, Mathf.Max(a, b)), only: s => s == Vector3.up);
                SeaGlass(side, -66, -TubeEnd - Tube);
                SeaGlass(side, -TubeEnd + Tube, TubeEnd - Tube);
                SeaGlass(side, TubeEnd + Tube, 66);

                // The tunnel: in on one end, along the sea, and out on the other end.
                float mid = side * TubeMiddle;
                TubeArch(At(-TubeEnd - Tube, 0, mid), At(TubeEnd + Tube, 0, mid), theme);
                foreach (int end in new[] { -1, 1 }) TubeArch(At(end * TubeEnd, 0, a), At(end * TubeEnd, 0, mid - side * Tube), theme);
                Wall(-TubeEnd - Tube, TubeEnd + Tube, mid + side * Tube, 0.1f);
                Wall(-TubeEnd + Tube, TubeEnd - Tube, mid - side * Tube, 0.1f);
                foreach (int end in new[] { -1, 1 })
                {
                    float x0 = end * (TubeEnd + Tube), x1 = end * (TubeEnd - Tube);
                    Solid(At(x0 - 0.1f, 0, Mathf.Min(a, mid + side * Tube)), At(x0 + 0.1f, 4.6f, Mathf.Max(a, mid + side * Tube)));
                    Solid(At(x1 - 0.1f, 0, Mathf.Min(a, mid - side * Tube)), At(x1 + 0.1f, 4.6f, Mathf.Max(a, mid - side * Tube)));
                }
                for (float x = -36; x <= 36; x += 12) LootStand(theme, x, mid + side * 1.1f, materials.Plain("#e9f7f5", 0.8f));

                for (int i = 0; i < 70; i++) Coral(Roll(-64, 64), side * (i % 2 == 0 ? Roll(18.4f, 22) : Roll(28.2f, 34)));
                for (int i = 0; i < 44; i++) Kelp(Roll(-64, 64), side * (i % 2 == 0 ? Roll(18.4f, 21.8f) : Roll(28.5f, 34)));
                for (int i = 0; i < 22; i++) SwimmingFish(side, i);
            }
            LootStands(theme, materials.Plain("#e9f7f5", 0.8f));
        }

        static void Wall(float x0, float x1, float z, float half) => Solid(At(x0, 0, z - half), At(x1, 4.6f, z + half));

        static void SeaGlass(int side, float x0, float x1)
        {
            float z = side * SeaFront;
            mesher.Add(materials.Glass, At(x0, 0.35f, z - 0.03f), At(x1, 4.5f, z + 0.03f), only: s => s.z != 0);
            Block(materials.Plain("#0f6f86", 0.7f, 0.4f), At(x0, 0, z - 0.15f), At(x1, 0.35f, z + 0.15f));
            mesher.Add(materials.Plain("#0f6f86", 0.7f, 0.4f), At(x0, 4.5f, z - 0.15f), At(x1, 4.7f, z + 0.15f));
            for (float x = x0; x <= x1 + 0.01f; x += (x1 - x0) / Mathf.Max(1, Mathf.Round((x1 - x0) / 5)))
                mesher.Add(materials.Plain("#0f6f86", 0.7f, 0.4f), At(x - 0.07f, 0.35f, z - 0.08f), At(x + 0.07f, 4.5f, z + 0.08f));
            Wall(x0, x1, z, 0.1f);
        }

        // Half a pipe of glass, with a glowing rib every few meters.
        static void TubeArch(Vector3 from, Vector3 to, FloorTheme theme)
        {
            const int parts = 9;
            const float high = 3.4f;
            Vector3 way = to - from, along = way.normalized, across = Vector3.Cross(Vector3.up, along);
            Vector3 Point(int i)
            {
                float angle = Mathf.PI * i / parts;
                return across * (Mathf.Cos(angle) * Tube) + Vector3.up * (Mathf.Pow(Mathf.Max(0, Mathf.Sin(angle)), 0.7f) * high);
            }
            for (int i = 0; i < parts; i++)
            {
                Vector3 a = Point(i), b = Point(i + 1);
                var turn = Quaternion.LookRotation(along, Vector3.Cross(along, b - a).normalized);
                mesher.Add(materials.Glass, (from + to) / 2 + (a + b) / 2, new((b - a).magnitude, 0.03f, way.magnitude), turn, only: s => s.y != 0);
            }
            int ribs = Mathf.Max(1, Mathf.RoundToInt(way.magnitude / 5.5f));
            for (int k = 0; k <= ribs; k++)
                for (int i = 0; i < parts; i++)
                {
                    Vector3 place = Vector3.Lerp(from, to, k / (float)ribs);
                    mesher.Pole(k % 2 == 0 ? materials.Shine(theme.neon, 1.6f) : materials.Plain("#0f6f86", 0.7f, 0.4f), place + Point(i), place + Point(i + 1), 0.06f, -1, 6);
                }
        }

        static void Coral(float x, float z)
        {
            string[] colors = { "#ff6f7d", "#ff9d3f", "#d86bff", "#ffd84a", "#5affc8" };
            var material = materials.Plain(colors[dice.Next(5)], 0.35f);
            float size = Roll(0.5f, 1.3f);
            switch (dice.Next(3))
            {
                case 0: // branches
                    for (int i = 0; i < 7; i++)
                    {
                        var tip = At(x + Roll(-0.6f, 0.6f) * size, Roll(0.6f, 1.2f) * size, z + Roll(-0.6f, 0.6f) * size);
                        mesher.Pole(material, At(x, 0, z), tip, 0.09f * size, 0.05f * size, 6);
                        mesher.Ball(material, tip, 0.1f * size, 1, 6);
                    }
                    break;
                case 1: // a brain coral
                    mesher.Ball(material, At(x, 0.1f, z), size * 0.6f, 0.75f, 12);
                    break;
                default: // tubes
                    for (int i = 0; i < 5; i++)
                    {
                        float r = Roll(0.08f, 0.15f) * size, h = Roll(0.5f, 1.3f) * size;
                        mesher.Turned(material, At(x + Roll(-0.35f, 0.35f) * size, 0, z + Roll(-0.35f, 0.35f) * size), Quaternion.identity, 8, (r * 0.8f, 0), (r, h * 0.7f), (r * 1.5f, h), (r * 1.1f, h), (r * 0.7f, h * 0.7f));
                    }
                    break;
            }
        }

        static void Kelp(float x, float z)
        {
            var green = materials.Plain(dice.Next(2) == 0 ? "#2fae6a" : "#7fc23f", 0.3f);
            Vector3 last = At(x, 0, z);
            float bend = Roll(0, 6), high = Roll(2, 4.2f);
            for (int i = 1; i <= 6; i++)
            {
                var next = At(x + Mathf.Sin(bend + i) * 0.16f, high * i / 6, z + Mathf.Cos(bend + i * 1.3f) * 0.16f);
                mesher.Pole(green, last, next, 0.05f, 0.04f, 5);
                mesher.Ball(green, next + new Vector3(Mathf.Sin(i * 2), 0, Mathf.Cos(i * 2)) * 0.13f, 0.14f, 0.35f, 6);
                last = next;
            }
        }

        static void SwimmingFish(int side, int number)
        {
            string[] colors = { "#ff8a2a", "#3f9dff", "#ffd52e", "#ff5fa0", "#8affc0" };
            bool isShark = number == 0;
            var skin = isShark ? materials.Plain("#6f8796", 0.5f) : materials.Plain(colors[number % 5], 0.6f);
            float size = isShark ? 1.5f : Roll(0.22f, 0.5f);
            var fish = OwnMesh(isShark ? "Shark" : "Fish", m =>
            {
                m.Turned(skin, Vector3.back * size, Quaternion.Euler(90, 0, 0), 10, (0.02f * size, 0), (0.13f * size, 0.25f * size), (0.3f * size, 0.9f * size), (0.3f * size, 1.25f * size), (0.16f * size, 1.75f * size), (0, 1.95f * size));
                m.Add(skin, new(0, 0, -1.1f * size), new(0.03f, 0.55f * size, 0.35f * size), Quaternion.Euler(35, 0, 0));
                m.Add(skin, new(0, 0.33f * size, 0.05f), new(0.03f, 0.4f * size, 0.35f * size), Quaternion.Euler(-35, 0, 0));
                foreach (int s in new[] { -1, 1 })
                {
                    m.Add(skin, new(s * 0.36f * size, -0.08f * size, 0.1f), new(0.4f * size, 0.03f, 0.22f * size), Quaternion.Euler(0, s * 25, s * -20));
                    m.Ball(materials.Plain("#101018", 0.9f), new(s * 0.2f * size, 0.08f * size, 0.55f * size), 0.05f * size, 1, 6);
                }
            });
            // Above the tunnel, or in front of it and behind it.
            bool isHigh = isShark || number % 3 == 0;
            bool isFront = !isHigh && number % 2 == 1; // between the two entrances
            Vector3 middle = At(isFront ? Roll(-4, 4) : Roll(-25, 25), isHigh ? 4.05f : Roll(1.2f, 3.2f), side * (isHigh ? TubeMiddle : number % 2 == 0 ? 31.3f : 20.2f));
            Drift(5, fish, middle, new(isFront ? Roll(16, 36) : Roll(18, 38), isHigh ? 0.15f : 0.5f, isHigh ? 5 : 1.6f), Roll(0.6f, 1.4f) * (number % 2 == 0 ? 1 : -1), true);
        }
    }
}
