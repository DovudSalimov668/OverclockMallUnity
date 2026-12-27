using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>The color of all menus. Choose it under CUSTOMIZE in the start menu.</summary>
    public static class Accent
    {
        public const string Red = "#e8001c"; // the menus are built in this color
        public static Color Now => UiSkin.AccentNow;
    }

    /// <summary>
    /// Gives everything below this object the chosen UI style: colors, letters, shapes and frames.
    /// The menus are built red, black and white; those three are exchanged.
    /// </summary>
    [DefaultExecutionOrder(-100)] // before other scripts copy a color
    public partial class AccentPaint : MonoBehaviour
    {
        class Piece
        {
            public Graphic graphic;
            public Color color, painted;
            public Thick thick;
            public Color side;
            // Only pictures
            public Sprite sprite;
            public Image.Type type;
            public Image frame;
            public Quaternion turn;
            public bool isSlab, isWild;
            // Only texts
            public string words;
            public Font font;
            public FontStyle style;
            public int size, most;
        }

        readonly List<Piece> pieces = new();
        SkinPictures pictures;
        bool isReady;
        Color lastAccent = PartCatalog.ParseColor(Accent.Red);

        void Awake()
        {
            Paint();
        }

        void Collect()
        {
            isReady = true;
            foreach (var graphic in GetComponentsInChildren<Graphic>(true))
            {
                var piece = new Piece { graphic = graphic, color = graphic.color, painted = graphic.color };
                if (graphic.TryGetComponent(out piece.thick)) piece.side = piece.thick.Side;
                if (graphic is Image image)
                {
                    (piece.sprite, piece.type, piece.turn) = (image.sprite, image.type, image.transform.localRotation);
                    string name = image.sprite != null ? image.sprite.name : "";
                    piece.isSlab = name.StartsWith("Slab") && image.type != Image.Type.Filled;
                    piece.isWild = name is "Splash" or "Halftone" or "Burst" or "Brush";
                }
                else if (graphic is Text text)
                    (piece.words, piece.font, piece.style, piece.size, piece.most) = (text.text, text.font, text.fontStyle, text.fontSize, text.resizeTextMaxSize);
                pieces.Add(piece);
            }
        }

        static bool Same(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.02f;

        static bool IsRed(Color c) => c.r > 0.3f && c.g < c.r * 0.2f && c.b < c.r * 0.25f;

        // Red gets the accent. Grays become a mixture of the paper and the ink of the style. Other colors mean something and stay.
        static Color Change(Color c, UiSkin skin, Color accent)
        {
            float strength = c.r / 0.91f, high = Mathf.Max(c.r, c.g, c.b), low = Mathf.Min(c.r, c.g, c.b);
            if (IsRed(c)) return new(Mathf.Min(1, accent.r * strength), Mathf.Min(1, accent.g * strength), Mathf.Min(1, accent.b * strength), c.a);
            if (skin == UiSkin.All[0] || high - low > 0.09f) return c;
            var mixed = Color.Lerp(skin.paper, skin.ink, Mathf.Pow(Mathf.InverseLerp(0.03f, 0.97f, high), high < 0.35f ? 1.8f : 1.2f));
            mixed.a = c.a;
            return mixed;
        }

        /// <summary>Call this after another style or color was chosen.</summary>
        public void Paint()
        {
            if (!isReady) Collect();
            var (skin, accent, isFirst) = (UiSkin.Now, Accent.Now, UiSkin.Chosen == 0);
            var old = pictures;
            pictures = isFirst ? null : new SkinPictures(skin.shape);
            var font = skin.LoadFont();
            foreach (var piece in pieces)
            {
                if (piece.graphic == null) continue;
                // A script may have given it another color since, for example a chosen tab. Then only the accent changes.
                if (Same(piece.graphic.color, piece.painted))
                {
                    var color = Change(piece.color, skin, accent);
                    piece.graphic.color = piece.painted = piece.graphic is Text ? Lift(piece, color, skin) : color;
                }
                else if (Same(piece.graphic.color, lastAccent)) piece.graphic.color = accent;
                if (piece.isWild) piece.graphic.enabled = skin.isWild;
                if (piece.thick != null)
                {
                    piece.thick.Side = Change(piece.side, skin, accent);
                    piece.thick.enabled = skin.isThick || piece.graphic is Text;
                }
                if (piece.isSlab)
                {
                    Shape(piece, skin, isFirst);
                    // The white paper behind a window would shine through.
                    if (piece.sprite.name == "SlabWindow" && piece.color.r > 0.8f && piece.color.a > 0.5f && !IsRed(piece.color)) piece.graphic.color = skin.isWild ? piece.graphic.color : skin.frame * 0.35f + Color.black * 0.65f;
                }
                if (piece.graphic is Text text) Write(piece, text, skin, font, accent);
            }
            lastAccent = accent;
            old?.Dispose();
        }

        void Shape(Piece piece, UiSkin skin, bool isFirst)
        {
            var image = (Image)piece.graphic;
            (image.sprite, image.type) = isFirst ? (piece.sprite, piece.type) : (pictures.Fill, Image.Type.Sliced);
            if (!image.TryGetComponent<Tilt>(out _)) image.transform.localRotation = skin.isWild ? piece.turn : Quaternion.identity;
            image.pixelsPerUnitMultiplier = isFirst ? 1 : 1.5f;
            if (piece.frame == null)
            {
                if (isFirst || piece.color.a < 0.3f || image.rectTransform.rect is { width: > 0 and < 26 } or { height: > 0 and < 36 }) return;
                piece.frame = new GameObject("Skin Frame", typeof(RectTransform), typeof(LayoutElement)).AddComponent<Image>();
                piece.frame.GetComponent<LayoutElement>().ignoreLayout = true;
                var area = piece.frame.rectTransform;
                area.SetParent(image.transform, false);
                area.SetAsFirstSibling(); // behind the text of the button
                (area.anchorMin, area.anchorMax, area.offsetMin, area.offsetMax) = (Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                (piece.frame.raycastTarget, piece.frame.type, piece.frame.pixelsPerUnitMultiplier) = (false, Image.Type.Sliced, 1.5f);
                piece.frame.gameObject.layer = image.gameObject.layer;
            }
            piece.frame.enabled = !isFirst;
            if (isFirst) return;
            piece.frame.sprite = pictures.Frame;
            piece.frame.color = skin.frame;
        }

        static void Write(Piece piece, Text text, UiSkin skin, Font font, Color accent)
        {
            // Words that a script has changed in the meantime belong to that script.
            if (piece.words.Contains(Accent.Red)) text.text = piece.words.Replace(Accent.Red, "#" + ColorUtility.ToHtmlStringRGB(Lift(accent, skin.paper)));
            if (!IsTitle(piece)) font = null; // special letters are only good to read when they are big
            float scale = font != null ? skin.fontScale : 1;
            text.font = font != null ? font : piece.font;
            text.fontStyle = skin.isWild && IsTitle(piece) && font == null ? piece.style : piece.style is FontStyle.BoldAndItalic or FontStyle.Italic ? FontStyle.Normal : piece.style;
            text.fontSize = Mathf.Max(8, Mathf.RoundToInt(piece.size * scale));
            text.resizeTextMaxSize = Mathf.Max(8, Mathf.RoundToInt(piece.most * scale));
            if (text.resizeTextMinSize > text.resizeTextMaxSize) text.resizeTextMinSize = text.resizeTextMaxSize;
            Enlarge(piece, text);
            Edge(text);
        }

        // Pictures from code stay in memory until you throw them away.
        void OnDestroy() => pictures?.Dispose();
    }
}
