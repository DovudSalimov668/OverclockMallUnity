using UnityEngine;

namespace OverclockMall.EditorTools
{
    // The front sides of products, for the shelves of the big mall.
    public static partial class StorePictures
    {
        /// <summary>
        /// Eight rows with four boxes each: PC parts, phones, cartons, cans, cereals, tools in
        /// plastic, speakers and toys. White parts get the color of the product later.
        /// </summary>
        public static Texture2D Products() => FromPixels("Products", 1024, 1024, (x, y) =>
        {
            int row = Mathf.Min(7, (int)(y * 8)), kind = Mathf.Min(3, (int)(x * 4));
            float u = Mathf.Repeat(x * 4, 1), v = Mathf.Repeat(y * 8, 1);
            float middle = new Vector2(u - 0.5f, v - 0.55f).magnitude;
            bool Inside(float u0, float u1, float v0, float v1) => u > u0 && u < u1 && v > v0 && v < v1;
            // A few short lines that look like print.
            bool Print(float v0, int lines) => Inside(0.12f, 0.5f + 0.1f * kind, v0, v0 + lines * 0.07f) && Mathf.Repeat((v - v0) / 0.07f, 1) < 0.45f;

            float light = row switch
            {
                0 => Inside(0.1f, 0.9f, 0.36f, 0.86f) ? Fans(u, v) : Print(0.12f, 2) ? 0.15f : 1,
                1 => Inside(0.2f, 0.8f, 0.2f, 0.92f) ? (Inside(0.25f, 0.75f, 0.27f, 0.88f) ? 0.35f + 0.4f * Mathf.Repeat(u + v + kind * 0.2f, 1) : 0.08f) : 1,
                2 => Mathf.Abs(u - 0.5f) < 0.05f ? 0.95f : Print(0.1f, 3) || Inside(0.7f, 0.85f, 0.1f, 0.3f) ? 0.25f : 0.7f,
                3 => (Inside(0, 1, 0.3f, 0.72f) ? (middle < 0.17f ? 0.35f : 1) : v > 0.92f || v < 0.05f ? 0.75f : 0.6f) * (0.35f + 0.65f * Mathf.Sin(u * Mathf.PI)),
                4 => middle < 0.27f ? 0.25f + kind * 0.12f : Print(0.06f, 3) ? 0.2f : v > 0.86f ? 0.55f : 1,
                5 => new Vector2(u - 0.5f, (v - 0.9f) * 0.8f).magnitude < 0.06f ? 0.05f : Inside(0.2f, 0.8f, 0.18f, 0.72f) ? 0.3f + 0.35f * Mathf.PerlinNoise(u * 7 + kind * 9, v * 5) : 1,
                6 => Speaker(u, v),
                _ => Inside(0.15f, 0.85f, 0.25f, 0.9f) ? Creature(u, v, kind) : Print(0.08f, 2) ? 0.2f : 1
            };
            bool edge = u < 0.02f || u > 0.98f || v < 0.025f || v > 0.985f;
            return Color.white * (edge ? light * 0.45f : light);
        });

        static float Fans(float u, float v)
        {
            float left = new Vector2(u - 0.31f, (v - 0.61f) * 0.8f).magnitude, right = new Vector2(u - 0.69f, (v - 0.61f) * 0.8f).magnitude;
            float near = Mathf.Min(left, right);
            return near < 0.04f ? 0.7f : near < 0.17f ? (Mathf.Repeat(near * 22, 1) < 0.35f ? 0.55f : 0.22f) : 0.1f;
        }

        static float Speaker(float u, float v)
        {
            float big = new Vector2(u - 0.5f, (v - 0.36f) * 0.9f).magnitude, small = new Vector2(u - 0.5f, (v - 0.8f) * 0.9f).magnitude;
            if (big < 0.26f) return big < 0.08f ? 0.5f : big > 0.22f ? 0.8f : 0.1f + big * 0.5f;
            return small < 0.11f ? (small > 0.08f ? 0.8f : 0.15f) : 0.32f;
        }

        // A creature of 8 x 7 blocks, the same on the left and on the right.
        static float Creature(float u, float v, int kind)
        {
            int bx = (int)((u - 0.15f) / 0.7f * 10) - 1, by = (int)((v - 0.25f) / 0.65f * 9) - 1;
            if (bx is < 0 or > 7 || by is < 0 or > 6) return 0.12f;
            int half = Mathf.Min(bx, 7 - bx);
            bool on = Mathf.PerlinNoise(half * 0.9f + kind * 7.3f + 0.4f, by * 0.8f + 0.3f) > 0.42f || (half == 3 && by > 1);
            return on ? 1 : 0.12f;
        }
    }
}
