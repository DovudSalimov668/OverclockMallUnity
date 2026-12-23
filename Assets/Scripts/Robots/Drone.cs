using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// The security drone flies around the hall. It only sees what is in front of it, but when it
    /// finds you it calls all robots nearby. Then it stays seven meters away and shoots its taser.
    /// </summary>
    public class Drone : Robot
    {
        const float RunningFactor = 0.6f, FarFactor = 0.5f; // harder to hit: runners, and people far away

        int next, side = 1;
        float turnAt, height;
        Vector3 goal, velocity;

        /// <summary>The points it flies to, one after the other.</summary>
        public Vector3[] Route { get; set; } = { };
        /// <summary>It never leaves this box, and what happens outside is none of its business.</summary>
        public Bounds Area { get; set; }

        bool IsInside(Vector3 place) => Area.size == Vector3.zero || Area.Contains(place);

        protected override Vector3 Eyes => transform.position;

        public override void Setup(RobotSpawner spawner, RobotDef def, int group)
        {
            base.Setup(spawner, def, group);
            height = Home.y + (float)def.flyHeight;
            transform.position += Vector3.up * (float)def.flyHeight;
            goal = transform.position;
        }

        protected override bool CanSeePlayer() => IsInside(Player.position + Vector3.up) && base.CanSeePlayer();

        protected override void Patrol()
        {
            Now = State.Patrol;
            if (Route.Length > 0) GoTo(Route[next++ % Route.Length], Def.walkSpeed);
        }

        protected override void Think(bool sees)
        {
            base.Think(sees);
            // Fly smoothly, and never through a wall or a pillar.
            float speed = (float)(Now == State.Chase ? Def.chaseSpeed : Def.walkSpeed) * Health.SpeedFactor;
            Vector3 way = goal - transform.position;
            velocity = Vector3.MoveTowards(velocity, Vector3.ClampMagnitude(way * 1.5f, speed), 7 * Time.deltaTime);
            Vector3 step = velocity * Time.deltaTime;
            if (Physics.SphereCast(transform.position, (float)Def.radius, step.normalized, out var hit, step.magnitude + 0.1f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<Health>() == null)
            {
                step = Vector3.ProjectOnPlane(step, hit.normal); // slide along it
                velocity = Vector3.ProjectOnPlane(velocity, hit.normal) + hit.normal * 0.5f;
                side = -side;
            }
            transform.position += step;
            if (Now != State.Chase) Face(transform.position + velocity);
        }

        protected override void GoTo(Vector3 place, double speed)
        {
            place.y = height + Mathf.Sin(Time.time * 1.7f) * 0.12f; // it bobs a little
            goal = IsInside(place) ? place : Area.ClosestPoint(place);
        }

        protected override void Chase(bool sees)
        {
            base.Chase(sees);
            if (Now != State.Chase) return;
            Face(Player.position);
            if (Time.time > turnAt)
            {
                turnAt = Time.time + Random.Range(1.5f, 3.5f);
                side = -side;
            }
            // Circle around you.
            Vector3 away = Flat(transform.position - Player.position).normalized;
            GoTo(Player.position + away * (float)Def.keepAway + Vector3.Cross(Vector3.up, away) * (side * 3), Def.chaseSpeed);
        }

        protected override void Attack()
        {
            var attack = Def.attack;
            float chance = (float)attack.accuracy * Mathf.Lerp(1, FarFactor, DistanceToPlayer / (float)attack.range);
            if (Flat(Spawner.Player.Speed).magnitude > 5.5f) chance *= RunningFactor;
            bool hits = Random.value < chance;
            Vector3 chest = Player.position + Vector3.up * 1.1f, muzzle = transform.position + transform.forward * 0.3f;
            if (!hits) chest += Random.onUnitSphere * 0.9f;
            Spawner.Effects.ShowBeam(muzzle, chest, new Color(0.4f, 0.8f, 1));
            Spawner.Effects.ShowFlash(muzzle, new Color(0.4f, 0.8f, 1));
            if (hits) Spawner.HitTarget((float)attack.damage, transform.position, attack.Effect);
            Spawner.Attacked(this);
        }

        protected override void Stop() => velocity = Vector3.zero;
        protected override bool Arrived => Flat(goal - transform.position).magnitude < 0.8f;
    }
}
