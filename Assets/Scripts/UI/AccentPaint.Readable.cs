using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>
    /// Keeps every text readable, whatever the style: only titles get its special letters, nothing is tiny,
    /// only titles are slanted, and the color always stands out from what is behind it.
    /// </summary>
    public partial class AccentPaint
    {
        const int TitleSize = 30, Smallest = 20, SmallestInBoxes = 17;
        const float EnoughContrast = 7; // the strict rule for text on web pages

        static bool IsTitle(Piece piece) => piece.size >= TitleSize;

        // Small letters need a little more room than they had.
        static void Enlarge(Piece piece, Text text)
        {
            if (piece.size >= Smallest) return;
            if (text.rectTransform.rect.width < 150)
            {
                text.fontSize = Mathf.Max(text.fontSize, SmallestInBoxes); // names in small boxes would break into more lines
                return;
            }
            text.fontSize = Smallest;
            text.resizeTextMaxSize = Smallest;
            text.verticalOverflow = VerticalWrapMode.Overflow; // else a line that is a bit too high disappears
            var area = text.rectTransform;
            float missing = Smallest * 1.3f - area.rect.height;
            if (missing > 0 && area.anchorMin.y == area.anchorMax.y) area.sizeDelta += new Vector2(0, missing);
        }

        static void Edge(Text text)
        {
            if (Light(text.color) < 0.2f || text.TryGetComponent<Shadow>(out _)) return; // Outline is a Shadow, too
            var edge = text.gameObject.AddComponent<Outline>();
            (edge.effectColor, edge.effectDistance) = (new Color(0, 0, 0, 0.8f), new Vector2(1.2f, -1.2f));
        }

        // The color moves towards white or black until it stands out from what is behind it.
        static Color Lift(Piece piece, Color color, UiSkin skin)
        {
            // Scripts change the color of some buttons later. So light letters stay light and dark ones dark.
            var back = Behind(piece.graphic.rectTransform, skin.paper);
            float built = Light(piece.color);
            if (built < 0.1f && !IsRed(piece.color) && Light(back) <= 0.45f) return color;
            return Lift(color, built > 0.4f && Light(back) > 0.45f ? skin.paper : back);
        }

        internal static Color Lift(Color color, Color back)
        {
            bool isLight = Light(back) > 0.45f; // on a colored button white letters with a dark edge are best
            float alpha = color.a, enough = isLight ? 12 : EnoughContrast; // thin dark letters look paler than they are
            var goal = isLight ? Color.black : Color.white;
            for (int i = 0; i < 12 && Contrast(color, back) < enough; i++) color = Color.Lerp(color, goal, 0.15f);
            color.a = isLight ? 1 : Mathf.Max(alpha, 0.85f);
            return color;
        }

        // What is drawn under this text: a neighbor that lies there, or the window around it. Parents are painted first.
        static Color Behind(RectTransform text, Color nothing)
        {
            Vector3 middle = text.TransformPoint(text.rect.center);
            for (var place = (Transform)text; place.parent != null; place = place.parent)
            {
                for (int i = place.GetSiblingIndex() - 1; i >= 0; i--)
                    if (Covers(place.parent.GetChild(i), out var color)) return color;
                if (Covers(place.parent, out var around)) return around;
            }
            return nothing;

            bool Covers(Transform other, out Color color)
            {
                color = default;
                if (!other.gameObject.activeSelf || !other.TryGetComponent<Image>(out var image) || image.color.a < 0.5f || image.type == Image.Type.Filled) return false;
                if (image.name is "Skin Frame" || image.sprite != null && image.sprite.name is "Splash" or "Halftone" or "Burst" or "Brush") return false;
                color = image.color;
                return image.rectTransform.rect.Contains((Vector2)other.InverseTransformPoint(middle));
            }
        }

        // How bright a color looks to the eye, 0 to 1
        static float Light(Color color)
        {
            var c = color.linear;
            return 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
        }

        static float Contrast(Color a, Color b)
        {
            float x = Light(a), y = Light(b);
            return (Mathf.Max(x, y) + 0.05f) / (Mathf.Min(x, y) + 0.05f);
        }
    }
}
