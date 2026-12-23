using UnityEngine;

namespace OverclockMall
{
    public static partial class DetailedModels
    {
        // Solar cells with thin silver lines, on the front of a flat plate.
        static void SolarCells(ModelKit k, float x, float y, float z, int columns, int rows, float size)
        {
            for (int c = 0; c < columns; c++)
                for (int r = 0; r < rows; r++)
                {
                    float px = x + (c - (columns - 1) / 2f) * size, py = y + (r - (rows - 1) / 2f) * size;
                    k.Box(px, py, z, size * 0.92f, size * 0.92f, 0.004f, k.Base, Surface.Paint);
                    foreach (int side in new[] { -1, 1 }) k.Box(px + side * size * 0.2f, py, z - 0.0025f, 0.0016f, size * 0.9f, 0.001f, ModelKit.Steel, Surface.Steel);
                    k.Box(px, py, z - 0.0025f, size * 0.9f, 0.0016f, 0.001f, k.Accent, Surface.Plastic, 0, 0.6f);
                }
        }

        static void Shield(ModelKit k)
        {
            k.Box(0, 0.215f, 0, 0.36f, 0.41f, 0.014f, ModelKit.Dark, Surface.Metal);
            SolarCells(k, 0, 0.215f, -0.01f, 4, 5, 0.076f);
            foreach (int side in new[] { -1, 1 })
            {
                k.Box(side * 0.18f, 0.215f, -0.004f, 0.02f, 0.43f, 0.03f, ModelKit.Steel, Surface.Steel);
                k.Box(0, 0.215f + side * 0.205f, -0.004f, 0.36f, 0.02f, 0.03f, ModelKit.Steel, Surface.Steel);
                foreach (int up in new[] { -1, 1 })
                {
                    k.Box(side * 0.172f, 0.215f + up * 0.197f, -0.006f, 0.05f, 0.05f, 0.036f, ModelKit.Black, Surface.Rubber);
                    k.Pipe(new(side * 0.172f, 0.215f + up * 0.197f, -0.02f), new(side * 0.172f, 0.215f + up * 0.197f, -0.028f), 0.009f, k.Accent, Surface.Gold, -1, 6);
                }
                k.Box(side * 0.05f, 0.215f, 0.02f, 0.02f, 0.03f, 0.03f, ModelKit.Dark, Surface.Metal);
            }
            k.Pipe(new(0, 0.215f, -0.01f), new(0, 0.215f, -0.03f), 0.042f, ModelKit.Dark, Surface.Metal, 0.034f);
            k.Ring(new(0, 0.215f, -0.028f), ModelKit.AlongZ, 0.03f, 0.004f, k.Accent, Surface.Plastic, 1);
            k.Pipe(new(-0.06f, 0.215f, 0.036f), new(0.06f, 0.215f, 0.036f), 0.009f, ModelKit.Black, Surface.Rubber);
        }

        static void Greaves(ModelKit k)
        {
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 0.068f;
                k.Pipe(new(x, 0.03f, 0), new(x, 0.28f, 0), 0.042f, ModelKit.Black, Surface.Fabric, 0.05f);
                k.Box(x, 0.16f, -0.045f, 0.066f, 0.2f, 0.016f, k.Base, Surface.Paint);
                k.Box(x, 0.16f, -0.054f, 0.032f, 0.14f, 0.004f, ModelKit.White, Surface.Tech);
                foreach (float y in new[] { 0.07f, 0.12f, 0.2f, 0.25f }) k.Ring(new(x, y, 0), Quaternion.identity, 0.05f, 0.0055f, ModelKit.Copper, Surface.Copper);
                k.Ring(new(x, 0.16f, 0), Quaternion.identity, 0.048f, 0.004f, k.Accent, Surface.Plastic, 1);
                // Knee and foot
                k.Ball(new(x, 0.285f, -0.03f), new(0.038f, 0.03f, 0.03f), ModelKit.Steel, Surface.Steel);
                k.Box(x, 0.018f, -0.014f, 0.09f, 0.036f, 0.12f, ModelKit.Dark, Surface.Plate);
                k.Box(x, 0.004f, -0.014f, 0.096f, 0.01f, 0.126f, ModelKit.Black, Surface.Rubber);
                k.Pipe(new(x, 0.025f, 0.05f), new(x, 0.21f, 0.055f), 0.007f, ModelKit.Steel, Surface.Steel);
            }
        }

        static void Jetpack(ModelKit k)
        {
            k.Box(0, 0.18f, 0.015f, 0.2f, 0.25f, 0.09f, k.Base, Surface.Paint);
            k.Box(0, 0.18f, -0.034f, 0.05f, 0.2f, 0.012f, ModelKit.White, Surface.Tech);
            k.Box(0, 0.292f, -0.034f, 0.08f, 0.016f, 0.014f, k.Accent, Surface.Plastic, 0, 1);
            foreach (int side in new[] { -1, 1 })
            {
                foreach (float y in new[] { 0.12f, 0.235f }) Fan(k, side * 0.076f, y, -0.05f, 0.05f);
                k.Pipe(new(side * 0.075f, 0.075f, 0.02f), new(side * 0.075f, 0.035f, 0.02f), 0.026f, ModelKit.Steel, Surface.Steel, 0.042f);
                k.Pipe(new(side * 0.075f, 0.04f, 0.02f), new(side * 0.075f, 0.033f, 0.02f), 0.032f, k.Accent, Surface.Plastic, -1, 16, 1);
                k.Cable(new(side * 0.1f, 0.29f, 0), new(side * 0.1f, 0.08f, 0.055f), -0.01f, 0.005f, ModelKit.Black);
                k.Box(side * 0.06f, 0.19f, 0.068f, 0.03f, 0.25f, 0.014f, ModelKit.Black, Surface.Fabric);
            }
        }

        static void Wings(ModelKit k)
        {
            k.Box(0, 0.12f, 0.01f, 0.07f, 0.22f, 0.07f, ModelKit.Dark, Surface.Metal);
            k.Box(0, 0.12f, -0.028f, 0.045f, 0.15f, 0.008f, ModelKit.White, Surface.Tech);
            k.Box(0, 0.215f, -0.028f, 0.04f, 0.012f, 0.01f, k.Accent, Surface.Plastic, 0, 1);
            foreach (int side in new[] { -1, 1 })
            {
                k.Pipe(new(side * 0.03f, 0.13f, 0), new(side * 0.285f, 0.235f, 0), 0.009f, ModelKit.Steel, Surface.Steel, 0.005f);
                k.Ball(new(side * 0.042f, 0.135f, 0), Vector3.one * 0.022f, ModelKit.Black, Surface.Rubber);
                // Four feathers of solar cells, the outer ones hang lower
                for (int i = 0; i < 4; i++)
                {
                    float x = side * (0.085f + i * 0.056f), y = 0.1f + i * 0.03f, height = 0.15f - i * 0.018f;
                    k.Box(x, y, 0.004f, 0.052f, height, 0.008f, ModelKit.Dark, Surface.Metal, side * 12);
                    k.Box(x, y, -0.002f, 0.045f, height - 0.01f, 0.006f, k.Base, Surface.Paint, side * 12);
                    k.Box(x, y, -0.006f, 0.0025f, height - 0.02f, 0.003f, k.Accent, Surface.Plastic, side * 12, 1);
                }
            }
        }
    }
}
