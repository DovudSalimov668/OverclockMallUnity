using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace OverclockMall.EditorTools
{
    /// <summary>
    /// Draws the pictures that no download has: what the screens show, leaves and lamps. Each one
    /// is drawn once and saved in Assets/Materials. Delete the file to have it drawn again.
    /// </summary>
    public static partial class StorePictures
    {
        internal const string Folder = "Assets/Materials";

        /// <summary>A computer desktop with a few windows, for monitors and laptops.</summary>
        public static Texture2D Desktop() => FromUi("ScreenDesktop", 512, 384, screen =>
        {
            Box(screen, "#123a63", 0, 0, 512, 384);
            for (int i = 0; i < 12; i++) Box(screen, i % 2 == 0 ? "#17497c" : "#1b5590", 256 + i * 26, i * 14 - 60, 60, 460, 28);
            for (int i = 0; i < 5; i++) Box(screen, new[] { "#ffd43b", "#51cf66", "#ff7ae0", "#7cc4ff", "#ff922b" }[i], -226, 160 - i * 52, 30, 30);

            Box(screen, "#0d1220", -30, 40, 300, 200);
            Box(screen, "#2f3b57", -30, 130, 300, 20);
            Text(screen, "Overclock Monitor", "#cfe2ff", 13, -30, 130, 280);
            for (int i = 0; i < 14; i++)
            {
                float height = 30 + 70 * Mathf.Abs(Mathf.Sin(i * 0.9f)) + i * 3;
                Box(screen, height > 95 ? "#ff6b6b" : "#51cf66", -165 + i * 20, -48 + height / 2, 13, height);
            }
            Box(screen, "#e6ebf5", 140, -50, 190, 130);
            Box(screen, "#c02f9d", 140, 6, 190, 18);
            for (int i = 0; i < 5; i++) Box(screen, "#9aa7bd", 125 - i % 2 * 12, -18 - i * 17, 140 - i % 2 * 24, 6);

            Box(screen, "#0a0f1a", 0, -178, 512, 28);
            Box(screen, "#7cc4ff", -238, -178, 18, 18);
            Text(screen, "4.8 GHz   83 °C   23:59", "#cfe2ff", 13, 160, -178, 180);
        });

        /// <summary>An ad, for the televisions.</summary>
        public static Texture2D Show() => FromUi("ScreenShow", 768, 432, screen =>
        {
            Box(screen, "#2a0b3d", 0, 0, 768, 432);
            for (int i = 0; i < 16; i++) Box(screen, i % 2 == 0 ? "#c02f9d" : "#5b1f86", 0, 0, 1100, 22, i * 11.25f);
            Box(screen, "#12061f", 0, 0, 620, 270);
            Box(screen, "#ffd43b", 0, 131, 620, 8);
            Box(screen, "#ffd43b", 0, -131, 620, 8);
            Text(screen, "<b>MEGA SALE</b>", "#ffd43b", 84, 0, 50, 620);
            Text(screen, "<b>-30 %</b>  ON ALL GPUs", "#ffffff", 44, 0, -30, 620);
            Text(screen, "ByteForge PC  ·  only while stock lasts", "#ff9df0", 24, 0, -92, 620);
        });

        /// <summary>A leaf from close by: lighter veins along the middle.</summary>
        public static Texture2D Leaves() => FromPixels("Leaves", 128, 128, (x, y) =>
        {
            float side = Mathf.Abs(x - 0.5f) * 2, vein = Mathf.Repeat(y * 8 - side * 2.5f, 1);
            float light = 0.62f + 0.16f * Mathf.PerlinNoise(x * 9, y * 9);
            if (side < 0.05f) light = 1;
            else if (vein < 0.12f) light += 0.18f;
            return new Color(light * 0.55f, light, light * 0.5f);
        });

        /// <summary>A lamp with a frame and a grid of small prisms.</summary>
        public static Texture2D Lamp() => FromPixels("Lamp", 256, 128, (x, y) =>
        {
            bool frame = x < 0.02f || x > 0.98f || y < 0.05f || y > 0.95f;
            float prism = Mathf.Max(Mathf.Abs(Mathf.Repeat(x * 32, 1) - 0.5f), Mathf.Abs(Mathf.Repeat(y * 10, 1) - 0.5f)) * 2;
            return Color.white * (frame ? 0.55f : Mathf.Lerp(1, 0.8f, prism * prism * prism));
        });

        /// <summary>Glowing rings, for the plate in the middle of the workbench.</summary>
        public static Texture2D Rings() => FromPixels("Rings", 128, 128, (x, y) =>
        {
            float middle = new Vector2(x - 0.5f, y - 0.5f).magnitude * 2;
            float ring = Mathf.Pow(Mathf.Abs(Mathf.Cos(middle * Mathf.PI * 3.5f)), 6);
            return Color.white * (middle > 1 ? 0.35f : Mathf.Lerp(0.45f, 1, ring));
        });

        /// <summary>A soft white ball for smoke. Outside, it is transparent.</summary>
        public static Texture2D Puff() => FromPixels("Puff", 128, 128, (x, y) =>
        {
            float middle = new Vector2(x - 0.5f, y - 0.5f).magnitude * 2;
            float clouds = 0.6f + 0.6f * Mathf.PerlinNoise(x * 5, y * 5);
            return new Color(1, 1, 1, Mathf.SmoothStep(1, 0, middle) * Mathf.Clamp01(clouds) * 0.8f);
        }, true);

        /// <summary>80 x 80 cm of a shelf's back wall: holes for hooks, and a post with slots.</summary>
        public static Texture2D Pegboard() => FromPixels("Pegboard", 1024, 1024, (x, y) =>
        {
            const float size = 80, hole = 2.5f, post = 3; // in centimeters
            float cx = x * size, cy = y * size;
            float light = 0.93f + 0.07f * Mathf.PerlinNoise(x * 40, y * 40);
            if (cx < post)
            {
                bool slot = Mathf.Abs(Mathf.Abs(cx - post / 2) - 0.7f) < 0.18f && Mathf.Repeat(cy, 5) is > 1.2f and < 3.8f;
                light *= slot ? 0.2f : cx < 0.12f || cx > post - 0.12f ? 0.6f : 0.88f;
            }
            else
            {
                var middle = new Vector2(Mathf.Repeat(cx - post, hole) - hole / 2, Mathf.Repeat(cy, hole) - hole / 2);
                light *= Mathf.Lerp(0.22f, 1, Mathf.InverseLerp(0.26f, 0.36f, middle.magnitude));
            }
            return Color.white * (cy < 0.2f ? light * 0.55f : light); // the joint between two plates
        });

        /// <summary>One drawer of the workbench, 60 x 29 cm, with a handle and a name plate.</summary>
        public static Texture2D Drawer() => FromUi("Drawer", 512, 256, drawer =>
        {
            Box(drawer, "#0c1019", 0, 0, 512, 256);
            Box(drawer, "#5b6c8f", 0, 0, 496, 240);
            Box(drawer, "#3c4965", 3, -3, 490, 234);
            Box(drawer, "#1b2233", 0, 38, 250, 40);
            Box(drawer, "#aab6cc", 0, 46, 236, 16);
            Box(drawer, "#717f9b", 0, 36, 236, 5);
            Box(drawer, "#e6ebf5", 0, -46, 150, 46);
            Text(drawer, "<b>PARTS</b>", "#2a3347", 28, 0, -46, 150);
            foreach (int x in new[] { -228, 228 })
                foreach (int y in new[] { -100, 100 })
                    Box(drawer, "#aab6cc", x, y, 9, 9, 45);
        });

        /// <summary>64 x 4 cm of price tags, for the front edge of the boards.</summary>
        public static Texture2D PriceTags() => FromUi("PriceTags", 1024, 64, rail =>
        {
            var tags = new[] { ("RAM 16 GB", "49.99"), ("SSD 1 TB", "79.99"), ("FAN 120", "12.50"), ("CPU 8C", "299.-"), ("GPU SALE", "499.-"), ("PSU 750", "89.95") };
            Box(rail, "#5b6579", 0, 0, 1024, 64);
            Box(rail, "#8b96ab", 0, 29, 1024, 6);
            for (int i = 0; i < tags.Length; i++)
            {
                float middle = (i + 0.5f) * 1024 / tags.Length - 512;
                Box(rail, i == 4 ? "#ffd43b" : "#f4f6fa", middle, -3, 146, 50);
                Text(rail, tags[i].Item1, "#3a4356", 13, middle - 22, 13, 100);
                Text(rail, $"<b>{tags[i].Item2}</b>", i == 4 ? "#c4162a" : "#11151f", 27, middle - 20, -10, 104);
                for (int bar = 0; bar < 9; bar++) Box(rail, "#11151f", middle + 38 + bar * 3.6f, -4, bar % 3 == 0 ? 2.4f : 1.2f, 36);
            }
        });

        static Texture2D FromPixels(string name, int width, int height, Func<float, float, Color> color, bool transparent = false) => Saved(name, () =>
        {
            var picture = new Texture2D(width, height, transparent ? TextureFormat.RGBA32 : TextureFormat.RGB24, false);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    picture.SetPixel(x, y, color((x + 0.5f) / width, (y + 0.5f) / height));
            return picture;
        });

        // Puts the UI in front of a camera of its own, and photographs it.
        static Texture2D FromUi(string name, int width, int height, Action<Transform> draw) => Saved(name, () =>
        {
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var camera = new GameObject("Photo Camera").AddComponent<Camera>();
            camera.transform.position = new Vector3(0, -500, 0); // far away from the store
            camera.orthographic = true;
            camera.orthographicSize = height / 2f;
            camera.targetTexture = target;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 20;

            var canvas = new GameObject("Photo").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.transform.position = camera.transform.position + Vector3.forward * 10;
            canvas.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);
            draw(canvas.transform);
            Canvas.ForceUpdateCanvases();
            camera.Render();

            RenderTexture.active = target;
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            RenderTexture.active = null;
            Object.DestroyImmediate(canvas.gameObject);
            Object.DestroyImmediate(camera.gameObject);
            RenderTexture.ReleaseTemporary(target);
            return picture;
        });

        // "data" = the numbers in the picture are not colors. "bumps" = they are directions.
        internal static Texture2D Saved(string name, Func<Texture2D> draw, bool data = false, bool bumps = false)
        {
            string path = $"{Folder}/{name}.png";
            if (!File.Exists(path))
            {
                var picture = draw();
                File.WriteAllBytes(path, picture.EncodeToPNG());
                Object.DestroyImmediate(picture);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.anisoLevel = 8;
                importer.sRGBTexture = !data;
                if (bumps) importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void Box(Transform parent, string color, float x, float y, float width, float height, float turn = 0)
        {
            var image = new GameObject("Box").AddComponent<Image>();
            image.color = PartCatalog.ParseColor(color);
            Place(image.rectTransform, parent, x, y, width, height, turn);
        }

        static void Text(Transform parent, string words, string color, int size, float x, float y, float width)
        {
            var text = new GameObject("Text").AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = words;
            text.fontSize = size;
            text.color = PartCatalog.ParseColor(color);
            text.alignment = TextAnchor.MiddleCenter;
            Place(text.rectTransform, parent, x, y, width, size * 1.6f, 0);
        }

        static void Place(RectTransform area, Transform parent, float x, float y, float width, float height, float turn)
        {
            area.SetParent(parent, false);
            area.anchoredPosition = new Vector2(x, y);
            area.sizeDelta = new Vector2(width, height);
            area.localRotation = Quaternion.Euler(0, 0, turn);
        }
    }
}
