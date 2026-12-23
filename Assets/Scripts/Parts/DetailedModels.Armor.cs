using UnityEngine;

namespace OverclockMall
{
    // The front of these things is -Z.
    public static partial class DetailedModels
    {
        // A computer fan that blows to the front.
        static void Fan(ModelKit k, float x, float y, float z, float radius)
        {
            k.Pipe(new(x, y, z + 0.012f), new(x, y, z), radius, ModelKit.Black, Surface.Rubber, -1, 24);
            k.Ring(new(x, y, z), ModelKit.AlongZ, radius, 0.004f, ModelKit.Dark, Surface.Metal);
            k.Ring(new(x, y, z - 0.002f), ModelKit.AlongZ, radius * 0.88f, 0.0018f, k.Accent, Surface.Plastic, 1);
            for (int i = 0; i < 7; i++)
            {
                float angle = i * Mathf.PI * 2 / 7;
                var way = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                var center = new Vector3(x, y, z - 0.002f);
                k.Pipe(center + way * radius * 0.25f, center + way * radius * 0.8f, radius * 0.07f, ModelKit.Steel, Surface.Plastic, radius * 0.15f, 6);
            }
            k.Pipe(new(x, y, z), new(x, y, z - 0.007f), radius * 0.28f, k.Accent, Surface.Plastic);
        }

        static void Helmet(ModelKit k)
        {
            k.Box(0, 0.115f, 0.005f, 0.22f, 0.19f, 0.22f, k.Base, Surface.Paint);
            k.Box(0, 0.212f, 0.005f, 0.17f, 0.018f, 0.17f, k.Base, Surface.Paint);
            k.Box(0, 0.012f, 0.005f, 0.2f, 0.024f, 0.2f, ModelKit.Black, Surface.Rubber);
            // Visor
            k.Box(0, 0.13f, -0.107f, 0.19f, 0.07f, 0.012f, ModelKit.Black, Surface.Scuffed);
            k.Box(0, 0.13f, -0.114f, 0.17f, 0.05f, 0.006f, k.Accent, Surface.Plastic, 0, 0.55f);
            for (int i = 0; i < 6; i++) k.Box(-0.04f + i * 0.016f, 0.055f, -0.107f, 0.007f, 0.035f, 0.004f, Color.black, Surface.Rubber);
            // A window at the sides, as on a gaming PC
            foreach (int side in new[] { -1, 1 })
            {
                k.Box(side * 0.111f, 0.115f, 0.01f, 0.004f, 0.13f, 0.15f, ModelKit.Black, Surface.Scuffed);
                k.Box(side * 0.114f, 0.115f, 0.01f, 0.004f, 0.11f, 0.13f, ModelKit.White, Surface.Tech);
                k.Pipe(new(side * 0.112f, 0.115f, 0.01f), new(side * 0.126f, 0.115f, 0.01f), 0.03f, ModelKit.Dark, Surface.Metal);
                k.Ring(new(side * 0.126f, 0.115f, 0.01f), ModelKit.AlongX, 0.023f, 0.003f, k.Accent, Surface.Plastic, 1);
                k.Box(side * 0.1f, 0.055f, -0.108f, 0.012f, 0.06f, 0.008f, ModelKit.Steel, Surface.Steel);
            }
            k.Pipe(new(0.075f, 0.2f, 0.06f), new(0.075f, 0.29f, 0.07f), 0.003f, ModelKit.Steel, Surface.Steel);
            k.Ball(new(0.075f, 0.29f, 0.07f), Vector3.one * 0.007f, k.Accent, Surface.Plastic, 1);
        }

        static void Visor(ModelKit k)
        {
            k.Ring(new(0, 0.075f, 0.01f), Quaternion.identity, 0.115f, 0.009f, k.Base, Surface.Rubber);
            k.Box(0, 0.075f, -0.118f, 0.25f, 0.076f, 0.016f, ModelKit.Black, Surface.Carbon);
            k.Box(0, 0.075f, -0.127f, 0.225f, 0.054f, 0.006f, k.Accent, Surface.Plastic, 0, 0.45f);
            k.Box(0, 0.095f, -0.131f, 0.21f, 0.003f, 0.002f, ModelKit.White, Surface.Plastic, 0, 1);
            foreach (int side in new[] { -1, 1 })
            {
                k.Box(side * 0.122f, 0.075f, -0.06f, 0.012f, 0.04f, 0.12f, ModelKit.Dark, Surface.Metal);
                k.Box(side * 0.129f, 0.075f, -0.05f, 0.004f, 0.022f, 0.06f, ModelKit.White, Surface.Tech);
                k.Pipe(new(side * 0.115f, 0.075f, 0.02f), new(side * 0.135f, 0.075f, 0.02f), 0.024f, ModelKit.Steel, Surface.Steel);
            }
        }

        static void Chestplate(ModelKit k)
        {
            k.Box(0, 0.2f, 0, 0.31f, 0.36f, 0.05f, ModelKit.Dark, Surface.Metal);
            k.Box(0, 0.2f, -0.028f, 0.29f, 0.34f, 0.01f, k.Base, Surface.Circuit);
            // Processor in the middle, with a light around it
            k.Box(0, 0.255f, -0.037f, 0.1f, 0.1f, 0.012f, k.Accent, Surface.Plastic, 0, 0.6f);
            k.Box(0, 0.255f, -0.042f, 0.088f, 0.088f, 0.014f, ModelKit.Steel, Surface.Steel);
            k.Box(0, 0.255f, -0.05f, 0.055f, 0.055f, 0.004f, ModelKit.White, Surface.Tech);
            for (int i = 0; i < 4; i++) k.Box(-0.04f, 0.15f - i * 0.024f, -0.038f, 0.16f, 0.011f, 0.016f, i == 1 ? k.Accent : ModelKit.Black, Surface.Plastic);
            for (int i = 0; i < 6; i++) k.Pipe(new(0.075f + i % 2 * 0.028f, 0.07f + i / 2 * 0.035f, -0.03f), new(0.075f + i % 2 * 0.028f, 0.07f + i / 2 * 0.035f, -0.055f), 0.01f, k.Accent, Surface.Gold);
            foreach (int side in new[] { -1, 1 })
            {
                k.Box(side * 0.11f, 0.37f, 0, 0.07f, 0.05f, 0.09f, ModelKit.Black, Surface.Rubber);
                k.Box(side * 0.1f, 0.27f, -0.04f, 0.04f, 0.09f, 0.02f, ModelKit.Dark, Surface.Metal);
                for (int i = 0; i < 5; i++) k.Box(side * 0.1f, 0.235f + i * 0.0175f, -0.052f, 0.04f, 0.005f, 0.012f, ModelKit.Steel, Surface.Steel);
                foreach (float y in new[] { 0.045f, 0.34f }) k.Pipe(new(side * 0.13f, y, -0.03f), new(side * 0.13f, y, -0.038f), 0.007f, ModelKit.Steel, Surface.Steel, -1, 6);
            }
        }

        static void Vest(ModelKit k)
        {
            k.Box(0, 0.17f, 0, 0.3f, 0.32f, 0.08f, k.Base, Surface.Fabric);
            k.Box(0, 0.17f, -0.042f, 0.27f, 0.27f, 0.01f, ModelKit.Black, Surface.Carbon);
            foreach (int side in new[] { -1, 1 })
            {
                foreach (float y in new[] { 0.105f, 0.235f }) Fan(k, side * 0.07f, y, -0.055f, 0.053f);
                k.Box(side * 0.1f, 0.33f, 0, 0.055f, 0.035f, 0.095f, ModelKit.Black, Surface.Rubber);
                k.Cable(new(side * 0.02f, 0.17f, -0.055f), new(side * 0.07f, 0.17f, -0.055f), 0.01f, 0.003f, k.Accent);
            }
            k.Box(0, 0.025f, 0, 0.31f, 0.03f, 0.09f, ModelKit.Black, Surface.Rubber);
            k.Box(0, 0.025f, -0.048f, 0.05f, 0.036f, 0.008f, ModelKit.Steel, Surface.Steel);
        }
    }
}
