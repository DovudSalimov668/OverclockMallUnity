using UnityEngine;

namespace OverclockMall.EditorTools
{
    // The second half of the symbols.
    public static partial class UiPictures
    {
        static float More(string name, Vector2 p) => name switch
        {
            // Two arrows that meet in the middle, and two that fly apart.
            "Fuse" => Join(Join(ArrowRight(new(p.x + 0.52f, p.y)), ArrowRight(new(0.52f - p.x, p.y))), Box(p, 0, 0, 0.07f, 0.85f, 0.05f)),
            "Apart" => Join(Join(ArrowRight(new(p.x - 0.5f, p.y)), ArrowRight(new(-0.5f - p.x, p.y))), Box(p, 0, 0, 0.07f, 0.85f, 0.05f)),
            "Reroll" => Without(Box(Turn(p, 12), 0, 0, 0.72f, 0.72f, 0.18f), Dots(Turn(p, 12))),
            "Sound" => Join(Poly(p, -0.9f, 0.28f, -0.5f, 0.28f, 0, 0.75f, 0, -0.75f, -0.5f, -0.28f, -0.9f, -0.28f),
                Mathf.Max(Join(Hollow(Circle(p, 0, 0, 0.5f), 0.13f), Hollow(Circle(p, 0, 0, 0.88f), 0.13f)), Mathf.Abs(p.y) - p.x * 0.9f + 0.05f)),
            "Mouse" => Without(Box(p, 0, 0, 0.55f, 0.88f, 0.5f), Join(Box(p, 0, 0.5f, 0.05f, 0.22f, 0.04f), Hollow(Box(p, 0, 0, 0.45f, 0.78f, 0.42f), 0.06f))),
            "View" => Without(Mathf.Max(Circle(p, 0, -0.62f, 1.12f), Circle(p, 0, 0.62f, 1.12f)), Hollow(Circle(p, 0, 0, 0.38f), 0.13f)),
            "Robots" => Without(Join(Join(Box(p, 0, -0.12f, 0.7f, 0.6f, 0.16f), Box(p, 0, 0.65f, 0.045f, 0.2f)), Join(Circle(p, 0, 0.84f, 0.13f), Box(p, 0, -0.12f, 0.88f, 0.2f, 0.06f))),
                Join(Join(Circle(p, -0.3f, 0.05f, 0.15f), Circle(p, 0.3f, 0.05f, 0.15f)), Box(p, 0, -0.42f, 0.36f, 0.07f))),
            "Creative" => Without(Poly(p, 0, 0.95f, 0.82f, 0.48f, 0.82f, -0.48f, 0, -0.95f, -0.82f, -0.48f, -0.82f, 0.48f),
                Join(Join(Box(Turn(p, 60), 0.02f, 0.42f, 0.05f, 0.42f), Box(Turn(p, -60), -0.02f, 0.42f, 0.05f, 0.42f)), Box(p, 0, -0.45f, 0.05f, 0.47f))),
            "Play" => Poly(p, -0.55f, 0.8f, 0.8f, 0, -0.55f, -0.8f),
            "Quit" => Join(Without(Hollow(Box(p, -0.2f, 0, 0.62f, 0.85f, 0.08f), 0.15f), Box(p, 0.4f, 0, 0.2f, 0.38f)), ArrowRight(new((p.x - 0.42f) * 0.9f, p.y * 0.9f))),
            "Clock" => Without(Circle(p, 0, 0, 0.88f), Join(Hollow(Circle(p, 0, 0, 0.74f), 0.08f), Join(Box(p, 0, 0.22f, 0.06f, 0.28f), Box(p, 0.17f, 0, 0.22f, 0.06f)))),
            "Food" => Without(Join(Poly(p, -0.6f, 0.45f, 0.6f, 0.45f, 0.42f, -0.92f, -0.42f, -0.92f), Join(Box(p, 0, 0.52f, 0.72f, 0.12f, 0.05f), Box(Turn(p, -14), 0.05f, 0.78f, 0.06f, 0.24f))), Box(p, 0, -0.15f, 0.8f, 0.05f)),
            "Person" => Join(Circle(p, 0, 0.5f, 0.38f), Mathf.Max(Box(p, 0, -0.75f, 0.72f, 0.7f, 0.5f), -0.92f - p.y)),
            "Bench" => Join(Box(p, 0, 0.12f, 0.92f, 0.13f, 0.04f), Join(Join(Box(p, -0.66f, -0.45f, 0.11f, 0.45f), Box(p, 0.66f, -0.45f, 0.11f, 0.45f)), Poly(p, -0.1f, 0.95f, -0.38f, 0.5f, -0.05f, 0.5f, -0.15f, 0.25f, 0.35f, 0.65f, 0.05f, 0.65f, 0.25f, 0.95f))),
            "Skull" => Without(Join(Circle(p, 0, 0.18f, 0.72f), Box(p, 0, -0.55f, 0.4f, 0.32f, 0.08f)),
                Join(Join(Circle(p, -0.28f, 0.08f, 0.19f), Circle(p, 0.28f, 0.08f, 0.19f)), Join(Box(p, -0.13f, -0.72f, 0.035f, 0.2f), Box(p, 0.13f, -0.72f, 0.035f, 0.2f)))),
            "Arrow" => Poly(p, -0.7f, 0.5f, 0.7f, 0.5f, 0, -0.6f),
            _ => throw new System.ArgumentException("No symbol called " + name)
        };

        static float ArrowRight(Vector2 p) => Join(Poly(p, 0.38f, 0, -0.02f, 0.42f, -0.02f, -0.42f), Box(p, -0.2f, 0, 0.22f, 0.11f));

        static float Dots(Vector2 p)
        {
            float dots = Circle(p, 0, 0, 0.13f);
            for (int i = 0; i < 4; i++) dots = Join(dots, Circle(p, (i & 1) * 0.74f - 0.37f, (i & 2) * 0.37f - 0.37f, 0.13f));
            return dots;
        }
    }
}
