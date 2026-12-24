using System;
using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Hand-made models with many small parts. They replace the simple shapes of the browser game.
    /// Every method draws one shape. A shape without a method here is drawn from part_shapes.json.
    /// </summary>
    public static partial class DetailedModels
    {
        /// <summary>Returns null if there is no detailed model for this shape.</summary>
        public static Action<ModelKit> Find(string shape) => shape switch
        {
            "rifle" => Rifle,
            "pistol" => Pistol,
            "railgun" => Railgun,
            "shotgun" => Shotgun,
            "launcher" => Launcher,
            "minigun" => Minigun,
            "disk" => DiskThrower,
            "bow" => Bow,
            "twincannon" => TwinCannon,
            "pointer" => LaserPointer,
            "hammer" => Hammer,
            "mace" => Mace,
            "blade" => Blade,
            "katana" => Katana,
            "saber" => LightSaber,
            "stars" => Shurikens,
            "whip" => TaserWhip,
            "cablewhip" => CableWhip,
            "baton" => Baton,
            "axe" => Axe,
            "helmet" => Helmet,
            "visor" => Visor,
            "chestplate" => Chestplate,
            "vest" => Vest,
            "shield" => Shield,
            "greaves" => Greaves,
            "jetpack" => Jetpack,
            "wings" => Wings,
            "batterypack" => BatteryPack,
            "arm" => SpareArm,
            "rucksack" => Rucksack,
            "grenade" => Grenade,
            "scanner" => Scanner,
            "turret" => Turret,
            "router" => Router,
            "vacuum" => Vacuum,
            "decoy" => Decoy,
            "smoke" => SmokeBomb,
            "bluebomb" => BlueScreenBomb,
            "injector" => Injector,
            "powerbankgadget" => PowerBank,
            "samovar" => Samovar,
            "tandoor" => Tandoor,
            "fridge" => Fridge,
            "kazan" => Kazan,
            "blob" => Blob,
            "cableball" => CableBall,
            "pixel" => Pixel,
            "ctrlz" => CtrlZ,
            _ => null
        };

        static void Rifle(ModelKit k)
        {
            // Body
            k.Box(0.02f, 0.066f, 0, 0.3f, 0.058f, 0.05f, k.Base, Surface.Paint);
            k.Box(-0.02f, 0.034f, 0, 0.2f, 0.022f, 0.042f, ModelKit.Dark, Surface.Metal);
            k.Plates(0.07f, 0.066f, 0.026f, 0.15f, 0.036f, ModelKit.White, Surface.Carbon);
            k.Strip(0.07f, 0.09f, 0.026f, 0.17f);
            k.Vents(-0.055f, 0.07f, 0.0255f, 5, 0.026f);
            k.Screws(-0.115f, 0.082f, 0.025f);
            k.Screws(-0.115f, 0.05f, 0.025f);
            k.Screws(0.16f, 0.05f, 0.025f);
            k.Rail(-0.1f, 0.15f, 0.097f, 0.026f);
            k.Scope(0.01f, 0.135f, 0.12f, 0.016f);
            // Barrel with a glowing tube inside a cage
            k.Barrel(0.17f, 0.31f, 0.07f, 0, 0.011f, k.Accent, Surface.Plastic, -1, 0.8f);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3;
                k.Barrel(0.17f, 0.32f, 0.07f + Mathf.Sin(angle) * 0.021f, Mathf.Cos(angle) * 0.021f, 0.0035f, ModelKit.Steel, Surface.Steel);
            }
            for (int i = 0; i < 4; i++) k.Ring(0.185f + i * 0.042f, 0.07f, 0, 0.021f, 0.0045f, ModelKit.Dark, Surface.Metal);
            k.Barrel(0.315f, 0.4f, 0.07f, 0, 0.018f, ModelKit.Steel, Surface.Steel);
            k.Barrel(0.4f, 0.445f, 0.07f, 0, 0.023f, ModelKit.Black, Surface.Scuffed, 0.026f);
            k.Barrel(0.443f, 0.447f, 0.07f, 0, 0.015f, k.Accent, Surface.Plastic, -1, 1);
            // Battery, grip and stock
            k.Box(0.055f, 0.0f, 0, 0.055f, 0.07f, 0.034f, ModelKit.Black, Surface.Scuffed, 8);
            k.Plates(0.055f, 0.0f, 0.0175f, 0.03f, 0.04f, k.Accent, Surface.TechLight, 0.25f);
            k.Grip(-0.075f, 0.028f, 0.085f, 0.03f);
            k.Barrel(-0.24f, -0.12f, 0.074f, 0, 0.014f, ModelKit.Steel, Surface.Steel);
            k.Box(-0.235f, 0.045f, 0, 0.09f, 0.022f, 0.034f, k.Base, Surface.Paint, 8);
            k.Box(-0.295f, 0.052f, 0, 0.06f, 0.09f, 0.042f, k.Base, Surface.Paint);
            k.Box(-0.332f, 0.05f, 0, 0.018f, 0.1f, 0.046f, ModelKit.Black, Surface.Rubber);
            k.Screws(-0.295f, 0.075f, 0.021f);
            k.Cable(new(-0.1f, 0.05f, 0.03f), new(0.16f, 0.045f, 0.03f), 0.018f, 0.003f, k.Accent);
            k.Led(-0.09f, 0.095f, 0.024f, 0.004f);
        }

        static void Pistol(ModelKit k)
        {
            k.Box(0.015f, 0.106f, 0, 0.18f, 0.03f, 0.036f, k.Base, Surface.Metal);
            k.Box(0.005f, 0.083f, 0, 0.15f, 0.02f, 0.032f, ModelKit.Black, Surface.Scuffed);
            k.Vents(-0.052f, 0.106f, 0.0182f, 5, 0.022f, 0.007f, -12);
            k.Plates(0.03f, 0.106f, 0.018f, 0.07f, 0.02f, ModelKit.White, Surface.Tech);
            k.Strip(0.03f, 0.093f, 0.0165f, 0.1f, 0.003f);
            k.Screws(-0.02f, 0.083f, 0.016f, 0.0028f);
            k.Screws(0.07f, 0.083f, 0.016f, 0.0028f);
            // Cooling fins and sights
            for (int i = 0; i < 7; i++) k.Box(-0.005f + i * 0.011f, 0.125f, 0, 0.004f, 0.01f, 0.03f, ModelKit.Steel, Surface.Steel);
            k.Box(-0.066f, 0.127f, 0.009f, 0.01f, 0.012f, 0.006f, ModelKit.Black, Surface.Scuffed);
            k.Box(-0.066f, 0.127f, -0.009f, 0.01f, 0.012f, 0.006f, ModelKit.Black, Surface.Scuffed);
            k.Box(0.095f, 0.126f, 0, 0.012f, 0.01f, 0.005f, k.Accent, Surface.Plastic, 0, 0.8f);
            // Barrel: a glass tube with rings
            k.Barrel(0.1f, 0.155f, 0.104f, 0, 0.01f, k.Accent, Surface.Plastic, -1, 0.9f);
            for (int i = 0; i < 3; i++) k.Ring(0.112f + i * 0.015f, 0.104f, 0, 0.0125f, 0.0035f, ModelKit.Copper, Surface.Copper);
            k.Barrel(0.152f, 0.17f, 0.104f, 0, 0.015f, ModelKit.Steel, Surface.Steel, 0.012f);
            k.Barrel(0.168f, 0.172f, 0.104f, 0, 0.007f, k.Accent, Surface.Plastic, -1, 1);
            k.Grip(-0.05f, 0.076f, 0.078f, 0.028f);
            k.Led(-0.077f, 0.106f, 0, 0.005f);
        }
    }
}
