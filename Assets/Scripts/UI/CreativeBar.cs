using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OverclockMall
{
    /// <summary>
    /// The nine quick slots at the bottom of the screen in creative mode. The mouse wheel or the keys 1 to 9 choose
    /// one. Things to wear are put on at once; pressing the number of a food eats it.
    /// </summary>
    public class CreativeBar : MonoBehaviour
    {
        [SerializeField] CreativeMode mode;
        [SerializeField] PlayerPickup player;
        [SerializeField] PlayerGear gear;
        [SerializeField] PlayerFood food;
        [SerializeField] PlayerMovement movement;
        [SerializeField] ItemIcons icons;
        [SerializeField] ItemList names;
        [SerializeField] Hud hud;
        [SerializeField] GameObject bar;
        [SerializeField] ItemSlot[] slots;

        int chosen;
        bool isDirty;

        public int Count => slots.Length;
        public Item this[int index] => slots[index].Item;

        void Start()
        {
            player.Backpack.Changed += () => isDirty = true;
            gear.Changed += () => isDirty = true;
            Choose(0, false);
        }

        void Update()
        {
            bool show = mode.IsOn && !movement.MouseIsFree; // the windows have their own bar
            if (bar.activeSelf != show) bar.SetActive(show);
            if (!mode.IsOn || movement.MouseIsFree || Time.timeScale == 0) return;
            float wheel = Mouse.current?.scroll.ReadValue().y ?? 0;
            if (wheel != 0) Choose((chosen + (wheel > 0 ? Count - 1 : 1)) % Count, false);
            int number = PressedNumber();
            if (number >= 0) Choose(number, true);
        }

        /// <summary>0 to 8 for the keys 1 to 9, or -1.</summary>
        public static int PressedNumber()
        {
            if (Keyboard.current == null) return -1;
            for (int i = 0; i < 9; i++)
                if (Keyboard.current[Key.Digit1 + i].wasPressedThisFrame) return i;
            return -1;
        }

        /// <summary>The slot under a finger, 0 to 8, or -1. Fingers are thick, so a little above the slots and all below them counts too.</summary>
        public int SlotAt(Vector2 place)
        {
            if (!bar.activeInHierarchy) return -1;
            var corners = new Vector3[4]; // left bottom, left top, right top, right bottom
            for (int i = 0; i < Count; i++)
            {
                ((RectTransform)slots[i].transform).GetWorldCorners(corners);
                float height = corners[1].y - corners[0].y;
                if (place.x >= corners[0].x && place.x <= corners[2].x && place.y <= corners[1].y + height * 0.4f) return i;
            }
            return -1;
        }

        void Choose(int index, bool byNumber)
        {
            chosen = index;
            for (int i = 0; i < Count; i++) slots[i].SetMark(i == index);
            var item = slots[index].Item;
            if (item == null) return;
            hud.ShowMessage(names.Colored(item));
            if (IsWorn(item)) return;
            if (gear.SlotOf(item) != null) gear.PutOn(item);
            else if (item is FoodItem snack && byNumber) food.Eat(snack);
        }

        /// <summary>Puts an item in a slot and in your backpack. What was there before is gone.</summary>
        public void Put(int index, Item item)
        {
            var old = slots[index].Item;
            slots[index].Show(null, icons);
            if (old != null) ThrowAway(old);
            if (item == null) return;
            player.Backpack.TryAdd(item);
            slots[index].Show(item, icons);
            if (index == chosen || gear.SlotOf(item) is { } place && gear.Worn(place) == null) Choose(index, false);
        }

        /// <summary>Everything you carry and wear is gone.</summary>
        public void Clear()
        {
            for (int i = 0; i < Count; i++) Put(i, null);
            foreach (string slot in PlayerGear.Slots) gear.TakeOff(slot);
            player.Backpack.Remove(player.Backpack.Items.ToList());
        }

        /// <summary>The first empty slot, or the chosen one if all are full.</summary>
        public int FreeSlot()
        {
            int free = System.Array.FindIndex(slots, s => s.Item == null);
            return free < 0 ? chosen : free;
        }

        void ThrowAway(Item item)
        {
            if (IsWorn(item)) gear.TakeOff(gear.SlotOf(item));
            player.Backpack.Remove(item);
        }

        bool IsWorn(Item item) => gear.SlotOf(item) is { } place && gear.Worn(place) == item;

        // Items you dropped, ate or fused are no longer in the bar. LateUpdate, because while you
        // change clothes an item is for a moment neither in the backpack nor on you.
        void LateUpdate()
        {
            if (!isDirty) return;
            isDirty = false;
            foreach (var slot in slots)
                if (slot.Item != null && !IsWorn(slot.Item) && !player.Backpack.Items.Contains(slot.Item)) slot.Show(null, icons);
        }
    }
}
