using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall
{
    /// <summary>Puts random parts on the shelves and knows which one you are looking at.</summary>
    public class PartSpawner : MonoBehaviour
    {
        [Header("Scene")]
        [SerializeField] GameData data;
        [SerializeField, Tooltip("Its children are the places where a part can lie")] Transform lootSpots;
        [SerializeField] Material glowMaterial;

        [Header("Settings")]
        [SerializeField, Min(0), Tooltip("Only for places without a kind of shop")] int partCount = 40;
        [SerializeField, Tooltip("Parts farther away than this don't turn around")] float animateDistance = 25;
        [SerializeField, Tooltip("The same seed always gives the same parts. 0 = different every time")] int seed;

        // The same limits as in the browser game, so the store can't fill up with things nobody wants.
        public const int MaxDropped = 120;
        public const float DroppedSeconds = 180;

        readonly List<PartItem> items = new();
        readonly List<(PartItem item, float until)> dropped = new(); // the oldest is always the first
        readonly List<Material> glowMaterials = new();
        readonly Dictionary<PartItem, Transform> places = new(); // where the parts of the shops lie
        readonly List<(Transform place, float time)> empty = new(); // and when something new comes
        System.Random random;
        Mesh glowMesh;
        Transform viewer;

        public IReadOnlyList<PartItem> Items => items;
        public PartItem Target { get; set; }

        void Start()
        {
            CreateGlow(data.Catalog);
            viewer = Camera.main.transform;

            random = seed == 0 ? new System.Random() : new System.Random(seed);
            var free = new List<Transform>();
            foreach (Transform spot in lootSpots)
            {
                if (!data.Loot.Knows(spot.name)) free.Add(spot);
                else if (random.NextDouble() < data.Loot.FillRatio) Fill(spot);
            }

            for (int i = 0; i < partCount && free.Count > 0; i++)
            {
                int index = random.Next(free.Count);
                Spawn(data.Catalog.Roll(random), free[index].position);
                free.RemoveAt(index);
            }
        }

        /// <summary>More places for parts, for example in another scene.</summary>
        public void AddPlaces(Transform more)
        {
            foreach (Transform spot in more)
                if (random.NextDouble() < data.Loot.FillRatio) Fill(spot);
        }

        /// <summary>These places go away, and what still lies there too.</summary>
        public void ForgetPlaces(Transform gone)
        {
            foreach (var item in places.Where(p => p.Value.IsChildOf(gone)).Select(p => p.Key).ToList()) Remove(item);
            empty.RemoveAll(e => e.place.IsChildOf(gone));
        }

        // The name of a place says which kind of shop it belongs to.
        void Fill(Transform place) => places[Spawn(data.Loot.Roll(place.name, random), place.position)] = place;

        // Somebody took something. After a minute, something new lies there, but not in front of your nose.
        void Refill()
        {
            for (int i = empty.Count - 1; i >= 0; i--)
            {
                var (place, time) = empty[i];
                if (Time.time < time) continue;
                bool seen = (place.position - viewer.position).sqrMagnitude < 8 * 8;
                if (seen) empty[i] = (place, Time.time + 5);
                else { empty.RemoveAt(i); Fill(place); }
            }
        }

        /// <summary>Puts one thing into the world, ready to be picked up.</summary>
        public PartItem Spawn(Item thing, Vector3 position)
        {
            var rarity = data.Catalog.Rarity(thing.Tier);
            var root = new GameObject { layer = lootSpots.gameObject.layer };
            root.transform.SetParent(transform);
            root.transform.position = position;
            var model = AddMesh("Model", root.transform, data.Models.GetMesh(thing), data.Models.MaterialOf(thing));
            AddMesh("Glow", root.transform, glowMesh, glowMaterials[rarity.tier - 1]);

            var item = root.AddComponent<PartItem>();
            item.Setup(thing, rarity, model, items.Count * 2.399f); // a different phase, so they don't move in sync
            items.Add(item);
            return item;
        }

        /// <summary>Like Spawn, but it disappears after three minutes.</summary>
        public PartItem Drop(Item thing, Vector3 position)
        {
            if (dropped.Count >= MaxDropped) Remove(dropped[0].item);
            var item = Spawn(thing, position);
            dropped.Add((item, Time.time + DroppedSeconds));
            return item;
        }

        static Transform AddMesh(string name, Transform parent, Mesh mesh, Material material)
        {
            var child = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = parent.gameObject.layer };
            child.transform.SetParent(parent, false);
            child.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = child.GetComponent<MeshRenderer>();
            // sharedMaterial, not material: ".material" would make a slow private copy for every part.
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return child.transform;
        }

        // A flat disc in the color of the rarity, one material per rarity.
        void CreateGlow(PartCatalog catalog)
        {
            var sketch = new MeshSketch();
            sketch.Place(Vector3.up * 0.006f, Quaternion.identity, Vector3.one, Color.white, Surface.Plastic);
            sketch.Cylinder(0.15f, 0.17f, 0.012f, 20);
            glowMesh = sketch.Build("Glow");
            foreach (var rarity in catalog.Rarities)
                glowMaterials.Add(new Material(glowMaterial)
                {
                    name = "Glow " + rarity.name,
                    color = PartCatalog.ParseColor(rarity.color)
                });
        }

        void Update()
        {
            float time = Time.time, deltaTime = Time.deltaTime;
            while (dropped.Count > 0 && time >= dropped[0].until) Remove(dropped[0].item);
            if (hidden == null) Refill();
            Vector3 here = viewer.position;
            float near = animateDistance * animateDistance;
            foreach (var item in items)
                if ((item.Center - here).sqrMagnitude < near) item.Animate(time, deltaTime, item == Target);
        }

        /// <summary>
        /// The part near the middle of the screen that you can reach, or null.
        /// Same rules as findTarget() and canReachItem() in the browser game.
        /// </summary>
        public PartItem FindTarget(Vector3 eye, Vector3 direction, float range)
        {
            PartItem best = null;
            float bestScore = float.PositiveInfinity;
            foreach (var item in items)
            {
                if (hidden != null && !item.gameObject.activeSelf) continue;
                Vector3 toItem = item.Center - eye;
                if (toItem.sqrMagnitude > range * range) continue;
                float along = Vector3.Dot(toItem, direction);
                if (along <= 0) continue; // behind you
                float beside = (toItem - direction * along).magnitude;
                if (beside > 0.22f + along * 0.04f) continue; // aiming roughly at it is enough
                float score = along + beside * 4;
                if (score >= bestScore || IsBlocked(eye, toItem)) continue;
                best = item;
                bestScore = score;
            }
            return best;
        }

        List<PartItem> hidden;

        /// <summary>You are in another world: the parts of the mall disappear, but you can still drop yours.</summary>
        public void Hide()
        {
            Target = null;
            hidden = new(items);
            foreach (var item in hidden) item.gameObject.SetActive(false);
        }

        /// <summary>You are back. What you dropped over there now lies here.</summary>
        public void Show(Vector3 place)
        {
            if (hidden == null) return;
            Gather(place);
            foreach (var item in hidden) if (item != null) item.gameObject.SetActive(true);
            hidden = null;
        }

        /// <summary>The world around you changes. What you left lying around comes along to this place.</summary>
        public void Gather(Vector3 place)
        {
            if (hidden == null) return;
            Target = null;
            var before = new HashSet<PartItem>(hidden);
            int number = 0;
            foreach (var item in items)
                if (!before.Contains(item)) item.transform.position = place + Quaternion.Euler(0, number++ * 137.5f, 0) * Vector3.forward * (0.3f + 0.08f * number);
        }

        // Is there a wall or a shelf in between? Parts have no colliders, so they never block.
        static bool IsBlocked(Vector3 eye, Vector3 toItem)
        {
            float distance = toItem.magnitude;
            return distance > 0.12f && Physics.Raycast(eye, toItem / distance, distance - 0.12f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        public void Remove(PartItem item)
        {
            if (!items.Remove(item)) return;
            dropped.RemoveAll(d => d.item == item);
            if (Target == item) Target = null;
            if (places.Remove(item, out var place)) empty.Add((place, Time.time + data.Loot.SecondsUntilNew(item.Item)));
            Destroy(item.gameObject);
        }

        void OnDestroy()
        {
            Destroy(glowMesh);
            foreach (var material in glowMaterials) Destroy(material);
        }
    }
}
