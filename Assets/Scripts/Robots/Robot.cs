using UnityEngine;
using UnityEngine.AI;

namespace OverclockMall
{
    /// <summary>
    /// A robot does one thing at a time: stand around, patrol, look for a noise, or chase you.
    /// That is called a state machine. The kinds of robots change single steps of it.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class Robot : MonoBehaviour
    {
        protected enum State { Idle, Patrol, Alert, Chase }

        const float PlayerRadius = 0.35f, EyeShare = 0.85f; // the eyes are near the top

        protected State Now { get; set; }
        protected RobotSpawner Spawner { get; private set; }
        protected RobotDef Def { get; private set; }
        protected NavMeshAgent Agent { get; private set; } // Unity's pathfinder: give it a goal and it walks there
        protected Health Health { get; private set; }
        protected Vector3 Home { get; private set; }

        float until, nextAttack, nextPath, reactAt, sawPlayerAt;
        Vector3 lastSeen;
        bool noticed;

        /// <summary>How far it sees, in meters.</summary>
        public float Sight { get; set; }
        /// <summary>Robots of the same group help each other.</summary>
        public int Group { get; private set; }
        public RobotDef Kind => Def;
        public bool IsAngry => Now == State.Chase;
        protected Transform Player => Spawner.Target;
        /// <summary>2 = it hits twice as often.</summary>
        protected virtual float RateFactor => 1;
        protected virtual float MemoryFactor => 1; // how long it keeps coming after it lost sight of you
        protected virtual Vector3 Eyes => transform.position + Vector3.up * ((float)Def.height * EyeShare);
        protected float DistanceToPlayer => Flat(Player.position - transform.position).magnitude;

        public virtual void Setup(RobotSpawner spawner, RobotDef def, int group)
        {
            Spawner = spawner;
            Def = def;
            Group = group;
            Sight = (float)def.sight;
            Home = transform.position;
            Health = GetComponent<Health>();
            Health.Setup(spawner.Data.Combat, def.hp, def.armor);
            Health.Hurt += (amount, from) =>
            {
                Spawner.WasHurt(this, amount);
                Provoke(from);
            };
            Health.Died += () => Spawner.Died(this);

            if (def.flyHeight == 0) AddAgent();
            Wait();
        }

        void AddAgent()
        {
            // It looks for its map at once, so it must know which one before it wakes up.
            gameObject.SetActive(false);
            Agent = gameObject.AddComponent<NavMeshAgent>();
            Agent.agentTypeID = Spawner.Map.TypeFor((float)Def.radius);
            Agent.radius = (float)Def.radius;
            Agent.height = (float)Def.height;
            if (Def.width > 0) GetComponent<BoxCollider>().size = new Vector3((float)Def.width, (float)Def.height, (float)Def.width);
            Agent.acceleration = 18;
            Agent.angularSpeed = 400;
            Agent.stoppingDistance = (float)Def.attack.range * 0.6f;
            gameObject.SetActive(true);
        }

        void Update()
        {
            if (Time.deltaTime == 0 || Health.IsDead) return; // paused or already broken
            if (Health.IsStunned)
            {
                Stop();
                return;
            }
            bool sees = !Spawner.Player.IsDead && CanSeePlayer();
            if (sees) Notice();
            else noticed = false;
            Think(sees);
        }

        protected virtual void Think(bool sees)
        {
            if (Now == State.Chase) Chase(sees);
            else if (Now == State.Idle && Time.time >= until) Patrol();
            else if (Now == State.Patrol && Arrived) Wait();
            else if (Now == State.Alert && Arrived && until == 0) until = Time.time + (float)Spawner.Rules.searchSeconds; // look around
            else if (Now == State.Alert && until > 0 && Time.time >= until) GoHome();
        }

        // Nobody reacts at once. Without this short wait, robots feel unfair.
        void Notice()
        {
            sawPlayerAt = Time.time;
            lastSeen = Player.position;
            if (Now == State.Chase) return;
            if (!noticed) reactAt = Time.time + (float)Spawner.Rules.reactionSeconds;
            noticed = true;
            if (Time.time >= reactAt) Spawner.Alarm(this);
        }

        protected virtual void Chase(bool sees)
        {
            if (Spawner.Player.IsDead || Time.time > sawPlayerAt + Spawner.Rules.loseSightSeconds * MemoryFactor || Flat(transform.position - Home).magnitude > Def.leash)
            {
                if (Spawner.Player.IsDead) GoHome();
                else Search(lastSeen);
                return;
            }
            GoTo(sees ? Player.position : lastSeen, Def.chaseSpeed);
            bool inReach = sees && DistanceToPlayer <= Def.attack.range + PlayerRadius;
            if (inReach) Face(Player.position);
            if (inReach && Time.time >= nextAttack)
            {
                nextAttack = Time.time + 1 / ((float)Def.attack.rate * RateFactor);
                Attack();
            }
        }

        protected virtual void Attack()
        {
            Spawner.HitTarget((float)Def.attack.damage, transform.position, Def.attack.Effect);
            Spawner.Attacked(this);
        }

        /// <summary>Someone of the group saw you.</summary>
        public virtual void StartChase()
        {
            if (Now == State.Chase || Health.IsDead) return;
            Now = State.Chase;
            sawPlayerAt = Time.time;
            lastSeen = Player.position;
            nextAttack = Mathf.Max(nextAttack, Time.time + 0.3f);
        }

        /// <summary>Forgets you and starts from the beginning.</summary>
        public void CalmDown()
        {
            noticed = false;
            Stop();
            Wait();
        }

        // Being shot skips the reaction time.
        void Provoke(Vector3 from)
        {
            if (Now == State.Chase || Spawner.Player.IsDead) return;
            lastSeen = from;
            Spawner.Alarm(this);
        }

        /// <summary>Something was loud over there. Robots with good ears hear it from farther away.</summary>
        public virtual void Hear(Vector3 place, float range)
        {
            if (Now == State.Chase || Health.IsDead || Flat(place - transform.position).magnitude > range * Def.hearing) return;
            Search(place);
        }

        protected virtual void Search(Vector3 place)
        {
            if (Now == State.Chase) Spawner.LostYou(this);
            Now = State.Alert;
            until = 0;
            nextPath = 0;
            GoTo(place, Def.walkSpeed * 1.4);
        }

        protected void Wait()
        {
            Now = State.Idle;
            var seconds = Spawner.Rules.idleSeconds;
            until = Time.time + Random.Range((float)seconds[0], (float)seconds[1]);
        }

        protected virtual void Patrol()
        {
            Vector2 way = Random.insideUnitCircle * (float)Def.patrolRadius;
            Now = State.Patrol;
            nextPath = 0;
            GoTo(Home + new Vector3(way.x, 0, way.y), Def.walkSpeed);
        }

        void GoHome()
        {
            if (Now == State.Chase) Spawner.LostYou(this);
            Now = State.Patrol;
            nextPath = 0;
            GoTo(Home, Def.walkSpeed);
        }

        protected virtual bool CanSeePlayer()
        {
            if (Spawner.Player.IsSafe) return false;
            Vector3 chest = Player.position + Vector3.up * 1.1f, way = chest - Eyes;
            if (way.magnitude > Sight) return false;
            if (Def.fov < 360 && Vector3.Angle(transform.forward, Flat(way)) > Def.fov / 2) return false;
            foreach (var cloud in Spawner.Smoke)
                if (cloud.Hides(Eyes, chest)) return false;
            return !Spawner.IsBlocked(Eyes, chest);
        }

        /// <summary>Something pushes it aside. One that walks stays on its map.</summary>
        public void Shove(Vector3 way)
        {
            if (Agent == null) transform.position += way;
            else if (Agent.isOnNavMesh) Agent.Move(way);
        }

        // Finding a path costs time, so not in every frame.
        protected virtual void GoTo(Vector3 goal, double speed)
        {
            Agent.speed = (float)speed * Health.SpeedFactor;
            if (Time.time < nextPath || !Agent.isOnNavMesh) return;
            nextPath = Time.time + (float)Spawner.Rules.repathSeconds * (Now == State.Chase ? 0.4f : 1);
            // The goal may be inside a shelf. Then take the closest free place.
            if (Spawner.Map.FindPlace(goal, 3, Agent.agentTypeID, out var free)) goal = free;
            Agent.isStopped = false;
            Agent.SetDestination(goal);
        }

        protected virtual void Stop()
        {
            if (!Agent.isOnNavMesh) return;
            Agent.isStopped = true;
            Agent.velocity = Vector3.zero;
            nextPath = 0;
        }

        protected void Face(Vector3 point)
        {
            Vector3 way = Flat(point - transform.position);
            if (way.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), 360 * Time.deltaTime);
        }

        protected virtual bool Arrived => !Agent.isOnNavMesh || !Agent.pathPending && Agent.remainingDistance <= Agent.stoppingDistance + 0.1f;

        /// <summary>The same way, but up to so many degrees off. Nobody aims perfectly.</summary>
        protected static Vector3 Spread(Vector3 way, float degrees) => Quaternion.RotateTowards(Quaternion.identity, Random.rotation, Random.value * degrees) * way;

        protected static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);
    }
}
