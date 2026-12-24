using UnityEngine;

namespace OverclockMall
{
    // Swords and throwing stars. They lie along x: the handle at -0.24, the tip to the right, the sharp side up (+y).
    public static partial class DetailedModels
    {
        const float SwordY = 0.03f;

        static void Katana(ModelKit k)
        {
            // Handle: ray skin with a dark band wound around it, so that light diamonds stay free.
            k.Barrel(-0.27f, -0.05f, SwordY, 0, 0.0125f, ModelKit.White, Surface.Scuffed, 0.0135f);
            for (int i = 0; i < 11; i++)
            {
                float x = -0.26f + i * 0.0198f;
                foreach (int side in new[] { -1, 1 })
                    k.Ring(new(x, SwordY, 0), Quaternion.Euler(0, 0, -90 + side * 33), 0.0142f, 0.0026f, k.Base, Surface.Fabric);
            }
            k.Barrel(-0.284f, -0.268f, SwordY, 0, 0.0155f, ModelKit.Dark, Surface.Steel, 0.0165f);
            k.Ring(-0.268f, SwordY, 0, 0.0155f, 0.0018f, k.Accent, Surface.Gold);
            k.Box(-0.16f, SwordY, 0.0145f, 0.03f, 0.006f, 0.004f, k.Accent, Surface.Gold); // a small charm under the band
            // Guard: a round plate with a gold edge.
            k.Barrel(-0.05f, -0.043f, SwordY, 0, 0.038f, ModelKit.Dark, Surface.Steel);
            k.Ring(-0.0465f, SwordY, 0, 0.0385f, 0.0032f, k.Accent, Surface.Gold);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3;
                k.Ball(new(-0.0425f, SwordY + Mathf.Cos(a) * 0.026f, Mathf.Sin(a) * 0.026f), new(0.002f, 0.0045f, 0.0045f), k.Accent, Surface.Gold);
            }
            k.Box(-0.03f, SwordY, 0, 0.028f, 0.034f, 0.0105f, k.Accent, Surface.Gold);
            // The blade is bent, so it is made of short pieces that lie along a circle.
            const int pieces = 26;
            const float from = -0.018f, length = 0.74f, bend = 0.042f;
            for (int i = 0; i < pieces; i++)
            {
                float t = (i + 0.5f) / pieces, x = from + length * t, y = SwordY - bend * t * t;
                float tilt = Mathf.Atan(-2 * bend * t / length) * Mathf.Rad2Deg, wide = length / pieces * 1.06f;
                float tip = Mathf.Clamp01((t - 0.9f) / 0.1f), high = 0.03f * (1 - tip * tip * 0.75f);
                k.Box(x, y - 0.008f + tip * 0.004f, 0, wide, high * 0.55f, 0.0072f * (1 - tip * 0.5f), ModelKit.Dark, Surface.Steel, tilt); // back
                k.Box(x, y + 0.003f, 0, wide, high * 0.5f, 0.0052f * (1 - tip * 0.5f), ModelKit.Steel, Surface.Steel, tilt);
                // The hardened edge: a bright wave.
                float wave = Mathf.Sin(i * 1.7f) * 0.0012f;
                k.Box(x, y + 0.0115f + wave - tip * 0.007f, 0, wide, high * 0.3f, 0.0028f, ModelKit.White, Surface.Steel, tilt, 0.12f);
            }
        }

        static void LightSaber(ModelKit k)
        {
            // Handle, from the end to the emitter.
            k.Barrel(-0.27f, -0.255f, SwordY, 0, 0.015f, ModelKit.Dark, Surface.Metal, 0.018f);
            k.Barrel(-0.255f, -0.035f, SwordY, 0, 0.0165f, ModelKit.Steel, Surface.Steel);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                k.Box(-0.205f, SwordY + Mathf.Cos(a) * 0.0172f, Mathf.Sin(a) * 0.0172f, 0.085f, 0.0055f, 0.0055f, ModelKit.Black, Surface.Rubber);
            }
            foreach (float x in new[] { -0.15f, -0.143f, -0.07f, -0.063f }) k.Ring(x, SwordY, 0, 0.0172f, 0.0018f, ModelKit.Copper, Surface.Copper);
            k.Barrel(-0.138f, -0.075f, SwordY, 0, 0.0185f, ModelKit.Black, Surface.Carbon);
            k.Box(-0.11f, SwordY, 0.0195f, 0.03f, 0.013f, 0.005f, ModelKit.Dark, Surface.Metal);
            k.Ball(new(-0.115f, SwordY, 0.0225f), Vector3.one * 0.0045f, ModelKit.Red, Surface.Plastic, 1);
            k.Box(-0.102f, SwordY, 0.0225f, 0.005f, 0.008f, 0.002f, k.Accent, Surface.Plastic, 0, 1);
            k.Barrel(-0.06f, -0.03f, SwordY, 0, 0.0165f, ModelKit.Steel, Surface.Steel, 0.021f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2 + Mathf.PI / 4;
                k.Box(-0.022f, SwordY + Mathf.Cos(a) * 0.0185f, Mathf.Sin(a) * 0.0185f, 0.022f, 0.006f, 0.006f, ModelKit.Dark, Surface.Steel);
            }
            // The blade: white in the middle, colored light around it. SwordGlow adds the shine in the air.
            Color hot = Color.Lerp(k.Accent, Color.white, 0.72f);
            k.Barrel(-0.03f, 0.72f, SwordY, 0, 0.0125f, hot, Surface.Plastic, 0.0115f, 1);
            k.Barrel(0.72f, 0.745f, SwordY, 0, 0.0115f, hot, Surface.Plastic, 0.002f, 1);
        }

        // Three stars, one on the other, as you hold them between your fingers.
        static void Shurikens(ModelKit k)
        {
            for (int i = 0; i < 3; i++) Star(k, new(0.03f + i * 0.022f, 0.045f, (i - 1) * 0.012f), 0.055f, 12 + i * 21);
        }

        /// <summary>One throwing star that stands upright, seen from z.</summary>
        internal static void Star(ModelKit k, Vector3 middle, float radius, float turn)
        {
            for (int i = 0; i < 4; i++)
            {
                float a = (turn + i * 90) * Mathf.Deg2Rad;
                Vector3 way = new(Mathf.Cos(a), Mathf.Sin(a), 0), side = new(-way.y, way.x, 0);
                // Every point gets thinner in steps and has a bright edge.
                for (int j = 0; j < 6; j++)
                {
                    float t = (j + 0.5f) / 6, wide = radius * 0.62f * (1 - t) + 0.001f;
                    Vector3 p = middle + way * (radius * (0.2f + t * 0.8f)) + side * (radius * 0.12f * t);
                    float tilt = turn + i * 90;
                    k.Box(p.x, p.y, p.z, radius * 0.15f, wide, 0.0036f * (1 - t * 0.5f), ModelKit.Dark, Surface.Steel, tilt);
                    Vector3 e = p + side * (wide / 2);
                    k.Box(e.x, e.y, e.z, radius * 0.16f, 0.003f, 0.0018f, ModelKit.White, Surface.Steel, tilt - 18, 0.1f);
                }
            }
            k.Ring(middle, Quaternion.Euler(90, 0, 0), radius * 0.2f, 0.0035f, ModelKit.Steel, Surface.Steel);
            k.Ring(middle, Quaternion.Euler(90, 0, 0), radius * 0.29f, 0.0014f, k.Accent, Surface.Plastic, 1);
        }
    }
}
