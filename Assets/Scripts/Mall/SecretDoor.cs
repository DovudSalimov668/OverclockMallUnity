using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>The door of the server room in the basement. It wants a keycard, and only the Janitor has one.</summary>
    public class SecretDoor : HoldTarget
    {
        const string Card = "server_keycard";
        const float SlideSpeed = 1.2f, Height = 2.45f;

        [SerializeField] GameData data;
        [SerializeField] PartSpawner parts;
        [SerializeField] RobotSpawner robots;
        [SerializeField] Hud hud;
        [SerializeField] Transform door;
        [SerializeField] MeshRenderer lamp;
        [SerializeField] Material green;

        bool isOpen;

        public override bool IsOpen => isOpen;
        public override bool CanOpen(Backpack backpack) => backpack.Items.Any(i => i.Id == Card);
        public override string Prompt(Backpack backpack) => CanOpen(backpack)
            ? Keys.Tell("Hold <b>E</b> to use the keycard")
            : "<color=#ff6b6b>Locked.</color> A small light blinks red: it wants a keycard.";

        void Start() => robots.Broken += DropCard;

        // Only as long as the door is locked.
        void DropCard(Robot robot)
        {
            if (robot is not Janitor || isOpen) return;
            var part = data.Catalog.Parts.First(p => p.id == Card);
            parts.Drop(data.Catalog.Roll(part, new System.Random()), Ground.Below(robot.transform.position + robot.transform.forward * 1.2f));
            hud.ShowMessage("The Janitor dropped a keycard. What does it open?");
        }

        public override void Open(Backpack backpack)
        {
            backpack.Remove(backpack.Items.First(i => i.Id == Card));
            isOpen = true;
            lamp.sharedMaterial = green;
            hud.ShowMessage("You opened the secret server room!");
        }

        void Update()
        {
            if (isOpen && door.localPosition.y < Height) door.localPosition += Vector3.up * (SlideSpeed * Time.deltaTime);
        }
    }
}
