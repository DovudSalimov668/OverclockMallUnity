using UnityEngine;

namespace OverclockMall.EditorTools
{
    // The hall in front of the store: closed shops, pillars and plants to hide behind.
    public static partial class StoreSceneBuilder
    {
        const float MallLeft = -24, MallRight = 28, MallFar = -14, MallHeight = 6, MallShutterHeight = 2.9f;

        static void BuildMall()
        {
            float t = WallThickness;
            Box("Mall Floor", materials.MallFloor, new(MallLeft, -0.3f, MallFar), new(MallRight, 0, 0));
            Box("Mall Ceiling", materials.Ceiling, new(MallLeft, MallHeight, MallFar), new(MallRight, MallHeight + t, 0));
            Box("Mall Left", materials.Wall, new(MallLeft - t, 0, MallFar), new(MallLeft, MallHeight, 0));
            Box("Mall Right", materials.Wall, new(MallRight, 0, MallFar), new(MallRight + t, MallHeight, 0));
            Box("Mall Wall", materials.Wall, new(MallLeft, 0, MallFar - t), new(MallRight, MallHeight, MallFar));
            // On our side, the wall has a gap for the store.
            Box("Mall Wall", materials.Wall, new(MallLeft, 0, 0), new(-HalfWidth, MallHeight, t));
            Box("Mall Wall", materials.Wall, new(HalfWidth, 0, 0), new(MallRight, MallHeight, t));
            Box("Mall Wall", materials.Wall, new(-HalfWidth, Height, 0), new(HalfWidth, MallHeight, t));
            NeonSign("ByteForge PC", "#2f9bff", 130, new Vector3(0, 5.3f, -0.03f), 0);

            // The neighbors, with the names and neon colors from storeZones.json.
            ClosedShop(-18, false, "Phones & Mobile", "#e8f4ff");
            ClosedShop(-10.8f, false, "Gaming Arcade", "#ff3fd8");
            ClosedShop(-3.6f, false, "Solar & Energy", "#ffd23f");
            ClosedShop(3.6f, false, "Audio & Hi-Fi", "#a970ff");
            ClosedShop(10.8f, false, "Home Appliances", "#ff8c42");
            ClosedShop(18, false, "Drones & RC", "#3fffe0");
            ClosedShop(-16, true, "Repair Corner", "#9cff57");
            ClosedShop(16, true, "Supermarket", "#5cff8d");

            foreach (float x in new[] { -13.5f, -5, 9, 17.5f }) Pillar(x, -7);
            foreach (float x in new[] { -9.2f, 2, 13.2f }) PlantIsland(x, -7);

            // The corner of the mall cop, with warning stripes on the floor.
            for (float x = 21; x <= 27; x += 1)
                Box("Warning Stripe", materials.Warning, new(x, 0, -11.2f), new(x + 0.5f, 0.004f, -11), false);
            NeonSign("SECURITY", "#ff4d4d", 120, new Vector3(MallRight - 0.03f, 4.2f, -7), 90);

            for (float x = -20; x <= 25; x += 7.5f)
            {
                foreach (float z in new[] { -10.5f, -3.5f })
                    Box("Lamp", materials.Lamp, new(x - 0.8f, MallHeight - 0.05f, z - 0.25f), new(x + 0.8f, MallHeight, z + 0.25f), false);
                PointLight(new Vector3(x, 4.4f, -7), 13, 9);
            }
        }

        // "ourSide" is the wall with our own store. There, everything looks the other way.
        static void ClosedShop(float x, bool ourSide, string name, string neon)
        {
            const float half = 2.6f, post = 0.2f, high = MallShutterHeight;
            float wall = ourSide ? 0 : MallFar, outward = ourSide ? -1 : 1;
            void Front(string part, Material material, float x0, float x1, float y0, float y1, float thick)
            {
                float z = wall + outward * thick;
                Box(part, material, new(x0, y0, Mathf.Min(wall, z)), new(x1, y1, Mathf.Max(wall, z)), false);
            }
            Front("Mall Shutter", materials.Shutter, x - half, x + half, 0, high, 0.05f);
            Front("Mall Post", materials.Metal, x - half - post, x - half, 0, high, 0.1f);
            Front("Mall Post", materials.Metal, x + half, x + half + post, 0, high, 0.1f);
            Front("Mall Sign", materials.Dark, x - half - post, x + half + post, high, high + 0.9f, 0.1f);
            NeonSign(name, neon, 62, new Vector3(x, high + 0.45f, wall + outward * 0.11f), ourSide ? 0 : 180);
        }

        static void Pillar(float x, float z)
        {
            Box("Pillar", materials.Wall, new(x - 0.45f, 0, z - 0.45f), new(x + 0.45f, MallHeight, z + 0.45f));
            Box("Pillar Base", materials.Metal, new(x - 0.5f, 0, z - 0.5f), new(x + 0.5f, 0.25f, z + 0.5f), false);
            Box("Pillar Light", materials.Neon, new(x - 0.46f, 2.6f, z - 0.46f), new(x + 0.46f, 2.66f, z + 0.46f), false);
        }

        static void PlantIsland(float x, float z)
        {
            Box("Planter", materials.WoodDark, new(x - 1.6f, 0, z - 0.5f), new(x + 1.6f, 0.55f, z + 0.5f));
            for (float px = x - 1.1f; px <= x + 1.2f; px += 1.1f) Furniture("pottedPlant", new(px, 0.4f, z), px * 70, false);
            Furniture("benchCushion", new(x, 0, z - 1.05f), 0);
            Furniture("benchCushion", new(x, 0, z + 1.05f), 180);
        }

        // Text in the world instead of on the screen. "turn" says which way it looks.
        static void NeonSign(string text, string color, int size, Vector3 position, float turn)
        {
            var sign = Canvas("Sign " + text, RenderMode.WorldSpace);
            sign.transform.SetPositionAndRotation(position, Quaternion.Euler(0, turn, 0));
            sign.transform.localScale = Vector3.one * 0.01f;
            sign.GetComponent<RectTransform>().sizeDelta = new Vector2(1400, 200);
            Label(sign.transform, "Text", text, size, color, Vector2.one / 2, Vector2.zero, new(1400, 200));
        }

        static void PointLight(Vector3 position, float range, float intensity)
        {
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(store);
            light.transform.position = position;
            light.type = LightType.Point;
            light.range = range;
            light.intensity = intensity;
            light.color = PartCatalog.ParseColor("#cfe2ff");
            light.shadows = LightShadows.None;
        }
    }
}
