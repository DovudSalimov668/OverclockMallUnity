using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    /// <summary>
    /// Draws the frames and symbols of the windows. Everything is white, so the builder can give it
    /// any color. A shape is a function: how far is this point from the edge (minus = inside)?
    /// Saved in Assets/Materials/Ui. Delete a file there to have it drawn again.
    /// </summary>
    public static partial class UiPictures
    {
        const string Folder = StorePictures.Folder + "/Ui";

        // Frames: the corners stay as they are, only the middle is stretched.
        // Slabs: four corners that are never quite square. They are stretched as a whole, so long ones look slanted.
        public static Sprite Panel => Slab("SlabWindow", 1024, new(0.002f, 0.022f), new(0.988f, 0), new(1, 0.985f), new(0.012f, 1), 1);
        public static Sprite Round => Slab("SlabButton", 512, new(0, 0.03f), new(0.965f, 0.1f), new(1, 1), new(0.022f, 0.9f), 0.45f);
        /// <summary>For cards with text down to the edge, so nearly straight.</summary>
        public static Sprite CardShape => Slab("SlabCard", 256, new(0, 0), new(0.985f, 0.012f), new(1, 1), new(0.02f, 0.975f));
        /// <summary>A leaning tile behind a single letter.</summary>
        public static Sprite Tile => Slab("SlabTile", 128, new(0.05f, 0), new(0.92f, 0.07f), new(1, 0.96f), new(0, 0.9f), 0.6f);
        /// <summary>Leans to the right, for bars and marks.</summary>
        public static Sprite Lean => Slab("SlabLean", 256, new(0, 0), new(0.96f, 0), new(1, 1), new(0.04f, 1));
        /// <summary>Printed dots: large in the upper right corner, nothing at the lower left.</summary>
        public static Sprite Halftone => Frame("Halftone", 512, 0, p =>
        {
            var turned = new Vector2(p.x + p.y, p.y - p.x) * 0.7071f;
            var cell = new Vector2(Mathf.Repeat(turned.x, 16) - 8, Mathf.Repeat(turned.y, 16) - 8);
            float size = Mathf.Clamp01((p.x + p.y) / 512) * 9.5f;
            return size < 0.6f ? 0 : Mathf.Clamp01(size - cell.magnitude);
        });
        /// <summary>A star with uneven spikes.</summary>
        public static Sprite Burst => Frame("Burst", 512, 0, p =>
        {
            const int spikes = 11;
            float turn = Mathf.Repeat(Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2), 1) * spikes;
            int number = Mathf.FloorToInt(turn);
            float tip = 1 - Mathf.Abs(turn - number - 0.5f) * 2, longest = 175 + Mathf.Repeat(number * 47.7f, 75);
            return Mathf.Clamp01(Mathf.Lerp(108, longest, tip) - p.magnitude);
        });
        public static Sprite Glow => Frame("Glow", 96, 44, p => Mathf.Pow(Mathf.Clamp01(1 - (Rounded(p, 26, 12) + 1) / 20), 2));
        /// <summary>Bright at the top, nothing at the bottom.</summary>
        public static Sprite Fade => Frame("Fade", 32, 0, p => Mathf.Pow(Mathf.Clamp01(p.y / 32 + 0.5f), 1.6f));
        /// <summary>Bright in the middle, nothing at the left and right end.</summary>
        public static Sprite Beam => Frame("Beam", 128, 0, p => Mathf.SmoothStep(1, 0, Mathf.Abs(p.x) / 63));
        /// <summary>Bright in the middle of its height: the glow along a line.</summary>
        public static Sprite Shine => Frame("Shine", 128, 0, p => Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(p.y) / 62), 2.2f));
        public static Sprite Edges => Frame("Edges", 128, 0, p => Mathf.Pow(Mathf.Clamp01(p.magnitude / 88), 3.2f));
        public static Sprite Halo => Frame("Halo", 128, 0, p => Mathf.Pow(Mathf.Clamp01(1 - p.magnitude / 64), 1.8f));
        public static Sprite Ring => Frame("Ring", 128, 0, p => Line(p.magnitude - 58, 4));
        public static Sprite Disc => Frame("Disc", 128, 0, p => Mathf.Clamp01(62 - p.magnitude));
        /// <summary>A piece of a circle around the cross. It points to who hit you.</summary>
        public static Sprite Arc => Frame("Arc", 256, 0, p =>
            Line(p.magnitude - 112, 5) * Mathf.Clamp01((26 - Vector2.Angle(Vector2.up, p)) / 14));
        // Crumpled paper: folds with a bright and a dark side, fibers and small spots. Gives how bright each pixel is.
        static Func<Vector2, float> Paper(int size, float strength)
        {
            var random = new System.Random(size);
            float Any(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            var folds = new (Vector2 across, float place, float power, float width)[22];
            for (int i = 0; i < folds.Length; i++)
            {
                float turn = Any(0, Mathf.PI);
                folds[i] = (new(Mathf.Cos(turn), Mathf.Sin(turn)), Any(-0.5f, 0.5f) * size, Any(-0.11f, 0.11f), Any(0.03f, 0.16f) * size);
            }
            return p =>
            {
                float light = 0.84f;
                foreach (var (across, place, power, width) in folds)
                {
                    // Every fold bends a little, and is not equally deep everywhere.
                    float bend = Mathf.PerlinNoise(p.x * 5 / size + place, p.y * 5 / size + 9) - 0.5f;
                    float away = Vector2.Dot(p, across) - place + bend * size * 0.12f;
                    float deep = Mathf.PerlinNoise(p.x * 3 / size + width, p.y * 3 / size + place + 50);
                    light += (away > 0 ? 1 : -0.8f) * power * strength * deep * 1.6f * Mathf.Exp(-Mathf.Abs(away) / width);
                }
                light += (Mathf.PerlinNoise(p.x * 0.11f + 80, p.y * 0.55f + 80) - 0.5f) * 0.07f * strength; // fibers
                return light + (Any(0, 1) - 0.5f) * 0.05f;
            };
        }

        /// <summary>A soft shadow. The middle is stretched.</summary>
        public static Sprite Soft => Frame("SoftShadow", 256, 100, p =>
        {
            float x = Mathf.InverseLerp(126, 40, Mathf.Abs(p.x)), y = Mathf.InverseLerp(126, 40, Mathf.Abs(p.y));
            return Mathf.SmoothStep(0, 1, x) * Mathf.SmoothStep(0, 1, y);
        });
        /// <summary>One stroke with a dry brush, from left to right.</summary>
        public static Sprite Brush => Frame("Brush", 1024, 0, p =>
        {
            float along = p.x / 1024 + 0.5f, across = p.y / 512;
            float hair = Mathf.PerlinNoise(along * 7, across * 46 + 20), rough = Mathf.PerlinNoise(along * 34, across * 90);
            float edge = 0.86f + (Mathf.PerlinNoise(along * 9, 3) - 0.5f) * 0.3f - Mathf.Abs(across);
            float dry = Mathf.InverseLerp(0.35f, 1, along) * 0.75f; // the paint runs out on the right
            float start = Mathf.InverseLerp(0, 0.03f + hair * 0.05f, along), end = Mathf.InverseLerp(1, 0.86f + hair * 0.1f, along);
            return Mathf.Clamp01(edge * 14) * Mathf.Clamp01((hair * 0.75f + rough * 0.4f - dry * 0.62f) * 9 - 0.6f) * start * end;
        });
        /// <summary>Drops of ink.</summary>
        public static Sprite Splash => Frame("Splash", 512, 0, p =>
        {
            var random = new System.Random(77);
            float ink = 0;
            for (int i = 0; i < 46; i++)
            {
                float turn = (float)random.NextDouble() * 6.283f, far = Mathf.Pow((float)random.NextDouble(), 0.8f) * 235, size = Mathf.Lerp(62, 2, far / 235) * (0.35f + (float)random.NextDouble());
                ink = Mathf.Max(ink, Mathf.Clamp01(size - Vector2.Distance(p, new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * far)));
            }
            return ink;
        });

        static Sprite Slab(string name, int size, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float folds = 0)
        {
            Vector2[] corners = { a, b, c, d };
            for (int i = 0; i < 4; i++) corners[i] = (corners[i] - Vector2.one / 2) * (size - 2);
            return Frame(name, size, 0, p =>
            {
                float inside = 1;
                for (int i = 0; i < 4; i++)
                {
                    Vector2 from = corners[i], edge = (corners[(i + 1) % 4] - from).normalized;
                    inside = Mathf.Min(inside, Mathf.Clamp01(edge.x * (p.y - from.y) - edge.y * (p.x - from.x) + 0.5f));
                }
                return inside;
            }, folds > 0 ? Paper(size, folds) : null);
        }

        static float Rounded(Vector2 p, float half, float radius)
        {
            var far = new Vector2(Mathf.Abs(p.x) - half + radius, Mathf.Abs(p.y) - half + radius);
            return Vector2.Max(far, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(far.x, far.y), 0) - radius;
        }

        static float Line(float distance, float width) => Mathf.Clamp01(0.5f + width / 2 - Mathf.Abs(distance + width / 2));

        // "alpha" gets a point in pixels, measured from the middle.
        static Sprite Frame(string name, int size, int border, Func<Vector2, float> alpha, Func<Vector2, float> light = null)
        {
            string path = $"{Folder}/{name}.png";
            if (!File.Exists(path))
            {
                var picture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        var place = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f);
                        float bright = light == null ? 1 : Mathf.Clamp01(light(place));
                        picture.SetPixel(x, y, new Color(bright, bright, bright, alpha(place)));
                    }
                Directory.CreateDirectory(Folder);
                File.WriteAllBytes(path, picture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(picture);
                AssetDatabase.ImportAsset(path);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = Vector4.one * border;
                importer.mipmapEnabled = border == 0; // symbols are often shown much smaller
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed; // small, and thin lines stay clean
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
