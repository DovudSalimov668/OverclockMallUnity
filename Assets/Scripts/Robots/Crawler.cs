using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// A machine with four legs, as high as your hips. It runs after you, ducks, and jumps at you.
    /// It can't turn in the air, so take one step to the side when it ducks.
    /// </summary>
    public class Crawler : Robot
    {
        const float HitDistance = 1.15f, SameFloor = 1.6f;

        enum Jump { No, Duck, Air }

        Jump jump;
        float began, nextJump;
        Vector3 direction;
        bool hitPlayer;
        Transform body;

        protected override void Think(bool sees)
        {
            if (jump == Jump.No) base.Think(sees);
            else Leap();
        }

        protected override void Chase(bool sees)
        {
            var leap = Def.leap;
            if (sees && Time.time >= nextJump && DistanceToPlayer >= leap.minRange && DistanceToPlayer <= leap.maxRange
                && Mathf.Abs(Player.position.y - transform.position.y) < SameFloor)
            {
                Stop();
                (jump, began, nextJump) = (Jump.Duck, Time.time, Time.time + (float)leap.cooldown);
                Spawner.Act(this, "Charge", (float)leap.windup);
                return;
            }
            base.Chase(sees);
        }

        void Leap()
        {
            var leap = Def.leap;
            if (body == null) body = transform.Find("Body");
            float seconds = Time.time - began;
            if (jump == Jump.Duck)
            {
                Face(Player.position);
                if (seconds < leap.windup) return;
                direction = Flat(Player.position - transform.position) * 1.1f; // where you are now, and a little farther
                (jump, began, hitPlayer) = (Jump.Air, Time.time, false);
                Spawner.Act(this, "Attack", (float)leap.seconds);
                return;
            }
            float way = Mathf.Clamp01(seconds / (float)leap.seconds);
            Agent.Move(direction * (Time.deltaTime / (float)leap.seconds)); // stops at walls by itself
            body.localPosition = Vector3.up * (4 * (float)leap.height * way * (1 - way));
            if (!hitPlayer && DistanceToPlayer < HitDistance && Mathf.Abs(Player.position.y - body.position.y) < SameFloor)
            {
                hitPlayer = true;
                Spawner.HitTarget((float)leap.damage, transform.position);
                Spawner.Attacked(this);
            }
            if (way < 1) return;
            jump = Jump.No;
            Spawner.Effects.ShowSparks(transform.position + Vector3.up * 0.1f, Vector3.up, new Color(1, 0.8f, 0.4f), 8);
        }

        // Stunned in the air: it falls down.
        protected override void Stop()
        {
            base.Stop();
            jump = Jump.No;
            if (body != null) body.localPosition = Vector3.zero;
        }
    }
}
