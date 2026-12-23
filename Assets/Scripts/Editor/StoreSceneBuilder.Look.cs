using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall.EditorTools
{
    // How everything on the screen looks: red, black and white. Nothing is straight, letters are cut out of paper.
    public static partial class StoreSceneBuilder
    {
        const string Blue = "#e8001c", Pink = "#e8001c", Gold = "#ffffff", Green = "#ffffff", Red = "#e8001c", Quiet = "#b4b4b4", Bright = "#ffffff",
            Night = "#0a0a0a", Ink = "#0a0a0a", Paper = "#1e1e22";

        static Font uiFont, uiBold;

        // Without the free Rajdhani font, Unity's own font is used.
        static Font UiFont(bool bold)
        {
            if (uiFont == null)
            {
                uiFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/ThirdParty/Rajdhani/Rajdhani-Medium.ttf");
                uiBold = AssetDatabase.LoadAssetAtPath<Font>("Assets/ThirdParty/Rajdhani/Rajdhani-SemiBold.ttf");
                if (uiFont == null || uiBold == null) uiFont = uiBold = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return bold ? uiBold : uiFont;
        }

        static Color Faded(string color, float alpha)
        {
            var c = PartCatalog.ParseColor(color);
            c.a = alpha;
            return c;
        }

        // One of our own pictures. The mouse goes through it.
        static Image Picture(Transform parent, string name, Sprite sprite, Color color, Vector2 position, Vector2 size)
        {
            var image = Area(parent, name, "#ffffff", position, size).GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (sprite.border.x > 0) image.type = Image.Type.Sliced;
            return image;
        }

        static Image Symbol(Transform parent, string symbol, string color, Vector2 position, float size) =>
            Picture(parent, symbol + " Symbol", UiPictures.Symbol(symbol), PartCatalog.ParseColor(color), position, Vector2.one * size);

        // As large as its parent, minus a margin (or larger, with a negative one).
        static Image Fill(Transform parent, string name, Sprite sprite, Color color, float margin = 0)
        {
            var image = Picture(parent, name, sprite, color, Vector2.zero, Vector2.zero);
            Stretch(image.rectTransform, margin);
            return image;
        }

        static void Stretch(RectTransform area, float margin = 0)
        {
            (area.anchorMin, area.anchorMax) = (Vector2.zero, Vector2.one);
            (area.offsetMin, area.offsetMax) = (Vector2.one * margin, Vector2.one * -margin);
        }

        // The background of a window or a box on the screen.
        static RectTransform Glass(Transform parent, string name, Vector2 position, Vector2 size, string accent, float alpha = 0.975f, bool large = true)
        {
            // Layers of paper at different depths: a soft shadow, a red sheet, and the thick black one with a white edge.
            var glass = Picture(parent, name, UiPictures.Panel, new Color(0, 0, 0, 0), position, size);
            glass.raycastTarget = true;
            float wide = large ? 14 : 2;
            var soft = Fill(glass.transform, "Soft Shadow", UiPictures.Soft, new Color(0, 0, 0, large ? 0.85f : 0.6f), large ? -90 : -30);
            soft.type = Image.Type.Sliced;
            soft.pixelsPerUnitMultiplier = large ? 1 : 3;
            soft.rectTransform.anchoredPosition += large ? new Vector2(26, -34) : new Vector2(8, -10);
            Deep(soft, 120);
            if (large)
            {
                var red = Fill(glass.transform, "Red", UiPictures.Panel, PartCatalog.ParseColor(Red), -wide - 6);
                red.rectTransform.anchoredPosition += new Vector2(-16, -14);
                red.transform.localRotation = Quaternion.Euler(0, 0, -1.3f);
                MakeThick(red, new(6, -10), "#7a0010", 0.35f);
                Deep(red, 70);
            }
            // The white edge is a sheet of its own, because small boxes give it the color of the item.
            var edge = Fill(glass.transform, "Edge", UiPictures.Panel, Color.white, -wide);
            MakeThick(edge, large ? new(10, -14) : new(6, -7), large ? "#8c8c8c" : Red, 0.1f);
            var face = Fill(glass.transform, "Face", UiPictures.Panel, Faded(Paper, 1), (large ? 5 : 3) - wide);
            MakeThick(face, Vector2.right * 0.01f, Night, 0.35f);
            if (large)
            {
                // Only in the corner and round, so the text in the window stays easy to read.
                float dots = Mathf.Min(size.x, size.y) * 0.5f;
                Pin(Picture(glass.transform, "Dots", UiPictures.Halftone, Faded(Red, 0.8f), Vector2.zero, new(dots, dots)), Vector2.one, new(4, 4));
                var star = Picture(glass.transform, "Star", UiPictures.Burst, Faded("#ffffff", 0.035f), new(-size.x * 0.22f, -size.y * 0.12f), Vector2.one * size.y * 0.95f);
                star.gameObject.AddComponent<Jitter>().SetUp(0, 8, 6);
            }
            return glass.rectTransform;
        }

        // How far behind (or in front of, below 0) its window a layer lies. You see it when the window tilts.
        static void Deep(Component layer, float depth) => layer.transform.localPosition += Vector3.forward * depth;

        static Thick MakeThick(Component picture, Vector2 depth, string side, float shade) =>
            picture.gameObject.AddComponent<Thick>().SetUp(depth, PartCatalog.ParseColor(side), shade);

        // What comes up behind a window: darkness, a stroke of red paint across the screen, ink and a turning star.
        static void Backdrop(RectTransform window)
        {
            var back = new GameObject("Backdrop", typeof(RectTransform)).GetComponent<RectTransform>();
            back.SetParent(window, false);
            back.SetAsFirstSibling();
            Deep(back, 220);
            Picture(back, "Darkness", UiPictures.Fade, new Color(0.02f, 0, 0.01f, 0.62f), Vector2.zero, new(4200, 3000)).sprite = null;
            var paint = Picture(back, "Paint", UiPictures.Brush, PartCatalog.ParseColor("#c20018"), new(-40, 30), new(2700, 1050));
            paint.transform.localRotation = Quaternion.Euler(0, 0, 13);
            var star = Picture(back, "Star", UiPictures.Burst, Faded("#0a0a0a", 0.95f), new(640, 250), new(900, 900));
            star.gameObject.AddComponent<Jitter>().SetUp(1, 8, 14);
            Deep(star, 60);
            var ink = Picture(back, "Ink", UiPictures.Splash, Color.white, new(-790, -380), new(340, 340));
            Deep(ink, -60);
            window.gameObject.AddComponent<Tilt>();
        }

        // Fixes a picture to a corner or edge of its parent.
        static Image Pin(Image image, Vector2 corner, Vector2 move)
        {
            var area = image.rectTransform;
            area.anchorMin = area.anchorMax = area.pivot = corner;
            area.anchoredPosition = move;
            return image;
        }

        // The top of a window: a star with a symbol, and the name in letters cut out of paper.
        static void Heading(RectTransform window, string symbol, string title, string help, string accent)
        {
            float top = window.sizeDelta.y / 2, left = -window.sizeDelta.x / 2;
            Picture(window, "Star White", UiPictures.Burst, Color.white, new(left + 52, top - 34), new(150, 150)).transform.localRotation = Quaternion.Euler(0, 0, -8);
            Picture(window, "Star Red", UiPictures.Burst, PartCatalog.ParseColor(Red), new(left + 52, top - 34), new(132, 132)).transform.localRotation = Quaternion.Euler(0, 0, -8);
            Symbol(window, symbol, "#ffffff", new(left + 52, top - 34), 46);
            CutOut(window, title, new(left + 122, top - 40), 50);
            Label(window, "Help", help, 19, Quiet, Vector2.one / 2, new(0, -top + 26), new(window.sizeDelta.x - 80, 30));
        }

        // Every letter on its own piece of paper: black, white or red, large or small, and never straight. Returns the width.
        static float CutOut(Transform parent, string text, Vector2 left, float size)
        {
            var row = new GameObject("Cut Out", typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(parent, false);
            row.anchoredPosition = left;
            Deep(row, -55);
            var random = new System.Random(text.Length * 31 + text[0]);
            var looks = new[] { ("#ffffff", Ink), (Ink, "#ffffff"), (Red, "#ffffff") };
            float x = 0;
            int last = 2;
            foreach (char letter in text)
            {
                if (letter == ' ') { x += size * 0.42f; continue; }
                last = (last + 1 + random.Next(2)) % 3; // never the same twice
                float big = size * (0.86f + (float)random.NextDouble() * 0.34f);
                var paper = Picture(row, "Paper " + letter, UiPictures.Tile, PartCatalog.ParseColor(looks[last].Item1), Vector2.zero, Vector2.zero);
                var ink = Label(paper.transform, "Letter", letter.ToString(), Mathf.RoundToInt(big), looks[last].Item2, Vector2.one / 2, Vector2.zero, new(big * 2, big * 1.4f), true);
                ink.fontStyle = FontStyle.Bold;
                Object.DestroyImmediate(ink.GetComponent<Shadow>());
                float width = ink.preferredWidth + big * 0.3f;
                paper.rectTransform.sizeDelta = new(width, big * 1.12f);
                paper.rectTransform.anchoredPosition = new(x + width / 2, ((float)random.NextDouble() - 0.5f) * size * 0.16f);
                paper.transform.localRotation = Quaternion.Euler(0, 0, (float)random.NextDouble() * 14 - 7);
                MakeThick(paper, new(size * 0.06f, -size * 0.11f), last == 0 ? "#8a8a8a" : last == 1 ? "#5a5a5a" : "#6e000e", 0.2f).Rim(2.5f, last == 0 ? Color.black : Color.white);
                paper.gameObject.AddComponent<Jitter>().SetUp(1.4f, 4);
                x += width * 0.94f;
            }
            return x;
        }

        // A key of the keyboard, for hints.
        static RectTransform KeyCap(Transform parent, string key, Vector2 position, float width = 34)
        {
            var cap = Picture(parent, "Key " + key, UiPictures.Round, PartCatalog.ParseColor(Gold), position, new(width, 32));
            MakeThick(cap, new(2, -5), "#7d7d7d", 0.15f);
            var text = Label(cap.transform, "Text", key, 20, Ink, Vector2.one / 2, new(0, 1), new(width, 32), true);
            Object.DestroyImmediate(text.GetComponent<Shadow>());
            return cap.rectTransform;
        }

        // A bar that gets longer and shorter with its x scale. "position" is its left end.
        static RectTransform Meter(Transform parent, string name, string color, Vector2 position, float width, float height)
        {
            var back = Picture(parent, name + " Back", UiPictures.Lean, Faded("#3a3a3a", 1), position + new Vector2(width / 2, 0), new(width + 4, height + 4));
            var bar = Picture(back.transform, name, UiPictures.Fade, PartCatalog.ParseColor(color), new(-width / 2, 0), new(width, height));
            bar.sprite = null; // a plain color, so the end stays sharp at every length
            bar.type = Image.Type.Simple;
            bar.rectTransform.pivot = new Vector2(0, 0.5f);
            return bar.rectTransform;
        }
    }
}
