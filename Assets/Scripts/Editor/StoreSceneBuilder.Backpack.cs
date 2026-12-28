using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall.EditorTools
{
    // The window that opens with Tab.
    public static partial class StoreSceneBuilder
    {
        static readonly string[] BackpackTabs = { "All", "Weapons", "Wear", "Parts", "Food" };

        /// <summary>For a mall that is already built: new tabs in its backpack window.</summary>
        public static void RenewBackpackTabs()
        {
            var panel = Object.FindAnyObjectByType<BackpackPanel>();
            var window = panel.transform.Find("Backpack Window");
            var old = window.Find("Tabs");
            int order = old.GetSiblingIndex();
            Object.DestroyImmediate(old.gameObject);
            var tabs = BuildTabs(window, BackpackTabs);
            tabs.transform.SetSiblingIndex(order);
            Set(panel, "sorting", tabs);
        }

        static void BuildBackpackPanel(GameData data, Workbench bench, PlayerPickup player, PlayerMovement movement, Hud hud, ItemIcons icons)
        {
            Vector2 middle = Vector2.one / 2;
            var panel = hud.gameObject.AddComponent<BackpackPanel>();
            var window = Glass(hud.transform, "Backpack Window", new(0, 58), WindowSize, Blue);
            Backdrop(window);
            window.gameObject.AddComponent<PopIn>(); // brings its CanvasGroup with it
            Heading(window, "Bag", "BACKPACK", "Click or E equips or eats   ·   Q drops   ·   Tab or Esc closes this window", Blue);

            Set(panel, "sorting", BuildTabs(window, BackpackTabs));
            Set(panel, "list", BuildItemList(window, data, icons, "Nothing in here yet. Take some parts from the shelves."));
            Set(panel, "details", BuildDetails(window, data, new(RightX, 331), new(RightWidth, 602), 236, 520));
            Set(panel, "dropButton", MakeButton(window, "Drop", "DROP  [Q]", 25, "#46536f", new(RightX + 175, -306), new(334, 54), "Arrow"));
            var wear = MakeButton(window, "Equip", "EQUIP  [E]", 25, "#1f86c9", new(RightX - 175, -306), new(334, 54), "Chest");
            Set(panel, "wearButton", wear);
            Set(panel, "wearText", wear.GetComponentInChildren<Text>());
            Set(panel, "food", player.GetComponent<PlayerFood>());
            Set(panel, "makers", player.GetComponent<PlayerMakers>());

            // How heavy it is, next to the title.
            Symbol(window, "Weight", Quiet, new(340, 380), 32);
            var weight = Label(window, "Weight", "", 22, Bright, middle, new(615, 393), new(180, 30), true);
            weight.alignment = TextAnchor.MiddleRight;
            Label(window, "Weight Title", "WEIGHT", 17, Quiet, middle, new(440, 393), new(150, 26)).alignment = TextAnchor.MiddleLeft;
            Set(panel, "weight", weight);
            Set(panel, "weightBar", Meter(window, "Weight Bar", "#ffffff", new(367, 370), 338, 10).GetComponent<Image>());

            // What you wear, in a strip of its own under the window.
            var gear = player.GetComponent<PlayerGear>();
            var strip = Glass(window, "Gear", new(0, -496), new(WindowSize.x, 116), Blue, 0.95f, false);
            var row = strip.gameObject.AddComponent<GearRow>();
            List<Object> buttons = new(), pictures = new(), symbols = new(), edges = new();
            string[] signs = { "Weapon", "Head", "Chest", "Legs", "Back", "Gadget" };
            for (int i = 0; i < PlayerGear.Slots.Count; i++)
            {
                var button = MakeButton(strip, PlayerGear.Slots[i], "", 18, "#1a2540", new(-607.5f + i * 243, 0), new(235, 92));
                var text = button.GetComponentInChildren<Text>();
                (text.alignment, text.rectTransform.anchoredPosition, text.rectTransform.sizeDelta) = (TextAnchor.MiddleLeft, new(42, 0), new(140, 84));
                ShrinkToFit(text);
                var picture = new GameObject("Picture").AddComponent<RawImage>();
                picture.transform.SetParent(button.transform, false);
                (picture.rectTransform.anchoredPosition, picture.rectTransform.sizeDelta) = (new(-74, 0), Vector2.one * 80);
                (picture.raycastTarget, picture.enabled) = (false, false);
                symbols.Add(Symbol(button.transform, signs[i], "#3b4a6b", new(-74, 0), 50));
                pictures.Add(picture);
                edges.Add(Picture(button.transform, "Edge", UiPictures.Lean, Color.white, new(0, -((RectTransform)button.transform).sizeDelta.y / 2 + 7), new(((RectTransform)button.transform).sizeDelta.x - 24, 6))); // the color of the rarity
                buttons.Add(button);
            }
            Set(row, "data", data);
            Set(row, "gear", gear);
            Set(row, "icons", icons);
            Set(row, "buttons", buttons.ToArray());
            Set(row, "pictures", pictures.ToArray());
            Set(row, "symbols", symbols.ToArray());
            Set(row, "edges", edges.ToArray());
            Set(panel, "gear", gear);

            Set(panel, "window", window.gameObject);
            Set(panel, "data", data);
            Set(panel, "bench", bench);
            Set(panel, "player", player);
            Set(panel, "movement", movement);
            Set(panel, "hud", hud);
            window.gameObject.SetActive(false);
        }
    }
}
