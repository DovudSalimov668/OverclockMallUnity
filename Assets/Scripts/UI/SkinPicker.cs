using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>A page with one card for each UI style. Every card looks like the style it stands for.</summary>
    public class SkinPicker : MonoBehaviour
    {
        const int Columns = 5;
        static readonly Vector2 CardSize = new(270, 190), Gap = new(18, 18);

        readonly List<SkinPictures> pictures = new();
        readonly List<Image> marks = new();
        AccentPaint paint;
        Text opener;
        GameObject page;

        /// <summary>Adds the button that opens the page.</summary>
        public static SkinPicker AddTo(Transform parent, Vector2 anchor, Vector2 position, AccentPaint paint)
        {
            var button = Box(parent, "UI Style", anchor, position, new(330, 46), new Color(0.15f, 0.16f, 0.2f));
            var picker = button.gameObject.AddComponent<SkinPicker>();
            picker.paint = paint;
            picker.opener = Words(button.transform, "", 20, Color.white, Vector2.zero, new(320, 40), null);
            button.gameObject.AddComponent<Button>().onClick.AddListener(picker.Open);
            picker.ShowName();
            return picker;
        }

        void ShowName()
        {
            opener.text = "UI STYLE:  " + UiSkin.Now.name;
            var skin = UiSkin.Now;
            opener.font = skin.LoadFont() is { } font ? font : UsualFont;
            opener.fontSize = Mathf.RoundToInt(20 * (skin.font == null ? 1 : skin.fontScale));
            GetComponent<Image>().color = Accent.Now;
        }

        static Font UsualFont => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        void Open()
        {
            if (page == null) Build();
            page.SetActive(true);
            page.transform.SetAsLastSibling();
            Mark();
        }

        void Build()
        {
            // Over everything else in this menu
            var root = GetComponentInParent<Canvas>().rootCanvas.transform;
            var shade = Box(root, "Style Page", Vector2.one / 2, Vector2.zero, Vector2.zero, new Color(0.01f, 0.01f, 0.02f, 0.96f));
            (shade.rectTransform.anchorMin, shade.rectTransform.anchorMax, shade.rectTransform.sizeDelta) = (Vector2.zero, Vector2.one, Vector2.zero);
            page = shade.gameObject;
            Words(page.transform, "CHOOSE A UI STYLE", 46, Color.white, new(0, 440), new(900, 70), null);
            Words(page.transform, "All menus and signs on the screen change at once", 20, new(0.7f, 0.7f, 0.75f), new(0, 392), new(900, 36), null);
            for (int i = 0; i < UiSkin.All.Length; i++)
            {
                int row = i / Columns, inRow = Mathf.Min(Columns, UiSkin.All.Length - row * Columns);
                float x = (i % Columns - (inRow - 1) / 2f) * (CardSize.x + Gap.x), y = 250 - row * (CardSize.y + Gap.y);
                AddCard(i, new(x, y));
            }
            var done = Box(page.transform, "Done", Vector2.one / 2, new(0, -420), new(300, 60), Accent.Now);
            Words(done.transform, "DONE", 28, Color.white, Vector2.zero, new(280, 50), null);
            done.gameObject.AddComponent<Button>().onClick.AddListener(() => page.SetActive(false));
        }

        void AddCard(int number, Vector2 position)
        {
            var skin = UiSkin.All[number];
            var shapes = new SkinPictures(skin.shape);
            pictures.Add(shapes);
            var font = skin.LoadFont();
            float scale = font == null ? 1 : skin.fontScale;

            var mark = Box(page.transform, "Mark", Vector2.one / 2, position, CardSize + Vector2.one * 14, Color.white);
            mark.raycastTarget = false;
            marks.Add(mark);
            var card = Skinned(page.transform, skin.name, position, CardSize, skin.paper);
            card.gameObject.AddComponent<Button>().onClick.AddListener(() => Choose(number));
            Words(card.transform, skin.name, Mathf.RoundToInt(28 * scale), skin.ink, new(0, 56), new(250, 44), font);
            Words(card.transform, skin.like, Mathf.RoundToInt(17 * scale), Color.Lerp(skin.paper, skin.ink, 0.7f), new(0, 22), new(250, 30), font);
            var button = Skinned(card.transform, "Sample", new(-52, -42), new(130, 46), skin.accent);
            Words(button.transform, "PLAY", Mathf.RoundToInt(20 * scale), skin.ink, Vector2.zero, new(120, 40), font);
            Skinned(card.transform, "Sample", new(70, -42), new(76, 46), Color.Lerp(skin.paper, skin.ink, 0.2f));

            Image Skinned(Transform parent, string name, Vector2 place, Vector2 size, Color color)
            {
                var fill = Box(parent, name, Vector2.one / 2, place, size, color);
                var frame = Box(fill.transform, "Frame", Vector2.one / 2, Vector2.zero, size, skin.frame);
                frame.raycastTarget = false;
                foreach (var (image, sprite) in new[] { (fill, shapes.Fill), (frame, shapes.Frame) })
                    (image.sprite, image.type, image.pixelsPerUnitMultiplier) = (sprite, Image.Type.Sliced, 1.5f);
                return fill;
            }
        }

        void Choose(int number)
        {
            UiSkin.Chosen = number;
            PlayerPrefs.Save();
            paint.Paint();
            ShowName();
            Mark();
        }

        void Mark()
        {
            for (int i = 0; i < marks.Count; i++) marks[i].enabled = i == UiSkin.Chosen;
        }

        static Image Box(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            var area = image.rectTransform;
            area.SetParent(parent, false);
            (area.anchorMin, area.anchorMax, area.anchoredPosition, area.sizeDelta) = (anchor, anchor, position, size);
            image.color = color;
            image.gameObject.layer = parent.gameObject.layer;
            return image;
        }

        static Text Words(Transform parent, string words, int size, Color color, Vector2 position, Vector2 area, Font font)
        {
            var text = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            text.rectTransform.SetParent(parent, false);
            (text.rectTransform.anchoredPosition, text.rectTransform.sizeDelta) = (position, area);
            (text.text, text.color, text.alignment, text.raycastTarget) = (words, color, TextAnchor.MiddleCenter, false);
            text.font = font != null ? font : UsualFont;
            (text.fontSize, text.resizeTextForBestFit, text.resizeTextMinSize, text.resizeTextMaxSize) = (size, true, 8, size);
            text.gameObject.layer = parent.gameObject.layer;
            return text;
        }

        void OnDisable()
        {
            if (page != null) page.SetActive(false); // the menu was closed
        }

        void OnDestroy()
        {
            foreach (var picture in pictures) picture.Dispose();
        }
    }
}
