using UnityEngine;

namespace OverclockMall
{
    public static partial class DetailedModels
    {
        static void BatteryPack(ModelKit k)
        {
            k.Box(0, 0.16f, 0.015f, 0.25f, 0.29f, 0.1f, k.Base, Surface.Rubber);
            foreach (float y in new[] { 0.035f, 0.275f }) k.Box(0, y, -0.03f, 0.26f, 0.04f, 0.075f, ModelKit.Dark, Surface.Metal);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.087f + i * 0.058f;
                k.Pipe(new(x, 0.05f, -0.055f), new(x, 0.235f, -0.055f), 0.0255f, k.Accent, Surface.Plastic);
                k.Pipe(new(x, 0.233f, -0.055f), new(x, 0.253f, -0.055f), 0.01f, ModelKit.Steel, Surface.Steel);
                k.Ring(new(x, 0.09f, -0.055f), Quaternion.identity, 0.0255f, 0.003f, ModelKit.Black, Surface.Rubber);
                k.Box(x, 0.16f, -0.08f, 0.02f, 0.06f, 0.004f, ModelKit.White, Surface.TechLight);
                k.Box(x, 0.275f, -0.069f, 0.03f, 0.008f, 0.004f, k.Accent, Surface.Plastic, 0, i < 3 ? 1 : 0);
                if (i > 0) k.Cable(new(x - 0.058f, 0.25f, -0.055f), new(x, 0.25f, -0.055f), -0.014f, 0.004f, Color.red);
            }
            foreach (int side in new[] { -1, 1 }) k.Box(side * 0.07f, 0.16f, 0.07f, 0.035f, 0.28f, 0.014f, ModelKit.Black, Surface.Fabric);
        }

        static void SpareArm(ModelKit k)
        {
            k.Box(-0.2f, 0.045f, 0, 0.08f, 0.085f, 0.09f, ModelKit.Dark, Surface.Metal);
            k.Plates(-0.2f, 0.045f, 0.045f, 0.05f, 0.05f, ModelKit.White, Surface.Tech);
            foreach (int side in new[] { -1, 1 })
            {
                k.Barrel(-0.16f, 0.03f, 0.045f + side * 0.016f, 0, 0.01f, ModelKit.Steel, Surface.Steel);
                k.Barrel(-0.09f, -0.02f, 0.045f, side * 0.024f, 0.011f, k.Accent, Surface.Paint);
                k.Barrel(0.06f, 0.18f, 0.045f, side * 0.014f, 0.009f, k.Base, Surface.Steel);
                // Two fingers with joints
                k.Pipe(new(0.2f, 0.045f, side * 0.018f), new(0.24f, 0.045f, side * 0.04f), 0.009f, ModelKit.Dark, Surface.Metal);
                k.Pipe(new(0.24f, 0.045f, side * 0.04f), new(0.285f, 0.045f, side * 0.016f), 0.009f, ModelKit.Steel, Surface.Steel, 0.004f);
                k.Pipe(new(0.24f, 0.033f, side * 0.04f), new(0.24f, 0.057f, side * 0.04f), 0.011f, k.Accent, Surface.Paint);
            }
            k.Pipe(new(0.045f, 0.045f, -0.034f), new(0.045f, 0.045f, 0.034f), 0.034f, ModelKit.Dark, Surface.Metal);
            k.Pipe(new(0.045f, 0.045f, -0.037f), new(0.045f, 0.045f, 0.037f), 0.018f, k.Accent, Surface.Plastic, -1, 16, 0.8f);
            k.Barrel(0.175f, 0.205f, 0.045f, 0, 0.028f, ModelKit.Dark, Surface.Metal);
            k.Cable(new(-0.17f, 0.09f, 0), new(0.19f, 0.07f, 0), -0.02f, 0.004f, k.Accent);
        }

        static void Rucksack(ModelKit k)
        {
            k.Box(0, 0.17f, 0, 0.22f, 0.31f, 0.12f, k.Base, Surface.Fabric);
            foreach (int side in new[] { -1, 1 })
            {
                foreach (int back in new[] { -1, 1 }) k.Pipe(new(side * 0.115f, 0.01f, back * 0.062f), new(side * 0.115f, 0.335f, back * 0.062f), 0.008f, ModelKit.Steel, Surface.Steel);
                k.Box(side * 0.075f, 0.17f, 0.078f, 0.035f, 0.28f, 0.014f, ModelKit.Black, Surface.Fabric);
                k.Box(side * 0.055f, 0.32f, -0.064f, 0.018f, 0.06f, 0.008f, ModelKit.Black, Surface.Rubber);
                k.Box(side * 0.055f, 0.3f, -0.07f, 0.024f, 0.014f, 0.006f, k.Accent, Surface.Gold);
            }
            k.Box(0, 0.335f, -0.004f, 0.24f, 0.03f, 0.135f, k.Accent, Surface.Fabric);
            k.Box(0, 0.12f, -0.072f, 0.16f, 0.13f, 0.03f, k.Base, Surface.Fabric);
            k.Box(0, 0.187f, -0.074f, 0.165f, 0.01f, 0.034f, k.Accent, Surface.Plastic, 0, 0.7f);
            k.Box(0, 0.12f, -0.089f, 0.07f, 0.05f, 0.004f, ModelKit.White, Surface.Tech);
            k.Pipe(new(-0.12f, 0.375f, 0), new(0.12f, 0.375f, 0), 0.022f, ModelKit.Dark, Surface.Fabric);
        }

        static void Grenade(ModelKit k)
        {
            k.Ball(new(0, 0.075f, 0), Vector3.one * 0.06f, k.Accent, Surface.Plastic, 0.7f);
            k.Pipe(new(0, 0.012f, 0), new(0, 0.035f, 0), 0.042f, ModelKit.Dark, Surface.Metal, 0.056f);
            k.Pipe(new(0, 0.115f, 0), new(0, 0.138f, 0), 0.056f, ModelKit.Dark, Surface.Metal, 0.036f);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3;
                var way = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                k.Pipe(way * 0.058f + Vector3.up * 0.03f, way * 0.058f + Vector3.up * 0.12f, 0.0095f, k.Base, Surface.Paint);
            }
            foreach (float y in new[] { 0.035f, 0.075f, 0.115f }) k.Ring(new(0, y, 0), Quaternion.identity, 0.062f, 0.0045f, ModelKit.Steel, Surface.Steel);
            k.Pipe(new(0, 0.135f, 0), new(0, 0.162f, 0), 0.018f, ModelKit.Steel, Surface.Steel);
            k.Box(0.022f, 0.166f, 0, 0.062f, 0.007f, 0.018f, ModelKit.Dark, Surface.Metal, -8);
            k.Box(0.057f, 0.132f, 0, 0.007f, 0.06f, 0.018f, ModelKit.Dark, Surface.Metal, 12);
            k.Ring(new(-0.03f, 0.152f, 0), ModelKit.AlongZ, 0.015f, 0.0025f, ModelKit.Steel, Surface.Steel);
        }

        static void Scanner(ModelKit k)
        {
            k.Box(0, 0.1f, 0, 0.13f, 0.2f, 0.028f, k.Base, Surface.Paint);
            k.Box(0, 0.128f, -0.015f, 0.112f, 0.115f, 0.004f, ModelKit.Black, Surface.Scuffed);
            k.Box(0, 0.128f, -0.018f, 0.1f, 0.103f, 0.003f, new Color(0.02f, 0.1f, 0.12f), Surface.Plastic);
            for (int i = 1; i < 4; i++) k.Ring(new(0, 0.128f, -0.02f), ModelKit.AlongZ, i * 0.0145f, 0.001f, k.Accent, Surface.Plastic, 1);
            k.Box(0, 0.128f, -0.02f, 0.095f, 0.0015f, 0.001f, k.Accent, Surface.Plastic, 35, 1);
            k.Ball(new(0.02f, 0.145f, -0.02f), new(0.004f, 0.004f, 0.002f), Color.red, Surface.Plastic, 1);
            for (int i = 0; i < 6; i++) k.Box(-0.035f + i % 3 * 0.035f, 0.048f - i / 3 * 0.024f, -0.016f, 0.024f, 0.014f, 0.007f, i == 0 ? k.Accent : ModelKit.Black, Surface.Rubber);
            foreach (int side in new[] { -1, 1 })
            {
                k.Box(side * 0.066f, 0.1f, 0, 0.012f, 0.16f, 0.034f, ModelKit.Black, Surface.Rubber);
                k.Pipe(new(side * 0.045f, 0.195f, 0), new(side * 0.052f, 0.315f, 0), 0.006f, ModelKit.Black, Surface.Rubber, 0.004f);
                k.Ball(new(side * 0.052f, 0.315f, 0), Vector3.one * 0.0065f, k.Accent, Surface.Plastic, 1);
            }
        }
    }
}
