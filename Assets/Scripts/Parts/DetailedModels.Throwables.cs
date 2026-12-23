using UnityEngine;

namespace OverclockMall
{
    // Small things you throw or use once. The front looks to -Z.
    public static partial class DetailedModels
    {
        static readonly Color Smoke = PartCatalog.ParseColor("#8a8f99"), Blue = PartCatalog.ParseColor("#1b6fe0");

        /// <summary>A round shape made of slices, like on a potter's wheel. Every point is (radius, height).</summary>
        static void Turned(ModelKit k, Color color, Surface surface, params Vector2[] points)
        {
            for (int i = 1; i < points.Length; i++)
                k.Pipe(Vector3.up * points[i - 1].y, Vector3.up * points[i].y, points[i - 1].x, color, surface, points[i].x, 24);
        }

        static Vector3 Around(float degrees) => Quaternion.Euler(0, degrees, 0) * Vector3.back;

        static void SmokeBomb(ModelKit k)
        {
            Turned(k, k.Base, Surface.Paint, new(0.044f, 0), new(0.05f, 0.008f), new(0.05f, 0.145f), new(0.036f, 0.16f));
            foreach (float y in new[] { 0.012f, 0.05f, 0.138f }) k.Ring(new(0, y, 0), Quaternion.identity, 0.05f, 0.003f, ModelKit.Steel, Surface.Steel);
            k.Pipe(new(0, 0.085f, 0), new(0, 0.115f, 0), 0.0508f, k.Accent, Surface.Paint, -1, 24);
            k.Box(0, 0.1f, -0.0505f, 0.032f, 0.02f, 0.003f, ModelKit.White, Surface.TechLight);
            // Holes where the smoke comes out
            for (int i = 0; i < 8; i++)
            {
                var way = Around(i * 45 + 22);
                k.Pipe(way * 0.046f + Vector3.up * 0.068f, way * 0.0515f + Vector3.up * 0.068f, 0.006f, Color.black, Surface.Rubber, -1, 8);
            }
            k.Pipe(new(0, 0.158f, 0), new(0, 0.178f, 0), 0.018f, ModelKit.Steel, Surface.Steel);
            k.Box(0.018f, 0.18f, 0, 0.055f, 0.006f, 0.016f, ModelKit.Dark, Surface.Metal, -8);
            k.Box(0.051f, 0.143f, 0, 0.006f, 0.065f, 0.016f, ModelKit.Dark, Surface.Metal, 8);
            k.Ring(new(-0.03f, 0.17f, 0), ModelKit.AlongZ, 0.014f, 0.0024f, ModelKit.Steel, Surface.Steel);
            foreach (var puff in new[] { new Vector4(0.02f, 0.207f, 0, 0.02f), new(-0.008f, 0.225f, 0.012f, 0.024f), new(0.014f, 0.25f, -0.006f, 0.018f) })
                k.Ball(puff, Vector3.one * puff.w, Smoke, Surface.Fabric);
        }

        static void BlueScreenBomb(ModelKit k)
        {
            // An old monitor with a fuse
            k.Box(0, 0.082f, -0.02f, 0.2f, 0.14f, 0.09f, k.Base, Surface.Plastic);
            k.Box(0, 0.082f, 0.045f, 0.15f, 0.105f, 0.07f, k.Base, Surface.Plastic);
            k.Box(0, 0.006f, 0, 0.13f, 0.012f, 0.11f, ModelKit.Dark, Surface.Plastic);
            k.Box(0, 0.088f, -0.065f, 0.17f, 0.112f, 0.006f, ModelKit.Black, Surface.Scuffed);
            k.Box(0, 0.088f, -0.068f, 0.155f, 0.098f, 0.004f, Blue, Surface.Plastic, 0, 0.8f);
            // The sad face and lines of text
            foreach (float y in new[] { 0.1f, 0.118f }) k.Box(-0.055f, y, -0.071f, 0.007f, 0.007f, 0.002f, Color.white, Surface.Plastic, 0, 1);
            k.Box(-0.037f, 0.109f, -0.071f, 0.005f, 0.022f, 0.002f, Color.white, Surface.Plastic, 0, 1);
            foreach (int side in new[] { -1, 1 }) k.Box(-0.032f, 0.109f + side * 0.013f, -0.071f, 0.011f, 0.005f, 0.002f, Color.white, Surface.Plastic, side * 40, 1);
            for (int i = 0; i < 4; i++) k.Box(-0.06f + (0.115f - i * 0.02f) / 2, 0.08f - i * 0.01f, -0.071f, 0.115f - i * 0.02f, 0.004f, 0.002f, Color.white, Surface.Plastic, 0, 0.8f);
            for (int i = 0; i < 3; i++) k.Pipe(new(0.05f + i * 0.015f, 0.022f, -0.063f), new(0.05f + i * 0.015f, 0.022f, -0.07f), 0.0045f, i == 0 ? k.Accent : ModelKit.Dark, Surface.Plastic, -1, 8);
            for (int i = 0; i < 6; i++) k.Box(-0.045f + i * 0.018f, 0.09f, 0.0805f, 0.008f, 0.06f, 0.003f, Color.black, Surface.Rubber);
            k.Pipe(new(0, 0.15f, 0), new(0, 0.168f, 0), 0.02f, ModelKit.Dark, Surface.Metal);
            k.Cable(new(0, 0.168f, 0), new(0.05f, 0.2f, 0), -0.018f, 0.004f, ModelKit.Copper);
            k.Ball(new(0.05f, 0.2f, 0), Vector3.one * 0.01f, k.Accent, Surface.Plastic, 1);
        }

        static void Injector(ModelKit k)
        {
            const float y = 0.035f;
            k.Barrel(-0.075f, 0.065f, y, 0, 0.02f, k.Accent, Surface.Plastic, -1, 0.7f);
            foreach (float x in new[] { -0.075f, -0.04f, -0.005f, 0.03f, 0.065f }) k.Ring(x, y, 0, 0.0205f, 0.0025f, ModelKit.Steel, Surface.Steel);
            for (int i = 0; i < 3; i++)
            {
                var way = Quaternion.Euler(i * 120, 0, 0) * Vector3.up * 0.0235f + Vector3.up * y;
                k.Pipe(new Vector3(-0.08f, way.y, way.z), new Vector3(0.07f, way.y, way.z), 0.0035f, k.Base, Surface.Paint, -1, 8);
            }
            // The needle
            k.Barrel(0.065f, 0.08f, y, 0, 0.022f, ModelKit.Dark, Surface.Metal);
            k.Barrel(0.08f, 0.1f, y, 0, 0.016f, ModelKit.Steel, Surface.Steel, 0.006f);
            k.Barrel(0.1f, 0.16f, y, 0, 0.0025f, ModelKit.Steel, Surface.Steel, 0.0006f);
            // Handle, plunger and dial
            k.Box(-0.085f, y, 0, 0.01f, 0.07f, 0.03f, ModelKit.Black, Surface.Scuffed);
            k.Barrel(-0.135f, -0.085f, y, 0, 0.007f, ModelKit.Steel, Surface.Steel);
            k.Barrel(-0.147f, -0.135f, y, 0, 0.02f, k.Base, Surface.Rubber);
            k.Pipe(new(-0.02f, y + 0.02f, 0), new(-0.02f, y + 0.036f, 0), 0.013f, ModelKit.Dark, Surface.Metal);
            k.Pipe(new(-0.02f, y + 0.036f, 0), new(-0.02f, y + 0.038f, 0), 0.0105f, Color.white, Surface.Plastic);
            k.Box(-0.018f, y + 0.0385f, 0, 0.012f, 0.0015f, 0.002f, Color.red, Surface.Plastic, 0, 0.6f);
            k.Cable(new(-0.06f, y + 0.022f, 0), new(0.072f, y + 0.02f, 0.006f), -0.012f, 0.0028f, k.Accent);
        }

        static void PowerBank(ModelKit k)
        {
            k.Box(0, 0.026f, 0, 0.18f, 0.04f, 0.1f, k.Base, Surface.Plastic);
            foreach (int side in new[] { -1, 1 })
            {
                k.Box(side * 0.086f, 0.026f, 0, 0.018f, 0.05f, 0.108f, ModelKit.Black, Surface.Rubber);
                // Two paddles like on a defibrillator
                k.Box(side * 0.045f, 0.051f, 0.018f, 0.045f, 0.01f, 0.045f, ModelKit.Dark, Surface.Metal);
                k.Box(side * 0.045f, 0.066f, 0.018f, 0.014f, 0.022f, 0.04f, Color.red, Surface.Rubber);
                k.Cable(new(side * 0.045f, 0.06f, 0.036f), new(side * 0.01f, 0.03f, 0.052f), -0.012f, 0.003f, ModelKit.Black);
            }
            // The cross, charge lights and sockets
            k.Box(0, 0.048f, 0.018f, 0.008f, 0.004f, 0.026f, Color.red, Surface.Plastic, 0, 0.8f);
            k.Box(0, 0.048f, 0.018f, 0.026f, 0.004f, 0.008f, Color.red, Surface.Plastic, 0, 0.8f);
            for (int i = 0; i < 5; i++) k.Box(-0.044f + i * 0.022f, 0.047f, -0.032f, 0.015f, 0.004f, 0.009f, k.Accent, Surface.Plastic, 0, i < 4 ? 1 : 0);
            foreach (float x in new[] { -0.045f, -0.01f })
            {
                k.Box(x, 0.026f, -0.05f, 0.024f, 0.012f, 0.004f, ModelKit.Steel, Surface.Steel);
                k.Box(x, 0.026f, -0.052f, 0.018f, 0.006f, 0.002f, Color.black, Surface.Rubber);
            }
            k.Box(0.042f, 0.026f, -0.051f, 0.04f, 0.018f, 0.003f, ModelKit.White, Surface.Tech);
        }
    }
}
