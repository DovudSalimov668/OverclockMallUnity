using UnityEngine;

namespace OverclockMall
{
    public static partial class DetailedModels
    {
        // A handle with tape around it, from x = -0.24 to "end".
        static void Handle(ModelKit k, float end, float y, float radius, Color color, Surface surface)
        {
            k.Barrel(-0.24f, end, y, 0, radius, color, surface);
            k.Barrel(-0.248f, -0.232f, y, 0, radius * 1.45f, ModelKit.Dark, Surface.Metal);
            for (int i = 0; i < 10; i++) k.Ring(-0.215f + i * 0.0105f, y, 0, radius * 1.02f, radius * 0.22f, ModelKit.Black, Surface.Rubber);
            k.Ring(-0.225f, y, 0, radius * 1.1f, 0.0025f, k.Accent, Surface.Plastic, 0.8f);
        }

        // A big processor cooler on a stick.
        static void Hammer(ModelKit k)
        {
            Handle(k, 0.14f, 0.05f, 0.0125f, ModelKit.Wood, Surface.Wood);
            for (int i = 0; i < 9; i++) k.Box(0.18f, 0.068f, -0.064f + i * 0.016f, 0.1f, 0.12f, 0.0035f, ModelKit.Steel, Surface.Steel);
            k.Box(0.18f, 0.005f, 0, 0.09f, 0.014f, 0.13f, ModelKit.Copper, Surface.Copper);
            foreach (float y in new[] { 0.035f, 0.068f, 0.1f })
                foreach (float x in new[] { 0.155f, 0.2f }) k.Pipe(new(x, y, -0.074f), new(x, y, 0.074f), 0.0058f, ModelKit.Copper, Surface.Copper);
            foreach (int side in new[] { -1, 1 })
                foreach (float x in new[] { 0.155f, 0.2f }) k.Ring(new(x, 0.068f, side * 0.074f), Quaternion.Euler(0, 0, 90), 0.0165f, 0.0055f, ModelKit.Copper, Surface.Copper);
            // The side that hits, hot
            k.Box(0.236f, 0.068f, 0, 0.018f, 0.128f, 0.142f, ModelKit.Dark, Surface.Plate);
            k.Box(0.2465f, 0.068f, 0, 0.006f, 0.1f, 0.112f, k.Accent, Surface.Scuffed, 0, 0.35f);
            for (int i = -1; i <= 1; i++) k.Box(0.25f, 0.068f + i * 0.032f, 0, 0.004f, 0.006f, 0.1f, k.Accent, Surface.Plastic, 0, 1);
            // The fan at the back
            k.Box(0.122f, 0.068f, 0, 0.022f, 0.12f, 0.13f, k.Base, Surface.Paint);
            k.Barrel(0.108f, 0.134f, 0.068f, 0, 0.052f, ModelKit.Black, Surface.Scuffed);
            for (int i = 0; i < 3; i++) k.Ring(0.108f, 0.068f, 0, 0.022f + i * 0.013f, 0.0015f, ModelKit.Steel, Surface.Steel);
            k.Barrel(0.09f, 0.112f, 0.052f, 0, 0.018f, ModelKit.Dark, Surface.Metal);
            k.Cable(new(-0.1f, 0.062f, 0.008f), new(0.115f, 0.1f, 0.06f), 0.01f, 0.003f, k.Accent);
        }

        // A keyboard on a stick.
        static void Mace(ModelKit k)
        {
            Handle(k, 0.03f, 0.045f, 0.013f, ModelKit.Dark, Surface.Metal);
            k.Box(0.13f, 0.045f, 0, 0.21f, 0.024f, 0.13f, k.Base, Surface.Paint);
            k.Box(0.13f, 0.034f, 0, 0.214f, 0.006f, 0.134f, k.Accent, Surface.Plastic, 0, 0.9f);
            k.Box(0.022f, 0.045f, 0, 0.022f, 0.034f, 0.06f, ModelKit.Dark, Surface.Metal);
            for (int column = 0; column < 9; column++)
                for (int row = 0; row < 5; row++)
                {
                    bool bright = (column * 7 + row * 3) % 11 == 0;
                    float x = 0.044f + column * 0.0215f, z = -0.049f + row * 0.0245f;
                    k.Box(x, 0.0615f, z, 0.0185f, 0.012f, 0.0205f, bright ? k.Accent : ModelKit.Black, Surface.Plastic, 0, bright ? 0.5f : 0);
                    k.Box(x, 0.068f, z, 0.0125f, 0.003f, 0.0145f, bright ? k.Accent : ModelKit.Dark, Surface.Plastic);
                }
            // Spikes at the front, screws below
            for (int i = 0; i < 4; i++) k.Barrel(0.232f, 0.262f, 0.045f, -0.045f + i * 0.03f, 0.0085f, ModelKit.Steel, Surface.Steel, 0.0005f);
            k.Screws(0.05f, 0.045f, 0.065f, 0.004f);
            k.Screws(0.21f, 0.045f, 0.065f, 0.004f);
            k.Cable(new(0.02f, 0.045f, 0.03f), new(-0.13f, 0.045f, 0.014f), 0.02f, 0.0035f, ModelKit.Black);
        }

        static void Blade(ModelKit k)
        {
            Handle(k, -0.08f, 0.028f, 0.0125f, k.Base, Surface.Metal);
            // Guard with a chip in it
            k.Box(-0.07f, 0.028f, 0, 0.034f, 0.044f, 0.09f, ModelKit.Dark, Surface.Metal);
            k.Box(-0.07f, 0.051f, 0, 0.02f, 0.004f, 0.06f, ModelKit.White, Surface.Tech);
            foreach (int side in new[] { -1, 1 })
            {
                k.Barrel(-0.085f, -0.03f, 0.028f, side * 0.05f, 0.008f, ModelKit.Steel, Surface.Steel, 0.005f);
                k.Ball(new(-0.028f, 0.028f, side * 0.05f), Vector3.one * 0.0065f, k.Accent, Surface.Plastic, 1);
                k.Box(-0.03f, 0.028f, side * 0.02f, 0.06f, 0.014f, 0.007f, ModelKit.Steel, Surface.Steel);
                // The edge is light, held by a thin metal frame
                k.Box(0.1f, 0.028f, side * 0.017f, 0.24f, 0.005f, 0.012f, k.Accent, Surface.Plastic, 0, 1);
                k.Barrel(0.215f, 0.265f, 0.028f, side * 0.009f, 0.0095f, k.Accent, Surface.Plastic, 0.0005f, 1);
            }
            k.Box(0.075f, 0.028f, 0, 0.25f, 0.011f, 0.022f, ModelKit.Dark, Surface.Steel);
            k.Box(0.06f, 0.0345f, 0, 0.19f, 0.003f, 0.012f, ModelKit.White, Surface.Tech);
            for (int i = 0; i < 5; i++) k.Pipe(new(-0.015f + i * 0.042f, 0.034f, 0), new(-0.015f + i * 0.042f, 0.0375f, 0), 0.0035f, ModelKit.Steel, Surface.Steel, -1, 6);
        }

        // A cord that lies in curves from x = -0.06 forward. Every few steps comes a ring or a light.
        static void Cord(ModelKit k, float radius, Color color, Surface surface, float glow, Vector3 tip)
        {
            const int steps = 30;
            Vector3 Point(float t) => Vector3.Lerp(new(-0.06f, 0.03f, 0), tip, t)
                + new Vector3(Mathf.Sin(t * 12) * 0.03f, 0, Mathf.Sin(t * 9.5f) * 0.09f * Mathf.Sin(t * Mathf.PI));
            for (int i = 0; i < steps; i++)
            {
                Vector3 from = Point(i / (float)steps), to = Point((i + 1) / (float)steps);
                float thin = radius * (1 - 0.5f * i / steps);
                k.Pipe(from, to + (to - from) * 0.15f, thin, color, surface, -1, 10);
                if (i % 3 == 1) k.Ring((from + to) / 2, Quaternion.FromToRotation(Vector3.up, to - from), thin * 1.15f, thin * 0.35f, k.Accent, Surface.Plastic, glow);
            }
        }

        static void TaserWhip(ModelKit k)
        {
            Handle(k, -0.07f, 0.03f, 0.0145f, k.Base, Surface.Scuffed);
            k.Barrel(-0.1f, -0.055f, 0.03f, 0, 0.021f, ModelKit.Dark, Surface.Metal, 0.014f);
            k.Box(-0.09f, 0.052f, 0, 0.05f, 0.012f, 0.026f, k.Accent, Surface.Paint);
            k.Box(-0.09f, 0.059f, 0, 0.02f, 0.004f, 0.012f, Color.red, Surface.Plastic, 0, 0.8f);
            Cord(k, 0.0075f, ModelKit.Black, Surface.Rubber, 1, new(0.26f, 0.02f, 0));
            // Two needles for the electricity
            k.Box(0.268f, 0.02f, 0, 0.03f, 0.02f, 0.034f, ModelKit.Dark, Surface.Metal);
            foreach (int side in new[] { -1, 1 }) k.Barrel(0.28f, 0.315f, 0.02f, side * 0.01f, 0.004f, ModelKit.Steel, Surface.Steel, 0.0008f);
            k.Barrel(0.282f, 0.302f, 0.02f, 0, 0.003f, k.Accent, Surface.Plastic, -1, 1);
        }

        static void CableWhip(ModelKit k)
        {
            Handle(k, -0.07f, 0.03f, 0.0135f, ModelKit.Dark, Surface.Metal);
            // Three cables twisted together, held by a clamp
            k.Barrel(-0.09f, -0.05f, 0.03f, 0, 0.019f, ModelKit.Copper, Surface.Copper);
            Cord(k, 0.0095f, k.Base, Surface.Fabric, 0.7f, new(0.2f, 0.02f, 0.02f));
            // The end is a power plug
            k.Box(0.205f, 0.02f, 0.02f, 0.04f, 0.024f, 0.042f, ModelKit.Black, Surface.Scuffed);
            k.Box(0.187f, 0.02f, 0.02f, 0.012f, 0.028f, 0.046f, k.Accent, Surface.Plastic, 0, 0.5f);
            for (int i = -1; i <= 1; i++) k.Box(0.235f, 0.02f, 0.02f + i * 0.012f, 0.026f, 0.009f, 0.003f, ModelKit.Steel, Surface.Gold);
        }

        static void Baton(ModelKit k)
        {
            k.Barrel(-0.19f, -0.04f, 0.025f, 0, 0.016f, ModelKit.Black, Surface.Rubber);
            for (int i = 0; i < 9; i++) k.Ring(-0.175f + i * 0.0125f, 0.025f, 0, 0.0163f, 0.003f, ModelKit.Black, Surface.Scuffed);
            k.Barrel(-0.205f, -0.185f, 0.025f, 0, 0.019f, ModelKit.Dark, Surface.Metal);
            k.Barrel(-0.05f, -0.025f, 0.025f, 0, 0.026f, ModelKit.Dark, Surface.Plate);
            k.Box(-0.075f, 0.043f, 0, 0.026f, 0.008f, 0.014f, k.Accent, Surface.Plastic, 0, 0.6f);
            k.Barrel(-0.03f, 0.17f, 0.025f, 0, 0.0125f, k.Base, Surface.Carbon);
            foreach (int side in new[] { -1, 1 })
            {
                k.Barrel(-0.02f, 0.175f, 0.025f, side * 0.0145f, 0.0028f, ModelKit.Copper, Surface.Copper);
                k.Barrel(0.18f, 0.205f, 0.025f, side * 0.009f, 0.0045f, ModelKit.Steel, Surface.Steel, 0.002f);
            }
            for (int i = 0; i < 6; i++) k.Ring(0.005f + i * 0.03f, 0.025f, 0, 0.0155f, i % 2 == 0 ? 0.0045f : 0.003f, k.Accent, Surface.Plastic, 1);
            k.Barrel(0.165f, 0.183f, 0.025f, 0, 0.0185f, ModelKit.Dark, Surface.Metal);
            k.Ball(new(0.196f, 0.025f, 0), Vector3.one * 0.005f, k.Accent, Surface.Plastic, 1);
        }

        // Two motherboards ground sharp. The blade points to the side (-Z).
        static void Axe(ModelKit k)
        {
            Handle(k, 0.235f, 0.022f, 0.012f, ModelKit.Wood, Surface.Wood);
            k.Barrel(0.225f, 0.243f, 0.022f, 0, 0.016f, ModelKit.Dark, Surface.Metal);
            k.Box(0.16f, 0.022f, 0.0f, 0.1f, 0.036f, 0.036f, ModelKit.Dark, Surface.Metal);
            k.Box(0.16f, 0.022f, -0.075f, 0.13f, 0.01f, 0.13f, k.Base, Surface.Circuit);
            k.Box(0.16f, 0.022f, 0.035f, 0.06f, 0.012f, 0.04f, ModelKit.Steel, Surface.Steel);
            // The sharp side: steel strips, each a bit thinner
            for (int i = 0; i < 4; i++) k.Box(0.16f, 0.022f, -0.141f - i * 0.009f, 0.155f + i * 0.012f, 0.012f - i * 0.0028f, 0.0105f, ModelKit.Steel, Surface.Steel);
            k.Box(0.16f, 0.022f, -0.1745f, 0.2f, 0.0022f, 0.004f, k.Accent, Surface.Plastic, 0, 0.9f);
            // Chips, slots and capacitors on the board
            k.Box(0.145f, 0.029f, -0.075f, 0.042f, 0.006f, 0.042f, ModelKit.Steel, Surface.Steel);
            k.Box(0.145f, 0.0325f, -0.075f, 0.026f, 0.003f, 0.026f, ModelKit.White, Surface.Tech);
            for (int i = 0; i < 3; i++) k.Box(0.19f + i * 0.0105f, 0.03f, -0.08f, 0.0055f, 0.008f, 0.09f, i == 1 ? k.Accent : ModelKit.Black, Surface.Plastic);
            for (int i = 0; i < 5; i++) k.Pipe(new(0.108f, 0.026f, -0.03f - i * 0.018f), new(0.108f, 0.039f, -0.03f - i * 0.018f), 0.0055f, k.Accent, Surface.Gold);
            foreach (float x in new[] { 0.125f, 0.195f }) k.Pipe(new(x, 0.03f, 0), new(x, 0.043f, 0), 0.006f, ModelKit.Steel, Surface.Steel, -1, 6);
            k.Led(0.16f, 0.041f, 0, 0.005f);
        }
    }
}
