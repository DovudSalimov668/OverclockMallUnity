using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Old wallpaper and wet carpet.
    public static partial class StorePictures
    {
        static float Dirt(float x, float y) =>
            Mathf.Lerp(0.82f, 1, Mathf.PerlinNoise(x * 4 + 3, y * 4)) * Mathf.Lerp(0.92f, 1, Mathf.PerlinNoise(x * 23, y * 23 + 9)) * Mathf.Lerp(0.95f, 1, Mathf.PerlinNoise(x * 90, y * 90));

        /// <summary>Thin stripes with small arrows between them.</summary>
        public static Texture2D YellowWallpaper() => FromPixels("Backrooms/Wallpaper", 512, 512, (x, y) =>
        {
            float column = Mathf.Repeat(x * 8, 1), arrow = Mathf.Repeat(y * 10 + Mathf.Abs(column - 0.5f) * 1.3f, 1);
            float light = column < 0.05f || column > 0.95f ? 0.86f : arrow < 0.16f && Mathf.Abs(column - 0.5f) < 0.3f ? 0.9f : 1;
            return Color.white * (light * Dirt(x, y));
        });

        /// <summary>Large diamonds with a flower in each, for the hotel.</summary>
        public static Texture2D HotelWallpaper() => FromPixels("Backrooms/HotelWallpaper", 512, 512, (x, y) =>
        {
            Vector2 p = new(Mathf.Repeat(x * 4 + (Mathf.Repeat(y * 4, 2) < 1 ? 0 : 0.5f), 1) - 0.5f, Mathf.Repeat(y * 4, 1) - 0.5f);
            float diamond = Mathf.Abs(p.x) + Mathf.Abs(p.y), petals = p.magnitude - 0.2f - 0.09f * Mathf.Cos(Mathf.Atan2(p.y, p.x) * 6);
            float light = Mathf.Abs(diamond - 0.47f) < 0.02f ? 1.25f : petals < 0 ? (petals > -0.03f ? 1.3f : 1.1f) : 0.78f;
            return Color.white * (light * 0.75f * Dirt(x, y));
        });

        public static Texture2D Carpet() => FromPixels("Backrooms/Carpet", 512, 512, (x, y) =>
        {
            float fibers = Mathf.PerlinNoise(x * 210, y * 60) * 0.5f + Mathf.PerlinNoise(x * 60, y * 210) * 0.5f;
            float wet = Mathf.SmoothStep(0.72f, 1, Mathf.PerlinNoise(x * 3 + 7, y * 3 + 2) * 1.5f);
            return Color.white * (Mathf.Lerp(0.6f, 1, fibers) * wet);
        });

        /// <summary>Small white bathroom tiles.</summary>
        public static Texture2D PoolTiles() => FromPixels("Backrooms/PoolTiles", 512, 512, (x, y) =>
        {
            float a = Mathf.Repeat(x * 8, 1), b = Mathf.Repeat(y * 8, 1);
            if (a < 0.045f || b < 0.045f) return new Color(0.62f, 0.7f, 0.7f);
            float each = Mathf.Repeat(Mathf.Sin(Mathf.Floor(x * 8) * 12.9f + Mathf.Floor(y * 8) * 78.2f) * 43758, 1);
            return Color.white * Mathf.Lerp(0.9f, 1, each);
        });
    }
}
