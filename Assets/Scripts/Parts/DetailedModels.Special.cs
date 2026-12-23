using UnityEngine;

namespace OverclockMall
{
    public static partial class DetailedModels
    {
        // Throws old CDs.
        static void DiskThrower(ModelKit k)
        {
            k.Box(-0.01f, 0.055f, 0, 0.2f, 0.022f, 0.07f, ModelKit.Dark, Surface.Metal);
            k.Box(-0.01f, 0.1f, 0, 0.17f, 0.012f, 0.06f, k.Base, Surface.Paint);
            for (int i = 0; i < 4; i++)
            {
                float y = 0.071f + i * 0.0062f;
                k.Pipe(new(0.03f, y, 0), new(0.03f, y + 0.002f, 0), 0.075f, i % 2 == 0 ? k.Accent : ModelKit.Steel, Surface.Steel, -1, 32);
            }
            k.Pipe(new(0.03f, 0.05f, 0), new(0.03f, 0.112f, 0), 0.012f, ModelKit.Copper, Surface.Copper);
            k.Ring(new(0.03f, 0.108f, 0), Quaternion.identity, 0.022f, 0.004f, k.Accent, Surface.Plastic, 1);
            foreach (int side in new[] { -1, 1 })
            {
                k.Pipe(new(0.105f, 0.045f, side * 0.045f), new(0.105f, 0.108f, side * 0.045f), 0.009f, ModelKit.Black, Surface.Rubber);
                k.Box(-0.075f, 0.078f, side * 0.029f, 0.05f, 0.035f, 0.01f, k.Base, Surface.Paint);
            }
            k.Plates(-0.05f, 0.055f, 0.035f, 0.08f, 0.012f, ModelKit.White, Surface.Tech);
            k.Strip(0.04f, 0.055f, 0.0355f, 0.07f);
            k.Screws(-0.095f, 0.055f, 0.036f, 0.003f);
            k.Grip(-0.06f, 0.044f, 0.075f, 0.03f);
        }

        // The bow lies flat, its string runs to the side (Z).
        static void Bow(ModelKit k)
        {
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 last = new(0.06f, 0.03f, side * 0.04f);
                for (int i = 1; i <= 7; i++)
                {
                    float t = i / 7f;
                    Vector3 next = new(0.06f + 0.05f * Mathf.Sin(t * 2.2f) - 0.13f * t * t, 0.03f, side * (0.04f + 0.19f * t));
                    k.Pipe(last, next, 0.011f - t * 0.005f, i % 2 == 0 ? k.Base : ModelKit.Dark, i % 2 == 0 ? Surface.Steel : Surface.Metal);
                    k.Ball(next, Vector3.one * (0.0125f - t * 0.005f), ModelKit.Steel, Surface.Steel);
                    last = next;
                }
                k.Pipe(last, new(-0.12f, 0.034f, 0), 0.0016f, k.Accent, Surface.Plastic, -1, 6, 1); // the string is made of light
                k.Ball(last, Vector3.one * 0.009f, k.Accent, Surface.Plastic, 0.8f);
                k.Ring(new(0.068f, 0.03f, side * 0.075f), ModelKit.AlongZ, 0.0125f, 0.004f, ModelKit.Copper, Surface.Copper);
                k.Ring(new(0.071f, 0.03f, side * 0.088f), ModelKit.AlongZ, 0.012f, 0.004f, ModelKit.Copper, Surface.Copper);
            }
            k.Pipe(new(0.055f, 0.03f, -0.045f), new(0.055f, 0.03f, 0.045f), 0.016f, ModelKit.Black, Surface.Rubber);
            k.Box(-0.02f, 0.02f, 0, 0.17f, 0.018f, 0.026f, k.Base, Surface.Metal);
            k.Plates(-0.03f, 0.02f, 0.0135f, 0.09f, 0.011f, ModelKit.White, Surface.Tech);
            // The arrow: an antenna
            k.Barrel(-0.13f, 0.2f, 0.036f, 0, 0.0035f, ModelKit.Steel, Surface.Steel);
            k.Barrel(0.195f, 0.235f, 0.036f, 0, 0.0095f, k.Accent, Surface.Plastic, 0.0005f, 0.8f);
            for (int i = 0; i < 4; i++) k.Pipe(new(0.12f + i * 0.02f, 0.036f, -0.024f + i * 0.004f), new(0.12f + i * 0.02f, 0.036f, 0.024f - i * 0.004f), 0.0018f, ModelKit.Copper, Surface.Copper, -1, 8);
            k.Grip(-0.075f, 0.012f, 0.07f, 0.026f);
        }

        // The jackpot weapon: two reactors in one gun.
        static void TwinCannon(ModelKit k)
        {
            foreach (int side in new[] { -1, 1 })
            {
                float z = side * 0.058f;
                k.Barrel(-0.1f, 0.27f, 0.1f, z, 0.026f, ModelKit.Dark, Surface.Metal);
                k.Barrel(0.255f, 0.298f, 0.1f, z, 0.031f, k.Accent, Surface.Gold, 0.036f);
                k.Barrel(0.296f, 0.3f, 0.1f, z, 0.024f, k.Accent, Surface.Plastic, -1, 1);
                for (int i = 0; i < 5; i++) k.Ring(0.04f + i * 0.042f, 0.1f, z, 0.028f, 0.005f, i % 2 == 0 ? k.Accent : ModelKit.Copper, i % 2 == 0 ? Surface.Gold : Surface.Copper);
                k.Ball(new(-0.13f, 0.1f, z), new(0.055f, 0.045f, 0.045f), k.Accent, Surface.Plastic, 0.7f);
                for (int i = 0; i < 3; i++) k.Ring(-0.16f + i * 0.03f, 0.1f, z, i == 1 ? 0.047f : 0.041f, 0.0045f, ModelKit.Steel, Surface.Steel);
                k.Barrel(-0.2f, -0.17f, 0.1f, z, 0.034f, ModelKit.Black, Surface.Scuffed);
                k.Cable(new(-0.19f, 0.13f, z), new(0.03f, 0.13f, z), -0.03f, 0.005f, k.Accent);
            }
            k.Box(-0.02f, 0.1f, 0, 0.32f, 0.05f, 0.06f, k.Base, Surface.Paint);
            k.Box(-0.02f, 0.128f, 0, 0.2f, 0.008f, 0.045f, ModelKit.White, Surface.Tech);
            k.Rail(-0.1f, 0.1f, 0.136f, 0.02f);
            k.Box(-0.02f, 0.066f, 0, 0.24f, 0.022f, 0.1f, ModelKit.Dark, Surface.Plate);
            k.Box(0.02f, 0.052f, 0, 0.14f, 0.004f, 0.06f, k.Accent, Surface.Plastic, 0, 0.8f);
            k.Grip(-0.09f, 0.058f, 0.085f, 0.034f);
            k.Box(-0.24f, 0.09f, 0, 0.08f, 0.05f, 0.07f, k.Accent, Surface.Gold);
            k.Box(-0.285f, 0.085f, 0, 0.018f, 0.09f, 0.08f, ModelKit.Black, Surface.Rubber);
        }

        static void LaserPointer(ModelKit k)
        {
            k.Barrel(-0.1f, 0.08f, 0.022f, 0, 0.014f, k.Base, Surface.Steel);
            k.Barrel(0.078f, 0.125f, 0.022f, 0, 0.0165f, k.Accent, Surface.Gold);
            k.Barrel(0.123f, 0.138f, 0.022f, 0, 0.0165f, k.Accent, Surface.Gold, 0.01f);
            k.Barrel(0.137f, 0.14f, 0.022f, 0, 0.007f, Color.red, Surface.Plastic, -1, 1);
            for (int i = 0; i < 9; i++) k.Ring(-0.07f + i * 0.007f, 0.022f, 0, 0.014f, 0.0018f, ModelKit.Black, Surface.Rubber);
            foreach (float x in new[] { -0.08f, 0.005f, 0.075f }) k.Ring(x, 0.022f, 0, 0.0145f, 0.003f, k.Accent, Surface.Gold);
            k.Box(0.035f, 0.036f, 0, 0.03f, 0.008f, 0.012f, ModelKit.Black, Surface.Scuffed);
            k.Pipe(new(0.035f, 0.038f, 0), new(0.035f, 0.043f, 0), 0.0045f, Color.red, Surface.Plastic, -1, 16, 0.7f);
            k.Barrel(-0.112f, -0.098f, 0.022f, 0, 0.011f, k.Accent, Surface.Gold);
            k.Ring(new(-0.118f, 0.022f, 0), ModelKit.AlongZ, 0.008f, 0.0016f, ModelKit.Steel, Surface.Steel);
        }
    }
}
