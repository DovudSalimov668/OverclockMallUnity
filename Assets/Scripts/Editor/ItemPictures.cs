using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OverclockMall.EditorTools
{
    /// <summary>
    /// Puts 16 surfaces (steel, rubber, computer chips, ...) next to each other in ONE picture, and
    /// Unity cuts it into a stack. One stack means one material for all items, and that is fast to
    /// draw. Most of them are grey, because the colors are stored in the meshes. Without the
    /// downloaded textures, the surfaces are simply smooth.
    /// </summary>
    public static class ItemPictures
    {
        const int Size = 512, PerRow = 4; // pixels of one surface, and how many are in a row
        const float Brightness = 0.8f;

        // These keep the colors of the photo.
        static bool IsColored(Surface surface) => surface is Surface.Tech or Surface.TechLight or Surface.Carbon;

        // Some surfaces have their file under another name.
        static string File(Surface surface) => surface switch
        {
            Surface.Paint => "Powder",
            Surface.Food => "Wall",
            _ => surface.ToString()
        };

        public static Texture2DArray Colors() => Combine("Items_Color", "Color.jpg", Color.white, true, false, (surface, pixels) =>
        {
            if (IsColored(surface)) return pixels;
            float average = pixels.Average(p => p.grayscale);
            return pixels.Select(p => Color.white * Mathf.Min(1, p.grayscale / average * Brightness));
        });

        public static Texture2DArray Bumps() => Combine("Items_Normal", "Normal.jpg", new Color(0.5f, 0.5f, 1), false, true, (_, pixels) => pixels);

        /// <summary>Red says how much metal there is, the invisible alpha channel how smooth it is.</summary>
        public static Texture2DArray Mask() => Combine("Items_Mask", "Mask.png", new Color(0, 0, 0, 0.45f), false, false, (_, pixels) => pixels);

        static Texture2DArray Combine(string name, string file, Color missing, bool colors, bool bumps,
            Func<Surface, Color[], System.Collections.Generic.IEnumerable<Color>> change)
        {
            string path = $"{StorePictures.Folder}/{name}.png";
            // Drawing and importing take a few seconds, so only when a source picture is newer.
            var sources = ((Surface[])Enum.GetValues(typeof(Surface))).Select(x => $"{StoreMaterials.Textures}/{File(x)}_{file}").Where(System.IO.File.Exists);
            bool isReady = System.IO.File.Exists(path) && sources.All(x => System.IO.File.GetLastWriteTimeUtc(x) < System.IO.File.GetLastWriteTimeUtc(path));
            if (isReady && AssetDatabase.LoadAssetAtPath<Texture2DArray>(path) is Texture2DArray ready) return ready;

            var picture = new Texture2D(Size * PerRow, Size * PerRow, TextureFormat.RGBA32, false, true);
            foreach (Surface surface in Enum.GetValues(typeof(Surface)))
            {
                string source = $"{StoreMaterials.Textures}/{File(surface)}_{file}";
                var pixels = System.IO.File.Exists(source) ? change(surface, Read(source)).ToArray() : Enumerable.Repeat(missing, Size * Size).ToArray();
                int row = PerRow - 1 - (int)surface / PerRow; // the stack starts at the top left
                picture.SetPixels((int)surface % PerRow * Size, row * Size, Size, Size, pixels);
            }
            System.IO.File.WriteAllBytes(path, picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = bumps ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2DArray;
            var cut = new TextureImporterSettings();
            importer.ReadTextureSettings(cut);
            (cut.flipbookColumns, cut.flipbookRows) = (PerRow, PerRow);
            importer.SetTextureSettings(cut);
            (importer.sRGBTexture, importer.anisoLevel, importer.maxTextureSize, importer.wrapMode) = (colors, 8, Size * PerRow, TextureWrapMode.Repeat);
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2DArray>(path);
        }

        // Unity makes smaller copies of a picture, each half as large. We take the one that fits.
        static Color[] Read(string path)
        {
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, true, true);
            picture.LoadImage(System.IO.File.ReadAllBytes(path));
            int level = Mathf.Max(0, Mathf.RoundToInt(Mathf.Log(picture.width / (float)Size, 2)));
            var small = picture.GetPixels(level);
            int width = Mathf.Max(1, picture.width >> level), height = small.Length / width;
            // Not every picture is square or large enough: then some points are used twice.
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    pixels[y * Size + x] = small[y * height / Size * width + x * width / Size];
            Object.DestroyImmediate(picture);
            return pixels;
        }
    }
}
