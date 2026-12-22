using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall
{
    /// <summary>Puts random parts on the shelves and knows which one you are looking at.</summary>
    public class PartSpawner : MonoBehaviour
    {
        [Header("Data (the same files as in the browser game)")]
        [SerializeField] TextAsset partsJson;
        [SerializeField] TextAsset rarityJson;
        [SerializeField] TextAsset shapesJson;

        [Header("Scene")]
        [SerializeField, Tooltip("Its children are the places where a part can lie")] Transform lootSpots;
        [SerializeField] Material partMaterial;
        [SerializeField] Material glowMaterial;

        [Header("Settings")]
        [SerializeField, Min(0)] int partCount = 40;
        [SerializeField, Tooltip("The same seed always gives the same parts. 0 = different every time")] int seed;

        readonly List<PartItem> items = new();
        readonly List<Material> glowMaterials = new();
        PartModels models;
        Mesh glowMesh;

        public IReadOnlyList<PartItem> Items => items;
        public PartItem Target { get; set; }

        void Start()
        {
            var catalog = new PartCatalog(partsJson.text, rarityJson.text);
            models = new PartModels(shapesJson.text, partMaterial);
            CreateGlow(catalog);

            var random = seed == 0 ? new System.Random() : new System.Random(seed);
            var free = new List<Transform>();
            foreach (Transform spot in lootSpots) free.Add(spot);

            for (int i = 0; i < partCount && free.Count > 0; i++)
            {
                int index = random.Next(free.Count);
                var (part, rarity) = catalog.Roll(random);
                Spawn(part, rarity, free[index].position);
                free.RemoveAt(index);
            }
        }

        void Spawn(PartDef part, RarityTier rarity, Vector3 position)
        {
            var root = new GameObject();
            root.transform.SetParent(transform);
            root.transform.position = position;
            var model = AddMesh("Model", root.transform, models.GetMesh(part), models.Material);
            AddMesh("Glow", root.transform, glowMesh, glowMaterials[rarity.tier - 1]);

            var item = root.AddComponent<PartItem>();
            item.Setup(part, rarity, model, items.Count * 2.399f); // a different phase, so they don't move in sync
            items.Add(item);
        }

        static Transform AddMesh(string name, Transform parent, Mesh mesh, Material material)
        {
            var child = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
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
            sketch.Place(Vector3.up * 0.006f, Quaternion.identity, Vector3.one, Vector2.zero);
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
            foreach (var item in items) item.Animate(time, deltaTime, item == Target);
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
            if (Target == item) Target = null;
            Destroy(item.gameObject);
        }

        void OnDestroy()
        {
            models?.Dispose();
            Destroy(glowMesh);
            foreach (var material in glowMaterials) Destroy(material);
        }
    }
}
