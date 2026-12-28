using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace OverclockMall
{
    /// <summary>A robot on your side: a small turret that stands still, or a vacuum that runs and bites.</summary>
    public class Helper : MonoBehaviour
    {
        const float TurretRange = 14, BiteRange = 0.8f, Speed = 6, HuntRange = 16, FollowDistance = 2.5f;

        RobotSpawner robots;
        ShotEffects effects;
        NavMeshAgent agent; // only the vacuums in the mall have one
        bool canWalk;
        Vector3 step;
        Transform spinning;
        float until, nextAttack, nextPath, damage, rate;

        public static void Turret(RobotSpawner robots, ShotEffects effects, Vector3 place, Quaternion turn, float seconds, float damage, float rate) =>
            Make("Turret", "turret", robots, effects, place, turn, seconds, damage, rate);

        public static void Vacuum(RobotSpawner robots, ShotEffects effects, Vector3 place, float seconds, float damage)
        {
            var helper = Make("Vacuum Buddy", "vacuum", robots, effects, place, Quaternion.identity, seconds, damage, 2);
            (helper.canWalk, helper.step) = (true, place);
            if (robots.OtherWay != null) return; // the Backrooms have no map for agents, see Walk
            helper.gameObject.SetActive(false);
            helper.agent = helper.gameObject.AddComponent<NavMeshAgent>();
            helper.agent.agentTypeID = robots.Map.TypeFor(0);
            helper.agent.radius = 0.3f;
            helper.agent.height = 0.4f;
            helper.agent.speed = Speed;
            helper.agent.acceleration = 25;
            helper.agent.angularSpeed = 500;
            helper.agent.stoppingDistance = 0.6f;
            helper.gameObject.SetActive(true);
        }

        static Helper Make(string name, string look, RobotSpawner robots, ShotEffects effects, Vector3 place, Quaternion turn, float seconds, float damage, float rate)
        {
            var helper = robots.Models.BuildFriend(look).AddComponent<Helper>();
            helper.name = name;
            helper.transform.SetPositionAndRotation(place, turn);
            (helper.robots, helper.effects, helper.until, helper.damage, helper.rate) = (robots, effects, Time.time + seconds, damage, rate);
            helper.spinning = helper.transform.Find("Spinning");
            effects.ShowSparks(place + Vector3.up * 0.3f, Vector3.up, new Color(0.4f, 1, 0.5f), 15);
            return helper;
        }

        void Update()
        {
            if (Time.time > until)
            {
                effects.ShowSparks(transform.position + Vector3.up * 0.3f, Vector3.up, new Color(0.4f, 1, 0.5f), 15);
                Destroy(gameObject);
                return;
            }
            if (spinning != null) spinning.Rotate(0, 900 * Time.deltaTime, 0);

            Vector3 eyes = transform.position + Vector3.up * 0.6f;
            var target = robots.EnemiesNear(transform.position, canWalk ? HuntRange : TurretRange)
                .Where(r => !robots.IsBlocked(eyes, Middle(r)))
                .OrderBy(r => (r.transform.position - transform.position).sqrMagnitude).FirstOrDefault();
            if (canWalk) Walk(target);
            else if (target != null) transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(Flat(target.transform.position - transform.position)), 400 * Time.deltaTime);
            if (target == null || Time.time < nextAttack) return;

            if (!canWalk)
            {
                Vector3 muzzle = eyes + transform.forward * 0.3f;
                effects.ShowBeam(muzzle, Middle(target), new Color(0.4f, 1, 0.5f), 0.02f);
                effects.ShowFlash(muzzle, new Color(0.4f, 1, 0.5f));
            }
            // It can't reach a drone under the ceiling.
            else if ((target.GetComponent<Collider>().ClosestPoint(transform.position) - transform.position).magnitude > BiteRange) return;
            nextAttack = Time.time + 1 / Mathf.Max(0.2f, rate);
            effects.ShowSparks(Middle(target), Vector3.up, new Color(0.4f, 1, 0.5f), 4);
            target.Hit(damage, transform.position);
        }

        void Walk(Health target)
        {
            if (agent == null)
            {
                Roll(target);
                return;
            }
            if (Time.time < nextPath || !agent.isOnNavMesh) return;
            nextPath = Time.time + 0.25f;
            Transform you = robots.Player.transform;
            agent.SetDestination(target != null && !(target.TryGetComponent<Robot>(out var robot) && robot.Kind.flyHeight != 0) ? target.transform.position
                : you.position - you.forward * FollowDistance);
        }

        // From cell to cell of the maze, to the monster or back to you.
        void Roll(Health target)
        {
            if (robots.OtherWay == null) return; // you are on your way home
            Vector3 goal = target != null ? target.transform.position : robots.Player.transform.position;
            if (Flat(goal - transform.position).magnitude < (target != null ? BiteRange * 0.8f : FollowDistance)) return;
            if (Time.time >= nextPath)
            {
                nextPath = Time.time + 0.25f;
                step = robots.OtherWay(transform.position, goal);
            }
            step.y = transform.position.y;
            Vector3 way = step - transform.position;
            if (way.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), 500 * Time.deltaTime);
            transform.position = Vector3.MoveTowards(transform.position, step, Speed * Time.deltaTime);
        }

        static Vector3 Middle(Health enemy) => enemy.GetComponent<Collider>().bounds.center;
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z) + Vector3.forward * 0.0001f;
    }
}
