using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OverclockMall
{
    /// <summary>
    /// The gadget you carry, used with G: grenades, helpers, a teleporter and more. Every one has
    /// a cooldown. What each one does is in PlayerGadget.Effects.cs.
    /// </summary>
    [RequireComponent(typeof(PlayerGear), typeof(PlayerHealth), typeof(PlayerMovement))]
    public partial class PlayerGadget : MonoBehaviour
    {
        [SerializeField] GameData data;
        [SerializeField] Hud hud;
        [SerializeField] ShotEffects effects;
        [SerializeField] RobotSpawner robots;
        [SerializeField] InputAction useKey = new("Use gadget", InputActionType.Button, "<Keyboard>/g");

        PlayerGear gear;
        PlayerHealth health;
        PlayerMovement movement;
        PlayerWeapon weapon;
        // Every gadget remembers its own cooldown, so changing them back and forth doesn't help.
        readonly Dictionary<string, float> readyAt = new();
        float cooldown = 1;

        public FusedItem Item => gear.Worn("gadget");
        /// <summary>0 means ready, 1 means just used.</summary>
        public float Waiting => !IsAlwaysReady && Item != null && readyAt.TryGetValue(Item.Serial, out float at) ? Mathf.Clamp01((at - Time.time) / cooldown) : 0;

        /// <summary>0.6 waits 40% less. Green tea does that for a while.</summary>
        public float WaitFactor { get; set; } = 1;
        /// <summary>For creative mode: no waiting.</summary>
        public bool IsAlwaysReady { get; set; }

        public event Action<FusedItem> Used;
        public event Action<Vector3> Exploded;

        void Awake()
        {
            gear = GetComponent<PlayerGear>();
            health = GetComponent<PlayerHealth>();
            movement = GetComponent<PlayerMovement>();
            weapon = GetComponent<PlayerWeapon>();
        }

        void Start()
        {
            health.CameBack += () => rewound = false;
            health.AddLastChance(SaveMe);
        }

        void OnEnable() => Keys.Follow(useKey).Enable();
        void OnDisable() => useKey.Disable();

        void Update()
        {
            if (Time.deltaTime == 0) return; // the pause menu is open
            Remember();
            if (Time.time > boostUntil) movement.BoostFactor = weapon.RateFactor = 1;
            if (useKey.WasPressedThisFrame() && !health.IsDead && !movement.MouseIsFree) Use();
        }

        public bool Use()
        {
            var item = Item;
            if (item == null)
            {
                hud.ShowMessage("You have no gadget. Make one at the workbench and equip it with Tab.");
                return false;
            }
            if (Waiting > 0)
            {
                hud.ShowMessage($"{item.Name} is ready in {Mathf.CeilToInt(readyAt[item.Serial] - Time.time)} s");
                return false;
            }
            if (!Activate(item)) return false;
            StartCooldown(item);
            return true;
        }

        void StartCooldown(FusedItem item)
        {
            cooldown = Mathf.Max(0.5f, Stat("cooldown", 10) * WaitFactor);
            readyAt[item.Serial] = Time.time + cooldown;
            Used?.Invoke(item);
        }

        float Stat(string id, float missing) => Item != null && Item.Stats.TryGetValue(id, out double value) ? (float)value : missing;
    }
}
