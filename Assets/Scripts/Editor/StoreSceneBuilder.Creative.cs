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
            strip.GetComponent<Image>().enabled = false;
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
            BuildCreativeWindow(panel, hud, data);
            Set(panel, "data", data);
            Set(panel, "mode", mode);
            Set(panel, "bar", bar);
            Set(panel, "movement", movement);
            Set(panel, "icons", icons);
            return mode;
        }

        // A quick slot: a dark leaning card with its number. The chosen one is red.
        static ItemSlot Slot(Transform parent, string name, Vector2 position, int number)
        {
            var card = Picture(parent, name, UiPictures.CardShape, Faded("#17171b", 0.96f), position, Vector2.one * (SlotSize - 6));
            card.raycastTarget = true;
            card.type = Image.Type.Simple;
            MakeThick(card, new(3, -5), "#4a4a52", 0.3f).Rim(2, Faded("#ffffff", 0.75f));
            Fill(card.transform, "Light", UiPictures.Fade, new Color(1, 1, 1, 0.06f), 3).type = Image.Type.Simple;
            var mark = Fill(card.transform, "Mark", UiPictures.CardShape, PartCatalog.ParseColor(Red), 2);
            mark.type = Image.Type.Simple;
            mark.gameObject.SetActive(false);
            var picture = new GameObject("Picture").AddComponent<RawImage>();
            picture.transform.SetParent(card.transform, false);
            (picture.rectTransform.sizeDelta, picture.raycastTarget, picture.enabled) = (Vector2.one * (SlotSize - 12), false, false);
            Label(card.transform, "Number", number.ToString(), 15, "#ffffff", new(0, 1), new(5, -1), new(20, 20), true).alignment = TextAnchor.UpperLeft;
            var slot = card.gameObject.AddComponent<ItemSlot>();
            Set(slot, "picture", picture);
            Set(slot, "mark", mark.gameObject);
            return slot;
        }

        static Object[] SlotRow(Transform parent, int count, float y)
        {
            var slots = new Object[count];
            for (int i = 0; i < count; i++) slots[i] = Slot(parent, $"Slot {i + 1}", new((i - (count - 1) / 2f) * SlotSize, y), i + 1);
            return slots;
        }
    }
}
