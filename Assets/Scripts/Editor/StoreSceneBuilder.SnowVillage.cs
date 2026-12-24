using OverclockMall.Snow;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // The village at the bottom, with warm windows and a big tree, and the finish arch.
    public static partial class StoreSceneBuilder
    {
        static void BuildSnowVillage(Transform mountain)
        {
            foreach (var (z, side, wide, turn) in new[]
            {
                (1398f, -34f, 8f, 80f), (1400, 34, 9, -80), (1424, -38, 10, 100), (1426, 37, 8, -95), (1450, -30, 9, 140),
                (1452, 29, 10, -140), (1466, -13, 8, 170), (1468, 12, 9, -172), (1482, -32, 11, 150), (1484, 31, 9, -150)
            })
                SnowHouse(SnowSlope.Center(z) + side, z, wide, turn);
            FinishArch();
            VillageTree(SnowSlope.Center(1446), 1446);
            // Lamps along the way out. They only glow; four real lights are enough.
            for (int i = 0; i < 6; i++)
                foreach (int side in new[] { -1, 1 })
                {
                    float z = 1392 + i * 11;
                    var draw = SnowMesher(z);
                    Vector3 foot = OnSnow(SnowSlope.Center(z) + side * 19, z);
                    draw.Pole(materials.Plain("#22222c", 0.4f), foot, foot + Vector3.up * 3, 0.06f, 0.04f, 6);
                    draw.Ball(materials.Shine("#ffc06a", 2.4f), foot + Vector3.up * 3.15f, 0.2f, 1, 10);
                }
            foreach (var (x, z) in new[] { (-22f, 1412f), (22, 1412), (0, 1438), (0, 1466) })
            {
                var lamp = new GameObject("Village Light").AddComponent<Light>();
                lamp.transform.SetParent(mountain, false);
                lamp.transform.position = OnSnow(x, z, 5);
                (lamp.type, lamp.range, lamp.intensity, lamp.color) = (LightType.Point, 26, 60, new Color(1, 0.62f, 0.3f));
            }
        }

        static void SnowHouse(float x, float z, float wide, float angle)
        {
            var draw = SnowMesher(z);
            Vector3 foot = OnSnow(x, z, -0.6f);
            var turn = Quaternion.Euler(0, angle, 0);
            var wood = materials.Plain("#6b4328", 0.2f);
            var beam = materials.Plain("#3b2417", 0.2f);
            var snow = materials.Plain("#eaf0ff", 0.3f);
            var light = materials.Shine("#ffb04a", 1.8f);
            float deep = wide * 0.8f, high = 3.6f, roof = wide * 0.36f;
            void Box(Material m, float px, float py, float pz, float sx, float sy, float sz, float roll = 0) =>
                draw.Add(m, foot + turn * new Vector3(px, py, pz), new Vector3(sx, sy, sz), turn * Quaternion.Euler(0, 0, roll));

            Box(materials.Plain("#77757f", 0.1f), 0, 0.5f, 0, wide + 0.2f, 1.1f, deep + 0.2f); // stone foot
            Box(wood, 0, 1 + high / 2, 0, wide, high, deep);
            foreach (int a in new[] { -1, 1 })
                foreach (int b in new[] { -1, 1 }) Box(beam, a * wide / 2, 1 + high / 2, b * deep / 2, 0.26f, high, 0.26f);
            // The gable gets narrower in steps, hidden by the edge of the roof.
            for (int i = 0; i < 6; i++) Box(i % 2 == 0 ? wood : beam, 0, 1 + high + roof * (i + 0.5f) / 6, 0, wide * (1 - (i + 0.6f) / 6), roof / 6, deep);
            float half = wide / 2 + 0.8f, tilt = Mathf.Atan2(roof, wide / 2) * Mathf.Rad2Deg, length = half / Mathf.Cos(tilt * Mathf.Deg2Rad);
            foreach (int side in new[] { -1, 1 })
            {
                float px = side * half / 2, py = 1 + high + roof - half / 2 * Mathf.Tan(tilt * Mathf.Deg2Rad);
                Box(beam, px, py + 0.1f, 0, length, 0.2f, deep + 1.6f, -side * tilt);
                Box(snow, px, py + 0.42f, 0, length + 0.1f, 0.45f, deep + 1.7f, -side * tilt);
            }
            Box(materials.Plain("#77757f", 0.1f), wide * 0.25f, 2.2f + high + roof, -deep * 0.2f, 0.8f, 2, 0.8f);
            Box(snow, wide * 0.25f, 3.3f + high + roof, -deep * 0.2f, 0.95f, 0.25f, 0.95f);
            // Windows with crosses, in front and on the sides.
            foreach (int face in new[] { -1, 1 })
            {
                foreach (float px in new[] { -wide * 0.3f, wide * 0.3f }) Window(new(px, 2.9f, face * deep / 2), 0);
                Window(new(face * wide / 2, 2.9f, 0), 90);
            }
            Box(beam, 0, 2.1f, deep / 2 + 0.03f, 1.2f, 2.3f, 0.12f);
            Box(light, 0, 3.6f, deep / 2 + 0.25f, 0.22f, 0.3f, 0.22f);

            void Window(Vector3 at, float yaw)
            {
                var way = turn * Quaternion.Euler(0, yaw, 0);
                Vector3 middle = foot + turn * at;
                draw.Add(beam, middle, new Vector3(1.5f, 1.4f, 0.12f), way);
                draw.Add(light, middle, new Vector3(1.24f, 1.14f, 0.16f), way);
                draw.Add(beam, middle, new Vector3(0.07f, 1.14f, 0.2f), way);
                draw.Add(beam, middle, new Vector3(1.24f, 0.07f, 0.2f), way);
            }
        }

        static void FinishArch()
        {
            const float z = SnowSlope.Finish, half = 11;
            float x = SnowSlope.Center(z);
            var draw = SnowMesher(z);
            var red = materials.Shine("#e8001c", 1.2f);
            float top = Mathf.Max(OnSnow(x - half, z).y, OnSnow(x + half, z).y) + 6;
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 foot = OnSnow(x + side * half, z, -0.4f);
                draw.Add(materials.Plain("#14141a", 0.5f), foot, new Vector3(x + side * half, top, z) + new Vector3(0.9f, 0, 0.9f));
            }
            draw.Add(red, new Vector3(x, top, z), new Vector3(half * 2 + 1.6f, 0.25f, 1.2f), Quaternion.identity);
            draw.Add(materials.Plain("#14141a", 0.5f), new Vector3(x, top + 1, z), new Vector3(half * 2 + 1.2f, 1.8f, 0.8f), Quaternion.identity);
            // A checkered band.
            for (int i = 0; i < 44; i++)
                draw.Add(materials.Plain(i % 2 == i / 22 ? "#f4f4f4" : "#101014", 0.4f), new Vector3(x - 10.5f + i % 22, top + (i < 22 ? 0.6f : 1.4f), z - 0.42f), new Vector3(1, 0.8f, 0.06f), Quaternion.identity);
        }

        static void VillageTree(float x, float z)
        {
            SnowTree(x, z, 15, 0);
            var draw = SnowMesher(z);
            var colors = new[] { "#ff3b4e", "#ffc23a", "#38c8ff", "#7dff6a" };
            for (int i = 0; i < 90; i++)
            {
                float t = i / 90f, angle = i * 2.4f, r = 3.5f * (1 - t * 0.9f);
                draw.Ball(materials.Shine(colors[i % 4], 2.2f), OnSnow(x, z, 2 + t * 12) + new Vector3(Mathf.Cos(angle) * r, 0, Mathf.Sin(angle) * r), 0.14f, 1, 6);
            }
            draw.Ball(materials.Shine("#ffd75a", 3), OnSnow(x, z, 15), 0.45f, 1, 8);
        }
    }
}
