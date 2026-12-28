using UnityEngine;

namespace OverclockMall
{
    /// <summary>A taped box with two or three good things inside. After a while somebody fills it again.</summary>
    public class SealedBox : HoldTarget
    {
        const float RefillSeconds = 150, NotWhileCloserThan = 8, LidSpeed = 260, OpenAngle = 125, BetterChance = 0.5f;

        [SerializeField] GameData data;
        [SerializeField] PartSpawner parts;
        [SerializeField] Transform player;
        [SerializeField, Tooltip("What is in it depends on the shop")] string zone;
        [SerializeField, Tooltip("The two halves of the lid")] Transform left, right;

        System.Random random;
        bool isOpen;
        float refillAt, angle;

        public override bool IsOpen => isOpen;
        public override string Prompt(Backpack _) => Keys.Tell("Hold <b>E</b> to rip the box open  <color=#ff8c42>(loud!)</color>");

        void Awake() => random = new System.Random(GetHashCode());

        public override void Open(Backpack _)
        {
            isOpen = enabled = true;
            refillAt = Time.time + RefillSeconds;
            int count = random.Next(2, 4);
            for (int i = 0; i < count; i++)
            {
                var item = data.Loot.Roll(zone, random);
                if (random.NextDouble() < BetterChance) // a second try, and the better one counts
                {
                    var other = data.Loot.Roll(zone, random);
                    if (other.Tier > item.Tier) item = other;
                }
                parts.Drop(item, transform.position + new Vector3((i - (count - 1) / 2f) * 0.33f, 0.42f, 0));
            }
        }

        // Only runs while the lid moves or the box waits for new things. 41 boxes that do nothing cost nothing.
        void Update()
        {
            if (isOpen && Time.time > refillAt && Vector3.Distance(player.position, transform.position) > NotWhileCloserThan) isOpen = false;
            angle = Mathf.MoveTowards(angle, isOpen ? OpenAngle : 0, LidSpeed * Time.deltaTime);
            left.localRotation = Quaternion.Euler(0, 0, angle);
            right.localRotation = Quaternion.Euler(0, 0, -angle);
            if (!isOpen && angle == 0) enabled = false;
        }
    }
}
