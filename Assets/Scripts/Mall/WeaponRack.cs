using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Real weapons on the wall of a shop. Hold E and you take the highest one, but the robots hear it.
    /// When you are far away, somebody hangs up new ones after a while.
    /// </summary>
    public class WeaponRack : HoldTarget
    {
        const float RefillSeconds = 600, NotWhileCloserThan = 15;
        const int Tier = 2;

        [SerializeField] GameData data;
        [SerializeField] PartSpawner parts;
        [SerializeField] Transform player;
        [SerializeField, Tooltip("What hangs there, from top to bottom")] GameObject[] shown = { };
        [SerializeField, Tooltip("The id of each one in fusionTables.json")] string[] ids = { };

        float refillAt;

        // The first one that still hangs there, or -1.
        int Next => System.Array.FindIndex(shown, s => s.activeSelf);
        FusedDef Def(int number) => data.FusionData.Tables.bases.First(b => b.id == ids[number]);

        public override bool IsOpen => Next < 0;
        public override string Prompt(Backpack _) => Next < 0 ? "" : Keys.Tell($"Hold <b>E</b> to take: {Def(Next).name}  <color=#ff8c42>(loud!)</color>");

        public override void Open(Backpack _)
        {
            int number = Next;
            if (number < 0) return;
            shown[number].SetActive(false);
            var weapon = data.Fusion.Make(Def(number), Tier, new SeededRandom((uint)Random.Range(1, int.MaxValue)));
            Vector3 floor = transform.position + transform.forward * 0.6f;
            floor.y = player.position.y + 0.02f;
            parts.Drop(weapon, floor);
            refillAt = Time.time + RefillSeconds;
            enabled = true;
        }

        void Start() => enabled = false;

        void Update()
        {
            if (Time.time < refillAt || Vector3.Distance(player.position, transform.position) < NotWhileCloserThan) return;
            foreach (var weapon in shown) weapon.SetActive(true);
            enabled = false;
        }
    }
}
