using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>What the special properties (affixes) of the things you wear and carry do. Weapons do the rest themselves.</summary>
    [RequireComponent(typeof(PlayerGear), typeof(PlayerWeapon), typeof(LightMeter))]
    public class PlayerEffects : MonoBehaviour
    {
        const float WearSeconds = 10;

        [SerializeField] GameData data;
        [SerializeField] Hud hud;
        [SerializeField, Tooltip("Shines in all colors while you wear something with RGB")] Light glow;

        // Since when you have the things that get worse with time.
        readonly Dictionary<string, float> heldSince = new();
        PlayerGear gear;
        PlayerPickup player;
        PlayerWeapon weapon;
        PlayerHealth health;
        Health body;
        LightMeter meter;
        CharacterController feet;
        List<FusedItem> worn = new();
        float nextJingle, nextWear;
        bool rests, sings, glows, shieldUsed;
        int solar;

        CombatRules Rules => data.Combat.Rules;
        public bool IsDark => meter.Brightness < Rules.darkThreshold;

        /// <summary>The jingle of an item with ads. Everybody can hear it, also the robots.</summary>
        public event Action Jingle;

        void Awake()
        {
            gear = GetComponent<PlayerGear>();
            player = GetComponent<PlayerPickup>();
            weapon = GetComponent<PlayerWeapon>();
            health = GetComponent<PlayerHealth>();
            body = GetComponent<Health>();
            meter = GetComponent<LightMeter>();
            feet = GetComponent<CharacterController>();
        }

        void Start()
        {
            gear.Changed += LookAtGear;
            health.CameBack += NewLife;
            LookAtGear();
        }

        // Only when you change something, not in every frame.
        void LookAtGear()
        {
            worn = PlayerGear.Slots.Select(gear.Worn).Where(i => i != null).ToList();
            bool Any(string effect) => worn.Exists(i => i.Has(effect));
            (rests, sings, glows) = (Any("rest_heal"), Any("jingle"), Any("rgb_glow"));
            solar = worn.Count(i => i.Has("solar_recharge") || i.Id == "helios_aegis");
            glow.enabled = glows;
            if (sings && nextJingle < Time.time) nextJingle = Time.time + (float)Rules.jingleEverySeconds;
            if (!Any("first_hit_shield")) body.HasShield = false;
            else if (!shieldUsed) body.HasShield = true;
        }

        void Update()
        {
            if (Time.deltaTime == 0 || health.IsDead) return;
            if (rests && feet.isGrounded && feet.velocity.magnitude < Rules.restMaxSpeed) body.Heal((float)Rules.restHealPerSecond * Time.deltaTime);
            weapon.SolarRecharge = solar * (float)Rules.solarEnergyPerSecond * meter.Brightness;
            if (glows) glow.color = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.25f, 1), 0.9f, 1);

            if (sings && Time.time >= nextJingle)
            {
                nextJingle = Time.time + (float)Rules.jingleEverySeconds;
                Jingle?.Invoke();
                weapon.MakeNoise(transform.position, (float)data.Combat.RobotRules.noise["shot"]);
            }
            if (body.ShieldWasUsed)
            {
                (body.ShieldWasUsed, shieldUsed) = (false, true);
                hud.ShowMessage("Your warranty covered that hit.");
            }
            if (Time.time >= nextWear) Age();
        }

        void Age()
        {
            nextWear = Time.time + WearSeconds;
            var old = worn.Concat(player.Backpack.Items.OfType<FusedItem>()).Where(i => i.Has("decay")).ToList();
            foreach (var item in old) heldSince.TryAdd(item.Serial, Time.time);
            foreach (string gone in heldSince.Keys.Except(old.Select(i => i.Serial)).ToList()) heldSince.Remove(gone);
            if (old.Count > 0) gear.AddUp(); // armor gets worse too
        }

        /// <summary>1 = as good as new. Planned obsolescence takes 1% every minute, down to a half.</summary>
        public float Wear(FusedItem item)
        {
            if (!heldSince.TryGetValue(item.Serial, out float since)) return 1;
            return Mathf.Max((float)Rules.decayFloor, 1 - (Time.time - since) / 60 * (float)Rules.decayPerMinute);
        }

        void NewLife()
        {
            shieldUsed = false;
            // Spaghetti code: the numbers are a little different in every life.
            foreach (var item in worn.Concat(player.Backpack.Items.OfType<FusedItem>()).Where(i => i.Has("shuffle")))
                data.Fusion.Shuffle(item, (float)Rules.shuffleAmount);
            LookAtGear();
            gear.AddUp();
        }
    }
}
