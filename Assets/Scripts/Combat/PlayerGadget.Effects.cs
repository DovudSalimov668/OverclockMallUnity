using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    // One small method for every kind of gadget.
    public partial class PlayerGadget
    {
        const float RewindSeconds = 5;

        readonly ProjectileDef thrown = new() { shape = "ball", speed = 13, gravity = 12, lifetime = 4 };
        readonly ProjectileDef stick = new() { shape = "stick_grenade", speed = 13, gravity = 12, lifetime = 4 };
        readonly ProjectileDef samsa = new() { shape = "ball", speed = 24, gravity = 3, lifetime = 3 };

        readonly Queue<(float time, Vector3 position, float health)> past = new();
        float boostUntil;
        bool rewound;

        // False if it can't be used right now. Then there is no cooldown either.
        bool Activate(FusedItem item)
        {
            float radius = Stat("radius", 4), seconds = Stat("duration", 5), damage = Stat("damage", 5);
            switch (item.Id)
            {
                case "emp_grenade" or "blue_screen_bomb":
                    Throw(thrown, new Color(0.35f, 0.6f, 1), at => Emp(at, radius, seconds));
                    return true;
                case "stick_grenade":
                    Throw(stick, new Color(1, 0.6f, 0.2f), at =>
                    {
                        Blast(at, radius, damage);
                        weapon.MakeNoise(at, (float)data.Combat.RobotRules.noise["explosion"]);
                        Exploded?.Invoke(at);
                    });
                    return true;
                case "memory_leak_grenade":
                    Throw(thrown, new Color(0.4f, 1, 0.5f), at => EffectArea.Puddle(effects, robots, at, radius, radius, seconds, damage));
                    return true;
                case "the_memory_leak":
                    Throw(thrown, new Color(0.4f, 1, 0.5f), at => EffectArea.Puddle(effects, robots, at, radius * 0.4f, radius * 1.6f, seconds, damage));
                    return true;
                case "smoke_bomb":
                    Throw(thrown, new Color(0.75f, 0.78f, 0.85f), at => EffectArea.Smoke(effects, robots, at, radius, seconds));
                    return true;
                case "quantum_tandoor":
                    health.Heal(Stat("heal", 10));
                    Throw(samsa, new Color(1, 0.6f, 0.2f), at => Blast(at, 1.6f, damage));
                    return true;
                case "revive_power_bank":
                    if (health.Current >= health.Max - 0.5f) return Refuse("You are not hurt.");
                    health.Heal(Stat("heal", 50));
                    return true;
                case "overclock_injector":
                    movement.BoostFactor = weapon.RateFactor = 1 + Stat("speed", 20) / 100;
                    boostUntil = Time.time + seconds;
                    return true;
                case "router_teleporter" or "router_of_teleportation":
                    return Teleport(Stat("range", 25));
                case "wifi_scanner":
                    robots.ScanUntil = Time.time + seconds;
                    robots.ScanRange = radius;
                    return true;
                case "hologram_decoy":
                    robots.ShowDecoy(transform.position + transform.forward * 1.2f, transform.rotation, seconds);
                    return true;
                case "mini_turret":
                    Helper.Turret(robots, effects, InFront(1.4f), transform.rotation, seconds, damage, Stat("rate", 3));
                    return true;
                case "robo_vacuum_buddy":
                    Helper.Vacuum(robots, effects, InFront(1.2f), seconds, damage);
                    return true;
                case "robo_vac_commander":
                    for (int i = -1; i <= 1; i++) Helper.Vacuum(robots, effects, InFront(1.2f) + transform.right * (i * 0.8f), seconds, damage);
                    return true;
                case "the_ctrl_z":
                    return Rewind();
                default:
                    return Refuse($"{item.Name} does nothing.");
            }
        }

        bool Refuse(string why)
        {
            hud.ShowMessage(why);
            return false;
        }

        void Throw(ProjectileDef def, Color color, System.Action<Vector3> land)
        {
            Transform eyes = movement.Aim;
            var shot = effects.MakeShot(def.shape, color, eyes.position + eyes.forward * 0.4f - eyes.up * 0.1f);
            shot.Launch((eyes.forward + Vector3.up * 0.12f).normalized * (float)def.speed, def,
                (hit, position) => land(position + (hit?.normal ?? Vector3.up) * 0.1f));
        }

        void Emp(Vector3 center, float radius, float seconds)
        {
            var stun = new HitEffect { type = "emp", seconds = seconds };
            effects.ShowFlash(center, new Color(0.35f, 0.6f, 1));
            effects.ShowSparks(center, Vector3.up, new Color(0.35f, 0.6f, 1), 60);
            foreach (var enemy in robots.EnemiesInBlast(center, radius)) enemy.Hit(1, center, stun);
        }

        void Blast(Vector3 center, float radius, float damage)
        {
            effects.ShowFlash(center, new Color(1, 0.6f, 0.2f));
            effects.ShowSparks(center, Vector3.up, new Color(1, 0.6f, 0.2f), 30);
            foreach (var enemy in robots.EnemiesInBlast(center, radius)) enemy.Hit(damage, transform.position);
        }

        // A charged power bank in your pocket saves you once.
        bool SaveMe()
        {
            if (Item?.Id != "revive_power_bank" || Waiting > 0) return false;
            float heal = Stat("heal", 50);
            StartCooldown(Item);
            health.Heal(heal);
            hud.ShowMessage("Your power bank saved you!");
            return true;
        }

        // To the place you look at, but never into a wall: the robots' map knows the free floor.
        bool Teleport(float range)
        {
            Transform eyes = movement.Aim;
            Vector3 goal = Physics.Raycast(eyes.position, eyes.forward, out var hit, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? hit.point + hit.normal * 0.5f : eyes.position + eyes.forward * range;
            goal = Ground.Below(goal);
            Vector3 place = goal;
            if (robots.OtherWay == null && !robots.Map.FindPlace(goal, 3, robots.Map.TypeFor(0), out place)) return Refuse("There is no room over there.");
            effects.ShowSparks(transform.position + Vector3.up, Vector3.up, new Color(0.7f, 0.4f, 1), 40);
            movement.JumpTo(place);
            effects.ShowSparks(place + Vector3.up, Vector3.up, new Color(0.7f, 0.4f, 1), 40);
            return true;
        }

        Vector3 InFront(float distance)
        {
            Vector3 place = transform.position + transform.forward * distance;
            if (robots.OtherWay != null) // the Backrooms: as far as the next wall
                return transform.position + transform.forward * (Physics.SphereCast(transform.position + Vector3.up * 0.5f, 0.3f, transform.forward, out var wall, distance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? wall.distance : distance);
            return robots.Map.FindPlace(place, 2, robots.Map.TypeFor(0), out var free) ? free : transform.position;
        }

        // Ctrl+Z needs to know where you were and how you felt five seconds ago.
        void Remember()
        {
            if (health.IsDead) past.Clear();
            else past.Enqueue((Time.time, transform.position, health.Current));
            while (past.Count > 1 && past.Peek().time < Time.time - RewindSeconds) past.Dequeue();
        }

        bool Rewind()
        {
            if (rewound) return Refuse("Ctrl+Z works once per life.");
            if (past.Count == 0) return false;
            var then = past.Peek();
            rewound = true;
            movement.JumpTo(then.position);
            health.Heal(Mathf.Max(0, then.health - health.Current)); // it never costs you health
            past.Clear();
            return true;
        }
    }
}
