using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// The Fusion Workbench. It takes a few seconds, stops if you walk away (your parts are
    /// safe then), and only rolls the dice at the very end.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class Workbench : MonoBehaviour
    {
        // The same distances as in the browser game's workbench.ts, from the edge of the table.
        public const float UseRange = 1.8f;
        const float LeaveRange = 3.5f;

        [SerializeField] GameData data;
        [SerializeField] PlayerPickup player;
        [SerializeField, Tooltip("Shows the finished item above the table")] MeshFilter display;
        [SerializeField] Light glow;

        BoxCollider table;
        List<Item> parts;
        float startTime, seconds;

        public event Action Started;
        /// <summary>The new item, and whether it was too heavy and now lies on the floor.</summary>
        public event Action<FusedItem, bool> Finished;
        public event Action<string> Cancelled;
        /// <summary>The item, the parts you got back, and how many of them were too heavy and lie on the floor.</summary>
        public event Action<FusedItem, IReadOnlyList<PartInstance>, int> TakenApart;

        /// <summary>The item with its new properties, and whether it became too heavy and lies on the floor.</summary>
        public event Action<FusedItem, bool> Rerolled;

        /// <summary>The first missions need a weapon, so luck must not give you a helmet then.</summary>
        public bool PromisesWeapon { get; set; }

        public bool IsFusing => parts != null;
        public float Progress => IsFusing ? Mathf.Clamp01((Time.time - startTime) / seconds) : 0;
        /// <summary>True while this part is on the workbench: you can't drop it then.</summary>
        public bool IsUsing(Item item) => IsFusing && parts.Contains(item);
        public bool InReach => isActiveAndEnabled && Distance() <= UseRange;

        void Awake()
        {
            table = GetComponent<BoxCollider>();
            display.GetComponent<MeshRenderer>().enabled = false;
            glow.intensity = 0;
        }

        // Measured on the floor plan: how high the table is doesn't matter.
        float Distance()
        {
            Vector3 position = player.transform.position;
            Vector3 offset = position - table.bounds.ClosestPoint(position);
            if (Mathf.Abs(offset.y) > 2) return float.MaxValue; // that one is on another floor
            offset.y = 0;
            return offset.magnitude;
        }

        public bool StartFusion(IReadOnlyList<Item> chosen)
        {
            if (IsFusing || !InReach || !data.Fusion.IsValid(chosen)) return false;
            parts = chosen.ToList();
            startTime = Time.time;
            seconds = (float)data.Fusion.Seconds(parts);
            display.GetComponent<MeshRenderer>().enabled = false;
            glow.color = Color.white;
            Started?.Invoke();
            return true;
        }

        /// <summary>Turns a fused item back into 1 or 2 of its parts.</summary>
        public bool TakeApart(FusedItem item)
        {
            if (IsFusing || !InReach || !player.Backpack.Remove(item)) return false;
            var back = data.Fusion.TakeApart(item, new SeededRandom(UnpredictableSeed()));
            int onFloor = back.Count(part => !player.GiveOrDrop(part));
            display.GetComponent<MeshRenderer>().enabled = false;
            glow.intensity = 0;
            TakenApart?.Invoke(item, back, onFloor);
            return true;
        }

        /// <summary>Gives an item new special properties. The part is used up.</summary>
        public bool Reroll(FusedItem item, PartInstance price)
        {
            if (IsFusing || !InReach || !Fusion.CanReroll(item, price)) return false;
            var backpack = player.Backpack;
            if (!backpack.Items.Contains(item) || !backpack.Items.Contains(price)) return false;
            backpack.Remove(new Item[] { item, price });

            var changed = data.Fusion.Reroll(item, price, new SeededRandom(UnpredictableSeed()));
            bool tooHeavy = !player.GiveOrDrop(changed);
            Display(changed);
            Rerolled?.Invoke(changed, tooHeavy);
            return true;
        }

        void Update()
        {
            // Turn the finished item slowly, so you can see it from all sides.
            display.transform.Rotate(0, 50 * Time.deltaTime, 0);
            if (!IsFusing) return;

            glow.intensity = Progress * 6 * (0.75f + 0.25f * Mathf.Sin(Time.time * 25)); // flickers faster than you can count
            if (Distance() > LeaveRange) Cancel("You walked away from the workbench. Your parts are safe.");
            else if (Progress >= 1) Finish();
        }

        void Cancel(string reason)
        {
            parts = null;
            glow.intensity = 0;
            Cancelled?.Invoke(reason);
        }

        void Finish()
        {
            var item = data.Fusion.Fuse(parts, new SeededRandom(UnpredictableSeed()));
            for (int i = 0; PromisesWeapon && !data.Combat.IsWeapon(item) && i < 200; i++) item = data.Fusion.Fuse(parts, new SeededRandom(UnpredictableSeed()));
            player.Backpack.Remove(parts);
            parts = null;

            bool tooHeavy = !player.GiveOrDrop(item);
            Display(item);
            Finished?.Invoke(item, tooHeavy);
        }

        // Floats above the table, in a light with the color of its rarity.
        void Display(FusedItem item)
        {
            display.sharedMesh = data.Models.GetMesh(item);
            var renderer = display.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = data.Models.MaterialOf(item);
            renderer.enabled = true;
            glow.color = PartCatalog.ParseColor(data.Catalog.Rarity(item.Tier).color);
            glow.intensity = 3;
        }

        /// <summary>Takes the finished item away from the table.</summary>
        public void ClearDisplay()
        {
            display.GetComponent<MeshRenderer>().enabled = false;
            glow.intensity = 0;
        }

        static uint UnpredictableSeed()
        {
            var bytes = new byte[4];
            using var generator = RandomNumberGenerator.Create();
            generator.GetBytes(bytes);
            return BitConverter.ToUInt32(bytes, 0);
        }
    }
}
