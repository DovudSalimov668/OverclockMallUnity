using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall.EditorTools
{
    // The window of creative mode: pages on the left, the grid in the middle, one item in detail on the right.
    public static partial class StoreSceneBuilder
    {
        const float Cell = 106, GridX = -152, GridTop = 268;

        static void BuildCreativeWindow(CreativePanel panel, Hud hud, GameData data)
        {
            var screen = Area(hud.transform, "Creative Window", "#000000", Vector2.zero, Vector2.zero);
            Stretch(screen);
            screen.GetComponent<Image>().color = new Color(0, 0, 0, 0.6f);
            Backdrop(screen);
            screen.gameObject.AddComponent<PopIn>();
            var window = Glass(screen, "Window", new(0, 4), new(1500, 880), Red);
            Heading(window, "Creative", "ALL ITEMS", "", Red);

            BuildPages(panel, window);
            BuildSearch(panel, window);
            BuildRarities(panel, window);
            BuildGrid(panel, window);
            Set(panel, "details", BuildDetails(window, data, new(500, 330), new(420, 640), 250, 560));

            var quick = new GameObject("Quick Slots", typeof(RectTransform)).GetComponent<RectTransform>();
            quick.SetParent(window, false);
            quick.anchoredPosition = new(GridX - 4, -340);
            Set(panel, "quickSlots", SlotRow(quick, 9, 0));
            Set(panel, "destroyButton", MakeButton(window, "Destroy", "CLEAR", 22, "#26262b", new(-640, -340), new(170, 62), "Quit"));
            var help = Label(window, "Help", "Click: take it   ·   Right click or 1 to 9: into the quick bar   ·   CLEAR: throw away what you hold, or everything", 19, Quiet, Vector2.one / 2, new(0, -409), new(1300, 30));
            help.raycastTarget = false;

            var held = new GameObject("On The Mouse").AddComponent<RawImage>();
            held.transform.SetParent(screen, false);
            held.rectTransform.sizeDelta = Vector2.one * 92;
            held.rectTransform.pivot = new(0.5f, 0.8f); // it hangs
            held.raycastTarget = false;
            Set(panel, "held", held);
            Set(panel, "window", screen.gameObject);
            screen.gameObject.SetActive(false);
        }

        static void BuildPages(CreativePanel panel, RectTransform window)
        {
            string[] names = { "WEAPONS", "ARMOR", "GADGETS", "PARTS", "FOOD" }, symbols = { "Weapon", "Chest", "Gadget", "Bench", "Food" };
            var buttons = new Object[names.Length];
            var labels = new Object[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                var button = MakeButton(window, "Page " + i, names[i], 25, "#26262b", new(-640, 224 - i * 96), new(176, 78), symbols[i]);
                (buttons[i], labels[i]) = (button, button.transform.Find("Text").GetComponent<Text>());
            }
            Set(panel, "tabs", buttons);
            FlyIn(window, buttons);
            Set(panel, "tabNames", labels);
        }

        static void BuildSearch(CreativePanel panel, RectTransform window)
        {
            var title = Label(window, "Title", "", 26, "#ffffff", Vector2.one / 2, new(-636, 298), new(190, 40), true);
            (title.alignment, title.fontStyle) = (TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            Set(panel, "title", title);

            var box = Area(window, "Search", "#f2f2f2", new(GridX + 176, 352), new(400, 48));
            box.GetComponent<Image>().sprite = UiPictures.Round;
            MakeThick(box, new(4, -7), Red, 0.3f);
            Symbol(box, "View", "#0a0a0a", new(-160, 0), 26);
            Text Line(string name, string text, string color)
            {
                var line = Label(box, name, text, 22, color, Vector2.one / 2, new(18, 0), new(290, 40), true);
                (line.alignment, line.supportRichText) = (TextAnchor.MiddleLeft, false);
                Object.DestroyImmediate(line.GetComponent<Shadow>());
                return line;
            }
            var hint = Line("Hint", "Search all items", "#77777f");
            var written = Line("Text", "", "#0a0a0a");
            var field = box.gameObject.AddComponent<InputField>();
            (field.textComponent, field.placeholder, field.targetGraphic, field.characterLimit) = (written, hint, box.GetComponent<Image>(), 24);
            (field.customCaretColor, field.caretColor, field.caretWidth, field.selectionColor) = (true, PartCatalog.ParseColor(Red), 3, Faded(Red, 0.4f));
            field.navigation = new Navigation { mode = Navigation.Mode.None };
            Set(panel, "search", field);
        }

        static void BuildRarities(CreativePanel panel, RectTransform window)
        {
            var chips = new Object[5];
            for (int i = 0; i < 5; i++)
            {
                var chip = Area(window, "Rarity", "#ffffff", new(GridX - 300 + i * 150, 298), new(142, 34));
                chip.GetComponent<Image>().sprite = UiPictures.Lean;
                var button = Clickable(chip);
                var glow = Fill(chip, "Glow", UiPictures.Lean, new Color(1, 1, 1, 0));
                Set(chip.gameObject.AddComponent<HoverGrow>(), "glow", glow);
                var text = Label(chip, "Text", "", 18, "#ffffff", Vector2.one / 2, Vector2.zero, new(130, 32), true);
                Object.DestroyImmediate(text.GetComponent<Shadow>());
                ShrinkToFit(text);
                chips[i] = button;
            }
            Set(panel, "rarities", chips);
        }

        static void BuildGrid(CreativePanel panel, RectTransform window)
        {
            const float wide = 7 * Cell, high = 5 * Cell;
            var view = Area(window, "Grid", "#0c0c10", new(GridX, GridTop - high / 2), new(wide + 12, high + 8));
            view.gameObject.AddComponent<RectMask2D>();
            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(view, false);
            (content.anchorMin, content.anchorMax, content.pivot, content.sizeDelta) = (new(0, 1), Vector2.one, new(0.5f, 1), Vector2.zero);
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            (grid.cellSize, grid.padding) = (Vector2.one * Cell, new RectOffset(6, 6, 6, 6));
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Set(panel, "slotTemplate", GridSlot(content));

            var track = Area(window, "Scrollbar", "#0c0c10", new(GridX + wide / 2 + 18, GridTop - high / 2), new(14, high + 8));
            var handle = Area(track, "Handle", Red, Vector2.zero, Vector2.zero);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            (bar.handleRect, bar.targetGraphic, bar.direction) = (handle, handle.GetComponent<Image>(), Scrollbar.Direction.BottomToTop);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            (scroll.viewport, scroll.content, scroll.horizontal, scroll.verticalScrollbar) = (view, content, false, bar);
            (scroll.scrollSensitivity, scroll.movementType, scroll.inertia, scroll.decelerationRate) = (Cell * 0.6f, ScrollRect.MovementType.Elastic, true, 0.05f);
            Set(panel, "scroll", scroll);
        }

        // A card: the picture, a stripe in the color of the rarity and the name.
        static ItemSlot GridSlot(Transform parent)
        {
            var card = Area(parent, "Slot", "#000000", Vector2.zero, Vector2.one * Cell);
            card.GetComponent<Image>().color = new Color(0, 0, 0, 0); // only catches the mouse
            Image Layer(string name, Sprite sprite, Color color, float margin)
            {
                var layer = Fill(card, name, sprite, color, margin);
                layer.type = Image.Type.Simple;
                return layer;
            }
            Layer("Face", UiPictures.CardShape, Faded("#24242a", 1), 4);
            Layer("Light", UiPictures.Fade, new Color(1, 1, 1, 0.05f), 8);
            var mark = Layer("Mark", UiPictures.CardShape, PartCatalog.ParseColor(Red), 2);
            mark.gameObject.SetActive(false);
            var stripe = Picture(card, "Stripe", UiPictures.Lean, Color.white, new(0, -26), new(Cell - 14, 4));
            var picture = new GameObject("Picture").AddComponent<RawImage>();
            picture.transform.SetParent(card, false);
            (picture.rectTransform.anchoredPosition, picture.rectTransform.sizeDelta, picture.raycastTarget, picture.enabled) = (new(0, 13), Vector2.one * 74, false, false);
            var name = Label(card, "Name", "", 14, "#ffffff", Vector2.one / 2, new(0, -38), new(Cell - 14, 22), true);
            (name.resizeTextForBestFit, name.resizeTextMinSize, name.resizeTextMaxSize, name.verticalOverflow) = (true, 9, 15, VerticalWrapMode.Truncate);
            var slot = card.gameObject.AddComponent<ItemSlot>();
            Set(slot, "picture", picture);
            Set(slot, "mark", mark.gameObject);
            Set(slot, "label", name);
            Set(slot, "stripe", stripe);
            return slot;
        }
    }
}
