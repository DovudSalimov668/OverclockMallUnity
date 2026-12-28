using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OverclockMall
{
    /// <summary>
    /// The weapon in your hand: when it may fire, how hot it is and how much energy you have.
    /// How the shots fly is in PlayerWeapon.Shots.cs.
    /// </summary>
    [RequireComponent(typeof(PlayerPickup), typeof(PlayerMovement))]
    public partial class PlayerWeapon : MonoBehaviour
    {
        const float NormalEnergy = 100, StartEnergy = 50, EnergyPerSecond = 1;

        [SerializeField] GameData data;
        [SerializeField] Hud hud;
        [SerializeField] ShotEffects effects;
        [SerializeField, Tooltip("Shows the weapon in front of the camera")] MeshFilter hand;
        [SerializeField] InputAction coolKey = new("Cool the weapon", InputActionType.Button, "<Keyboard>/r");

        PlayerPickup player;
        PlayerMovement movement;
        PlayerEffects special;
        InputAction attack;
        Vector3 handPosition;
        Quaternion handRotation;
        float nextShot, lastShot, blockedUntil, kick, charging, drawn = 1, lowered, vent;
        bool mouseWasCaptured;

        /// <summary>True while you are knocked out.</summary>
        public bool IsFrozen { get; set; }
        /// <summary>What you hold. Null means your bare hands.</summary>
        public FusedItem Item { get; private set; }
        /// <summary>From 0 to 100. At 100 the weapon stops for three seconds.</summary>
        public float Heat { get; private set; }
        public float Energy { get; private set; } = StartEnergy;
        public float MaxEnergy => NormalEnergy + ExtraEnergy;
        /// <summary>From a battery on your back.</summary>
        public float ExtraEnergy { get; set; }
        /// <summary>From armor: 0.3 means 30% less heat.</summary>
        public float HeatResist { get; set; }
        /// <summary>1.2 attacks 20% faster. The injector does that for a while.</summary>
        public float RateFactor { get; set; } = 1;
        /// <summary>1.15 hurts 15% more, and extra energy per second. Both from food.</summary>
        public float DamageFactor { get; set; } = 1;
        public float ExtraRecharge { get; set; }
        /// <summary>From items that charge in the light.</summary>
        public float SolarRecharge { get; set; }
        public bool IsBlocked => Time.time < blockedUntil;

        WeaponDef Weapon => data.Combat.Weapon(Item);
        /// <summary>True for hammers, blades and whips.</summary>
        public bool IsMelee => Item != null && Weapon.mode == "melee";
        /// <summary>The color of its shots and sparks.</summary>
        public string Color => Weapon.color;
        /// <summary>Hammers, axes and long swords.</summary>
        public bool NeedsBothHands => IsMelee && Item.Def.model.shape is "katana" or "estoc" or "saber" or "hammer" or "axe" or "mace" or "war_hammer" or "sledgehammer" or "wood_axe" or "bat";
        /// <summary>These always strike down from above.</summary>
        public bool IsHeavy => IsMelee && Item.Def.model.shape is "hammer" or "axe" or "mace" or "war_hammer" or "sledgehammer" or "wood_axe" or "war_mace";
        public float SecondsPerAttack => 1 / Mathf.Max(0.1f, Stat("rate", 1) * RateFactor);
        CombatRules Rules => data.Combat.Rules;

        public event Action Changed, Overheated, Empty, Cooled;
        public event Action<WeaponDef> Fired;
        /// <summary>True if that hit was the last one.</summary>
        public event Action<bool> HitTarget;
        /// <summary>Where it was loud, and how many meters away you can hear it.</summary>
        public event Action<Vector3, float> Noise;

        void Awake()
        {
            player = GetComponent<PlayerPickup>();
            movement = GetComponent<PlayerMovement>();
            special = GetComponent<PlayerEffects>();
            attack = InputSystem.actions.FindAction("Player/Attack", true);
            handPosition = hand.transform.localPosition;
            handRotation = hand.transform.localRotation;
            hand.sharedMesh = null;
        }

        void OnEnable() => Keys.Follow(coolKey).Enable();
        void OnDisable() => coolKey.Disable();

        /// <summary>Null means your bare hands.</summary>
        public void Hold(FusedItem item)
        {
            Item = item;
            hand.sharedMesh = item == null ? null : data.Models.GetMesh(item);
            hand.GetComponent<MeshRenderer>().sharedMaterial = item == null ? data.Models.Material : data.Models.MaterialOf(item);
            nextShot = Time.time + 0.3f; // drawing it takes a moment
            drawn = 0;
            Changed?.Invoke();
        }

        /// <summary>For a new start after you were knocked out.</summary>
        public void Recover()
        {
            Heat = 0;
            blockedUntil = 0;
            Energy = Mathf.Max(Energy, StartEnergy);
        }

        void Update()
        {
            if (Time.timeScale == 0 || IsFrozen) return; // the pause menu is open
            Energy = Mathf.Min(MaxEnergy, Energy + (EnergyPerSecond + ExtraRecharge + SolarRecharge) * Time.deltaTime);
            if (Time.time > lastShot + Rules.heatCoolDelaySeconds)
                Heat = Mathf.Max(0, Heat - (float)Rules.heatCoolPerSecond * Time.deltaTime);
            if (coolKey.WasPressedThisFrame() && Heat > 0 && !IsBlocked && !movement.MouseIsFree)
            {
                Block(Rules.ventSeconds);
                Cooled?.Invoke();
            }

            // The click that captures the mouse again must not fire. So it had to be captured before.
            bool captured = Cursor.lockState == CursorLockMode.Locked && !movement.MouseIsFree;
            if (captured && mouseWasCaptured && Time.time >= nextShot && !IsBlocked) Trigger();
            else charging = 0;
            mouseWasCaptured = captured;
            MoveHand();
        }

        // Most weapons fire while you hold the button. A charging one fires when you let go.
        void Trigger()
        {
            bool pressed = attack.IsPressed();
            if (Weapon.mode != "charge")
            {
                if (pressed) Attack(1);
                return;
            }
            if (pressed) charging = Mathf.Min(1, charging + Time.deltaTime / Mathf.Max(0.1f, (float)Weapon.chargeSeconds));
            else if (charging > 0)
            {
                Attack(Mathf.Max((float)Weapon.minCharge, charging));
                charging = 0;
            }
        }

        // Nothing works until then, and afterward the weapon is cold.
        void Block(double seconds)
        {
            blockedUntil = Time.time + (float)seconds;
            Heat = 0;
        }

        public void AddEnergy(float amount) => Energy = Mathf.Min(MaxEnergy, Energy + amount);
        public void MakeNoise(Vector3 place, float range) => Noise?.Invoke(place, range);
        public void ClearHeat() => Heat = 0;

        /// <summary>For things that run on energy, like a hover pack. False if there isn't enough.</summary>
        public bool UseEnergy(float amount)
        {
            if (Energy < amount) return false;
            Energy -= amount;
            return true;
        }

        // "power" is less than 1 if you let go before the weapon was charged.
        void Attack(float power)
        {
            float cost = Stat("energy");
            nextShot = Time.time + SecondsPerAttack / movement.Hurry;
            if (Refuses()) return;
            if (Energy < cost)
            {
                hud.ShowMessage("Not enough energy. It comes back slowly.");
                Empty?.Invoke();
                return;
            }
            Energy -= cost;
            lastShot = Time.time;
            kick = 1;
            Fired?.Invoke(Weapon);
            Noise?.Invoke(transform.position, (float)data.Combat.RobotRules.noise[Weapon.mode == "melee" ? "melee" : "shot"]);
            Shoot(power);
            SideEffects();

            Heat += Stat("heat") * (1 - HeatResist);
            if (Heat < Rules.heatMax) return;
            Block(Rules.overheatLockSeconds);
            hud.ShowMessage("Too hot! It needs three seconds. Press R earlier to cool it.");
            Overheated?.Invoke();
        }

        float Stat(string id, float missing = 0)
        {
            IReadOnlyDictionary<string, double> stats = Item?.Stats ?? Weapon.stats;
            return stats.TryGetValue(id, out double value) ? (float)value : missing;
        }

        // Guns jump back a little, hammers and blades swing.
        void MoveHand()
        {
            kick = Mathf.MoveTowards(kick, 0, Time.deltaTime * 5 * movement.Hurry);
            bool melee = Weapon.mode == "melee";
            float time = Time.deltaTime * movement.Hurry;
            // A new weapon comes up from below, a hot one is tipped to let the steam out, and when you run it sinks a little.
            drawn = Mathf.MoveTowards(drawn, 1, time * 3.2f);
            vent = Mathf.MoveTowards(vent, IsBlocked ? 1 : 0, time * 4);
            lowered = Mathf.Lerp(lowered, movement.IsSprinting && Time.time > lastShot + 0.4f ? 1 : 0, 1 - Mathf.Exp(-9 * time));
            float below = Mathf.Pow(1 - drawn, 3), tip = Mathf.SmoothStep(0, 1, vent);
            hand.transform.localPosition = handPosition + (melee ? Vector3.forward * 0.25f : Vector3.back * 0.08f) * kick + UnityEngine.Random.insideUnitSphere * (charging * 0.006f)
                + new Vector3(-0.05f * lowered, -0.32f * below - 0.05f * lowered - 0.04f * tip, -0.03f * lowered);
            hand.transform.localRotation = Quaternion.Euler((melee ? kick * 65 : kick * -9) + below * 55 + lowered * 14 - tip * 20, -lowered * 26, tip * 38 + kick * 3) * handRotation;
        }
    }
}
