using UnityEngine;
using UnityEngine.InputSystem;

namespace OverclockMall
{
    /// <summary>Picks up the part you look at when you press E.</summary>
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerPickup : MonoBehaviour
    {
        [SerializeField] PartSpawner spawner;
        [SerializeField] Hud hud;
        [SerializeField] float range = 3f; // PICKUP_RANGE in the browser game

        readonly Backpack backpack = new();
        InputAction interact;
        Transform eyes;

        public Backpack Backpack => backpack;

        void Awake()
        {
            interact = InputSystem.actions.FindAction("Player/Interact", true);
            eyes = GetComponent<PlayerMovement>().Eyes;
        }

        void Start()
        {
            backpack.Changed += () => hud.ShowBackpack(backpack);
            hud.ShowBackpack(backpack);
        }

        // LateUpdate runs after every Update, so the camera has already moved.
        void LateUpdate()
        {
            var target = spawner.FindTarget(eyes.position, eyes.forward, range);
            if (target != spawner.Target)
            {
                spawner.Target = target;
                hud.ShowTarget(target);
            }
            if (target != null && interact.WasPressedThisFrame()) PickUp(target);
        }

        void PickUp(PartItem item)
        {
            if (!backpack.TryAdd(item.Item))
            {
                hud.ShowMessage($"{item.Item.Name} is too heavy: {Backpack.MaxKg:0} kg is the limit");
                return;
            }
            hud.ShowMessage($"+ {item.Rarity.name} {item.Item.Name}");
            hud.ShowTarget(null);
            spawner.Remove(item);
        }
    }
}
