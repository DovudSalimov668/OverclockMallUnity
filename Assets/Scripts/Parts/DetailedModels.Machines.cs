using UnityEngine;

namespace OverclockMall
{
    public static partial class DetailedModels
    {
        static void Turret(ModelKit k)
        {
            for (int i = 0; i < 3; i++)
            {
                float angle = i * Mathf.PI * 2 / 3 + 0.4f;
                var way = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                k.Pipe(Vector3.up * 0.13f, way * 0.055f + Vector3.up * 0.07f, 0.009f, ModelKit.Dark, Surface.Metal);
                k.Pipe(way * 0.055f + Vector3.up * 0.07f, way * 0.095f + Vector3.up * 0.005f, 0.0065f, ModelKit.Steel, Surface.Steel);
                k.Pipe(way * 0.095f, way * 0.095f + Vector3.up * 0.008f, 0.014f, ModelKit.Black, Surface.Rubber);
            }
            k.Pipe(new(0, 0.125f, 0), new(0, 0.155f, 0), 0.03f, ModelKit.Dark, Surface.Metal);
            k.Ring(new(0, 0.145f, 0), Quaternion.identity, 0.031f, 0.003f, k.Accent, Surface.Plastic, 1);
            k.Box(0, 0.2f, 0, 0.13f, 0.08f, 0.085f, k.Base, Surface.Paint);
            k.Plates(-0.005f, 0.2f, 0.043f, 0.08f, 0.045f, ModelKit.White, Surface.Tech);
            k.Screws(0.05f, 0.225f, 0.043f);
            k.Vents(0.048f, 0.185f, 0.043f, 3, 0.025f, 0.009f);
            foreach (int side in new[] { -1, 1 })
            {
                k.Barrel(0.06f, 0.19f, 0.195f, side * 0.02f, 0.01f, ModelKit.Steel, Surface.Steel);
                k.Barrel(0.18f, 0.21f, 0.195f, side * 0.02f, 0.0135f, ModelKit.Black, Surface.Scuffed);
                k.Ring(0.1f, 0.195f, side * 0.02f, 0.0115f, 0.003f, k.Accent, Surface.Plastic, 1);
            }
            k.Barrel(0.055f, 0.075f, 0.228f, 0, 0.012f, k.Accent, Surface.Plastic, -1, 1);
            k.Rail(-0.05f, 0.05f, 0.243f, 0.024f);
        }

        static void Router(ModelKit k)
        {
            k.Box(0, 0.03f, 0, 0.25f, 0.045f, 0.15f, k.Base, Surface.Scuffed);
            k.Box(0, 0.055f, 0, 0.19f, 0.008f, 0.11f, ModelKit.Dark, Surface.Carbon);
            for (int i = 0; i < 9; i++) k.Box(-0.06f + i * 0.015f, 0.06f, 0.02f, 0.005f, 0.003f, 0.05f, Color.black, Surface.Rubber);
            k.Ring(new(0, 0.061f, -0.028f), Quaternion.identity, 0.018f, 0.0025f, k.Accent, Surface.Plastic, 1);
            for (int i = 0; i < 5; i++) k.Box(-0.09f + i * 0.02f, 0.035f, -0.0755f, 0.009f, 0.005f, 0.003f, k.Accent, Surface.Plastic, 0, 1);
            for (int i = 0; i < 3; i++) k.Box(0.045f + i * 0.026f, 0.028f, -0.0755f, 0.02f, 0.017f, 0.003f, Color.black, Surface.Rubber);
            foreach (float x in new[] { -0.1f, -0.034f, 0.034f, 0.1f })
            {
                k.Pipe(new(x, 0.03f, 0.075f), new(x, 0.065f, 0.082f), 0.009f, ModelKit.Dark, Surface.Metal);
                k.Pipe(new(x, 0.06f, 0.082f), new(x * 1.15f, 0.24f, 0.082f), 0.008f, ModelKit.Black, Surface.Rubber, 0.005f);
                k.Ball(new(x * 1.15f, 0.243f, 0.082f), Vector3.one * 0.006f, k.Accent, Surface.Plastic, 1);
            }
            foreach (int side in new[] { -1, 1 }) k.Box(side * 0.1f, 0.004f, 0, 0.03f, 0.008f, 0.12f, ModelKit.Black, Surface.Rubber);
        }

        static void Vacuum(ModelKit k)
        {
            k.Pipe(new(0, 0.012f, 0), new(0, 0.062f, 0), 0.165f, k.Base, Surface.Paint, -1, 36);
            k.Ring(new(0, 0.035f, 0), Quaternion.identity, 0.165f, 0.008f, ModelKit.Black, Surface.Rubber);
            k.Ring(new(0, 0.06f, 0), Quaternion.identity, 0.145f, 0.003f, k.Accent, Surface.Plastic, 1);
            k.Pipe(new(0, 0.06f, 0), new(0, 0.067f, 0), 0.125f, ModelKit.Black, Surface.Carbon, -1, 36);
            k.Pipe(new(0, 0.066f, 0.03f), new(0, 0.085f, 0.03f), 0.042f, ModelKit.Dark, Surface.Metal, 0.036f);
            k.Ring(new(0, 0.077f, 0.03f), Quaternion.identity, 0.039f, 0.003f, k.Accent, Surface.Plastic, 1);
            k.Box(0, 0.068f, -0.06f, 0.07f, 0.004f, 0.045f, ModelKit.White, Surface.Tech);
            foreach (int side in new[] { -1, 1 })
            {
                k.Ball(new(side * 0.035f, 0.045f, -0.163f), new(0.011f, 0.011f, 0.007f), k.Accent, Surface.Plastic, 1);
                k.Pipe(new(side * 0.075f, 0.066f, -0.045f), new(side * 0.075f, 0.071f, -0.045f), 0.011f, k.Accent, Surface.Plastic);
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI / 4;
                    Vector3 center = new(side * 0.12f, 0.008f, -0.115f);
                    k.Pipe(center, center + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * 0.05f, 0.002f, ModelKit.Steel, Surface.Plastic, -1, 6);
                }
            }
        }

        static void Decoy(ModelKit k)
        {
            k.Pipe(Vector3.zero, new(0, 0.03f, 0), 0.1f, k.Base, Surface.Metal, 0.08f, 24);
            k.Pipe(new(0, 0.03f, 0), new(0, 0.036f, 0), 0.055f, k.Accent, Surface.Plastic, -1, 24, 1);
            k.Ring(new(0, 0.032f, 0), Quaternion.identity, 0.066f, 0.006f, ModelKit.Steel, Surface.Steel);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3;
                k.Ball(new(Mathf.Cos(angle) * 0.088f, 0.018f, Mathf.Sin(angle) * 0.088f), Vector3.one * 0.006f, k.Accent, Surface.Plastic, 1);
            }
            // The hologram: a person made of rings of light
            for (int i = 0; i < 15; i++)
            {
                float t = i / 14f, y = 0.06f + t * 0.24f;
                k.Ring(new(0, y, 0), Quaternion.identity, 0.022f + 0.024f * Mathf.Sin(t * 2.6f), 0.0018f, k.Accent, Surface.Plastic, 0.9f);
            }
            for (int i = -3; i <= 3; i++) k.Ring(new(0, 0.375f + i * 0.0105f, 0), Quaternion.identity, Mathf.Sqrt(0.0016f - i * i * 0.00011f), 0.0018f, k.Accent, Surface.Plastic, 0.9f);
        }
    }
}
