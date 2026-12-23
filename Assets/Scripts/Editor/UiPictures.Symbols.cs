using UnityEngine;

namespace OverclockMall.EditorTools
{
    // The small symbols, each put together from circles, boxes and polygons. The middle is 0, the edges are -1 and 1.
    public static partial class UiPictures
    {
        public static Sprite Symbol(string name) => Frame("Symbol" + name, 96, 0, p =>
        {
            float distance = Shape(name, p / 46);
            return Mathf.Clamp01(0.5f - distance * 46);
        });

        static float Shape(string name, Vector2 p) => name switch
        {
            "Health" => Join(Join(Circle(p, -0.42f, 0.28f, 0.46f), Circle(p, 0.42f, 0.28f, 0.46f)), Poly(p, -0.8f, 0.03f, 0, 0.42f, 0.8f, 0.03f, 0, -0.85f)),
            "Energy" => Poly(p, 0.25f, 0.95f, -0.6f, -0.1f, -0.05f, -0.1f, -0.25f, -0.95f, 0.6f, 0.15f, 0.05f, 0.15f),
            "Heat" => Without(Join(Circle(p, 0, -0.32f, 0.58f), Poly(p, -0.56f, -0.2f, -0.35f, 0.35f, -0.2f, 0.15f, 0.05f, 0.95f, 0.5f, 0.2f, 0.57f, -0.2f)), Join(Circle(p, 0, -0.5f, 0.24f), Poly(p, -0.22f, -0.45f, 0.02f, 0.05f, 0.22f, -0.45f))),
            "Bag" => Without(Join(Box(p, 0, -0.2f, 0.66f, 0.62f, 0.16f), Hollow(Box(p, 0, 0.55f, 0.24f, 0.3f, 0.2f), 0.13f)),
                Join(Hollow(Box(p, 0, -0.42f, 0.42f, 0.24f, 0.06f), 0.09f), Box(p, 0, 0.12f, 0.42f, 0.045f))),
            "Weight" => Join(Poly(p, -0.5f, 0.4f, 0.5f, 0.4f, 0.8f, -0.8f, -0.8f, -0.8f), Hollow(Circle(p, 0, 0.58f, 0.3f), 0.13f)),
            "Star" => Poly(p, 0, 0.95f, 0.23f, 0.3f, 0.92f, 0.28f, 0.37f, -0.13f, 0.57f, -0.8f, 0, -0.4f, -0.57f, -0.8f, -0.37f, -0.13f, -0.92f, 0.28f, -0.23f, 0.3f),
            "Weapon" => Join(Join(Box(p, 0.05f, 0.3f, 0.85f, 0.17f, 0.04f), Poly(p, -0.65f, 0.2f, -0.2f, 0.2f, -0.42f, -0.7f, -0.86f, -0.7f)), Join(Hollow(Box(p, -0.05f, -0.02f, 0.24f, 0.2f, 0.1f), 0.08f), Box(p, 0.1f, 0.55f, 0.28f, 0.07f, 0.03f))),
            "Head" => Without(Join(Circle(p, 0, 0.1f, 0.75f), Box(p, 0, -0.35f, 0.75f, 0.42f, 0.12f)), Join(Box(p, 0, -0.02f, 0.5f, 0.17f, 0.08f), Box(p, 0, -0.6f, 0.2f, 0.4f, 0.04f))),
            "Chest" => Without(Poly(p, -0.45f, 0.85f, -0.9f, 0.45f, -0.6f, 0, -0.6f, -0.75f, 0, -0.95f, 0.6f, -0.75f, 0.6f, 0, 0.9f, 0.45f, 0.45f, 0.85f), Join(Circle(p, 0, 0.95f, 0.35f), Box(p, 0, -0.35f, 0.035f, 0.6f))),
            "Legs" => Without(Poly(p, -0.6f, 0.9f, 0.6f, 0.9f, 0.7f, -0.9f, 0.18f, -0.9f, 0, 0.2f, -0.18f, -0.9f, -0.7f, -0.9f), Box(p, 0, 0.62f, 0.8f, 0.04f)),
            "Back" => Join(Join(Box(p, -0.4f, 0.2f, 0.28f, 0.6f, 0.26f), Box(p, 0.4f, 0.2f, 0.28f, 0.6f, 0.26f)), Join(Box(p, 0, 0.3f, 0.3f, 0.12f), Join(Poly(p, -0.62f, -0.5f, -0.18f, -0.5f, -0.4f, -0.98f), Poly(p, 0.62f, -0.5f, 0.18f, -0.5f, 0.4f, -0.98f)))),
            "Gadget" => Join(Circle(p, -0.1f, -0.22f, 0.64f), Join(Box(Turn(p, -35), 0, 0.55f, 0.17f, 0.16f), Join(Box(Turn(p, -60), 0, 0.95f, 0.05f, 0.14f), Circle(p, 0.86f, 0.62f, 0.13f)))),
            _ => More(name, p)
        };

        static float Join(float a, float b) => Mathf.Min(a, b);
        static float Without(float a, float b) => Mathf.Max(a, -b);
        static float Hollow(float a, float width) => Mathf.Abs(a + width / 2) - width / 2;
        static float Circle(Vector2 p, float x, float y, float radius) => (p - new Vector2(x, y)).magnitude - radius;

        static float Box(Vector2 p, float x, float y, float halfWidth, float halfHeight, float round = 0)
        {
            var far = new Vector2(Mathf.Abs(p.x - x) - halfWidth + round, Mathf.Abs(p.y - y) - halfHeight + round);
            return Vector2.Max(far, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(far.x, far.y), 0) - round;
        }

        static Vector2 Turn(Vector2 p, float degrees) => Quaternion.Euler(0, 0, -degrees) * p;

        // The distance to the nearest side. Each side that we cross on the way out switches inside and outside.
        static float Poly(Vector2 p, params float[] corners)
        {
            int count = corners.Length / 2;
            float best = float.MaxValue;
            bool inside = false;
            for (int i = 0, last = count - 1; i < count; last = i++)
            {
                Vector2 a = new(corners[i * 2], corners[i * 2 + 1]), b = new(corners[last * 2], corners[last * 2 + 1]);
                Vector2 side = b - a, to = p - a;
                best = Mathf.Min(best, (to - side * Mathf.Clamp01(Vector2.Dot(to, side) / side.sqrMagnitude)).magnitude);
                if (a.y > p.y != b.y > p.y && p.x < side.x * (p.y - a.y) / side.y + a.x) inside = !inside;
            }
            return inside ? -best : best;
        }
    }
}
