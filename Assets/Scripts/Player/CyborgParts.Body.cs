using UnityEngine;

namespace OverclockMall
{
    public partial class CyborgParts
    {
        void Leg()
        {
            Vector3 knee = At("calf_l"), ankle = At("foot_l"), ball = At("ball_l");
            Vector3 On1(float t) => Vector3.Lerp(knee, ankle, t);
            Vector3 side = Vector3.right, back = Vector3.forward;
            float floor = ball.y - 0.015f; // lower than 0 with longer legs
            On("calf_l", () =>
            {
                k.Pipe(knee - side * 0.066f, knee + side * 0.066f, 0.05f, ModelKit.Dark, Surface.Metal, -1, 20);
                k.Pipe(knee - side * 0.07f, knee + side * 0.07f, 0.026f, Glow, Surface.Plastic, -1, 16, 0.9f);
                k.Ball(knee - back * 0.03f, new(0.052f, 0.062f, 0.045f), k.Base, Surface.Plate);
                k.Pipe(On1(0.05f), On1(1), 0.024f, ModelKit.Steel, Surface.Steel);
                k.Pipe(On1(0.2f), On1(0.74f), 0.062f, k.Base, Surface.Plate, 0.042f, 20);
                k.Pipe(On1(0.28f), On1(0.44f), 0.0615f, ModelKit.Black, Surface.Carbon, 0.0565f, 20);
                k.Ring(On1(0.2f), Quaternion.identity, 0.06f, 0.006f, Glow, Surface.Plastic, 1);
                foreach (int s in new[] { -1, 1 })
                {
                    k.Pipe(On1(0.15f) + back * 0.052f + side * s * 0.025f, On1(0.6f) + back * 0.05f + side * s * 0.022f, 0.012f, ModelKit.Black, Surface.Scuffed);
                    k.Pipe(On1(0.6f) + back * 0.05f + side * s * 0.022f, On1(0.97f) + back * 0.03f + side * s * 0.015f, 0.007f, ModelKit.Steel, Surface.Steel);
                }
            });
            On("foot_l", () =>
            {
                k.Pipe(ankle - side * 0.045f, ankle + side * 0.045f, 0.03f, ModelKit.Dark, Surface.Metal);
                k.Box(ankle.x, floor + 0.055f, ankle.z - 0.045f, 0.07f, 0.045f, 0.13f, k.Base, Surface.Plate);
                k.Box(ankle.x, floor + 0.02f, ankle.z - 0.03f, 0.085f, 0.036f, 0.19f, ModelKit.Black, Surface.Rubber);
                k.Box(ankle.x, floor + 0.052f, ankle.z + 0.055f, 0.06f, 0.045f, 0.04f, ModelKit.Dark, Surface.Metal);
            });
            On("ball_l", () =>
            {
                k.Box(ball.x, floor + 0.018f, ball.z - 0.04f, 0.088f, 0.032f, 0.095f, ModelKit.Black, Surface.Rubber);
                k.Box(ball.x, floor + 0.04f, ball.z - 0.028f, 0.07f, 0.022f, 0.075f, k.Base, Surface.Plate);
                k.Box(ball.x, floor + 0.038f, ball.z - 0.068f, 0.05f, 0.008f, 0.006f, Glow, Surface.Plastic, 0, 1);
            });
        }

        // How far the skin or the jacket reaches at this height: sideways at the head, or back or front in the middle.
        static float Edge(Vector3[] points, float y, Vector3 way)
        {
            float far = 0;
            foreach (var p in points)
                if (Mathf.Abs(p.y - y) < 0.032f && (way.x != 0 ? Mathf.Abs(p.z - 0.005f) < 0.03f : Mathf.Abs(p.x) < 0.035f))
                    far = Mathf.Max(far, Vector3.Dot(p, way));
            return far;
        }

        float Back(float y) => Edge(jacket, y, Vector3.forward);

        void Zipper()
        {
            // The nearest points count most, or the zipper would hang in the air below a belly.
            float Front(float y)
            {
                float sum = 0, all = 0;
                foreach (var p in jacket)
                {
                    float near = 0.034f - Mathf.Abs(p.y - y);
                    if (near <= 0 || Mathf.Abs(p.x) > 0.03f || p.z > 0) continue;
                    near = near * near * (1.1f - Mathf.Abs(p.x) / 0.03f);
                    (sum, all) = (sum + p.z * near, all + near);
                }
                return all > 0 ? sum / all - 0.004f : -Edge(jacket, y, Vector3.back) - 0.002f;
            }
            float tall = At("neck_01").y / 1.521f; // of the usual body
            for (int i = 0; i < 24; i++)
            {
                float y = (0.94f + i * 0.023f) * tall, z = Front(y), next = Front(y + 0.023f);
                OnJacket(new(0, y, z), () =>
                {
                    k.Pipe(new(0, y, z), new(0, y + 0.024f, next), 0.006f, ModelKit.Black, Surface.Rubber, -1, 8);
                    k.Box(0, y + 0.006f, z - 0.004f, 0.014f, 0.006f, 0.007f, ModelKit.Steel, Surface.Steel);
                    k.Box(0, y + 0.017f, (z + next) / 2 - 0.004f, 0.014f, 0.006f, 0.007f, ModelKit.Steel, Surface.Steel);
                });
            }
            // A small glowing badge on the chest
            OnJacket(new(0.085f, 1.4f, Front(1.4f)), () => k.Box(0.085f, 1.4f, Front(1.4f) + 0.002f, 0.045f, 0.012f, 0.016f, Glow, Surface.Plastic, 0, 1));
        }

        // A thick seam around the collar, the sleeves and the bottom of the jacket.
        void Seams()
        {
            var surface = cloth.cloth switch { Cloth.Rubber => Surface.Rubber, Cloth.Carbon => Surface.Carbon, Cloth.Tech => Surface.Tech, Cloth.Gold => Surface.Gold, _ => Surface.Fabric };
            foreach (var hem in hems)
            {
                float thick = hem.line[0].y > 1.4f && Mathf.Abs(hem.line[0].x) < 0.15f ? 0.013f : 0.009f; // the collar is thicker
                const int corners = 8;
                sketch.Place(Vector3.zero, Quaternion.identity, Vector3.one, cloth.color, surface);
                sketch.Loop(hem.line, thick, corners);
                foreach (var weight in hem.weights)
                    for (int c = 0; c <= corners; c++) weights.Add(weight);
            }
        }

        void Spine()
        {
            for (int i = 0; i < 9; i++)
            {
                float y = 1.06f + i * 0.047f, z = Back(y) + 0.008f;
                OnJacket(new(0, y, z), () =>
                {
                    k.Box(0, y, z, 0.062f, 0.03f, 0.03f, ModelKit.Dark, Surface.Metal);
                    k.Box(0, y, z + 0.012f, 0.034f, 0.022f, 0.022f, k.Base, Surface.Plate);
                    k.Box(0, y, z + 0.023f, 0.012f, 0.012f, 0.006f, Glow, Surface.Plastic, 0, 1);
                    foreach (int side in new[] { -1, 1 }) k.Pipe(new(side * 0.03f, y, z), new(side * 0.052f, y + 0.008f, z - 0.004f), 0.006f, ModelKit.Steel, Surface.Steel, -1, 8);
                });
            }
            // The power cell between the shoulders
            float cellY = 1.36f, cellZ = Back(cellY) + 0.02f;
            OnJacket(new(0, cellY, cellZ), () =>
            {
                k.Pipe(new(0, cellY, cellZ - 0.025f), new(0, cellY, cellZ + 0.012f), 0.062f, ModelKit.Black, Surface.Scuffed, 0.054f, 24);
                k.Ring(new(0, cellY, cellZ + 0.013f), ModelKit.AlongZ, 0.044f, 0.007f, k.Base, Surface.Plate);
                k.Pipe(new(0, cellY, cellZ), new(0, cellY, cellZ + 0.014f), 0.034f, Glow, Surface.Plastic, -1, 24, 1);
                for (int i = 0; i < 6; i++)
                {
                    var way = Quaternion.Euler(0, 0, i * 60) * Vector3.up;
                    k.Pipe(new Vector3(0, cellY, cellZ + 0.016f) + way * 0.012f, new Vector3(0, cellY, cellZ + 0.016f) + way * 0.04f, 0.004f, ModelKit.Black, Surface.Scuffed, -1, 6);
                }
            });
            // Two cables from the cell to the metal shoulder
            Vector3 shoulder = At("upperarm_r");
            On("clavicle_r", () =>
            {
                k.Cable(new(-0.05f, cellY + 0.02f, cellZ), shoulder + new Vector3(0.02f, 0.03f, 0.07f), 0.012f, 0.008f, ModelKit.Black);
                k.Cable(new(-0.055f, cellY - 0.01f, cellZ), shoulder + new Vector3(0.02f, -0.02f, 0.075f), 0.016f, 0.007f, Glow * 0.7f);
            });
        }

        void Head()
        {
            var points = System.Array.ConvertAll(cutter.Points, p => p + toUsualHead);
            float temple = -Edge(points, 1.71f, Vector3.left);
            On("Head", () =>
            {
                // The eye
                k.Ring(new(-0.032f, 1.7f, -0.09f), ModelKit.AlongZ, 0.0165f, 0.0035f, ModelKit.Steel, Surface.Steel);
                k.Ball(new(-0.032f, 1.7f, -0.082f), Vector3.one * 0.0125f, EyeRed, Surface.Plastic, 1);
                // A disc at the temple with a small antenna
                k.Pipe(new(temple + 0.012f, 1.71f, 0), new(temple - 0.012f, 1.71f, 0), 0.026f, ModelKit.Dark, Surface.Metal, 0.022f, 20);
                k.Pipe(new(temple - 0.01f, 1.71f, 0), new(temple - 0.014f, 1.71f, 0), 0.012f, Glow, Surface.Plastic, -1, 16, 1);
                k.Pipe(new(temple - 0.006f, 1.72f, 0.018f), new(temple - 0.008f, 1.8f, 0.035f), 0.0035f, ModelKit.Steel, Surface.Steel, 0.0015f, 8);
                k.Cable(new(temple - 0.004f, 1.69f, 0.012f), new(-0.03f, 1.56f, Edge(points, 1.56f, Vector3.forward)), 0.01f, 0.005f, ModelKit.Black);
            });
        }
    }
}
