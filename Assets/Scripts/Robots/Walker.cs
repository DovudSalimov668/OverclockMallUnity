using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Two legs and two cannons. It stays some meters away, charges both cannons, and then fires a
    /// row of glowing shots. While it fires, it stands still. That is your chance to come close.
    /// </summary>
    public class Walker : Robot
    {
        static readonly Color shotColor = new(1, 0.55f, 0.15f);

        float nextVolley, nextShot;
        int left; // shots of this volley that are still to come

        bool IsFiring => left > 0;

        protected override void Chase(bool sees)
        {
            var bolts = Def.bolts;
            if (IsFiring)
            {
                Face(Player.position);
                if (Time.time < nextShot) return;
                Shoot(bolts);
                return;
            }
            base.Chase(sees);
            if (Now != State.Chase || !sees) return;
            if (DistanceToPlayer < Def.keepAway && DistanceToPlayer > Def.attack.range) Stop();
            Face(Player.position);
            if (Time.time < nextVolley || DistanceToPlayer > bolts.range) return;
            Stop();
            (left, nextShot) = (bolts.count, Time.time + (float)bolts.windup);
            nextVolley = nextShot + (float)(bolts.cooldown + bolts.count * bolts.pause);
            Spawner.Act(this, "Charge", (float)bolts.windup);
        }

        void Shoot(RobotDef.BoltDef bolts)
        {
            left--;
            nextShot = Time.time + (float)bolts.pause;
            int side = left % 2 == 0 ? 1 : -1; // left, right, left, right
            Vector3 muzzle = transform.position + transform.rotation * new Vector3(side * 0.42f, (float)Def.height * 0.72f, 0.75f);
            Vector3 way = Player.position + Vector3.up * 1.1f - muzzle;
            Bolt.Fire(Spawner, muzzle, Spread(way, (float)bolts.spread), bolts, shotColor, 1.6f);
            Spawner.Act(this, "Attack", (float)bolts.pause);
            Spawner.Shot(this);
        }

        protected override void Search(Vector3 place)
        {
            left = 0;
            base.Search(place);
        }
    }
}
