using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// A glowing shot of a robot. It is slow enough to see and to step aside. Rockets are bolts too:
    /// they turn after you, and they explode.
    /// </summary>
    public class Bolt : MonoBehaviour
    {
        const float LifeSeconds = 5, HitDistance = 0.42f, GiveUp = 3.5f; // so close to you, a rocket can't turn anymore

        RobotSpawner robots;
        RobotDef.BoltDef def;
        Vector3 velocity, start;
        Color color;
        float dieAt;

        Vector3 Chest => robots.Target.position + Vector3.up * 1.1f;

        public static void Fire(RobotSpawner robots, Vector3 from, Vector3 way, RobotDef.BoltDef def, Color color, float size)
        {
            // It borrows the look of your own shots, but not their way to fly.
            var shot = robots.Effects.MakeShot("ball", color, from);
            shot.enabled = false;
            shot.transform.localScale = Vector3.one * size;
            var trail = shot.GetComponent<TrailRenderer>();
            (trail.startWidth, trail.time) = (0.13f * size, def.homing > 0 ? 0.45f : 0.16f);

            var bolt = shot.gameObject.AddComponent<Bolt>();
            (bolt.robots, bolt.def, bolt.velocity, bolt.start, bolt.color) = (robots, def, way.normalized * (float)def.speed, from, color);
            bolt.dieAt = Time.time + LifeSeconds;
            robots.Effects.ShowFlash(from, color);
        }

        void Update()
        {
            if (Time.deltaTime == 0) return;
            if (def.homing > 0 && (Chest - transform.position).magnitude > GiveUp)
                velocity = Vector3.RotateTowards(velocity, (Chest - transform.position).normalized * velocity.magnitude, (float)def.homing * Time.deltaTime, 0);

            Vector3 from = transform.position, step = velocity * Time.deltaTime;
            // How close does it come to you on the way of this frame?
            Vector3 you = robots.Player.transform.position;
            float along = Mathf.Clamp01(Vector3.Dot(you + Vector3.up - from, step) / step.sqrMagnitude);
            Vector3 here = from + step * along;
            var middle = new Vector3(you.x, Mathf.Clamp(here.y, you.y + 0.2f, you.y + 1.7f), you.z);
            if ((here - middle).magnitude < HitDistance)
            {
                if (def.radius == 0) robots.HitTarget((float)def.damage, start);
                Land(here);
            }
            else if (Physics.Raycast(from, step.normalized, out var hit, step.magnitude + 0.08f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<Health>() == null) Land(hit.point);
            else if (Time.time >= dieAt) Land(from);
            else transform.position += step;
        }

        void Land(Vector3 place)
        {
            bool explodes = def.radius > 0;
            robots.Effects.ShowSparks(place, -velocity.normalized, color, explodes ? 45 : 8);
            if (explodes) robots.Burst(place, (float)def.radius, (float)def.damage, color);
            Destroy(gameObject);
        }
    }
}
