using UnityEngine;

namespace OverclockMall
{
    public static partial class DetailedModels
    {
        static void Railgun(ModelKit k)
        {
            // Two copper rails with magnets around them
            foreach (int side in new[] { -1, 1 })
            {
                k.Box(0.07f, 0.09f, side * 0.022f, 0.56f, 0.024f, 0.012f, ModelKit.Copper, Surface.Copper);
                k.Box(0.07f, 0.108f, side * 0.022f, 0.5f, 0.006f, 0.018f, ModelKit.Dark, Surface.Metal);
                k.Box(0.345f, 0.09f, side * 0.022f, 0.02f, 0.036f, 0.02f, ModelKit.Black, Surface.Scuffed);
            }
            k.Box(0.12f, 0.09f, 0, 0.42f, 0.006f, 0.02f, k.Accent, Surface.Plastic, 0, 1);
            for (int i = 0; i < 4; i++)
            {
                float x = 0.075f + i * 0.075f;
                for (int turn = 0; turn < 4; turn++) k.Ring(x - 0.009f + turn * 0.006f, 0.09f, 0, 0.04f, 0.0035f, ModelKit.Copper, Surface.Copper);
                k.Ring(x - 0.016f, 0.09f, 0, 0.041f, 0.006f, ModelKit.Black, Surface.Scuffed);
                k.Ring(x + 0.016f, 0.09f, 0, 0.041f, 0.006f, ModelKit.Black, Surface.Scuffed);
                k.Box(x, 0.138f, 0, 0.026f, 0.012f, 0.014f, k.Accent, Surface.Plastic, 0, 0.7f);
            }
            // Body with an open side: the electronics inside
            k.Box(-0.11f, 0.075f, 0, 0.26f, 0.07f, 0.062f, k.Base, Surface.Paint);
            k.Box(-0.11f, 0.034f, 0, 0.24f, 0.018f, 0.05f, ModelKit.Dark, Surface.Metal);
            k.Plates(-0.08f, 0.078f, 0.031f, 0.13f, 0.044f, ModelKit.White, Surface.Tech);
            k.Plates(-0.08f, 0.103f, 0.032f, 0.14f, 0.007f, ModelKit.Steel, Surface.Steel);
            k.Plates(-0.08f, 0.053f, 0.032f, 0.14f, 0.007f, ModelKit.Steel, Surface.Steel);
            k.Strip(-0.08f, 0.044f, 0.031f, 0.18f);
            k.Vents(-0.195f, 0.078f, 0.0315f, 4, 0.036f, 0.011f);
            k.Screws(-0.155f, 0.103f, 0.0345f, 0.003f);
            k.Screws(-0.005f, 0.103f, 0.0345f, 0.003f);
            // Three capacitors on top
            for (int i = 0; i < 3; i++)
            {
                k.Barrel(-0.2f + i * 0.055f, -0.155f + i * 0.055f, 0.123f, 0, 0.014f, k.Accent, Surface.Plastic);
                k.Barrel(-0.158f + i * 0.055f, -0.152f + i * 0.055f, 0.123f, 0, 0.0125f, ModelKit.Steel, Surface.Steel);
            }
            k.Cable(new(-0.2f, 0.11f, 0.034f), new(0.055f, 0.055f, 0.034f), 0.01f, 0.004f, k.Accent);
            k.Cable(new(-0.18f, 0.11f, -0.034f), new(0.13f, 0.052f, -0.034f), 0.012f, 0.004f, ModelKit.Black);
            k.Grip(-0.11f, 0.028f, 0.08f, 0.03f);
            k.Box(-0.275f, 0.075f, 0, 0.08f, 0.04f, 0.036f, ModelKit.Dark, Surface.Metal);
            k.Box(-0.315f, 0.06f, 0, 0.05f, 0.09f, 0.044f, k.Base, Surface.Paint);
            k.Box(-0.343f, 0.06f, 0, 0.014f, 0.1f, 0.048f, ModelKit.Black, Surface.Rubber);
        }

        static void Shotgun(ModelKit k)
        {
            foreach (int side in new[] { -1, 1 })
            {
                k.Barrel(-0.03f, 0.3f, 0.09f, side * 0.019f, 0.016f, ModelKit.Steel, Surface.Steel);
                k.Barrel(0.285f, 0.312f, 0.09f, side * 0.019f, 0.0195f, ModelKit.Dark, Surface.Metal);
                k.Barrel(0.31f, 0.3135f, 0.09f, side * 0.019f, 0.012f, k.Accent, Surface.Plastic, -1, 0.8f);
            }
            k.Box(0.12f, 0.109f, 0, 0.33f, 0.006f, 0.012f, ModelKit.Dark, Surface.Metal);
            k.Ball(new(0.28f, 0.115f, 0), Vector3.one * 0.0045f, k.Accent, Surface.Plastic, 1);
            foreach (float x in new[] { 0.02f, 0.25f }) k.Box(x, 0.09f, 0, 0.014f, 0.042f, 0.08f, ModelKit.Dark, Surface.Metal);
            // Wooden pump with grooves
            k.Box(0.135f, 0.066f, 0, 0.13f, 0.032f, 0.056f, ModelKit.Wood, Surface.Wood);
            for (int i = 0; i < 6; i++) k.Box(0.0875f + i * 0.019f, 0.066f, 0, 0.005f, 0.034f, 0.06f, ModelKit.Black, Surface.Rubber);
            // Body
            k.Box(-0.11f, 0.078f, 0, 0.18f, 0.066f, 0.062f, ModelKit.Dark, Surface.Metal);
            k.Plates(-0.1f, 0.085f, 0.031f, 0.1f, 0.026f, ModelKit.White, Surface.Tech);
            k.Strip(-0.1f, 0.064f, 0.0315f, 0.14f, 0.003f);
            foreach (float x in new[] { -0.18f, -0.04f }) { k.Screws(x, 0.1f, 0.031f, 0.0032f); k.Screws(x, 0.055f, 0.031f, 0.0032f); }
            // Capacitors, like on a big circuit board
            for (int i = 0; i < 3; i++)
            {
                float x = -0.17f + i * 0.055f;
                k.Pipe(new(x, 0.108f, 0), new(x, 0.152f, 0), 0.0185f, k.Accent, Surface.Plastic);
                k.Pipe(new(x, 0.15f, 0), new(x, 0.1545f, 0), 0.0165f, ModelKit.Steel, Surface.Steel);
                k.Ring(new(x, 0.113f, 0), Quaternion.identity, 0.0185f, 0.003f, ModelKit.Black, Surface.Rubber);
                k.Box(x, 0.13f, 0.0165f, 0.008f, 0.034f, 0.006f, ModelKit.Black, Surface.Plastic);
                k.Box(x, 0.1548f, 0, 0.022f, 0.0015f, 0.003f, ModelKit.Dark, Surface.Metal);
                k.Box(x, 0.1548f, 0, 0.003f, 0.0015f, 0.022f, ModelKit.Dark, Surface.Metal);
            }
            k.Cable(new(-0.03f, 0.105f, 0.03f), new(0.03f, 0.095f, 0.04f), -0.012f, 0.0035f, k.Accent);
            k.Cable(new(-0.03f, 0.105f, -0.03f), new(0.03f, 0.095f, -0.04f), -0.012f, 0.0035f, k.Accent);
            // Wooden stock
            k.Grip(-0.165f, 0.045f, 0.075f, 0.032f);
            k.Box(-0.245f, 0.066f, 0, 0.1f, 0.04f, 0.036f, ModelKit.Wood, Surface.Wood, 9);
            k.Box(-0.305f, 0.05f, 0, 0.07f, 0.074f, 0.04f, ModelKit.Wood, Surface.Wood, 5);
            k.Box(-0.343f, 0.047f, 0, 0.014f, 0.084f, 0.044f, ModelKit.Black, Surface.Rubber, 5);
            k.Screws(-0.3f, 0.052f, 0.02f);
        }

        static void Launcher(ModelKit k)
        {
            k.Barrel(-0.2f, 0.16f, 0.09f, 0, 0.056f, k.Base, Surface.Paint);
            foreach (float x in new[] { -0.19f, -0.07f, 0.06f }) k.Barrel(x - 0.012f, x + 0.012f, 0.09f, 0, 0.0615f, ModelKit.Dark, Surface.Metal);
            // The front opens like a flower and glows inside
            k.Barrel(0.15f, 0.215f, 0.09f, 0, 0.06f, ModelKit.Steel, Surface.Steel, 0.074f);
            k.Ring(0.215f, 0.09f, 0, 0.068f, 0.008f, ModelKit.Black, Surface.Rubber);
            k.Barrel(0.2f, 0.218f, 0.09f, 0, 0.06f, ModelKit.Black, Surface.Rubber);
            k.Barrel(0.217f, 0.221f, 0.09f, 0, 0.034f, k.Accent, Surface.Plastic, -1, 0.9f);
            for (int i = 0; i < 3; i++) k.Ring(0.2195f, 0.09f, 0, 0.042f + i * 0.008f, 0.0018f, k.Accent, Surface.Plastic, 0.5f);
            for (int i = 0; i < 6; i++)
            {
                float angle = (i + 0.5f) * Mathf.PI / 3;
                k.Barrel(0.08f, 0.155f, 0.09f + Mathf.Sin(angle) * 0.06f, Mathf.Cos(angle) * 0.06f, 0.007f, ModelKit.Copper, Surface.Copper);
            }
            // The end: a cap with a fan grill
            k.Barrel(-0.225f, -0.195f, 0.09f, 0, 0.048f, ModelKit.Black, Surface.Scuffed, 0.058f);
            for (int i = 1; i < 4; i++) k.Ring(-0.2255f, 0.09f, 0, i * 0.012f, 0.0018f, ModelKit.Steel, Surface.Steel);
            // Side box with electronics
            k.Plates(-0.005f, 0.09f, 0.057f, 0.1f, 0.05f, ModelKit.Dark, Surface.Metal);
            k.Plates(-0.005f, 0.09f, 0.06f, 0.08f, 0.034f, ModelKit.White, Surface.TechLight);
            foreach (float x in new[] { -0.05f, 0.04f }) { k.Screws(x, 0.108f, 0.06f, 0.0032f); k.Screws(x, 0.072f, 0.06f, 0.0032f); }
            k.Strip(-0.13f, 0.09f, 0.0555f, 0.07f, 0.006f);
            // Handle, rail and a display on top
            k.Rail(-0.17f, 0.05f, 0.15f, 0.028f);
            k.Box(-0.02f, 0.172f, 0, 0.055f, 0.034f, 0.036f, ModelKit.Black, Surface.Scuffed);
            k.Box(-0.0485f, 0.174f, 0, 0.003f, 0.024f, 0.028f, k.Accent, Surface.TechLight, 0, 0.6f);
            k.Grip(-0.08f, 0.032f, 0.085f, 0.034f);
            k.Box(0.075f, 0.018f, 0, 0.032f, 0.05f, 0.032f, ModelKit.Black, Surface.Rubber, 6);
            k.Cable(new(-0.17f, 0.045f, 0.045f), new(0.1f, 0.05f, 0.05f), 0.012f, 0.0045f, k.Accent);
        }

        static void Minigun(ModelKit k)
        {
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3, y = 0.1f + Mathf.Sin(angle) * 0.036f, z = Mathf.Cos(angle) * 0.036f;
                k.Barrel(-0.06f, 0.29f, y, z, 0.0115f, ModelKit.Steel, Surface.Steel);
                k.Barrel(0.285f, 0.306f, y, z, 0.0135f, ModelKit.Dark, Surface.Metal);
                k.Barrel(0.305f, 0.3075f, y, z, 0.008f, k.Accent, Surface.Plastic, -1, 0.8f);
            }
            k.Barrel(-0.06f, 0.27f, 0.1f, 0, 0.014f, ModelKit.Copper, Surface.Copper);
            foreach (float x in new[] { 0.05f, 0.16f, 0.265f })
            {
                k.Barrel(x - 0.007f, x + 0.007f, 0.1f, 0, 0.05f, ModelKit.Dark, Surface.Metal);
                k.Ring(x, 0.1f, 0, 0.05f, 0.004f, k.Accent, Surface.Paint);
            }
            // Motor
            k.Barrel(-0.18f, -0.05f, 0.1f, 0, 0.062f, k.Base, Surface.Paint);
            k.Barrel(-0.06f, -0.035f, 0.1f, 0, 0.068f, ModelKit.Black, Surface.Scuffed);
            k.Barrel(-0.19f, -0.17f, 0.1f, 0, 0.066f, ModelKit.Black, Surface.Scuffed);
            for (int i = 0; i < 10; i++)
            {
                float angle = i * Mathf.PI / 5;
                k.Barrel(-0.165f, -0.065f, 0.1f + Mathf.Sin(angle) * 0.063f, Mathf.Cos(angle) * 0.063f, 0.005f, ModelKit.Dark, Surface.Metal);
            }
            k.Ring(-0.115f, 0.1f, 0, 0.064f, 0.0035f, k.Accent, Surface.Plastic, 1);
            // Ammunition drum below, with a belt
            k.Pipe(new(-0.11f, 0.02f, -0.036f), new(-0.11f, 0.02f, 0.036f), 0.045f, ModelKit.Dark, Surface.Plate);
            foreach (int side in new[] { -1, 1 }) k.Ring(new(-0.11f, 0.02f, side * 0.036f), ModelKit.AlongZ, 0.032f, 0.003f, k.Accent, Surface.Plastic, 0.8f);
            k.Screws(-0.11f, 0.02f, 0.037f, 0.008f);
            // Body behind, with the handles
            k.Box(-0.235f, 0.09f, 0, 0.1f, 0.07f, 0.06f, ModelKit.Dark, Surface.Metal);
            k.Plates(-0.235f, 0.096f, 0.03f, 0.07f, 0.036f, ModelKit.White, Surface.Tech);
            k.Vents(-0.235f, 0.065f, 0.0305f, 6, 0.012f);
            k.Grip(-0.215f, 0.055f, 0.08f, 0.032f);
            k.Box(-0.295f, 0.085f, 0, 0.025f, 0.08f, 0.05f, ModelKit.Black, Surface.Rubber);
            // Carrying handle
            foreach (float x in new[] { -0.17f, -0.06f }) k.Pipe(new(x, 0.15f, 0), new(x, 0.188f, 0), 0.006f, ModelKit.Steel, Surface.Steel);
            k.Barrel(-0.18f, -0.05f, 0.19f, 0, 0.0095f, ModelKit.Black, Surface.Rubber);
            k.Cable(new(-0.2f, 0.12f, 0.032f), new(-0.05f, 0.08f, 0.068f), 0.01f, 0.004f, k.Accent);
        }
    }
}
