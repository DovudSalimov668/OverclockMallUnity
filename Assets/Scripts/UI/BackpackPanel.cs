using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>The backpack window: everything you carry, with the details of the item under the mouse.</summary>
    public class BackpackPanel : MonoBehaviour
    {
        [SerializeField] GameData data;
        [SerializeField] PlayerPickup player;
        [SerializeField] PlayerGear gear;
        [SerializeField] PlayerFood food;
        [SerializeField] PlayerMakers makers;
        [SerializeField] PlayerMovement movement;
        [SerializeField] Workbench bench;
        [SerializeField] Hud hud;
        [SerializeField] InputAction openKey = new("Open backpack", InputActionType.Button, "<Keyboard>/tab");
        [SerializeField] InputAction dropKey = new("Drop item", InputActionType.Button, "<Keyboard>/q");
        [SerializeField] InputAction wearKey = new("Equip item", InputActionType.Button, "<Keyboard>/e");

        [Header("Parts of the window")]
        [SerializeField] GameObject window;
        [SerializeField] ItemList list;
        [SerializeField, Tooltip("All, weapons, wear, parts, food")] TabRow sorting;
        [SerializeField] Button dropButton, wearButton;
        [SerializeField] ItemDetails details;
        [SerializeField] Text weight, wearText;
        [SerializeField] Image weightBar;

        readonly Color light = new(1, 1, 1);
        static Color heavy => Accent.Now;

        GearRow worn;
        List<Item> items = new();
        readonly DoubleTap twice = new();
        int row = -1; // the row the mouse was on last, or -1

        Item Current => row < 0 || items.Count == 0 ? null : items[Mathf.Min(row, items.Count - 1)];

        void Awake()
        {
            worn = window.GetComponentInChildren<GearRow>(true);
            window.SetActive(false);
            dropButton.onClick.AddListener(DropCurrent);
            wearButton.onClick.AddListener(WearCurrent);
            list.Clicked += item =>
            {
                // A finger only chooses with one tap, then come the buttons EQUIP and DROP. Two taps equip at once.
                if (!TouchControls.IsOn || twice.IsSecond(item)) WearCurrent();
            };
            list.Hovered += index => { row = index; Refresh(); };
            sorting.Changed += Refresh;
        }

        void Start() => player.Backpack.Changed += Refresh;

        void OnEnable()
        {
            Keys.Follow(openKey).Enable();
            Keys.Follow(dropKey).Enable();
            Keys.Follow(wearKey).Enable();
        }

        public bool IsOpen => window.activeSelf;

        void OnDisable()
        {
            openKey.Disable();
            dropKey.Disable();
            wearKey.Disable();
        }

        // LateUpdate, so the pause menu has already looked at the Esc key in this frame.
        void LateUpdate()
        {
            bool open = window.activeSelf;
            if (openKey.WasPressedThisFrame() && Keyboard.current?.altKey.isPressed != true) // Alt+Tab is for Windows
            {
                // The mouse is also free while the workbench window is open. Only one window at a time.
                if (open || !movement.MouseIsFree) SetOpen(!open);
            }
            else if (open && Keyboard.current?.escapeKey.wasPressedThisFrame == true) SetOpen(false);
            else if (open && dropKey.WasPressedThisFrame()) DropCurrent();
            else if (open && wearKey.WasPressedThisFrame()) WearCurrent();
        }

        void SetOpen(bool open)
        {
            window.SetActive(open);
            movement.MouseIsFree = open;
            if (open) FingerFit.Tell(window, "Tap an item to look at it   ·   Tap twice to equip or eat it");
            if (open && TouchControls.IsOn)
                foreach (var button in new[] { dropButton, wearButton })
                {
                    var place = (RectTransform)button.transform;
                    (place.sizeDelta, place.anchoredPosition) = (new(place.sizeDelta.x, 96), new(place.anchoredPosition.x, -322));
                }
            row = -1;
            Refresh();
        }

        void DropCurrent()
        {
            var item = Current;
            if (item == null) return;
            if (bench.IsUsing(item)) hud.ShowMessage("That part is on the workbench. Walk away to cancel the fusion.");
            else player.Drop(item);
        }

        void WearCurrent()
        {
            var item = Current;
            if (item is FoodItem snack)
            {
                // Eating takes a moment, so you see it better without the window.
                if (food.Eat(snack)) SetOpen(false);
                return;
            }
            if (item == null || gear.SlotOf(item) == null) return;
            if (bench.IsUsing(item)) hud.ShowMessage("That is on the workbench. Walk away to cancel the fusion.");
            else gear.PutOn(item);
        }

        // Only runs when something changed, not every frame.
        void Refresh()
        {
            if (!window.activeSelf) return;
            var backpack = player.Backpack;
            items = Sorted(backpack.Items).ToList();
            var current = Current;
            list.Show(items, item => item == current);

            if (current != null)
            {
                string slot = gear.SlotOf(current);
                string next = current is FusedItem maker && makers.SecondsLeft(maker) is var left and >= 0
                    ? $"<color=#ff4a5c>Next food in {Mathf.CeilToInt(left)} s</color>" : null;
                details.Show(current, slot == null ? null : gear.Worn(slot), next, Where(current, slot));
            }
            else details.Show(items.Count == 0 ? "" : (TouchControls.IsOn ? "Tap" : "Point at") + " an item to see what it is and where it goes.");
            worn.Mark(current == null ? null : gear.SlotOf(current));
            dropButton.interactable = current != null;
            wearButton.interactable = current is FoodItem || gear.SlotOf(current) != null;
            wearText.text = Keys.Tell(current is FoodItem ? "EAT  [E]" : "EQUIP  [E]");

            float filled = Mathf.Clamp01((float)(backpack.WeightKg / backpack.MaxKg));
            weight.text = $"{backpack.WeightKg:0.0} / {backpack.MaxKg:0} kg";
            weightBar.rectTransform.localScale = new Vector3(filled, 1, 1);
            weightBar.color = filled > 0.85f ? heavy : light;
        }

        string Where(Item item, string slot)
        {
            var kind = ItemKind.Of(item);
            string now = slot == null ? "" : $"\nThere now: {(gear.Worn(slot) is { } old ? old.Name : "nothing")}";
            return $"<b><color={kind.Color}>{kind.Name}</color></b>   {kind.Use}{now}";
        }

        // Everything: the newest on top. Under the other tabs: the best on top.
        IEnumerable<Item> Sorted(IReadOnlyList<Item> all) => sorting.Chosen == 0 ? all.Reverse()
            : all.Where(i => ItemKind.IsUnder(sorting.Chosen, i)).OrderByDescending(i => i.Tier).ThenBy(i => i.Name, StringComparer.Ordinal);
    }
}
