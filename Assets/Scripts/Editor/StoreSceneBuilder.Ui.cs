using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall.EditorTools
{
    // Small helpers that build windows, buttons and lists.
    public static partial class StoreSceneBuilder
    {
        // A colored rectangle, placed from the middle of its parent.
        static RectTransform Area(Transform parent, string name, string color, Vector2 position, Vector2 size)
        {
            var image = new GameObject(name).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = PartCatalog.ParseColor(color);
            image.rectTransform.anchoredPosition = position;
            image.rectTransform.sizeDelta = size;
            return image.rectTransform;
        }

        static Button MakeButton(Transform parent, string name, string text, int fontSize, string color, Vector2 position, Vector2 size, string symbol = null)
        {
            // The main button of a window is red. The others are black, all with a white edge and a shadow in the other color.
            bool isMain = color is "#1f86c9" or "#c02f9d" or "#c22a2e", isPainted = color == "#ffffff"; // white: a script gives it its color
            const string ink = "#ffffff";
            var area = Area(parent, name, isMain ? Red : isPainted ? color : "#26262b", position, size);
            area.localRotation = Quaternion.Euler(0, 0, (Mathf.Abs(name.GetHashCode()) % 3 - 1) * (size.x > 300 ? 0.8f : 1.6f));
            area.GetComponent<Image>().sprite = UiPictures.Round;
            var button = Clickable(area);
            // A thick key that sinks in when you press it.
            float thick = Mathf.Clamp(size.y * 0.17f, 5, 12);
            MakeThick(area, new(thick * 0.6f, -thick), isMain ? "#6e000e" : Red, 0.4f).Rim(2.5f, Color.white);
            Deep(area, -25);
            var glow = Fill(area, "Glow", UiPictures.Round, new Color(1, 1, 1, 0));
            Set(area.gameObject.AddComponent<HoverGrow>(), "glow", glow);
            float left = symbol == null ? 0 : fontSize * 1.3f; // room for the symbol
            var label = Label(area, "Text", text, fontSize, ink, Vector2.one / 2, new(left / 2, 0), size - new Vector2(16 + left, 0), true);
            if (text.Length > 0) label.fontStyle = FontStyle.BoldAndItalic;
            if (symbol != null)
            {
                label.alignment = TextAnchor.MiddleCenter;
                float width = Mathf.Min(label.preferredWidth, size.x - 30 - left);
                Symbol(area, symbol, ink, new(-width / 2 - 8, 0), fontSize * 1.15f);
            }
            return button;
        }

        // Without decoration, for the blocky windows of creative mode.
        static Button BlockButton(Transform parent, string name, string text, int fontSize, string color, Vector2 position, Vector2 size)
        {
            var area = Area(parent, name, color, position, size);
            Label(area, "Text", text, fontSize, "#ffffff", Vector2.one / 2, Vector2.zero, size - new Vector2(24, 0));
            return Clickable(area);
        }

        static Button Clickable(RectTransform area)
        {
            var button = area.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None }; // W A S D walks, it shouldn't jump between buttons
            var colors = button.colors;
            colors.normalColor = new Color(0.88f, 0.88f, 0.88f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
            colors.selectedColor = colors.normalColor;
            colors.disabledColor = new Color(0.4f, 0.4f, 0.45f, 0.6f);
            button.colors = colors;
            return button;
        }

        // Text for descriptions. Long ones get a smaller font.
        static Text InfoText(Transform window, Vector2 position, Vector2 size)
        {
            var text = Label(window, "Info", "", 23, "#e6ebf5", Vector2.one / 2, position, size);
            text.alignment = TextAnchor.UpperLeft;
            ShrinkToFit(text);
            return text;
        }

        static void ShrinkToFit(Text text)
        {
            text.resizeTextForBestFit = true;
            text.verticalOverflow = VerticalWrapMode.Truncate; // or it would never shrink
            text.resizeTextMinSize = 14;
            text.resizeTextMaxSize = text.fontSize;
        }

        // Buttons next to each other, above the list on the left side of a window. "names" can be "Symbol:Text".
        static TabRow BuildTabs(Transform window, params string[] names)
        {
            const float gap = 8;
            float each = (ListWidth - gap * (names.Length - 1)) / names.Length;
            var row = new GameObject("Tabs", typeof(RectTransform)).AddComponent<TabRow>();
            row.transform.SetParent(window, false);
            row.GetComponent<RectTransform>().anchoredPosition = new(ListX, 308);
            var buttons = new Button[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                var both = names[i].Split(':');
                buttons[i] = MakeButton(row.transform, both[^1], both[^1], 22, "#ffffff", new(-ListWidth / 2 + each / 2 + i * (each + gap), 0), new(each, 46), both.Length > 1 ? both[0] : null);
            }
            Set(row, "tabs", buttons);
            return row;
        }

        // The size of both large windows, and of the list on their left side.
        static readonly Vector2 WindowSize = new(1500, 860);
        const float ListX = -365, ListWidth = 716, RightX = 372, RightWidth = 684;
        static readonly Vector2 CardSize = new(133, 158);

        // Cards that scroll.
        static ItemList BuildItemList(Transform window, GameData data, ItemIcons icons, string emptyText)
        {
            var view = Picture(window, "Item List", UiPictures.CardShape, Faded("#000000", 0.45f), new(ListX, -52), new(ListWidth, 656));
            view.raycastTarget = true; // so the mouse wheel works between the cards too
            view.gameObject.AddComponent<RectMask2D>(); // hides cards that are scrolled out

            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(view.transform, false);
            (content.anchorMin, content.anchorMax, content.pivot, content.sizeDelta) = (new(0, 1), Vector2.one, new(0.5f, 1), Vector2.zero);
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(9, 9, 9, 9);
            grid.spacing = Vector2.one * 8;
            grid.cellSize = CardSize;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = view.gameObject.AddComponent<ScrollRect>();
            (scroll.viewport, scroll.content, scroll.horizontal) = (view.rectTransform, content, false);
            scroll.scrollSensitivity = 45;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            var empty = new GameObject("Empty", typeof(RectTransform)).GetComponent<RectTransform>();
            empty.SetParent(view.transform, false);
            Symbol(empty, "Bag", "#3a3a3a", new(0, 40), 130);
            Label(empty, "Text", emptyText, 24, Quiet, Vector2.one / 2, new(0, -60), new(600, 60));

            var list = view.gameObject.AddComponent<ItemList>();
            Set(list, "data", data);
            Set(list, "icons", icons);
            Set(list, "emptySign", empty.gameObject);
            Set(list, "rowTemplate", Card(content, "Card", Vector2.zero, CardSize).GetComponent<Button>());
            return list;
        }

        // The photo of an item with its name below, in the color of its rarity.
        static ItemCard Card(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var back = Picture(parent, name, UiPictures.CardShape, Faded("#0a0a0a", 1), position, size);
            back.raycastTarget = true;
            Clickable(back.rectTransform);
            var mark = Fill(back.transform, "Mark", UiPictures.Tile, Color.white, -9); // behind the card you have chosen
            mark.transform.localRotation = Quaternion.Euler(0, 0, 2.5f);
            mark.gameObject.SetActive(false);
            // The shine is as strong as its color says; ItemCard only changes the color.
            var edge = Fill(back.transform, "Edge", UiPictures.CardShape, Color.white);
            Fill(back.transform, "Face", UiPictures.CardShape, Faded("#17171a", 1), 4);
            MakeThick(back, new(4, -7), "#000000", 0);
            var shine = Fill(back.transform, "Shine", UiPictures.Halftone, new Color(1, 1, 1, 0.55f), 5);
            var glow = Fill(back.transform, "Glow", UiPictures.Round, new Color(1, 1, 1, 0));

            float photo = Mathf.Min(size.x - 28, size.y - 62);
            var picture = new GameObject("Picture").AddComponent<RawImage>();
            picture.transform.SetParent(back.transform, false);
            picture.rectTransform.anchoredPosition = new(0, size.y / 2 - photo / 2 - 8);
            picture.rectTransform.sizeDelta = Vector2.one * photo;
            (picture.raycastTarget, picture.enabled) = (false, false);

            var title = Label(back.transform, "Text", "", 17, "#ffffff", Vector2.one / 2, new(0, -size.y / 2 + 41), new(size.x - 14, 36), true);
            ShrinkToFit(title);
            title.resizeTextMinSize = 11;
            title.lineSpacing = 0.8f;
            var note = Label(back.transform, "Note", "", 14, Quiet, Vector2.one / 2, new(0, -size.y / 2 + 16), new(size.x - 12, 18));

            var card = back.gameObject.AddComponent<ItemCard>();
            Set(card, "picture", picture);
            Set(card, "title", title);
            Set(card, "note", note);
            Set(card, "mark", mark.gameObject);
            Set(card, "colored", new Object[] { shine, edge, glow });
            var hover = back.gameObject.AddComponent<HoverGrow>();
            Set(hover, "glow", glow);
            hover.Larger = 1.05f;
            return card;
        }
    }
}
