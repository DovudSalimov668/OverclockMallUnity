using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// The mall cop. Up close it hits everything in front of it. From farther away it crouches
    /// for almost a second and then runs straight at you. Step aside: if it hits a wall, it is
    /// stunned, and that is your chance.
    /// </summary>
    public class Mech : Robot
    {
        const float SlamArc = 120, RestSeconds = 10, RepairShare = 0.05f;

        enum Run { No, Windup, Running, Crashed }

        Run run;
        float runUntil, nextRun, calmSince;
        Vector3 direction;
        bool hitPlayer;

        protected virtual bool CanCharge => true;
        protected bool IsCharging => run != Run.No;

        protected override void Think(bool sees)
        {
            if (Now == State.Chase) calmSince = Time.time;
            else if (Time.time > calmSince + RestSeconds) Health.Heal(Health.Max * RepairShare * Time.deltaTime);

            // It crouches before it runs, so you know what comes.
            var body = transform.Find("Body");
            body.localScale = Vector3.MoveTowards(body.localScale, new Vector3(1, run is Run.Windup or Run.Crashed ? 0.88f : 1, 1), Time.deltaTime);

            if (run == Run.No) base.Think(sees);
            else Charge();
        }

        protected override void Chase(bool sees)
        {
            var charge = Def.charge;
            if (CanCharge && sees && Time.time >= nextRun && DistanceToPlayer >= charge.minRange && DistanceToPlayer <= charge.maxRange)
            {
                Stop();
                Begin(Run.Windup, charge.windup);
                nextRun = Time.time + (float)charge.cooldown;
                Spawner.WindingUp(this);
                return;
            }
            base.Chase(sees);
        }

        void Charge()
        {
            var charge = Def.charge;
            bool over = Time.time >= runUntil;
            if (run == Run.Windup)
            {
                Face(Player.position);
                if (!over) return;
                direction = Flat(Player.position - transform.position).normalized; // from now on it can't turn
                hitPlayer = false;
                Begin(Run.Running, charge.seconds);
            }
            else if (run == Run.Running)
            {
                float step = (float)charge.speed * Health.SpeedFactor * Time.deltaTime;
                Vector3 before = transform.position;
                Agent.Move(direction * step); // stops at walls by itself
                transform.rotation = Quaternion.LookRotation(direction);
                if (!hitPlayer && DistanceToPlayer < charge.hitRadius)
                {
                    hitPlayer = true;
                    Spawner.HitTarget((float)charge.damage, transform.position);
                    if (Player == Spawner.Player.transform) Spawner.Player.Push(direction * (float)charge.knockback + Vector3.up * 3);
                    Spawner.Attacked(this);
                }
                if (Vector3.Dot(transform.position - before, direction) < step * 0.3f)
                {
                    Begin(Run.Crashed, charge.crashStun);
                    Spawner.Effects.ShowSparks(transform.position + direction + Vector3.up * 1.5f, -direction, Color.white, 40);
                    Spawner.Crash(this);
                }
                else if (over) run = Run.No;
            }
            else if (over) run = Run.No;
        }

        void Begin(Run what, double seconds)
        {
            run = what;
            runUntil = Time.time + (float)seconds;
        }

        protected override void Attack()
        {
            if (Vector3.Angle(transform.forward, Flat(Player.position - transform.position)) > SlamArc / 2) return;
            base.Attack();
            Spawner.Effects.ShowSparks(transform.position + transform.forward * 1.6f + Vector3.up * 0.1f, Vector3.up, new Color(1, 0.8f, 0.4f), 20);
        }
    }
}
