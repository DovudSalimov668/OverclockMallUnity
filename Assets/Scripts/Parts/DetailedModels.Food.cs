using UnityEngine;

namespace OverclockMall
{
    // Machines that make food in your backpack. The front looks to -Z.
    public static partial class DetailedModels
    {
        static readonly Color Bread = PartCatalog.ParseColor("#d99a4e"), Clay = PartCatalog.ParseColor("#a87850");

        static void Samovar(ModelKit k)
        {
            Turned(k, ModelKit.Black, Surface.Scuffed, new(0.095f, 0), new(0.095f, 0.014f), new(0.07f, 0.026f), new(0.045f, 0.05f), new(0.06f, 0.07f));
            Turned(k, k.Base, Surface.Copper, new(0.06f, 0.07f), new(0.098f, 0.1f), new(0.116f, 0.14f), new(0.12f, 0.19f), new(0.112f, 0.24f), new(0.085f, 0.265f), new(0.05f, 0.275f));
            Turned(k, k.Base, Surface.Copper, new(0.05f, 0.275f), new(0.035f, 0.295f), new(0.035f, 0.33f), new(0.052f, 0.342f));
            foreach (var ring in new[] { new Vector2(0.117f, 0.14f), new(0.112f, 0.24f), new(0.052f, 0.342f) })
                k.Ring(new(0, ring.y, 0), Quaternion.identity, ring.x, 0.004f, k.Accent, Surface.Gold);
            // Teapot on top
            Turned(k, Color.white, Surface.Plastic, new(0.022f, 0.343f), new(0.036f, 0.36f), new(0.034f, 0.38f), new(0.014f, 0.393f));
            k.Ball(new(0, 0.398f, 0), Vector3.one * 0.007f, k.Accent, Surface.Gold);
            k.Pipe(new(0.03f, 0.362f, 0), new(0.058f, 0.386f, 0), 0.008f, Color.white, Surface.Plastic, 0.004f, 10);
            k.Ring(new(-0.038f, 0.37f, 0), ModelKit.AlongZ, 0.012f, 0.003f, Color.white, Surface.Plastic);
            foreach (int side in new[] { -1, 1 })
            {
                k.Ring(new(side * 0.128f, 0.215f, 0), ModelKit.AlongZ, 0.024f, 0.005f, k.Accent, Surface.Gold);
                k.Pipe(new(side * 0.15f, 0.2f, 0), new(side * 0.15f, 0.23f, 0), 0.008f, ModelKit.Wood, Surface.Wood);
            }
            // Tap, warm window and the wires of the power supply
            k.Pipe(new(0, 0.115f, -0.1f), new(0, 0.115f, -0.155f), 0.01f, k.Accent, Surface.Gold);
            k.Pipe(new(0, 0.118f, -0.148f), new(0, 0.09f, -0.153f), 0.008f, k.Accent, Surface.Gold);
            k.Box(0, 0.135f, -0.14f, 0.036f, 0.008f, 0.008f, ModelKit.Wood, Surface.Wood);
            k.Pipe(new(0, 0.195f, -0.115f), new(0, 0.195f, -0.124f), 0.022f, ModelKit.Steel, Surface.Steel);
            k.Pipe(new(0, 0.195f, -0.124f), new(0, 0.195f, -0.126f), 0.018f, Color.white, Surface.Plastic, -1, 16, 0.4f);
            k.Box(0.004f, 0.198f, -0.127f, 0.014f, 0.002f, 0.002f, Color.red, Surface.Plastic, 40);
            k.Cable(new(0.08f, 0.02f, 0.04f), new(0.095f, 0.12f, 0.05f), -0.01f, 0.004f, Color.red);
        }

        static void Tandoor(ModelKit k)
        {
            k.Box(0, 0.006f, 0, 0.3f, 0.012f, 0.3f, PartCatalog.ParseColor("#1d5e3a"), Surface.Circuit);
            Turned(k, k.Base, Surface.Food, new(0.14f, 0.012f), new(0.15f, 0.06f), new(0.147f, 0.13f), new(0.125f, 0.2f), new(0.09f, 0.25f), new(0.085f, 0.27f));
            k.Ring(new(0, 0.268f, 0), Quaternion.identity, 0.08f, 0.012f, Clay, Surface.Food);
            k.Pipe(new(0, 0.25f, 0), new(0, 0.266f, 0), 0.072f, Color.black, Surface.Rubber);
            k.Pipe(new(0, 0.262f, 0), new(0, 0.268f, 0), 0.05f, k.Accent, Surface.Food, -1, 16, 0.9f);
            foreach (float y in new[] { 0.06f, 0.13f }) k.Ring(new(0, y, 0), Quaternion.identity, 0.149f, 0.004f, ModelKit.Dark, Surface.Metal);
            // Fire door with bars
            k.Box(0, 0.075f, -0.146f, 0.1f, 0.08f, 0.016f, ModelKit.Dark, Surface.Metal);
            k.Box(0, 0.075f, -0.155f, 0.08f, 0.06f, 0.004f, k.Accent, Surface.Plastic, 0, 1);
            for (int i = 0; i < 5; i++) k.Pipe(new(-0.032f + i * 0.016f, 0.042f, -0.158f), new(-0.032f + i * 0.016f, 0.108f, -0.158f), 0.003f, ModelKit.Black, Surface.Scuffed, -1, 8);
            // Samsa on the rim
            for (int i = 0; i < 3; i++)
            {
                var place = Around(90 + i * 75) * 0.08f + Vector3.up * 0.288f;
                k.Ball(place, new(0.028f, 0.013f, 0.024f), Bread, Surface.Food);
            }
            // Parts on the circuit board, in its corners
            foreach (int side in new[] { -1, 1 })
            {
                k.Box(side * 0.128f, 0.016f, -0.128f, 0.03f, 0.008f, 0.03f, ModelKit.Black, Surface.Tech);
                k.Pipe(new(side * 0.13f, 0.012f, 0.13f), new(side * 0.13f, 0.042f, 0.13f), 0.01f, k.Accent, Surface.Plastic);
                k.Ball(new(side * 0.1f, 0.014f, -0.138f), Vector3.one * 0.004f, Color.green, Surface.Plastic, 1);
            }
        }
    }
}
