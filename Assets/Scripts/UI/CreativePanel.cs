using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>
    /// The window of creative mode: a grid with every item of the game, a field to search in, and a large picture of
    /// the item under the mouse. Click one to take it on the mouse, click a quick slot to put it there. The right
    /// mouse button puts it there at once.
    /// </summary>
    public class CreativePanel : MonoBehaviour
    {
        const int Columns = 7, Rows = 5;
        const float WaveSeconds = 0.014f; // the slots of a new page pop up one after the other

        [SerializeField] GameData data;
        [SerializeField] CreativeMode mode;
        [SerializeField] CreativeBar bar;
        [SerializeField] PlayerMovement movement;
        [SerializeField] ItemIcons icons;
        [SerializeField] InputAction openKey = new("Open all items", InputActionType.Button, "<Keyboard>/b");

        [Header("Parts of the window")]
        [SerializeField] GameObject window;
        [SerializeField, Tooltip("Copied for every slot of the grid")] ItemSlot slotTemplate;
        [SerializeField] ScrollRect scroll;
        [SerializeField] ItemSlot[] quickSlots;
        [SerializeField] Button[] tabs;
        [SerializeField] Text[] tabNames;
        [SerializeField] InputField search;
        [SerializeField] ItemDetails details;
        [SerializeField] Button[] rarities;
        [SerializeField] Button destroyButton;
        [SerializeField] Text title;
        [SerializeField] RawImage held;

        static readonly string[] Titles = { "WEAPONS", "ARMOR", "GADGETS", "PARTS", "FOOD" };
        static readonly Color Quiet = new(0.15f, 0.15f, 0.17f);
        static Color Chosen => Accent.Now;

        readonly SeededRandom random = new((uint)Environment.TickCount);
        readonly List<ItemSlot> slots = new();
        ItemSlot pointed;
        Item onMouse, shown;
        Vector2 lastMouse;
        float swing;
        int tab, tier = 5;

        void Awake()
        {
            window.SetActive(false);
            slotTemplate.gameObject.SetActive(false);
            destroyButton.onClick.AddListener(() =>
            {
                if (onMouse == null) bar.Clear();
                Hold(null);
                ShowBar();
            });
            for (int i = 0; i < rarities.Length; i++)
            {
                int number = i + 1; // a new variable, so that every button remembers its own number
                rarities[i].onClick.AddListener(() => { tier = number; Fill(); });
            }
            for (int i = 0; i < tabs.Length; i++)
            {
                int number = i;
                tabs[i].onClick.AddListener(() =>
                {
                    tab = number;
                    if (search.text != "") search.SetTextWithoutNotify("");
                    Fill();
                });
            }
            search.onValueChanged.AddListener(_ => Fill());
            foreach (var slot in quickSlots) Listen(slot, ClickQuick);
        }

        void Listen(ItemSlot slot, Action<ItemSlot, bool> click)
        {
            slot.Clicked += click;
            slot.Entered += s => { pointed = s; s.SetMark(true); Look(s.Item); };
            slot.Left += s => { s.SetMark(false); if (pointed == s) pointed = null; };
        }

        void OnEnable() => Keys.Follow(openKey).Enable();
        void OnDisable() => openKey.Disable();

        // LateUpdate, so the pause menu has already looked at the Esc key in this frame.
        void LateUpdate()
        {
            bool open = window.activeSelf;
            movement.IsTyping = open && search.isFocused;
            if (openKey.WasPressedThisFrame() && !movement.IsTyping && mode.IsOn && (open || !movement.MouseIsFree)) SetOpen(!open);
            else if (open && Keyboard.current?.escapeKey.wasPressedThisFrame == true) SetOpen(false);
            if (!window.activeSelf) return;

            int number = movement.IsTyping ? -1 : CreativeBar.PressedNumber();
            if (number >= 0 && pointed?.Item != null) PutCopy(number, pointed.Item);
            FollowMouse();
        }

        void SetOpen(bool open)
        {
            window.SetActive(open);
            movement.MouseIsFree = open;
            if (!open) movement.IsTyping = false;
            Hold(null);
            if (pointed != null) pointed.SetMark(false);
            pointed = null;
            if (!open) return;
            if (window.transform.Find("Window") is RectTransform sheet) sheet.localScale = Vector3.one * FingerFit.Growth(sheet, sheet.rect.size);
            FingerFit.Tell(window, "Tap: take it, then tap a slot   ·   Tap twice: straight into the quick bar   ·   CLEAR: throw away what you hold, or everything");
            Fill();
            ShowBar();
        }

        void Fill()
        {
            string word = search.text.Trim();
            bool isSearch = word.Length > 0;
            // A search looks through everything, not only through this page.
            var items = (isSearch ? Enumerable.Range(0, Titles.Length).SelectMany(ItemsOf).Where(i => NameOf(i).IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0) : ItemsOf(tab)).ToList();
            int wanted = Mathf.Max(Rows, Mathf.CeilToInt(items.Count / (float)Columns)) * Columns; // the last row is full too
            while (slots.Count < wanted)
            {
                var slot = Instantiate(slotTemplate, slotTemplate.transform.parent);
                slot.gameObject.SetActive(true);
                Listen(slot, ClickGrid);
                slots.Add(slot);
            }
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].gameObject.SetActive(i < wanted);
                var item = i < items.Count ? items[i] : null;
                if (i >= wanted) continue;
                slots[i].Show(item, icons, item == null ? "" : NameOf(item), item == null ? default : PartCatalog.ParseColor(data.Catalog.Rarity(item.Tier).color), (i / Columns + i % Columns) * WaveSeconds * 1.6f);
            }
            scroll.verticalNormalizedPosition = 1;
            title.text = isSearch ? $"{items.Count} FOUND" : $"{Titles[tab]}  <color=#8c8c94>{items.Count}</color>";
            if (items.Count > 0) Look(items[0]);
            else details.Show($"Nothing has \"{word}\" in its name.");
            for (int i = 0; i < tabs.Length; i++)
            {
                bool isOpen = i == tab && !isSearch;
                tabs[i].image.color = isOpen ? Chosen : Quiet;
                tabNames[i].rectTransform.parent.localScale = Vector3.one * (isOpen ? 1.06f : 1);
            }
            for (int i = 0; i < rarities.Length; i++)
            {
                var rarity = data.Catalog.Rarity(i + 1);
                var color = PartCatalog.ParseColor(rarity.color);
                bool isOn = i + 1 == tier;
                rarities[i].image.color = isOn ? color : Color.Lerp(color, Quiet, 0.82f);
                var name = rarities[i].GetComponentInChildren<Text>();
                (name.text, name.color) = (rarity.name.ToUpperInvariant(), isOn ? Color.black : color);
            }
        }

        static string NameOf(Item item) => item is FusedItem made ? made.Def.name : item.Name;

        void Look(Item item)
        {
            if (item == null || item == shown) return;
            shown = item;
            details.Show(item);
        }

        IEnumerable<Item> ItemsOf(int kind)
        {
            var fused = data.FusionData.Tables.bases.Concat(data.FusionData.Jackpots);
            IEnumerable<Item> Fused(params string[] categories) =>
                fused.Where(d => categories.Contains(d.category)).Select(d => (Item)data.Fusion.Make(d, tier, random));
            return kind switch
            {
                0 => Fused("ranged", "melee"),
                1 => Fused("armor", "back"),
                2 => Fused("gadget", "maker", "junk"),
                3 => data.Catalog.Parts.Select(NewPart),
                _ => data.Loot.Food.Values.Select(f => new FoodItem(f))
            };
        }

        Item NewPart(PartDef part) => new PartInstance(part, Mathf.Clamp(tier, part.tierMin, part.tierMax), 100);

        // Every item exists only once, so the grid keeps its own and you get a new one.
        Item Copy(Item item) => item switch
        {
            FusedItem made => data.Fusion.Make(made.Def, made.Tier, random),
            PartInstance part => new PartInstance(part.Def, part.Tier, part.Quality),
            FoodItem food => new FoodItem(food.Def),
            _ => null
        };

        void ClickGrid(ItemSlot slot, bool rightButton)
        {
            if (TouchControls.IsOn && rightButton && slot.Item != null) // the first of two taps already took it
            {
                Hold(null);
                PutCopy(bar.FreeSlot(), slot.Item);
            }
            else if (onMouse != null || slot.Item == null) Hold(null); // as in a real grid of samples: putting it back destroys it
            else if (rightButton) PutCopy(bar.FreeSlot(), slot.Item);
            else Hold(Copy(slot.Item));
        }

        void ClickQuick(ItemSlot slot, bool rightButton)
        {
            int index = Array.IndexOf(quickSlots, slot);
            var before = bar[index];
            if (onMouse == null && before == null) return;
            bar.Put(index, onMouse);
            Hold(rightButton ? null : before);
            ShowBar();
        }

        void PutCopy(int index, Item item)
        {
            bar.Put(index, Copy(item));
            ShowBar();
        }

        void ShowBar()
        {
            for (int i = 0; i < quickSlots.Length; i++) quickSlots[i].Show(bar[i], icons);
        }

        void Hold(Item item)
        {
            onMouse = item;
            held.gameObject.SetActive(item != null);
            if (item != null) held.texture = icons.Get(item);
        }

        void FollowMouse()
        {
            if (Mouse.current == null) return;
            var root = (RectTransform)window.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, Mouse.current.position.ReadValue(), null, out var place);
            held.rectTransform.anchoredPosition = place;
            // It hangs on the mouse and swings when you move it.
            float time = Mathf.Max(1e-4f, Time.unscaledDeltaTime);
            swing = Mathf.Lerp(swing, Mathf.Clamp((place.x - lastMouse.x) / time * -0.02f, -38, 38), 1 - Mathf.Exp(-10 * time));
            lastMouse = place;
            held.rectTransform.localRotation = Quaternion.Euler(0, 0, swing);
        }
    }
}
