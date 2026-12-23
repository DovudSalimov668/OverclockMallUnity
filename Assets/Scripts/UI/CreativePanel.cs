using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>
    /// The window of creative mode: a grid with every item of the game. Click one to take it on the mouse,
    /// click a quick slot to put it there. The right mouse button puts it there at once.
    /// </summary>
    public class CreativePanel : MonoBehaviour
    {
        const int Columns = 9, Rows = 5;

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
        [SerializeField] ItemSlot[] tabs, quickSlots;
        [SerializeField] Button[] rarities;
        [SerializeField] Button destroyButton;
        [SerializeField] Text title, tip;
        [SerializeField] RectTransform tipBox;
        [SerializeField] RawImage held;

        static readonly string[] Titles = { "Weapons", "Armor and Backs", "Gadgets and Makers", "Parts", "Food" };

        readonly SeededRandom random = new((uint)Environment.TickCount);
        readonly List<ItemSlot> slots = new();
        ItemSlot pointed;
        Item onMouse;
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
            foreach (var slot in tabs) slot.Clicked += (s, _) => { tab = Array.IndexOf(tabs, s); scroll.verticalNormalizedPosition = 1; Fill(); };
            foreach (var slot in quickSlots) Listen(slot, ClickQuick);
        }

        void Listen(ItemSlot slot, Action<ItemSlot, bool> click)
        {
            slot.Clicked += click;
            slot.Entered += s => { pointed = s; s.SetMark(true); };
            slot.Left += s => { s.SetMark(false); if (pointed == s) pointed = null; };
        }

        void OnEnable() => openKey.Enable();
        void OnDisable() => openKey.Disable();

        // LateUpdate, so the pause menu has already looked at the Esc key in this frame.
        void LateUpdate()
        {
            bool open = window.activeSelf;
            if (openKey.WasPressedThisFrame() && mode.IsOn && (open || !movement.MouseIsFree)) SetOpen(!open);
            else if (open && Keyboard.current?.escapeKey.wasPressedThisFrame == true) SetOpen(false);
            if (!window.activeSelf) return;

            int number = CreativeBar.PressedNumber();
            if (number >= 0 && pointed?.Item != null) PutCopy(number, pointed.Item);
            FollowMouse();
        }

        void SetOpen(bool open)
        {
            window.SetActive(open);
            movement.MouseIsFree = open;
            Hold(null);
            if (pointed != null) pointed.SetMark(false);
            pointed = null;
            if (!open) return;
            Fill();
            ShowBar();
        }

        void Fill()
        {
            var items = ItemsOf(tab).ToList();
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
                slots[i].Show(i < items.Count ? items[i] : null, icons);
            }
            title.text = Titles[tab];
            for (int i = 0; i < tabs.Length; i++)
            {
                if (tabs[i].Item == null) tabs[i].Show(ItemsOf(i).First(), icons);
                tabs[i].SetMark(i == tab);
            }
            for (int i = 0; i < rarities.Length; i++)
            {
                var rarity = data.Catalog.Rarity(i + 1);
                rarities[i].GetComponentInChildren<Text>().text = i + 1 == tier ? $"<b>[{rarity.name}]</b>" : rarity.name;
            }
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
            if (onMouse != null || slot.Item == null) Hold(null); // as in a real grid of samples: putting it back destroys it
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
            var item = onMouse == null ? pointed?.Item : null;
            tipBox.gameObject.SetActive(item != null);
            if (item == null) return;
            tip.text = FusionTexts.Describe(item, data.Catalog.Rarity(item.Tier), data.FusionData);
            tipBox.sizeDelta = new Vector2(480, tip.preferredHeight + 28);
            // To the right of the mouse, but never outside the screen.
            var limit = root.rect.size / 2 - tipBox.sizeDelta;
            if (place.x + 24 > limit.x) place.x -= tipBox.sizeDelta.x + 48;
            tipBox.anchoredPosition = new Vector2(place.x + 24, Mathf.Max(place.y + 12, tipBox.sizeDelta.y - root.rect.height / 2));
        }
    }
}
