using UnityEngine;

namespace OverclockMall
{
    public static partial class DetailedModels
    {
        static void Fridge(ModelKit k)
        {
            k.Box(0, 0.155f, 0.01f, 0.2f, 0.29f, 0.15f, k.Base, Surface.Paint);
            // Two doors with rubber seals, handles and hinges
            k.Box(0, 0.155f, -0.067f, 0.192f, 0.28f, 0.006f, ModelKit.Black, Surface.Rubber);
            k.Box(0, 0.105f, -0.08f, 0.2f, 0.185f, 0.022f, k.Base, Surface.Paint);
            k.Box(0, 0.252f, -0.08f, 0.2f, 0.095f, 0.022f, k.Base, Surface.Paint);
            foreach (var door in new[] { new Vector2(0.13f, 0.045f), new(0.235f, 0.02f) })
            {
                k.Pipe(new(0.078f, door.x - door.y, -0.105f), new(0.078f, door.x + door.y, -0.105f), 0.005f, ModelKit.Steel, Surface.Steel);
                foreach (int end in new[] { -1, 1 }) k.Pipe(new(0.078f, door.x + end * door.y * 0.8f, -0.09f), new(0.078f, door.x + end * door.y * 0.8f, -0.106f), 0.004f, ModelKit.Steel, Surface.Steel, -1, 8);
            }
            // Thermometer and magnets
            k.Box(-0.045f, 0.265f, -0.092f, 0.06f, 0.026f, 0.004f, ModelKit.Black, Surface.Scuffed);
            for (int i = 0; i < 3; i++) k.Box(-0.062f + i * 0.015f, 0.265f, -0.0945f, 0.009f, 0.014f, 0.002f, k.Accent, Surface.Plastic, 0, 1);
            k.Box(-0.05f, 0.155f, -0.092f, 0.045f, 0.035f, 0.002f, PartCatalog.ParseColor("#ffe98a"), Surface.Fabric, -6);
            k.Ball(new(-0.05f, 0.17f, -0.093f), Vector3.one * 0.005f, Color.red, Surface.Plastic);
            k.Box(-0.03f, 0.09f, -0.092f, 0.028f, 0.028f, 0.003f, k.Accent, Surface.Plastic, 12);
            // Cooler on top, pipes at the back, feet
            k.Box(0, 0.306f, 0.01f, 0.11f, 0.012f, 0.1f, ModelKit.Dark, Surface.Metal);
            for (int i = 0; i < 7; i++) k.Box(-0.045f + i * 0.015f, 0.322f, 0.01f, 0.005f, 0.022f, 0.095f, ModelKit.Steel, Surface.Steel);
            for (int i = 0; i < 6; i++) k.Pipe(new(-0.08f, 0.05f + i * 0.035f, 0.092f), new(0.08f, 0.05f + i * 0.035f, 0.092f), 0.004f, ModelKit.Black, Surface.Scuffed, -1, 8);
            for (int i = 0; i < 4; i++) k.Pipe(new(i % 2 * 0.16f - 0.08f, 0, i / 2 * 0.12f - 0.05f), new(i % 2 * 0.16f - 0.08f, 0.012f, i / 2 * 0.12f - 0.05f), 0.01f, ModelKit.Black, Surface.Rubber, -1, 10);
        }

        static void Kazan(ModelKit k)
        {
            // A round pot on three legs, full of plov
            Turned(k, k.Base, Surface.Gold, new(0.085f, 0.03f), new(0.115f, 0.06f), new(0.15f, 0.105f), new(0.168f, 0.16f), new(0.17f, 0.2f));
            k.Ring(new(0, 0.2f, 0), Quaternion.identity, 0.17f, 0.011f, k.Accent, Surface.Gold);
            k.Ring(new(0, 0.14f, 0), Quaternion.identity, 0.164f, 0.004f, k.Accent, Surface.Gold);
            for (int i = 0; i < 12; i++) k.Ball(Around(i * 30) * 0.17f + Vector3.up * 0.168f, Vector3.one * 0.008f, k.Accent, Surface.Gold);
            for (int i = 0; i < 3; i++)
                k.Pipe(Around(i * 120 + 60) * 0.1f + Vector3.up * 0.06f, Around(i * 120 + 60) * 0.135f, 0.014f, ModelKit.Black, Surface.Scuffed, 0.01f, 10);
            foreach (int side in new[] { -1, 1 }) k.Ring(new(side * 0.196f, 0.18f, 0), ModelKit.AlongZ, 0.028f, 0.007f, k.Accent, Surface.Gold);
            k.Ball(new(0, 0.195f, 0), new(0.16f, 0.045f, 0.16f), PartCatalog.ParseColor("#e0a54a"), Surface.Food);
            // Carrots, meat and a head of garlic. Always in the same places.
            var random = new System.Random(5);
            for (int i = 0; i < 26; i++)
            {
                float far = 0.03f + (float)random.NextDouble() * 0.095f;
                var place = Around(i * 137.5f) * far + Vector3.up * (0.197f + 0.045f * Mathf.Sqrt(1 - far * far / 0.0256f));
                if (i % 4 == 0) k.Ball(place, new(0.02f, 0.012f, 0.016f), PartCatalog.ParseColor("#6b3f24"), Surface.Food);
                else k.Pipe(place, place + Around(random.Next(360)) * 0.03f, 0.0042f, PartCatalog.ParseColor("#f07a1e"), Surface.Food, -1, 6);
            }
            k.Ball(new(0, 0.248f, 0), new(0.026f, 0.02f, 0.026f), PartCatalog.ParseColor("#efe6d2"), Surface.Food);
            k.Pipe(new(0, 0.262f, 0), new(0.003f, 0.285f, 0), 0.007f, PartCatalog.ParseColor("#e2d4b4"), Surface.Food, 0.003f, 8);
        }
    }
}
