using UnityEngine;

namespace OverclockMall.EditorTools
{
    /// <summary>A desk for one gamer, built from simple shapes. You sit on the -Z side.</summary>
    public static class GamingDesk
    {
        static readonly Color Coal = PartCatalog.ParseColor("#20242c"), Black = PartCatalog.ParseColor("#101217");
        const float Top = 0.75f;

        /// <summary>Everything except the picture on the screen.</summary>
        public static Mesh Furniture(Color light, Color second)
        {
            var sketch = new MeshSketch();
            var k = new ModelKit(sketch, Coal, light);
            Desk(k, light);
            Tower(k, light, second);
            Tools(k, light, second);
            Chair(k, light);
            return sketch.Build("Gaming desk");
        }

        static void Desk(ModelKit k, Color light)
        {
            k.Box(0, Top - 0.02f, 0, 1.6f, 0.04f, 0.75f, Black, Surface.Carbon);
            k.Box(0, Top - 0.02f, -0.377f, 1.58f, 0.012f, 0.006f, light, Surface.Plastic, 0, 1);
            foreach (int side in new[] { -1, 1 })
            {
                k.Box(side * 0.72f, 0.36f, 0, 0.06f, 0.7f, 0.08f, Coal, Surface.Metal);
                k.Box(side * 0.72f, 0.02f, 0, 0.07f, 0.04f, 0.68f, Coal, Surface.Metal);
            }
            k.Box(0, 0.5f, 0.05f, 1.4f, 0.07f, 0.03f, Coal, Surface.Metal);
        }

        static void Tower(ModelKit k, Color light, Color second)
        {
            const float x = 0.62f, y = Top;
            k.Box(x + 0.095f, y + 0.23f, 0.08f, 0.012f, 0.44f, 0.44f, Coal, Surface.Paint);
            k.Box(x, y + 0.455f, 0.08f, 0.2f, 0.012f, 0.44f, Coal, Surface.Paint);
            k.Box(x, y + 0.015f, 0.08f, 0.2f, 0.03f, 0.44f, Coal, Surface.Paint);
            k.Box(x, y + 0.23f, 0.295f, 0.2f, 0.44f, 0.012f, Coal, Surface.Paint);
            k.Box(x + 0.085f, y + 0.25f, 0.1f, 0.006f, 0.34f, 0.3f, Black, Surface.Tech);
            k.Box(x + 0.02f, y + 0.2f, 0.12f, 0.12f, 0.045f, 0.27f, Black, Surface.Paint); // the graphics card
            k.Box(x - 0.042f, y + 0.2f, 0.12f, 0.004f, 0.012f, 0.22f, second, Surface.Plastic, 0, 1);
            k.Pipe(new(x + 0.08f, y + 0.33f, 0.12f), new(x + 0.03f, y + 0.33f, 0.12f), 0.035f, light, Surface.Plastic, -1, 20, 1); // the water pump
            foreach (float z in new[] { 0.1f, 0.14f }) k.Cable(new(x + 0.04f, y + 0.35f, z), new(x + 0.03f, y + 0.44f, z + 0.06f), -0.02f, 0.008f, Black);
            for (int i = 0; i < 3; i++) // the fans in the front
            {
                float height = y + 0.095f + i * 0.135f;
                k.Ring(new(x, height, -0.14f), ModelKit.AlongZ, 0.057f, 0.007f, i == 1 ? second : light, Surface.Plastic, 1);
                k.Pipe(new(x, height, -0.145f), new(x, height, -0.13f), 0.016f, Coal, Surface.Plastic);
                for (int b = 0; b < 7; b++)
                {
                    var way = Quaternion.Euler(0, 0, b * 51.4f) * Vector3.up;
                    k.Pipe(new Vector3(x, height, -0.135f) + way * 0.014f, new Vector3(x, height, -0.135f) + way * 0.052f, 0.008f, Black, Surface.Plastic, 0.012f, 5);
                }
            }
        }

        static void Tools(ModelKit k, Color light, Color second)
        {
            const float y = Top;
            // The screen on its arm. The picture itself comes later.
            k.Box(-0.12f, y + 0.36f, 0.17f, 0.84f, 0.4f, 0.025f, Black, Surface.Plastic);
            k.Box(-0.12f, y + 0.3f, 0.195f, 0.3f, 0.2f, 0.03f, Coal, Surface.Plastic);
            k.Box(-0.12f, y + 0.36f, 0.186f, 0.5f, 0.012f, 0.006f, light, Surface.Plastic, 0, 1);
            k.Box(-0.12f, y + 0.12f, 0.22f, 0.05f, 0.24f, 0.03f, Coal, Surface.Metal);
            k.Box(-0.12f, y + 0.008f, 0.2f, 0.3f, 0.016f, 0.2f, Coal, Surface.Metal);

            k.Box(-0.08f, y + 0.003f, -0.17f, 0.95f, 0.005f, 0.33f, Black, Surface.Fabric); // the big mouse mat
            k.Box(-0.2f, y + 0.017f, -0.15f, 0.44f, 0.022f, 0.15f, Coal, Surface.Plastic, 4);
            for (int row = 0; row < 4; row++)
                for (int key = 0; key < 14; key++)
                    k.Box(-0.4f + key * 0.0305f, y + 0.032f, -0.2f + row * 0.033f, 0.025f, 0.009f, 0.026f, Color.Lerp(light, second, key / 13f), Surface.Plastic, 0, 0.55f);
            k.Ball(new(0.2f, y + 0.02f, -0.15f), new(0.032f, 0.02f, 0.055f), Coal, Surface.Plastic);
            k.Box(0.2f, y + 0.038f, -0.17f, 0.006f, 0.006f, 0.02f, light, Surface.Plastic, 0, 1);

            // Headphones on a stand
            k.Pipe(new(-0.68f, y, 0.1f), new(-0.68f, y + 0.27f, 0.1f), 0.012f, Coal, Surface.Metal);
            k.Pipe(new(-0.68f, y, 0.1f), new(-0.68f, y + 0.012f, 0.1f), 0.06f, Coal, Surface.Metal);
            k.Ring(new(-0.68f, y + 0.19f, 0.1f), ModelKit.AlongZ, 0.085f, 0.009f, Black, Surface.Rubber);
            foreach (int side in new[] { -1, 1 })
            {
                k.Pipe(new(-0.68f + side * 0.07f, y + 0.15f, 0.1f), new(-0.68f + side * 0.105f, y + 0.15f, 0.1f), 0.042f, Coal, Surface.Rubber);
                k.Ring(new(-0.68f + side * 0.106f, y + 0.15f, 0.1f), ModelKit.AlongX, 0.03f, 0.004f, second, Surface.Plastic, 1);
            }
        }

        static void Chair(ModelKit k, Color color)
        {
            const float z = -0.72f;
            for (int i = 0; i < 5; i++)
            {
                var foot = Quaternion.Euler(0, i * 72, 0) * Vector3.forward * 0.29f;
                k.Pipe(new(0, 0.11f, z), new Vector3(0, 0.07f, z) + foot, 0.026f, Coal, Surface.Metal, 0.018f, 10);
                k.Ball(new Vector3(0, 0.03f, z) + foot, new(0.024f, 0.03f, 0.03f), Black, Surface.Rubber);
            }
            k.Pipe(new(0, 0.1f, z), new(0, 0.42f, z), 0.03f, ModelKit.Steel, Surface.Steel);
            k.Box(0, 0.47f, z, 0.46f, 0.1f, 0.48f, Black, Surface.Fabric);
            k.Box(0, 0.86f, z - 0.25f, 0.42f, 0.72f, 0.09f, Black, Surface.Fabric, -8);
            k.Box(0, 1.1f, z - 0.225f, 0.26f, 0.13f, 0.07f, color, Surface.Fabric, -8); // the pillow
            foreach (int side in new[] { -1, 1 })
            {
                k.Box(side * 0.235f, 0.5f, z, 0.07f, 0.13f, 0.46f, color, Surface.Fabric);
                k.Box(side * 0.22f, 0.86f, z - 0.225f, 0.06f, 0.6f, 0.12f, color, Surface.Fabric, -8);
                k.Box(side * 0.29f, 0.58f, z - 0.03f, 0.03f, 0.22f, 0.05f, Coal, Surface.Metal);
                k.Box(side * 0.29f, 0.7f, z, 0.08f, 0.03f, 0.27f, Coal, Surface.Rubber);
            }
        }

        /// <summary>The glowing picture, as one flat rectangle.</summary>
        public static Mesh Screen()
        {
            const float x = -0.12f, y = Top + 0.36f, z = 0.156f, w = 0.405f, h = 0.185f;
            return new Mesh
            {
                name = "Screen",
                vertices = new Vector3[] { new(x - w, y - h, z), new(x - w, y + h, z), new(x + w, y + h, z), new(x + w, y - h, z) },
                normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back },
                uv = new Vector2[] { new(0, 0), new(0, 1), new(1, 1), new(1, 0) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
        }
    }
}
