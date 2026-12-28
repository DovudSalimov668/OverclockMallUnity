using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Scripting;

namespace OverclockMall
{
    // The classes below mirror combat.json and robots.json from the browser game. The names must
    // be the same as in the files. [Preserve] keeps Unity from removing them in a build, where it
    // can't see that they are filled from a file.

    [Preserve]
    public class CombatRules
    {
        public double armorConstant, maxDamageReduction, heatMax, heatCoolPerSecond, heatCoolDelaySeconds,
            overheatLockSeconds, ventSeconds, respawnSeconds, spawnProtectionSeconds, lootDropFraction, meleeArcDegrees, heatResistCap;
        public int meleeMaxTargets;

        // For the special properties of items.
        public double darkThreshold, darkBonus, solarEnergyPerSecond, decayPerMinute, decayFloor, restHealPerSecond, restMaxSpeed,
            chainRange, chainFactor, blinkChance, blinkDistance, refuseChance, confettiChance, jingleEverySeconds, hudFreezeSeconds,
            lagSeconds, shuffleAmount;
    }

    [Preserve]
    public class HitEffect
    {
        public string type; // slow, emp or burn
        public double amount, seconds, dps, slow;
    }

    [Preserve]
    public class ProjectileDef
    {
        public string shape;
        public double speed, gravity, lifetime, homing;
        public bool explode;
    }

    /// <summary>HOW a weapon works. How strong it is comes from fusion.</summary>
    [Preserve]
    public class WeaponDef
    {
        public string name, mode, color, sound; // mode: hitscan, pellets, projectile, melee or charge
        public double spread, chargeSeconds, minCharge = 0.3;
        public bool pierce;
        public int pellets, beams = 1;
        public ProjectileDef projectile;
        public HitEffect onHit;
        public Dictionary<string, double> stats; // only the fists have their own
    }

    [Preserve]
    public class RobotDef
    {
        [Preserve]
        public class Attack
        {
            public double damage, rate, range, slow, slowSeconds, accuracy = 1;

            /// <summary>Some attacks also slow you down.</summary>
            public HitEffect Effect => slow > 0 ? new HitEffect { type = "slow", amount = slow, seconds = slowSeconds } : null;
        }

        [Preserve]
        public class ChargeDef
        {
            public double damage, speed, seconds, windup, minRange, maxRange, cooldown, hitRadius, knockback, crashStun;
        }
        /// <summary>Soap that the Janitor throws. It leaves a puddle that hurts you and slows you down.</summary>
        [Preserve] public class SoapDef { public double damage, slow, radius, seconds, throwSeconds, cooldown, range; }

        /// <summary>A boss gets angrier the less health it has. "above" is the share of health where this part of the fight ends.</summary>
        [Preserve]
        public class PhaseDef
        {
            public string name;
            public double above, speed = 1, rate = 1;
            public bool charge;
            public int soapThrows, summon, runes, rockets;
        }

        /// <summary>Glowing shots that fly slowly enough to step aside. With a radius they explode.</summary>
        [Preserve] public class BoltDef { public double damage, speed, windup, pause, cooldown, range, spread, homing, radius; public int count = 1; }

        /// <summary>A jump at you. First it ducks, so you see it coming.</summary>
        [Preserve] public class LeapDef { public double damage, windup, seconds, height, minRange, maxRange, cooldown; }

        /// <summary>A circle of signs under your feet. A moment later, fire comes out of it.</summary>
        [Preserve] public class RuneDef { public double damage, radius, delay, cooldown; }

        /// <summary>For a few seconds, hits hardly do anything.</summary>
        [Preserve] public class ShieldDef { public double resist, seconds, cooldown; }

        [Preserve] public class Drops { public int[] count, tier; public string[] zones; public double chance; public double? quantumChance; }

        public string name;
        /// <summary>For humans: what they hold (a shape like "pistol"), and how much health they give back to friends.</summary>
        public string weapon;
        public double heal;
        public double hp, armor, radius, height, walkSpeed, chaseSpeed, sight, fov = 360, hearing, leash, patrolRadius, respawnSeconds,
            flyHeight, keepAway, alertRadius, width; // "width" for robots that are much wider than the space they need to walk
        public Attack attack;
        public ChargeDef charge;
        public SoapDef soap;
        public BoltDef bolts, rockets;
        public LeapDef leap;
        public RuneDef runes;
        public ShieldDef shield;
        public PhaseDef[] phases;
        public Drops drops;
    }

    [Preserve]
    public class RobotRules
    {
        public double reactionSeconds, repathSeconds, loseSightSeconds, searchSeconds;
        public double[] idleSeconds;
        public Dictionary<string, double> noise; // how far you hear a shot, a punch, ...
    }

    /// <summary>The ground floor, where everybody begins, is easier. The numbers are factors: 0.5 = half as much.</summary>
    [Preserve]
    public class FirstFloorRules
    {
        public string[] without; // these kinds don't live there
        public int mostPerPlace;
        public double farFromStart, hp, damage, respawn;
    }

    /// <summary>Every number of the fights.</summary>
    public class CombatData
    {
        [Preserve]
        class CombatFile
        {
            public CombatRules rules;
            public WeaponDef fists;
            public Dictionary<string, WeaponDef> weapons;
        }

        [Preserve]
        class RobotFile
        {
            public Dictionary<string, RobotDef> kinds;
            public RobotRules ai;
            public FirstFloorRules firstFloor;
        }

        readonly CombatFile combat;
        readonly RobotFile robots;

        public CombatRules Rules => combat.rules;
        public WeaponDef Fists => combat.fists;
        public RobotRules RobotRules => robots.ai;
        public FirstFloorRules FirstFloor => robots.firstFloor;
        public RobotDef Robot(string kind) => robots.kinds[kind];

        public CombatData(string combatJson, string robotsJson)
        {
            combat = JsonConvert.DeserializeObject<CombatFile>(combatJson);
            robots = JsonConvert.DeserializeObject<RobotFile>(robotsJson);
        }

        /// <summary>True for things you can hold and hit with. Armor and gadgets come later.</summary>
        public bool IsWeapon(Item item) => item is FusedItem && item.Category is "ranged" or "melee" && combat.weapons.ContainsKey(item.Id);

        /// <summary>Your bare hands, if you hold nothing.</summary>
        public WeaponDef Weapon(FusedItem item) => item == null ? Fists : combat.weapons[item.Id];

        /// <summary>
        /// What is left of the damage after armor. 100 armor halves it, 200 leaves a third: every
        /// point helps, but a little less than the one before.
        /// </summary>
        public float AfterArmor(float damage, float armor)
        {
            float reduction = Mathf.Min((float)Rules.maxDamageReduction, armor / (armor + (float)Rules.armorConstant));
            return damage * (1 - reduction);
        }
    }
}
