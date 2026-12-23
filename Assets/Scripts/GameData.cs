using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Loads all data files once when the game starts. Other scripts ask this object for them.
    /// The low order number makes its Awake() run before all others.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameData : MonoBehaviour
    {
        [Header("The same files as in the browser game")]
        [SerializeField] TextAsset parts;
        [SerializeField] TextAsset rarity;
        [SerializeField] TextAsset fusionTables;
        [SerializeField] TextAsset affixes;
        [SerializeField] TextAsset jackpots;
        [SerializeField] TextAsset brands;
        [SerializeField] TextAsset combat;
        [SerializeField] TextAsset robots;
        [SerializeField] TextAsset lootTables;
        [SerializeField] TextAsset consumables;
        [Header("Made for Unity")]
        [SerializeField] TextAsset shapes;
        [SerializeField] Material partMaterial;

        public PartCatalog Catalog { get; private set; }
        public FusionData FusionData { get; private set; }
        public Fusion Fusion { get; private set; }
        public CombatData Combat { get; private set; }
        public LootTables Loot { get; private set; }
        public PartModels Models { get; private set; }

        void Awake()
        {
            Catalog = new PartCatalog(parts.text, rarity.text);
            FusionData = new FusionData(fusionTables.text, affixes.text, jackpots.text, brands.text);
            Fusion = new Fusion(FusionData, Catalog);
            Combat = new CombatData(combat.text, robots.text);
            Loot = new LootTables(lootTables.text, consumables.text, Catalog);
            Models = new PartModels(shapes.text, partMaterial);
        }

        void OnDestroy() => Models?.Dispose();
    }
}
