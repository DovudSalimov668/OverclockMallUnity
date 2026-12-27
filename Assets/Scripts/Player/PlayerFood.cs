using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OverclockMall
{
    /// <summary>
    /// Eating. It takes a moment and makes you slow, then the food is gone and helps you: at once,
    /// or for a while. H eats what helps you most right now, and the backpack window can do it too.
    /// </summary>
    [RequireComponent(typeof(PlayerPickup), typeof(PlayerHealth), typeof(PlayerWeapon))]
    public class PlayerFood : MonoBehaviour
    {
        /// <summary>Something that food changes for a while.</summary>
        public class Boost
        {
            public string stat;
            public float amount, until;
        }

        [SerializeField] Hud hud;
        [SerializeField] InputAction eatKey = new("Eat", InputActionType.Button, "<Keyboard>/h");

        readonly List<Boost> boosts = new();
        PlayerPickup player;
        PlayerHealth health;
        PlayerMovement movement;
        PlayerWeapon weapon;
        PlayerGadget gadget;
        Health body;
        float startedAt;

        public IReadOnlyList<Boost> Boosts => boosts;
        /// <summary>What you are eating right now, or null.</summary>
        public FoodItem Eating { get; private set; }
        /// <summary>From 0 to 1.</summary>
        public float Progress => Eating == null ? 0 : Mathf.Clamp01((Time.time - startedAt) / Eating.Def.useTime);
        /// <summary>Golden chocolate milk saves you once.</summary>
        public bool HasSecondChance { get; private set; }

        public event Action<FoodItem> Started, Finished;
        /// <summary>A boost began or ended.</summary>
        public event Action Changed;

        void Awake()
        {
            player = GetComponent<PlayerPickup>();
            health = GetComponent<PlayerHealth>();
            movement = GetComponent<PlayerMovement>();
            weapon = GetComponent<PlayerWeapon>();
            gadget = GetComponent<PlayerGadget>();
            body = GetComponent<Health>();
        }

        void Start()
        {
            health.KnockedOut += Forget;
            health.Hurt += (amount, _) =>
            {
                if (Eating == null || amount < 1) return;
                Eating = null;
                hud.ShowMessage("You got hit and stopped eating.");
            };
            health.AddLastChance(() =>
            {
                if (!HasSecondChance) return false;
                HasSecondChance = false;
                body.Heal(body.Max);
                hud.ShowMessage("The golden milk gave you a second chance!");
                Changed?.Invoke();
                return true;
            });
        }

        void OnEnable() => Keys.Follow(eatKey).Enable();
        void OnDisable() => eatKey.Disable();

        void Update()
        {
            if (Time.deltaTime == 0) return; // the pause menu is open
            if (eatKey.WasPressedThisFrame() && !movement.MouseIsFree) EatBest();
            if (Eating != null && Progress >= 1) Swallow();
            if (boosts.RemoveAll(b => Time.time >= b.until) > 0) Changed?.Invoke();
            foreach (var boost in boosts)
                if (boost.stat == "heal") body.Heal(boost.amount * Time.deltaTime);
            Use();
        }

        float Sum(string stat)
        {
            float sum = 0;
            foreach (var boost in boosts)
                if (boost.stat == stat) sum += boost.amount;
            return sum;
        }

        // Tells everyone else what the food changes.
        void Use()
        {
            body.ExtraMax = Sum("maxHp");
            body.Resist = Sum("damageResist");
            weapon.DamageFactor = 1 + Sum("damage");
            weapon.ExtraRecharge = Sum("energyRegen");
            if (gadget != null) gadget.WaitFactor = 1 - Sum("cooldown");
            movement.SprintFactor = 1 + Sum("staminaRegen"); // you never get tired here, so you run faster instead
            movement.FoodFactor = (1 + Sum("speed")) * (Eating != null ? Eating.Def.useSlow : 1);
        }

        /// <summary>Starts to eat. The food must be in your backpack.</summary>
        public bool Eat(FoodItem food)
        {
            if (food == null || Eating != null || health.IsDead || !player.Backpack.Items.Contains(food)) return false;
            (Eating, startedAt) = (food, Time.time);
            Started?.Invoke(food);
            return true;
        }

        void EatBest()
        {
            if (Eating != null || health.IsDead) return;
            var food = player.Backpack.Items.OfType<FoodItem>().OrderByDescending(Worth).FirstOrDefault();
            if (food == null) hud.ShowMessage("You have nothing to eat. Look in the food court, or build a maker.");
            else if (Worth(food) <= 0) hud.ShowMessage("You don't need anything right now.");
            else Eat(food);
        }

        // Healing counts only for the health that is missing, so with full health you eat for the boost.
        float Worth(FoodItem food)
        {
            float missing = body.Max - body.Current, worth = 0;
            foreach (var effect in food.Def.effects)
                worth += effect.type switch
                {
                    "heal" => Mathf.Min(missing, effect.amount),
                    "fullHeal" => missing - 30, // too good for a scratch
                    "buff" => boosts.Exists(b => b.stat == effect.stat) ? 0 : 8,
                    "maxHp" => boosts.Exists(b => b.stat == "maxHp") ? 0 : 8,
                    "energy" => Mathf.Min(weapon.MaxEnergy - weapon.Energy, effect.amount) * 0.2f,
                    "clearHeat" => weapon.Heat * 0.2f,
                    _ => 0
                };
            return worth;
        }

        void Swallow()
        {
            var food = Eating;
            Eating = null;
            if (!player.Backpack.Remove(food)) return; // you dropped it in the meantime
            foreach (var effect in food.Def.effects) Apply(effect);
            Finished?.Invoke(food);
            Changed?.Invoke();
        }

        void Apply(FoodEffect effect)
        {
            switch (effect.type)
            {
                case "heal" when effect.duration > 0: Add("heal", effect.amount / effect.duration, effect.duration); break;
                case "heal": body.Heal(effect.amount); break;
                case "fullHeal": body.Heal(body.Max); break;
                case "maxHp": Add("maxHp", effect.amount, effect.duration); Use(); break; // now, because the healing comes next
                case "buff": Add(effect.stat, effect.amount, effect.duration); break;
                case "energy": weapon.AddEnergy(effect.amount); break;
                case "clearHeat": weapon.ClearHeat(); break;
                case "cleanse": body.Cleanse(); break;
                case "reviveCharge": HasSecondChance = true; break;
            }
        }

        // The same thing twice only starts the time again.
        void Add(string stat, float amount, float seconds)
        {
            boosts.RemoveAll(b => b.stat == stat);
            boosts.Add(new Boost { stat = stat, amount = amount, until = Time.time + seconds });
        }

        // You are knocked out: nothing of it stays.
        void Forget()
        {
            Eating = null;
            boosts.Clear();
            Use();
            Changed?.Invoke();
        }
    }
}
