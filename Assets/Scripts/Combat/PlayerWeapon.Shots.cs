using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    // How each kind of weapon hits: beams and pellets at once, disks and arrows after a flight,
    // hammers and blades everything in front of you.
    public partial class PlayerWeapon
    {
        const float MeleeHeight = 1.6f; // how far above or below your feet you can still hit

        /// <summary>Where shots start, if it isn't the weapon in front of the camera.</summary>
        public Func<Vector3?> Muzzle { get; set; }

        void Shoot(float power)
        {
            var weapon = Weapon;
            Color color = PartCatalog.ParseColor(weapon.color);
            float damage = Stat("damage") * power * DamageFactor * ItemFactor();
            if (weapon.mode == "melee")
            {
                Swing(weapon, damage, color);
                return;
            }

            Vector3 muzzle = Muzzle?.Invoke() ?? hand.transform.TransformPoint(Vector3.right * 0.3f); // the models point to the right
            effects.ShowFlash(muzzle, color);
            if (weapon.mode == "projectile")
            {
                Throw(weapon, damage, color, muzzle);
                return;
            }
            // Pellets and twin beams share the damage.
            int lines = weapon.mode == "pellets" ? Mathf.Max(1, weapon.pellets) : Mathf.Max(1, weapon.beams);
            for (int i = 0; i < lines; i++) Beam(weapon, damage / lines, color, muzzle);
        }

        // Unity looks along a line and tells us what is in the way. That is called a raycast.
        void Beam(WeaponDef weapon, float damage, Color color, Vector3 muzzle)
        {
            Transform eyes = movement.Aim;
            Vector2 miss = UnityEngine.Random.insideUnitCircle * (float)weapon.spread;
            Vector3 direction = (eyes.forward + eyes.right * miss.x + eyes.up * miss.y).normalized;
            float range = Stat("range", 30);
            Vector3 end = eyes.position + direction * range;

            // The nearest first. A railgun goes through everything that lives, until a wall.
            foreach (var hit in Physics.RaycastAll(eyes.position, direction, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .OrderBy(h => h.distance))
            {
                var target = hit.collider.GetComponentInParent<Health>();
                if (target != null) Hurt(target, damage, weapon);
                effects.ShowSparks(hit.point, hit.normal, color, target != null ? 8 : 4);
                if (target != null && weapon.pierce) continue;
                end = hit.point;
                break;
            }
            effects.ShowBeam(muzzle, end, color, weapon.pierce ? 0.06f : 0.025f);
        }

        // The blade needs a moment until it gets there.
        async void Swing(WeaponDef weapon, float damage, Color color)
        {
            if (Item != null) await Awaitable.WaitForSecondsAsync(Mathf.Min(0.16f, SecondsPerAttack * 0.33f) / movement.Hurry);
            if (this == null || IsFrozen) return;
            float reach = Stat("reach", 2);
            int left = Rules.meleeMaxTargets;
            foreach (var (target, point) in Near(transform.position, reach).OrderBy(t => Flat(t.point - transform.position).magnitude))
            {
                Vector3 way = Flat(point - transform.position);
                bool inFront = way.magnitude < 0.4f || Vector3.Angle(transform.forward, way) <= Rules.meleeArcDegrees / 2;
                if (!inFront || Mathf.Abs(point.y - transform.position.y) > MeleeHeight || !CanReach(movement.Eyes.position, target)) continue;
                Hurt(target, damage, weapon);
                effects.ShowSparks(point, Vector3.up, color, 12);
                if (--left == 0) break;
            }
        }

        void Throw(WeaponDef weapon, float damage, Color color, Vector3 muzzle)
        {
            Transform eyes = movement.Aim;
            // Aim at what the cross is on, although the shot starts at your hand.
            Vector3 goal = Physics.Raycast(eyes.position, eyes.forward, out var seen, 60, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? seen.point : eyes.position + eyes.forward * 60;
            if ((goal - eyes.position).magnitude < 1.2f) muzzle = eyes.position; // too close: your hand is already behind it

            float radius = Stat("radius");
            // Several at once fly side by side and share the damage.
            int count = Mathf.Max(1, weapon.pellets);
            damage /= count;
            for (int i = 0; i < count; i++)
            {
                var way = Quaternion.AngleAxis((i - (count - 1) / 2f) * (float)weapon.spread * Mathf.Rad2Deg, eyes.up) * (goal - muzzle).normalized;
                ThrowOne(way);
            }

            void ThrowOne(Vector3 way) => effects.MakeShot(weapon.projectile.shape, color, muzzle).Launch(way * (float)weapon.projectile.speed, weapon.projectile, (hit, position) =>
            {
                effects.ShowSparks(position, hit?.normal ?? Vector3.up, color, radius > 0 ? 40 : 10);
                if (radius > 0) Explode(position + (hit?.normal ?? Vector3.zero) * 0.1f, radius, damage, weapon, color);
                else if (hit?.collider.GetComponentInParent<Health>() is Health target && target != null) Hurt(target, damage, weapon);
            });
        }

        // Full damage in the middle, half at the edge. A wall protects.
        void Explode(Vector3 center, float radius, float damage, WeaponDef weapon, Color color)
        {
            effects.ShowFlash(center, color);
            Noise?.Invoke(center, (float)data.Combat.RobotRules.noise["explosion"]);
            foreach (var (target, point) in Near(center, radius).ToList())
                if (CanReach(center, target)) Hurt(target, damage * Mathf.Lerp(1, 0.5f, (point - center).magnitude / radius), weapon);
        }

        void Hurt(Health target, float damage, WeaponDef weapon)
        {
            if (target.IsDead) return;
            if (Has("delay")) HurtLater(target, damage, weapon);
            else HurtNow(target, damage, weapon);
        }

        void HurtNow(Health target, float damage, WeaponDef weapon)
        {
            target.Hit(damage, transform.position, weapon.onHit);
            HitTarget?.Invoke(target.IsDead);
            AfterHit(target, damage);
        }

        // Everything that lives within this distance, and the point of it that is closest. Not you:
        // the player is on the layer "Ignore Raycast".
        static IEnumerable<(Health target, Vector3 point)> Near(Vector3 center, float distance) =>
            Physics.OverlapSphere(center, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .Select(c => (target: c.GetComponentInParent<Health>(), shape: c))
                .Where(t => t.target != null) // walls have no closest point, so they are sorted out first
                .Select(t => (t.target, t.shape.ClosestPoint(center)));

        static bool CanReach(Vector3 from, Health target)
        {
            Vector3 middle = target.GetComponentInChildren<Collider>().bounds.center;
            return !Physics.Linecast(from, middle, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || hit.collider.GetComponentInParent<Health>() != null;
        }

        static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);
    }
}
