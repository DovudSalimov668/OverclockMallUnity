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
        [SerializeField] PartSpawner spawner;
        [SerializeField] PlayerPickup player;
        [SerializeField, Tooltip("Shows the finished item above the table")] MeshFilter display;
        [SerializeField] Light glow;

        BoxCollider table;
        List<Item> parts;
        float startTime, seconds;

        /// <summary>The new item, and whether it was too heavy and now lies on the table.</summary>
        public event Action<FusedItem, bool> Finished;
        public event Action<string> Cancelled;

        public bool IsFusing => parts != null;
        public float Progress => IsFusing ? Mathf.Clamp01((Time.time - startTime) / seconds) : 0;
        public bool InReach => Distance() <= UseRange;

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
            var backpack = player.Backpack;
            backpack.Remove(parts);
            parts = null;

            bool tooHeavy = !backpack.TryAdd(item);
            if (tooHeavy) spawner.Spawn(item, new Vector3(transform.position.x, table.bounds.max.y, transform.position.z));

            display.sharedMesh = data.Models.GetMesh(item);
            var renderer = display.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = data.Models.Material;
            renderer.enabled = !tooHeavy;
            glow.color = PartCatalog.ParseColor(data.Catalog.Rarity(item.Tier).color);
            glow.intensity = 3;
            Finished?.Invoke(item, tooHeavy);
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
