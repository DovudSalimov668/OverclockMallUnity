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

        static Button MakeButton(Transform parent, string name, string text, int fontSize, string color, Vector2 position, Vector2 size)
        {
            var area = Area(parent, name, color, position, size);
            var button = area.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None }; // W A S D walks, it shouldn't jump between buttons
            var colors = button.colors;
            colors.highlightedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.5f, 0.6f);
            button.colors = colors;
            Label(area, "Text", text, fontSize, "#ffffff", Vector2.one / 2, Vector2.zero, size - new Vector2(24, 0));
            return button;
        }

        // A list that scrolls. Returns the row that FusionPanel copies for every item.
        static Button BuildPartList(Transform window)
        {
            var view = Area(window, "Part List", "#151c2e", new(-300, -10), new(580, 580));
            view.gameObject.AddComponent<RectMask2D>(); // hides rows that are scrolled out

            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(view, false);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = content.pivot = Vector2.one;
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 10, 10);
            layout.spacing = 6;
            layout.childControlHeight = layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            var row = MakeButton(content, "Row", "", 23, "#ffffff", Vector2.zero, new(560, 44));
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 44;
            row.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
            return row;
        }
    }
}
