using UnityEngine;

namespace OverclockMall
{
    public static partial class DetailedModels
    {
        static readonly Color Board = PartCatalog.ParseColor("#1d5e3a");

        /// <summary>Electronics that melted into one lump.</summary>
        static void Blob(ModelKit k)
        {
            foreach (var lump in new[] { new Vector4(0, 0.055f, 0, 0.105f), new(0.07f, 0.05f, 0.03f, 0.07f), new(-0.075f, 0.04f, -0.03f, 0.065f), new(0.02f, 0.09f, -0.02f, 0.06f), new(-0.03f, 0.045f, 0.07f, 0.06f) })
                k.Ball(lump, new(lump.w, lump.w * 0.62f, lump.w), k.Base, Surface.Rubber);
            k.Box(-0.045f, 0.1f, -0.03f, 0.075f, 0.005f, 0.06f, Board, Surface.Circuit, 28);
            k.Box(0.075f, 0.09f, 0.02f, 0.06f, 0.005f, 0.05f, Board, Surface.Circuit, -42);
            k.Box(0.01f, 0.13f, -0.01f, 0.04f, 0.009f, 0.04f, ModelKit.White, Surface.Tech, 14);
            for (int i = 0; i < 7; i++)
            {
                var place = Around(i * 51) * 0.085f + Vector3.up * 0.082f;
                var up = (Around(i * 51) * 0.5f + Vector3.up).normalized;
                k.Pipe(place, place + up * 0.03f, 0.008f, i % 2 == 0 ? k.Accent : ModelKit.Black, Surface.Plastic, -1, 10);
                k.Pipe(place + up * 0.03f, place + up * 0.032f, 0.007f, ModelKit.Steel, Surface.Steel, -1, 10);
            }
            k.Cable(new(-0.1f, 0.06f, 0), new(0.04f, 0.12f, 0.03f), -0.03f, 0.004f, Color.red);
            k.Cable(new(0.1f, 0.05f, -0.03f), new(-0.02f, 0.11f, -0.05f), -0.025f, 0.004f, k.Accent);
            for (int i = 0; i < 4; i++) k.Ball(Around(i * 90 + 20) * 0.06f + Vector3.up * 0.108f, Vector3.one * 0.005f, k.Accent, Surface.Plastic, 1);
        }

        static void CableBall(ModelKit k)
        {
            var middle = Vector3.up * 0.1f;
            Color[] colors = { k.Base, k.Accent, ModelKit.Dark, k.Base, ModelKit.White };
            for (int i = 0; i < 15; i++)
                k.Ring(middle, Quaternion.Euler(i * 47, i * 83, i * 29), 0.072f + i % 4 * 0.006f, 0.0055f, colors[i % colors.Length], Surface.Rubber);
            // Loose ends with plugs: USB, network and headphones
            k.Cable(new(0.06f, 0.05f, -0.03f), new(0.14f, 0.012f, -0.05f), 0.01f, 0.005f, k.Base);
            k.Box(0.158f, 0.012f, -0.05f, 0.03f, 0.012f, 0.02f, ModelKit.Black, Surface.Rubber);
            k.Box(0.182f, 0.012f, -0.05f, 0.02f, 0.007f, 0.014f, ModelKit.Steel, Surface.Steel);
            k.Cable(new(-0.06f, 0.05f, 0.03f), new(-0.13f, 0.012f, 0.06f), 0.01f, 0.005f, k.Accent);
            k.Box(-0.147f, 0.012f, 0.06f, 0.03f, 0.015f, 0.018f, Color.white, Surface.Plastic);
            for (int i = 0; i < 4; i++) k.Box(-0.158f, 0.02f, 0.054f + i * 0.004f, 0.01f, 0.002f, 0.002f, ModelKit.Copper, Surface.Gold);
            k.Cable(new(0, 0.18f, 0), new(0.05f, 0.21f, -0.02f), -0.012f, 0.004f, ModelKit.Black);
            k.Pipe(new(0.05f, 0.21f, -0.02f), new(0.066f, 0.222f, -0.025f), 0.007f, ModelKit.Black, Surface.Rubber);
            k.Pipe(new(0.066f, 0.222f, -0.025f), new(0.086f, 0.237f, -0.031f), 0.0035f, ModelKit.Copper, Surface.Gold);
        }

        /// <summary>One broken pixel in a golden frame, with a sign like in a museum.</summary>
        static void Pixel(ModelKit k)
        {
            k.Box(0, 0.095f, 0.004f, 0.15f, 0.15f, 0.008f, ModelKit.Black, Surface.Scuffed);
            foreach (int side in new[] { -1, 1 })
            {
                k.Box(side * 0.073f, 0.095f, -0.004f, 0.018f, 0.164f, 0.024f, ModelKit.Copper, Surface.Gold);
                k.Box(0, 0.095f + side * 0.073f, -0.004f, 0.164f, 0.018f, 0.024f, ModelKit.Copper, Surface.Gold);
                foreach (int up in new[] { -1, 1 }) k.Ball(new(side * 0.073f, 0.095f + up * 0.073f, -0.016f), Vector3.one * 0.009f, ModelKit.Copper, Surface.Gold);
            }
            // A grid of dark pixels and the one that is stuck
            for (int i = 0; i < 36; i++)
            {
                bool stuck = i == 21;
                k.Box(-0.05f + i % 6 * 0.02f, 0.045f + i / 6 * 0.02f, -0.003f, 0.0175f, 0.0175f, 0.006f, stuck ? k.Accent : new Color(0.03f, 0.035f, 0.06f), Surface.Plastic, 0, stuck ? 1 : 0);
            }
            k.Box(0, 0.007f, 0, 0.13f, 0.014f, 0.07f, ModelKit.Wood, Surface.Wood);
            k.Box(0, 0.008f, -0.036f, 0.06f, 0.009f, 0.003f, ModelKit.Copper, Surface.Gold);
        }

        /// <summary>A huge key of a keyboard with an arrow that turns back.</summary>
        static void CtrlZ(ModelKit k)
        {
            k.Box(0, 0.012f, 0, 0.23f, 0.024f, 0.23f, ModelKit.Dark, Surface.Metal);
            k.Box(0, 0.027f, 0, 0.2f, 0.008f, 0.2f, k.Accent, Surface.Plastic, 0, 1);
            k.Box(0, 0.045f, 0, 0.21f, 0.03f, 0.21f, k.Base, Surface.Plastic);
            k.Box(0, 0.064f, 0, 0.18f, 0.014f, 0.18f, k.Base, Surface.Plastic);
            // The arrow: most of a circle, then the tip
            const float y = 0.073f, radius = 0.05f;
            for (int i = 0; i < 14; i++)
                k.Pipe(Around(i * 20 - 60) * radius + Vector3.up * y, Around(i * 20 - 39) * radius + Vector3.up * y, 0.007f, k.Accent, Surface.Plastic, -1, 8, 1);
            var tip = Around(-60) * radius + Vector3.up * y;
            var back = Quaternion.Euler(0, -90, 0) * Around(-60);
            k.Pipe(tip, tip + back * 0.048f, 0.021f, k.Accent, Surface.Plastic, 0.001f, 12, 1);
            for (int i = 0; i < 4; i++) k.Pipe(new(i % 2 * 0.2f - 0.1f, 0.024f, i / 2 * 0.2f - 0.1f), new(i % 2 * 0.2f - 0.1f, 0.028f, i / 2 * 0.2f - 0.1f), 0.006f, ModelKit.Steel, Surface.Steel, -1, 6);
        }
    }
}
