using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall.EditorTools
{
    // Creative mode: a sign, nine quick slots, and the window with every item.
    public static partial class StoreSceneBuilder
    {
        const float SlotSize = 72;

        static CreativeMode BuildCreative(GameData data, PlayerPickup player, PlayerMovement movement, Hud hud, ItemIcons icons)
        {
            var sign = Label(hud.transform, "Creative Sign", "<b><color=#e8001c>CREATIVE</color></b>   B  all items   ·   1 to 9  use   ·   Space twice  fly   ·   C  down   ·   V  view",
                22, "#ffffff", new Vector2(0.5f, 1), new(0, -132), new(1000, 34));
            var mode = player.gameObject.AddComponent<CreativeMode>();
            // A dark strip behind it, or you could not read it in front of bright signs.
            var strip0 = Picture(hud.transform, "Creative Sign Back", UiPictures.Beam, Faded(Night, 0.95f), Vector2.zero, new(1150, 40));
            strip0.rectTransform.anchorMin = strip0.rectTransform.anchorMax = strip0.rectTransform.pivot = new(0.5f, 1);
            strip0.rectTransform.anchoredPosition = new(0, -129);
            var both = new GameObject("Creative Hint", typeof(RectTransform)).GetComponent<RectTransform>();
            both.SetParent(hud.transform, false);
            Stretch(both);
            strip0.transform.SetParent(both, false);
            sign.transform.SetParent(both, false);
            Set(mode, "sign", both.gameObject);

            // The quick bar at the bottom of the screen.
            var strip = Area(hud.transform, "Quick Bar", "#e8001c", Vector2.zero, new(9 * SlotSize + 6, SlotSize + 6));
            strip.anchorMin = strip.anchorMax = new Vector2(0.5f, 0);
            strip.anchoredPosition = new(0, 56);
            var bar = hud.gameObject.AddComponent<CreativeBar>();
            Set(bar, "mode", mode);
            Set(bar, "player", player);
            Set(bar, "gear", player.GetComponent<PlayerGear>());
            Set(bar, "food", player.GetComponent<PlayerFood>());
            Set(bar, "movement", movement);
            Set(bar, "icons", icons);
            Set(bar, "names", hud.GetComponentInChildren<ItemList>(true));
            Set(bar, "hud", hud);
            Set(bar, "bar", strip.gameObject);
            Set(bar, "slots", SlotRow(strip, 9, 0));
            strip.gameObject.SetActive(false);

            var panel = hud.gameObject.AddComponent<CreativePanel>();
            BuildCreativeWindow(panel, hud);
            Set(panel, "data", data);
            Set(panel, "mode", mode);
            Set(panel, "bar", bar);
            Set(panel, "movement", movement);
            Set(panel, "icons", icons);
            return mode;
        }

        static void BuildCreativeWindow(CreativePanel panel, Hud hud)
        {
            Vector2 middle = Vector2.one / 2;
            var screen = Area(hud.transform, "Creative Window", "#000000", Vector2.zero, Vector2.zero);
            (screen.anchorMin, screen.anchorMax) = (Vector2.zero, Vector2.one);
            screen.GetComponent<Image>().color = new Color(0, 0, 0, 0.6f);

            // Tabs first, so the window covers their lower edge.
            var tabs = new Object[5];
            for (int i = 0; i < 5; i++) tabs[i] = Slot(screen, "Tab", new(-318 + i * 98, 346), new(92, 92), "#0a0a0a", "#ffffff", "#e8001c");
            Set(panel, "tabs", tabs);

            Backdrop(screen);
            screen.gameObject.AddComponent<PopIn>();
            var window = Glass(screen, "Window", Vector2.zero, new(764, 620), Red);
            var title = Label(window, "Title", "", 28, "#ffffff", middle, new(-160, 278), new(400, 40));
            title.alignment = TextAnchor.MiddleLeft;
            Set(panel, "title", title);
            var rarities = new Object[5];
            for (int i = 0; i < 5; i++)
            {
                var button = BlockButton(window, "Rarity", "", 19, "#0a0a0a", new(-284 + i * 142, 236), new(134, 32));
                ShrinkToFit(button.GetComponentInChildren<Text>());
                rarities[i] = button;
            }
            Set(panel, "rarities", rarities);

            var view = Area(window, "Grid", "#0b0d14", new(-18, 30), new(9 * SlotSize, 5 * SlotSize));
            view.gameObject.AddComponent<RectMask2D>();
            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(view, false);
            (content.anchorMin, content.anchorMax, content.pivot, content.sizeDelta) = (new(0, 1), Vector2.one, new(0.5f, 1), Vector2.zero);
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = Vector2.one * SlotSize;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Set(panel, "slotTemplate", Slot(content, "Slot", Vector2.zero, Vector2.one * SlotSize, "#1a1a1a", "#ffffff", "#5a5a5a"));

            var track = Block(window, "Scrollbar", new(341, 30), new(34, 5 * SlotSize), "#1a1a1a", "#ffffff", "#5a5a5a", 3);
            var handle = Block(track, "Handle", Vector2.zero, Vector2.zero, "#0a0a0a", "#ffffff", "#e8001c", 3);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            bar.handleRect = handle;
            bar.targetGraphic = handle.GetComponent<Image>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            (scroll.viewport, scroll.content, scroll.horizontal, scroll.verticalScrollbar) = (view, content, false, bar);
            scroll.scrollSensitivity = SlotSize;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            Set(panel, "scroll", scroll);

            var quick = new GameObject("Quick Slots", typeof(RectTransform)).GetComponent<RectTransform>();
            quick.SetParent(window, false);
            quick.anchoredPosition = new(-18, -202);
            Set(panel, "quickSlots", SlotRow(quick, 9, 0));
            Set(panel, "destroyButton", BlockButton(window, "Destroy", "<b>X</b>", 26, "#e8001c", new(341, -202), new(34, SlotSize)));
            Label(window, "Help", "Left click: take it on the mouse   ·   Right click or 1 to 9: into a quick slot   ·   X: throw everything away",
                16, "#ffffff", middle, new(0, -272), new(740, 30));

            // The item on the mouse and the box with its name, on top of everything.
            var held = new GameObject("On The Mouse").AddComponent<RawImage>();
            held.transform.SetParent(screen, false);
            held.rectTransform.sizeDelta = Vector2.one * 64;
            held.raycastTarget = false;
            Set(panel, "held", held);
            var tip = Glass(screen, "Name Box", Vector2.zero, new(480, 200), Red, 1, false);
            tip.pivot = new Vector2(0, 1);
            var text = Label(tip, "Text", "", 21, "#ffffff", middle, Vector2.zero, Vector2.zero);
            (text.rectTransform.anchorMin, text.rectTransform.anchorMax, text.rectTransform.sizeDelta) = (Vector2.zero, Vector2.one, new(-28, -20));
            text.alignment = TextAnchor.UpperLeft;
            Set(panel, "tip", text);
            Set(panel, "tipBox", tip);
            foreach (var image in tip.GetComponentsInChildren<Image>()) image.raycastTarget = false; // or it would be in the way of the mouse

            Set(panel, "window", screen.gameObject);
            screen.gameObject.SetActive(false);
        }

        // A rectangle that looks like a block: light from the top left, a shadow at the bottom right.
        static RectTransform Block(Transform parent, string name, Vector2 position, Vector2 size, string face, string light, string dark, float edge)
        {
            var block = Area(parent, name, dark, position, size);
            MakeThick(block, new(3, -5), "#000000", 0);
            Inside(block, "Light", light, Vector2.zero, new(-edge, edge));
            Inside(block, "Face", face, new(edge, edge), new(-edge, -edge));
            return block;
        }

        // Fills its parent, except for a margin at the bottom left and the top right.
        static void Inside(RectTransform parent, string name, string color, Vector2 low, Vector2 high)
        {
            var area = Area(parent, name, color, Vector2.zero, Vector2.zero);
            (area.anchorMin, area.anchorMax, area.offsetMin, area.offsetMax) = (Vector2.zero, Vector2.one, low, new(Mathf.Min(0, high.x), Mathf.Min(0, high.y)));
            if (high.y > 0) area.offsetMin = new Vector2(0, high.y);
            area.GetComponent<Image>().raycastTarget = false;
        }

        static ItemSlot Slot(Transform parent, string name, Vector2 position, Vector2 size, string face, string light, string dark)
        {
            var block = Block(parent, name, position, size, face, light, dark, 4);
            var mark = Area(block, "Mark", "#ffffff", Vector2.zero, size - Vector2.one * 8);
            mark.GetComponent<Image>().color = Faded(Red, 0.7f);
            mark.GetComponent<Image>().raycastTarget = false;
            mark.gameObject.SetActive(false);
            var picture = new GameObject("Picture").AddComponent<RawImage>();
            picture.transform.SetParent(block, false);
            picture.rectTransform.sizeDelta = Vector2.one * (SlotSize - 12);
            picture.raycastTarget = false;
            picture.enabled = false; // empty at first
            var slot = block.gameObject.AddComponent<ItemSlot>();
            Set(slot, "picture", picture);
            Set(slot, "mark", mark.gameObject);
            return slot;
        }

        static Object[] SlotRow(Transform parent, int count, float y)
        {
            var slots = new Object[count];
            for (int i = 0; i < count; i++) slots[i] = Slot(parent, $"Slot {i + 1}", new((i - (count - 1) / 2f) * SlotSize, y), Vector2.one * SlotSize, "#1a1a1a", "#ffffff", "#5a5a5a");
            return slots;
        }
    }
}
