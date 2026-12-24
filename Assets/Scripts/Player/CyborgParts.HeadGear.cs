using UnityEngine;

namespace OverclockMall
{
    // Things to wear on the head. The character looks to -Z here, the eyes are at a height of 1.70 m.
    public partial class CyborgParts
    {
        // A point on an oval around the head. 0 degrees = in front of the face, 90 = the left ear.
        static Vector3 Around(float degrees, float y, float wide, float deep)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new(Mathf.Sin(a) * wide, y, 0.006f - Mathf.Cos(a) * deep);
        }

        void Band(float from, float to, float y, float wide, float deep, float thick, Color color, Surface surface, float glow = 0, float step = 12)
        {
            for (float a = from; a < to - 0.1f; a += step)
                k.Pipe(Around(a, y, wide, deep), Around(Mathf.Min(a + step, to), y, wide, deep), thick, color, surface, -1, 8, glow);
        }

        void HeadGear(string name)
        {
            switch (name)
            {
                case "NEON VISOR":
                    for (int i = 0; i < 4; i++) Band(-72, 72, 1.689f + i * 0.0075f, 0.093f, 0.118f, 0.0045f, Glow, Surface.Plastic, 0.95f);
                    foreach (float y in new[] { 1.682f, 1.7185f }) Band(-80, 80, y, 0.095f, 0.12f, 0.004f, ModelKit.Black, Surface.Scuffed);
                    foreach (int s in new[] { -1, 1 }) k.Box(s * 0.092f, 1.7f, 0.03f, 0.01f, 0.034f, 0.085f, ModelKit.Dark, Surface.Metal);
                    break;
                case "HEADPHONES":
                    for (int i = 0; i < 12; i++)
                    {
                        Vector3 Over(float t) => new(Mathf.Cos(t) * 0.1f, 1.715f + Mathf.Sin(t) * 0.135f, 0.01f);
                        k.Pipe(Over(i * Mathf.PI / 12), Over((i + 1) * Mathf.PI / 12), 0.009f, ModelKit.Black, Surface.Scuffed, -1, 10);
                    }
                    foreach (int s in new[] { -1, 1 })
                    {
                        k.Pipe(new(s * 0.08f, 1.705f, 0.01f), new(s * 0.1f, 1.705f, 0.01f), 0.042f, ModelKit.Black, Surface.Rubber, -1, 24);
                        k.Pipe(new(s * 0.1f, 1.705f, 0.01f), new(s * 0.12f, 1.705f, 0.01f), 0.038f, k.Base, Surface.Plate, 0.03f, 24);
                        k.Ring(new(s * 0.112f, 1.705f, 0.01f), ModelKit.AlongX, 0.034f, 0.004f, Glow, Surface.Plastic, 1);
                    }
                    break;
                case "HORNS":
                    foreach (int s in new[] { -1, 1 })
                    {
                        Vector3 Horn(float t) => new(s * (0.045f + Mathf.Sin(t * 1.9f) * 0.062f), 1.785f + t * 0.155f, -0.045f - Mathf.Sin(t * 3.1f) * 0.035f);
                        for (int i = 0; i < 9; i++)
                            k.Pipe(Horn(i / 9f), Horn((i + 1) / 9f), 0.021f * (1 - i / 9.6f), i % 3 == 2 ? k.Base : ModelKit.Black, Surface.Scuffed, 0.021f * (1 - (i + 1) / 9.6f), 12);
                        k.Pipe(Horn(0.09f), Horn(0.13f), 0.0215f, Glow, Surface.Plastic, -1, 14, 1);
                    }
                    break;
                case "HALO":
                    k.Ring(new(0, 1.915f, 0.01f), Quaternion.identity, 0.105f, 0.007f, Glow, Surface.Plastic, 1);
                    k.Ring(new(0, 1.915f, 0.01f), Quaternion.identity, 0.125f, 0.0025f, Glow, Surface.Plastic, 1);
                    break;
                case "CROWN":
                    var gold = PartCatalog.ParseColor("#ffd36b");
                    for (int i = 0; i < 3; i++) Band(0, 360, 1.795f + i * 0.009f, 0.093f, 0.108f, 0.006f, gold, Surface.Gold, 0, 15);
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 foot = Around(i * 45, 1.815f, 0.093f, 0.108f), tip = Around(i * 45, 1.875f, 0.108f, 0.123f);
                        k.Pipe(foot, tip, 0.014f, gold, Surface.Gold, 0.002f, 8);
                        k.Ball(tip, Vector3.one * 0.008f, i % 2 == 0 ? Glow : gold, i % 2 == 0 ? Surface.Plastic : Surface.Gold, i % 2 == 0 ? 1 : 0);
                    }
                    break;
                case "CAP":
                    k.Ball(new(0, 1.765f, 0.008f), new(0.094f, 0.084f, 0.11f), ModelKit.Black, Surface.Fabric);
                    for (int i = 0; i < 5; i++) k.Box(0, 1.772f - i * 0.0035f, -0.11f - i * 0.015f, 0.15f - i * i * 0.004f, 0.006f, 0.022f, ModelKit.Black, Surface.Fabric);
                    Band(-40, 40, 1.79f, 0.092f, 0.108f, 0.004f, Glow, Surface.Plastic, 0.9f, 10);
                    k.Ball(new(0, 1.851f, 0.008f), Vector3.one * 0.008f, k.Base, Surface.Plate);
                    break;
                case "NINJA MASK":
                    k.Ball(new(0, 1.635f, -0.018f), new(0.08f, 0.052f, 0.1f), ModelKit.Black, Surface.Fabric);
                    for (int i = 0; i < 4; i++) Band(0, 360, 1.752f + i * 0.009f, 0.083f, 0.1f, 0.007f, ModelKit.Black, Surface.Fabric, 0, 15);
                    k.Box(0, 1.766f, -0.1f, 0.07f, 0.03f, 0.008f, k.Base, Surface.Plate);
                    k.Box(0, 1.766f, -0.105f, 0.034f, 0.006f, 0.003f, Glow, Surface.Plastic, 0, 1);
                    foreach (int s in new[] { -1, 1 }) k.Pipe(new(0, 1.76f, 0.112f), new(s * 0.05f, 1.6f, 0.17f), 0.011f, ModelKit.Black, Surface.Fabric, 0.006f, 8);
                    break;
            }
        }
    }
}
