using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Floor 9: the roof at sunset, with a pool, palms, sun beds and hot-air balloons in the distance.
    public static partial class StoreSceneBuilder
    {
        static void Sky(FloorTheme theme)
        {
            Material sand = materials.Plain("#f2d9a8", 0.15f), grass = materials.Meadow, white = materials.Plain("#fff6ea", 0.5f);
            foreach (int side in new[] { -1, 1 })
            {
                float a = side * 17.5f, b = side * 34.9f;
                // Sand around the pools, and a lawn with palms on both sides of it.
                mesher.Add(grass, At(-66, 0.004f, Mathf.Min(a, b)), At(66, 0.02f, Mathf.Max(a, b)), only: s => s == Vector3.up);
                mesher.Add(sand, At(-66, 0.01f, Mathf.Min(side * 21, side * 30.8f)), At(66, 0.03f, Mathf.Max(side * 21, side * 30.8f)), only: s => s == Vector3.up);
                foreach (float x in new[] { -36f, 26f }) Pool(x, side * 26, white);
                for (float x = -62; x <= 62; x += 9.5f) Palm(x + Roll(-1.5f, 1.5f), side * Roll(31.8f, 33.5f), Roll(4.5f, 7));
                for (float x = -60; x <= 60; x += 15) Palm(x, side * 18.8f, Roll(3.8f, 5));
                for (float x = -50; x <= 46; x += 6) if (Mathf.Abs(Mathf.Abs(x + 5) - 31) > 11) SunBed(x, side * 24, side);
            }
            for (int i = 0; i < 9; i++) Balloon(i);
            LootStands(theme, white);
        }

        static void Pool(float x, float z, Material rim)
        {
            const float w = 8.5f, d = 4;
            mesher.Add(materials.PoolTiles, At(x - w, 0.02f, z - d), At(x + w, 0.06f, z + d), only: s => s == Vector3.up);
            mesher.Add(materials.ForMall("water", "#3fd0ff"), At(x - w, 0.2f, z - d), At(x + w, 0.24f, z + d), only: s => s == Vector3.up);
            foreach (int s in new[] { -1, 1 })
            {
                Block(rim, At(x - w - 0.5f, 0, z + s * (d + 0.25f) - 0.25f), At(x + w + 0.5f, 0.32f, z + s * (d + 0.25f) + 0.25f));
                Block(rim, At(x + s * (w + 0.25f) - 0.25f, 0, z - d), At(x + s * (w + 0.25f) + 0.25f, 0.32f, z + d));
            }
            // Swim rings.
            foreach (float dx in new[] { -4f, 1.5f, 5f }) mesher.Ring(materials.Plain(Sweet, 0.8f), At(x + dx, 0.3f, z + Roll(-2, 2)), Quaternion.identity, 0.55f, 0.17f);
        }

        static void Palm(float x, float z, float height)
        {
            var bark = materials.Plain("#a87a4c", 0.2f);
            Vector3 last = At(x, 0, z), lean = new(Roll(-0.16f, 0.16f), 0, Roll(-0.16f, 0.16f));
            for (int i = 1; i <= 7; i++)
            {
                float t = i / 7f;
                var next = At(x, height * t, z) + lean * height * t * t;
                mesher.Pole(bark, last, next, 0.2f - t * 0.06f, 0.15f - t * 0.05f, 8);
                last = next;
            }
            for (int i = 0; i < 9; i++) // each leaf bends down in four steps
            {
                var turn = Quaternion.Euler(0, i * 40 + x * 9, 0);
                Vector3 from = last;
                for (int k = 0; k < 4; k++)
                {
                    var step = turn * Quaternion.Euler(-28 + k * 27, 0, 0) * Vector3.forward * height * 0.13f;
                    mesher.Add(materials.Plain(i % 2 == 0 ? "#3f9a4a" : "#6fbf4a", 0.3f), from + step / 2, new(0.5f - k * 0.1f, 0.02f, height * 0.135f), Quaternion.LookRotation(step));
                    from += step;
                }
            }
            for (int i = 0; i < 3; i++) mesher.Ball(materials.Plain("#6a4526", 0.3f), last + new Vector3(Mathf.Cos(i * 2.1f), -0.8f, Mathf.Sin(i * 2.1f)) * 0.2f, 0.13f, 1, 8);
            SolidPost(At(x, 0, z), 0.22f, height);
        }

        static void SunBed(float x, float z, int side)
        {
            var cloth = materials.Plain(Sweet, 0.2f);
            mesher.Add(materials.WoodLight, At(x - 0.35f, 0.25f, z - 0.95f), At(x + 0.35f, 0.32f, z + 0.95f));
            mesher.Add(cloth, At(x - 0.33f, 0.32f, z - 0.93f), At(x + 0.33f, 0.4f, z + 0.93f));
            mesher.Add(cloth, At(x, 0.62f, z + side * 1.15f), new(0.66f, 0.08f, 0.8f), Quaternion.Euler(side * -42, 0, 0));
            Solid(At(x - 0.35f, 0, z - 0.95f), At(x + 0.35f, 0.4f, z + 1.2f));
            mesher.Pole(materials.Plain("#ffffff", 0.5f), At(x + 0.9f, 0, z), At(x + 0.9f, 2.4f, z), 0.035f, -1, 7);
            mesher.Turned(cloth, At(x + 0.9f, 2.05f, z), Quaternion.identity, 10, (1.3f, 0), (0.7f, 0.28f), (0, 0.42f));
            mesher.Turned(cloth, At(x + 0.9f, 2.04f, z), Quaternion.identity, 10, (0, 0.4f), (0.7f, 0.26f), (1.3f, 0)); // from below
        }

        static void Balloon(int number)
        {
            string one = Sweet;
            var balloon = OwnMesh("Balloon", m =>
            {
                m.Turned(materials.Plain(one, 0.5f), Vector3.zero, Quaternion.identity, 20, (0.7f, 0), (2.6f, 2.2f), (3.5f, 4.4f), (3.2f, 6.2f), (1.9f, 7.6f), (0, 8.1f));
                m.Ring(materials.Plain("#fff6ea", 0.5f), Vector3.up * 4.4f, Quaternion.identity, 3.42f, 0.22f, 2.6f);
                m.Add(materials.WoodLight, new(0, -2, 0), new(1.2f, 0.9f, 1.2f), Quaternion.identity);
                foreach (int s in new[] { -1, 1 }) foreach (int t in new[] { -1, 1 }) m.Pole(materials.WoodDark, new(s * 0.55f, -1.6f, t * 0.55f), new(s * 0.5f, 0.1f, t * 0.5f), 0.02f, -1, 4);
            });
            float far = number * 0.7f;
            Drift(9, balloon, At(Mathf.Cos(far) * 105, Roll(8, 30), Mathf.Sin(far) * 85), new(6, 1.5f, 6), Roll(0.15f, 0.35f), false);
        }
    }
}
