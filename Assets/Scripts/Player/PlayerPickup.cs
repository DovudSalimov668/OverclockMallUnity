using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random; // System has a Random too

namespace OverclockMall
{
    /// <summary>Picks up the part you look at when you press E, and puts things back on the floor.</summary>
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerPickup : MonoBehaviour
    {
        [SerializeField] PartSpawner spawner;
        [SerializeField] Hud hud;
        [SerializeField] float range = 3f; // PICKUP_RANGE in the browser game

        readonly Backpack backpack = new();
        InputAction interact;
        PlayerMovement movement;
        PartItem shown; // what the text on the screen is about

        public Backpack Backpack => backpack;
        /// <summary>True while you are knocked out.</summary>
        public bool IsFrozen { get; set; }

        // For everything that wants to know, like the sounds.
        public event Action<Item> PickedUp, Dropped, TooHeavy;

        void Awake()
        {
            interact = InputSystem.actions.FindAction("Player/Interact", true);
            movement = GetComponent<PlayerMovement>();
        }

        void Start()
        {
            backpack.Changed += () => hud.ShowBackpack(backpack);
            hud.ShowBackpack(backpack);
        }

        // LateUpdate runs after every Update, so the camera has already moved.
        void LateUpdate()
        {
            if (Time.timeScale == 0 || IsFrozen) return; // the pause menu is open
            var target = spawner.FindTarget(movement.Aim.position, movement.Aim.forward, range);
            spawner.Target = target;
            // Not "target != shown": Unity says a destroyed object is equal to null, and then the
            // text would stay when the part you look at disappears.
            if (!ReferenceEquals(target, shown))
            {
                shown = target;
                hud.ShowTarget(target);
            }
            if (target != null && interact.WasPressedThisFrame()) PickUp(target);
        }

        void PickUp(PartItem item)
        {
            if (!backpack.TryAdd(item.Item))
            {
                hud.ShowMessage($"{item.Item.Name} is too heavy: {backpack.MaxKg:0} kg is the limit");
                TooHeavy?.Invoke(item.Item);
                return;
            }
            hud.ShowMessage($"+ {item.Rarity.name} {item.Item.Name}");
            var thing = item.Item;
            spawner.Remove(item);
            PickedUp?.Invoke(thing);
        }

        public void Drop(Item item)
        {
            if (!backpack.Remove(item)) return;
            spawner.Drop(item, DropPosition());
            hud.ShowMessage($"Dropped {item.Name}");
            Dropped?.Invoke(item);
        }

        /// <summary>Puts it in your backpack. Returns false if it was too heavy and now lies on the floor.</summary>
        public bool GiveOrDrop(Item item)
        {
            if (backpack.TryAdd(item)) return true;
            spawner.Drop(item, DropPosition());
            return false;
        }

        // Just in front of your feet, but never inside a wall or a shelf.
        Vector3 DropPosition()
        {
            Vector3 feet = transform.position;
            // A little random, so that several things don't lie exactly in each other. This comes
            // before the check, or it could push something into the corner of a shelf.
            Vector3 way = transform.forward * 0.8f + new Vector3(Random.value - 0.5f, 0, Random.value - 0.5f) * 0.24f;
            float distance = way.magnitude;
            Vector3 direction = way / distance;
            // A ball as wide as an item flies there. A ray has no width: it would let things lie half in a shelf.
            if (Physics.SphereCast(feet + Vector3.up * 0.3f, 0.15f, direction, out var wall, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                distance = wall.distance;
            Vector3 spot = feet + direction * distance;
            // You may be in the air, but the thing belongs on the floor.
            if (Physics.Raycast(spot + Vector3.up * 0.2f, Vector3.down, out var floor, 40, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                spot.y = floor.point.y;
            return spot;
        }
    }
}
