using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>What you wear and hold: one thing per place. It doesn't count as backpack weight.</summary>
    [NoAutoStaticsCleanup] // the list below never changes
    [RequireComponent(typeof(PlayerPickup), typeof(PlayerWeapon), typeof(PlayerMovement))]
    public class PlayerGear : MonoBehaviour
    {
        /// <summary>The places, in the order of the window.</summary>
        public static IReadOnlyList<string> Slots { get; } = new[] { "weapon", "head", "chest", "legs", "back", "gadget" };

        [SerializeField] GameData data;
        [SerializeField] Hud hud;

        readonly Dictionary<string, FusedItem> worn = new();
        PlayerPickup player;
        PlayerWeapon weapon;
        PlayerMovement movement;
        Health health;
        PlayerEffects special;

        public event Action Changed;

        void Awake()
        {
            player = GetComponent<PlayerPickup>();
            weapon = GetComponent<PlayerWeapon>();
            movement = GetComponent<PlayerMovement>();
            health = GetComponent<Health>();
            special = GetComponent<PlayerEffects>();
            // Not in the test program: it would write over your real backpack.
            if (gameObject.scene.name == "Mall" && (Application.isEditor || !Debug.isDebugBuild)) gameObject.AddComponent<BackpackSave>().Begin(data);
        }

        public FusedItem Worn(string slot) => worn.TryGetValue(slot, out var item) ? item : null;

        /// <summary>Where an item goes, or null if you can't wear or hold it.</summary>
        public string SlotOf(Item item)
        {
            if (item is not FusedItem fused) return null;
            if (data.Combat.IsWeapon(fused)) return "weapon";
            return fused.Category switch
            {
                "armor" => fused.Def.slot,
                "back" => "back",
                "gadget" => "gadget",
                _ => null
            };
        }

        /// <summary>Out of the backpack and on. What was there before goes back into the backpack.</summary>
        public bool PutOn(Item item)
        {
            string slot = SlotOf(item);
            if (slot == null || !player.Backpack.Remove(item)) return false;
            var old = Worn(slot);
            Wear(slot, (FusedItem)item);
            if (old == null || player.Backpack.TryAdd(old)) return true;
            Wear(slot, old);
            player.GiveOrDrop(item);
            hud.ShowMessage($"{old.Name} doesn't fit into your backpack");
            return false;
        }

        public bool TakeOff(string slot)
        {
            var item = Worn(slot);
            if (item == null) return false;
            Wear(slot, null);
            if (player.Backpack.TryAdd(item)) return true;
            Wear(slot, item);
            hud.ShowMessage($"{item.Name} doesn't fit into your backpack");
            return false;
        }

        /// <summary>For loading: puts it on without taking it out of the backpack.</summary>
        public void Restore(string slot, FusedItem item) => Wear(slot, item);

        void Wear(string slot, FusedItem item)
        {
            worn[slot] = item;
            if (slot == "weapon") weapon.Hold(item);
            AddUp();
            Changed?.Invoke();
        }

        /// <summary>The sum of everything you wear, like gearTotals() in the browser game.</summary>
        public void AddUp()
        {
            var clothes = worn.Where(w => w.Value != null && w.Key != "weapon" && w.Key != "gadget").Select(w => w.Value).ToList();
            float Sum(string stat) => (float)clothes.Sum(c => c.Stats.TryGetValue(stat, out double value) ? value : 0);

            health.Armor = Mathf.Max(0, clothes.Sum(c => c.Stats.TryGetValue("armor", out double value) ? (float)value * (special != null ? special.Wear(c) : 1) : 0));
            weapon.HeatResist = Mathf.Clamp(Sum("heatResist"), 0, (float)data.Combat.Rules.heatResistCap) / 100;
            weapon.ExtraEnergy = Mathf.Max(0, Sum("capacity"));
            movement.GearFactor = Mathf.Max(0.3f, 1 + Sum("speed") / 100);
            player.Backpack.ExtraKg = Mathf.Max(0, Sum("carry"));

            movement.Lift = Sum("thrust");
            movement.LiftEnergy = Sum("energy"); // a hover pack needs some, wings don't
        }
    }
}
