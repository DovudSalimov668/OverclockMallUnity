using System;
using UnityEngine;

namespace OverclockMall
{
    // Small things on top of the simple shapes. Hundreds of these lie on the shelves, so only a few pieces each.
    public static partial class DetailedModels
    {
        /// <summary>Drawn in addition to the shape from part_shapes.json. Null if there is nothing to add.</summary>
        public static Action<ModelKit> Extras(string shape) => shape switch
        {
            "chip" => k =>
            {
                k.Box(0, 0.0655f, 0, 0.11f, 0.003f, 0.11f, ModelKit.White, Surface.Tech);
                for (int i = 0; i < 9; i++)
                    foreach (int side in new[] { -1, 1 }) k.Box(-0.1f + i * 0.025f, 0.012f, side * 0.134f, 0.01f, 0.016f, 0.014f, ModelKit.Copper, Surface.Gold);
            },
            "gpu" => k =>
            {
                for (int i = 0; i < 12; i++)
                {
                    float angle = i * Mathf.PI / 3;
                    var middle = new Vector3(i < 6 ? -0.1f : 0.1f, 0.112f, 0);
                    var way = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    k.Pipe(middle + way * 0.022f, middle + way * 0.062f, 0.004f, ModelKit.Steel, Surface.Plastic, 0.011f, 5);
                }
                k.Box(0, 0.05f, -0.091f, 0.34f, 0.012f, 0.004f, k.Accent, Surface.Plastic, 0, 0.9f);
                for (int i = 0; i < 3; i++) k.Box(0.222f, 0.045f, -0.05f + i * 0.045f, 0.004f, 0.02f, 0.032f, Color.black, Surface.Rubber);
                k.Box(-0.03f, -0.006f, 0.07f, 0.2f, 0.018f, 0.004f, ModelKit.Copper, Surface.Gold);
            },
            "box" => k =>
            {
                k.Box(0, 0.06f, -0.122f, 0.13f, 0.055f, 0.004f, ModelKit.White, Surface.TechLight);
                for (int i = 0; i < 6; i++) k.Box(0.151f, 0.06f, -0.075f + i * 0.03f, 0.004f, 0.07f, 0.01f, Color.black, Surface.Rubber);
                for (int i = 0; i < 4; i++) k.Pipe(new(i % 2 * 0.26f - 0.13f, 0.178f, i / 2 * 0.2f - 0.1f), new(i % 2 * 0.26f - 0.13f, 0.184f, i / 2 * 0.2f - 0.1f), 0.009f, ModelKit.Steel, Surface.Steel, -1, 6);
                k.Ball(new(0.115f, 0.08f, -0.122f), Vector3.one * 0.007f, k.Accent, Surface.Plastic, 1);
            },
            "drive" => k =>
            {
                k.Box(0.025f, 0.0555f, 0.02f, 0.06f, 0.002f, 0.035f, ModelKit.White, Surface.Tech);
                for (int i = 0; i < 4; i++) k.Pipe(new(i % 2 * 0.19f - 0.095f, 0.048f, i / 2 * 0.13f - 0.065f), new(i % 2 * 0.19f - 0.095f, 0.053f, i / 2 * 0.13f - 0.065f), 0.007f, ModelKit.Steel, Surface.Steel, -1, 6);
                for (int i = 0; i < 6; i++) k.Box(0.123f, 0.015f, -0.035f + i * 0.014f, 0.004f, 0.008f, 0.006f, ModelKit.Copper, Surface.Gold);
            },
            "fan" => k =>
            {
                foreach (int side in new[] { -1, 1 })
                {
                    k.Ring(new(0, 0.13f, side * 0.031f), ModelKit.AlongZ, 0.112f, 0.004f, k.Accent, Surface.Plastic, 0.9f);
                    for (int i = 0; i < 7; i++)
                    {
                        float angle = i * Mathf.PI * 2 / 7;
                        var middle = new Vector3(0, 0.13f, side * 0.033f);
                        var way = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                        k.Pipe(middle + way * 0.036f, middle + way * 0.1f, 0.007f, ModelKit.Steel, Surface.Plastic, 0.017f, 5);
                    }
                    for (int i = 0; i < 4; i++) k.Pipe(new(i % 2 * 0.22f - 0.11f, 0.02f + i / 2 * 0.22f, side * 0.028f), new(i % 2 * 0.22f - 0.11f, 0.02f + i / 2 * 0.22f, side * 0.033f), 0.008f, ModelKit.Steel, Surface.Steel, -1, 6);
                }
            },
            "speaker" => k =>
            {
                // The front, where the loudspeakers are, is at +Z.
                k.Ring(new(0, 0.11f, 0.111f), ModelKit.AlongZ, 0.075f, 0.007f, ModelKit.Black, Surface.Rubber);
                k.Ring(new(0, 0.11f, 0.111f), ModelKit.AlongZ, 0.05f, 0.004f, ModelKit.Black, Surface.Rubber);
                k.Ring(new(0, 0.24f, 0.111f), ModelKit.AlongZ, 0.03f, 0.005f, ModelKit.Steel, Surface.Steel);
                k.Box(0, 0.15f, -0.101f, 0.14f, 0.18f, 0.004f, ModelKit.Dark, Surface.Metal);
                k.Box(0, 0.19f, -0.104f, 0.09f, 0.05f, 0.003f, ModelKit.White, Surface.TechLight);
                foreach (int side in new[] { -1, 1 }) k.Pipe(new(side * 0.025f, 0.1f, -0.1f), new(side * 0.025f, 0.1f, -0.115f), 0.01f, side > 0 ? Color.red : ModelKit.Black, Surface.Plastic);
            },
            _ => null
        };
    }
}
