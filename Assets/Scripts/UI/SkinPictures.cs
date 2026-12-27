using System;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Draws the two pictures of a UI style: the fill gets the color of the button, the frame lies on top.
    /// Their corners keep their size however large the button is.
    /// </summary>
    public class SkinPictures : IDisposable
    {
        const int Size = 96, Border = 30;

        public Sprite Fill { get; }
        public Sprite Frame { get; }

        public SkinPictures(SkinShape shape)
        {
            bool isPixelated = shape is SkinShape.Block or SkinShape.Wood;
            Fill = Draw((x, y) => FillOf(shape, x, y), isPixelated);
            Frame = Draw((x, y) => FrameOf(shape, x, y), isPixelated);
        }

        static Sprite Draw(Func<float, float, Vector2> look, bool isPixelated)
        {
            var picture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = isPixelated ? FilterMode.Point : FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    var (px, py) = isPixelated ? (x / 3 * 3 + 1.5f, y / 3 * 3 + 1.5f) : (x + 0.5f, y + 0.5f);
                    Vector2 look2 = look(px, py); // x = how bright, y = how solid
                    float light = Mathf.Clamp01(look2.x);
                    pixels[y * Size + x] = new Color(light, light, light, Mathf.Clamp01(look2.y));
                }
            picture.SetPixels(pixels);
            picture.Apply(false, true);
            var sprite = Sprite.Create(picture, new Rect(0, 0, Size, Size), Vector2.one / 2, 100, 0, SpriteMeshType.FullRect, Vector4.one * Border);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        // How far a point is from the nearest edge, and from the nearest corner cut at 45 degrees.
        static float Edge(float x, float y) => Mathf.Min(Mathf.Min(x, Size - x), Mathf.Min(y, Size - y));
        static float Line(float distance, float width) => Mathf.Clamp01(width / 2 + 0.5f - Mathf.Abs(distance));
        static float Cut(float x, float y, float size)
        {
            // only top left and bottom right
            float a = (x + (Size - y) - size) * 0.707f, b = (Size - x + y - size) * 0.707f;
            return Mathf.Min(Edge(x, y), Mathf.Min(a, b));
        }
        static float Round(float x, float y, float radius)
        {
            float dx = Mathf.Max(0, radius - Mathf.Min(x, Size - x)), dy = Mathf.Max(0, radius - Mathf.Min(y, Size - y));
            return dx > 0 && dy > 0 ? radius - new Vector2(dx, dy).magnitude : Edge(x, y);
        }

        static Vector2 FillOf(SkinShape shape, float x, float y)
        {
            float edge = Edge(x, y), up = y / Size;
            switch (shape)
            {
                case SkinShape.Block:
                    bool isLight = y > Size - 9 && x < Size - 6 || x < 9 && y > 6, isDark = y < 9 || x > Size - 9;
                    return new(isLight ? 1 : isDark ? 0.5f : 0.78f, 1);
                case SkinShape.Wood:
                    float plank = Mathf.Repeat(y, 24) < 3 ? 0.62f : 0.86f + 0.08f * Mathf.Sin(x * 0.35f + Mathf.Floor(y / 24) * 2);
                    return new(edge < 3 ? 0.5f : plank, 1);
                case SkinShape.Ornate: return new(0.8f + 0.2f * up, Mathf.Clamp01(edge / 9) * 0.94f);
                case SkinShape.CutCorner: return new(0.85f + 0.15f * up, Mathf.Clamp01(Cut(x, y, 20)));
                case SkinShape.Terminal: return new(Mathf.Repeat(y, 4) < 2 ? 1 : 0.78f, Round(x, y, 8) * 0.95f);
                case SkinShape.Plate:
                    float scratch = 0.9f + 0.1f * Mathf.PerlinNoise(x * 0.5f, y * 0.06f);
                    return new((edge < 5 ? 0.6f : 1) * scratch * (0.75f + 0.25f * up), Mathf.Clamp01(Mathf.Min(Cut(x, y, 12), Cut(Size - x, y, 12))));
                case SkinShape.Hologram: return new(Mathf.Repeat(y, 6) < 1.5f ? 0.7f : 1, 0.78f);
                case SkinShape.Thin: return new(0.85f + 0.15f * up, Mathf.Clamp01(edge / 3) * 0.93f);
                case SkinShape.Comic: return new(up > 0.55f ? 1 : 0.86f, Mathf.Clamp01(Round(x, y, 14)));
                case SkinShape.Soft: return new(0.9f + 0.1f * up, Mathf.Clamp01(Round(x, y, 16)));
                default: return new(0.88f + 0.12f * up, 1);
            }
        }

        static Vector2 FrameOf(SkinShape shape, float x, float y)
        {
            float edge = Edge(x, y), cx = Mathf.Min(x, Size - x), cy = Mathf.Min(y, Size - y);
            switch (shape)
            {
                case SkinShape.Block: return new(y > Size / 2f ? 1 : 0.55f, edge < 3 ? 1 : 0);
                case SkinShape.Wood:
                    bool isNail = cx is > 9 and < 15 && cy is > 9 and < 15;
                    return new(edge < 3 ? 0.35f : isNail ? 0.5f : 1, edge < 6 || isNail ? 1 : 0);
                case SkinShape.Ornate:
                    // A thin line with a diamond and a curl in every corner
                    float diamond = Mathf.Abs(cx - 12) + Mathf.Abs(cy - 12), curl = new Vector2(cx - 21, cy - 21).magnitude;
                    float line = cx > 19 || cy > 19 ? Line(edge - 12, 1.4f) : 0;
                    return new(1, Mathf.Max(line, Mathf.Max(Mathf.Clamp01(5.5f - diamond), cx < 24 && cy < 24 ? Line(curl - 6, 1.3f) * 0.8f : 0)));
                case SkinShape.CutCorner:
                    float cut = Cut(x, y, 20);
                    return new(1, Mathf.Max(Line(cut - 1.5f, 2), x < 28 && y < 7 && cut > 0 ? 1 : 0));
                case SkinShape.Terminal: return new(1, Mathf.Max(Line(Round(x, y, 8) - 2, 2.2f), Line(Round(x, y, 8) - 6.5f, 1) * 0.5f));
                case SkinShape.Plate:
                    float plate = Mathf.Min(Cut(x, y, 12), Cut(Size - x, y, 12)), bolt = new Vector2(cx - 13, cy - 13).magnitude;
                    return new(1, Mathf.Max(Line(plate - 1.5f, 2.5f), Mathf.Clamp01(3.5f - bolt) * 0.8f));
                case SkinShape.Hologram: return new(1, Mathf.Max(cx < 22 || cy < 22 ? (cx < 22 && cy < 22 ? Line(edge - 1.5f, 3) : 0) : 0, Mathf.Clamp01(1 - edge / 14) * 0.35f));
                case SkinShape.Thin: return new(1, Mathf.Max(Line(edge - 2, 1.3f), Line(edge - 6, 1) * 0.45f));
                case SkinShape.Comic: return new(1, Line(Round(x, y, 14) - 2.5f, 5.5f));
                case SkinShape.Soft: return new(1, y < 5 && Round(x, y, 16) > 0 ? 1 : 0);
                default: return new(1, x < 4 ? 1 : 0);
            }
        }

        public void Dispose()
        {
            foreach (var sprite in new[] { Fill, Frame })
            {
                UnityEngine.Object.Destroy(sprite.texture);
                UnityEngine.Object.Destroy(sprite);
            }
        }
    }
}
