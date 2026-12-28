using System;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>A shot that really flies: a disk, an arrow, a small drone or a glowing ball.</summary>
    public class Projectile : MonoBehaviour
    {
        const float Radius = 0.08f, StickSeconds = 12;

        Vector3 velocity;
        float gravity, dieAt, homing, turned;
        Action<RaycastHit?, Vector3> landed;

        /// <summary>A throwing star turns this many degrees per second and stays where it hits.</summary>
        public float Spin { get; set; }

        /// <summary>A grenade turns over and over, and is gone when it lands. In degrees per second.</summary>
        public float Tumble { get; set; }

        /// <summary>"landed" gets what it hit, or null if it flew until its time was up.</summary>
        public void Launch(Vector3 velocity, ProjectileDef def, Action<RaycastHit?, Vector3> landed)
        {
            this.velocity = velocity;
            this.landed = landed;
            gravity = (float)def.gravity;
            homing = (float)def.homing;
            dieAt = Time.time + (float)def.lifetime;
            Aim();
        }

        void Aim()
        {
            transform.rotation = Quaternion.LookRotation(velocity);
            if (Tumble != 0)
            {
                turned += Tumble * Time.deltaTime;
                transform.rotation *= Quaternion.Euler(0, -90, 0) * Quaternion.Euler(0, 0, -turned); // these models point to the right
                return;
            }
            if (Spin == 0) return;
            turned += Spin * Time.deltaTime;
            transform.rotation *= Quaternion.Euler(72, 14, 0) * Quaternion.Euler(0, 0, turned);
        }

        void Update()
        {
            if (Time.deltaTime == 0) return; // the pause menu is open
            velocity += Vector3.down * (gravity * Time.deltaTime);
            if (homing > 0) Steer();
            Vector3 step = velocity * Time.deltaTime;
            // Look along the whole way of this frame. A fast shot would jump through thin walls otherwise.
            if (Physics.SphereCast(transform.position, Radius, step.normalized, out var hit, step.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) Land(hit, hit.point);
            else if (Time.time >= dieAt) Land(null, transform.position);
            else
            {
                transform.position += step;
                Aim();
            }
        }

        // Small drones turn toward the closest robot in front of them.
        void Steer()
        {
            const float sight = 12;
            Health best = null;
            float bestAngle = 60;
            foreach (var near in Physics.OverlapSphere(transform.position, sight, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                float angle = Vector3.Angle(velocity, near.bounds.center - transform.position);
                if (angle > bestAngle || near.GetComponentInParent<Health>() is not Health target || target == null) continue;
                (best, bestAngle) = (target, angle);
            }
            if (best == null) return;
            Vector3 way = best.GetComponent<Collider>().bounds.center - transform.position;
            velocity = Vector3.RotateTowards(velocity, way.normalized * velocity.magnitude, homing * Time.deltaTime, 0);
        }

        void Land(RaycastHit? hit, Vector3 position)
        {
            landed(hit, position);
            if (Spin == 0 || hit is not { } wall)
            {
                Destroy(gameObject);
                return;
            }
            // One point goes into the wall, or into the robot, which then carries it around.
            transform.SetPositionAndRotation(position + wall.normal * 0.035f, Quaternion.LookRotation(Vector3.Cross(wall.normal, Vector3.up + transform.right * 0.3f), wall.normal) * Quaternion.Euler(0, 0, UnityEngine.Random.Range(-25, 25)));
            if (wall.collider.GetComponentInParent<Health>() is { } target && target != null) transform.SetParent(wall.collider.transform, true);
            enabled = false;
            Destroy(gameObject, StickSeconds);
        }
    }
}
