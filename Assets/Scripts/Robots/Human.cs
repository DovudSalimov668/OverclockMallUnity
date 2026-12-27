using UnityEngine;
using System.Linq;

namespace OverclockMall
{
    /// <summary>
    /// People who work against you: guards, police, soldiers and others. Those with a gun keep some
    /// meters away, aim (you see it) and fire a short row of shots. The others run to you and hit.
    /// What everyone can do stands in robots.json.
    /// </summary>
    public class Human : Robot
    {
        const float SwingSeconds = 0.75f, HealSeconds = 6, HealRange = 9;
        static readonly Color shotColor = new(1, 0.8f, 0.35f);
        static readonly Vector3 Grip = new(-0.06f, 0.035f, 0);

        float nextVolley, nextShot, nextHeal;
        int left; // shots of this volley that are still to come
        Transform hand, fingers, weapon;

        /// <summary>Is this one of the human kinds?</summary>
        public static bool Is(string kind) => kind is "guard" or "guardess" or "officer" or "riot" or "soldier" or "commando" or "sniper"
            or "fireman" or "builder" or "medic" or "director" or "runner";

        bool HasGun => Def.bolts != null;

        public override void Setup(RobotSpawner spawner, RobotDef def, int group)
        {
            base.Setup(spawner, def, group);
            var bones = GetComponentsInChildren<Transform>();
            hand = bones.FirstOrDefault(b => b.name == "Bip01 R Hand");
            fingers = bones.FirstOrDefault(b => b.name == "Bip01 R Finger2");
            if (hand == null || string.IsNullOrEmpty(def.weapon)) return;
            weapon = new GameObject("Weapon", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            weapon.SetParent(hand, true); // it falls together with the body
            weapon.GetComponent<MeshFilter>().sharedMesh = spawner.Data.Models.GetWeapon(def.weapon);
            weapon.GetComponent<MeshRenderer>().sharedMaterial = spawner.Data.Models.Material;
        }

        // After the animation of this frame: the weapon goes where the hand is now.
        void LateUpdate()
        {
            if (weapon == null || hand == null || Health.IsDead) return;
            Vector3 palm = fingers != null ? Vector3.Lerp(hand.position, fingers.position, 0.8f) : hand.position;
            Quaternion turn;
            if (HasGun)
            {
                // Calm: the gun points down. Angry: it points at you.
                Vector3 way = IsAngry ? Player.position + Vector3.up * 1.1f - palm : transform.forward * 0.35f + Vector3.down;
                turn = Quaternion.LookRotation(way, IsAngry ? Vector3.up : transform.forward);
            }
            else turn = Quaternion.LookRotation(Vector3.Cross(hand.position - palm, transform.right).normalized, palm - hand.position);
            turn *= Quaternion.Euler(0, -90, 0); // the models point to the right
            weapon.SetPositionAndRotation(palm - turn * Grip, turn);
        }

        protected override void Chase(bool sees)
        {
            if (left > 0)
            {
                Face(Player.position);
                if (Time.time >= nextShot) Shoot();
                return;
            }
            base.Chase(sees);
            if (Def.heal > 0) HealFriends();
            if (!HasGun || Now != State.Chase || !sees) return;
            var bolts = Def.bolts;
            if (DistanceToPlayer < Def.keepAway && DistanceToPlayer > Def.attack.range) Stop();
            if (Time.time < nextVolley || DistanceToPlayer > bolts.range || DistanceToPlayer <= Def.attack.range) return;
            Stop();
            (left, nextShot) = (bolts.count, Time.time + (float)bolts.windup);
            nextVolley = nextShot + (float)(bolts.cooldown * Random.Range(0.8f, 1.3f) + bolts.count * bolts.pause);
            Spawner.Act(this, "Aim", (float)bolts.windup + 0.05f);
        }

        void Shoot()
        {
            var bolts = Def.bolts;
            nextShot = Time.time + (float)bolts.pause;
            // No pause between the shots: all at once, like a shotgun.
            int now = bolts.pause > 0 ? 1 : left;
            left -= now;
            Vector3 muzzle = transform.position + transform.rotation * new Vector3(0.12f, (float)Def.height * 0.76f, 0.7f);
            Vector3 way = Player.position + Vector3.up * 1.1f - muzzle;
            for (int i = 0; i < now; i++) Bolt.Fire(Spawner, muzzle, Spread(way, (float)bolts.spread), bolts, shotColor, 0.7f);
            Spawner.Act(this, "Shoot", Mathf.Max((float)bolts.pause, 0.3f));
            Spawner.Shot(this);
        }

        // The medic helps everyone who is hurt and near.
        void HealFriends()
        {
            if (Time.time < nextHeal) return;
            nextHeal = Time.time + HealSeconds;
            foreach (var friend in Spawner.Near(transform.position, HealRange))
                if (friend is Human) friend.GetComponent<Health>().Heal((float)Def.heal);
        }

        protected override void Attack()
        {
            base.Attack();
            Spawner.Act(this, weapon != null && !HasGun ? "Swing" : "Punch", SwingSeconds);
        }

        protected override void Search(Vector3 place)
        {
            left = 0;
            base.Search(place);
        }
    }
}
