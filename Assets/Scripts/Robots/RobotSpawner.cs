using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>Puts robots at their posts, brings them back after a while, and drops what they carried.</summary>
    public class RobotSpawner : MonoBehaviour
    {
        const float SafeDistance = 7; // nobody appears right next to you
        const float AwakeDistance = 55;

        [SerializeField] GameData data;
        [SerializeField] PlayerHealth player;
        [SerializeField] PlayerWeapon weapon;
        [SerializeField] PartSpawner parts;
        [SerializeField] ShotEffects effects;
        [SerializeField] WalkMap map;
        [SerializeField, Tooltip("How the eyes glow")] Material calm, angry;
        [SerializeField, Tooltip("Animated bodies. Kinds that are not in this list are made of simple shapes")] AnimatedModel[] looks = { };

        readonly System.Random random = new();
        readonly List<Robot> robots = new();
        readonly Dictionary<Robot, RobotPost> posts = new();
        readonly List<(RobotPost post, int group, float at)> waiting = new();
        RobotModels models;
        Transform decoy;
        bool isOn = true;
        WalkMap homeMap; // only while you are away on a visit
        HashSet<Robot> stayedHome;
        UnityEngine.SceneManagement.Scene here;
        float nextNap;

        public GameData Data => data;
        public PlayerHealth Player => player;
        public ShotEffects Effects => effects;
        public WalkMap Map => map;
        public RobotModels Models => models;
        /// <summary>Off: there are no robots at all.</summary>
        public bool IsOn
        {
            get => isOn;
            set
            {
                isOn = value;
                foreach (var robot in robots)
                {
                    robot.gameObject.SetActive(isOn);
                    if (isOn) robot.CalmDown();
                }
            }
        }

        /// <summary>Clouds that nobody can look through.</summary>
        public List<EffectArea> Smoke { get; } = new();
        /// <summary>Until then, the scanner shows robots through walls.</summary>
        public float ScanUntil { get; set; }
        public float ScanRange { get; set; }
        /// <summary>Whom the robots are after: you, or your hologram.</summary>
        public Transform Target => decoy != null ? decoy : player.transform;
        public RobotRules Rules => data.Combat.RobotRules;
        public IReadOnlyList<Robot> Robots => robots;
        public AnimatedModel[] Looks { get => looks; set => looks = value; }

        public event Action<Robot> Broken, AttackedPlayer, Alarmed, Calmed, MechWindup, MechCrash;
        public event Action<Boss> BossPhase;
        /// <summary>A robot fired one of its glowing shots.</summary>
        public event Action<Robot> Fired;
        /// <summary>Something exploded here.</summary>
        public event Action<Vector3> Exploded;
        /// <summary>A robot lost this much health.</summary>
        public event Action<Robot, float> Hurt;

        void Awake() =>
            models = new RobotModels(data.Models.Material, calm, angry, looks);

        // The map of a large mall takes a moment. The robots come when it is ready.
        IEnumerator Start()
        {
            while (!map.IsReady) yield return null;
            here = gameObject.scene;
            weapon.Noise += (place, range) => { if (isOn) foreach (var robot in robots) robot.Hear(place, range); };
            int group = 0;
            Vector3 start = player.transform.position;
            var easy = data.Combat.FirstFloor;
            foreach (var post in GetComponentsInChildren<RobotPost>())
            {
                int count = post.count;
                if (IsFirstFloor(post.transform.position))
                {
                    if (easy.without.Contains(post.kind) || (post.transform.position - start).magnitude < easy.farFromStart) continue;
                    count = Mathf.Min(count, easy.mostPerPlace);
                }
                for (int i = 0; i < count; i++) Spawn(post, group);
                group++;
            }
        }

        void Update()
        {
            if (!isOn) return;
            for (int i = waiting.Count - 1; i >= 0; i--)
            {
                var (post, group, at) = waiting[i];
                if (post.gameObject.scene != here || Time.time < at || (post.transform.position - player.transform.position).magnitude < SafeDistance) continue;
                waiting.RemoveAt(i);
                Spawn(post, group);
            }
            if (Time.time >= nextNap) LetSleep();
            foreach (var robot in robots)
                if (robot.isActiveAndEnabled) models.ShowMood(robot);
        }

        // Only the mall has floors. On a visit to another world nothing is easier.
        bool IsFirstFloor(Vector3 place) => homeMap == null && Mathf.Abs(place.y) < 2.5f;

        // Robots far away, or on another floor, sleep until you come closer. That saves a lot of work.
        void LetSleep()
        {
            nextNap = Time.time + 0.4f;
            Vector3 you = player.transform.position;
            foreach (var robot in robots)
            {
                Vector3 way = robot.transform.position - you;
                bool awake = robot.IsAngry || Mathf.Abs(way.y) < 6 && way.sqrMagnitude < AwakeDistance * AwakeDistance;
                if (robot.gameObject.activeSelf != awake) robot.gameObject.SetActive(awake);
            }
        }

        /// <summary>You went to another place. The robots at home sleep, and the ones that live there wake up.</summary>
        public IEnumerator Visit(WalkMap there)
        {
            foreach (var robot in robots) robot.CalmDown();
            stayedHome = new HashSet<Robot>(robots);
            (homeMap, map, here) = (map, there, there.gameObject.scene);
            while (there != null && !there.IsReady) yield return null;
            if (there == null) yield break; // you left again already
            int group = 1000;
            foreach (var post in there.GetComponentsInChildren<RobotPost>())
            {
                for (int i = 0; i < post.count; i++) Spawn(post, group);
                group++;
            }
        }

        public void EndVisit()
        {
            if (stayedHome == null) return;
            foreach (var robot in robots.Where(r => !stayedHome.Contains(r)).ToList())
            {
                posts.Remove(robot);
                robots.Remove(robot);
                models.Forget(robot);
                Destroy(robot.gameObject);
            }
            waiting.RemoveAll(w => w.post.gameObject.scene != gameObject.scene);
            (map, homeMap, stayedHome, here) = (homeMap, null, null, gameObject.scene);
        }

        void Spawn(RobotPost post, int group)
        {
            Vector2 aside = UnityEngine.Random.insideUnitCircle * (post.count > 1 ? 1.5f : 0.1f);
            var robot = Make(post.kind, post.transform.position + new Vector3(aside.x, 0, aside.y), post.transform.rotation, group);
            if (post.sight > 0) robot.Sight = post.sight;
            if (IsFirstFloor(post.transform.position)) robot.GetComponent<Health>().Setup(data.Combat, robot.Kind.hp * data.Combat.FirstFloor.hp, robot.Kind.armor);
            if (robot is Drone drone) (drone.Route, drone.Area) = (post.route, post.area);
            posts[robot] = post;
        }

        /// <summary>The boss calls some help. They come at once, and they don't come back when they are broken.</summary>
        public void CallHelp(Robot boss, string kind, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 aside = Quaternion.Euler(0, 360f * i / count, 0) * Vector3.forward * 3;
                Make(kind, boss.transform.position + aside, Quaternion.LookRotation(aside), boss.Group).StartChase();
            }
        }

        public void LostYou(Robot robot) => Calmed?.Invoke(robot);
        public void EnterPhase(Boss boss) => BossPhase?.Invoke(boss);

        Robot Make(string kind, Vector3 place, Quaternion turn, int group)
        {
            var def = data.Combat.Robot(kind);
            if (map.FindPlace(place, 3, map.TypeFor(def.flyHeight > 0 ? 0 : (float)def.radius), out var free)) place = free;

            var body = models.Build(kind, def);
            body.transform.SetParent(transform);
            body.transform.SetPositionAndRotation(place, turn);
            var robot = (Robot)body.AddComponent(kind switch
            {
                "drone" or "eyedrone" => typeof(Drone),
                "crawler" => typeof(Crawler),
                "walker" => typeof(Walker),
                "warden" => typeof(Warden),
                "terminator" => typeof(Terminator),
                "mech" => typeof(Mech),
                "janitor" => typeof(Janitor),
                _ when Human.Is(kind) => typeof(Human),
                _ => typeof(Robot)
            });
            robot.Setup(this, def, group);
            robot.name = def.name;
            robot.GetComponent<Health>().Hurt += (_, _) => models.Flash(robot);
            robots.Add(robot);
            body.SetActive(isOn);
            return robot;
        }

        /// <summary>One sees you: now the whole group comes.</summary>
        public void Alarm(Robot first)
        {
            if (!first.IsAngry) Alarmed?.Invoke(first);
            float alarm = (float)first.Kind.alertRadius; // a drone also calls all others to come and look
            foreach (var robot in robots)
                if (robot == first || robot.Group == first.Group) robot.StartChase();
                else if (alarm > 0 && (robot.transform.position - first.transform.position).magnitude < alarm)
                    robot.Hear(player.transform.position, float.MaxValue);
        }

        /// <summary>All robots whose body is within this distance.</summary>
        public List<Robot> Near(Vector3 center, float distance) => !isOn ? new List<Robot>() :
            robots.Where(r => (Closest(r, center) - center).sqrMagnitude <= distance * distance).ToList();

        // A robot that sleeps has no working collider. Unity then answers with "center" itself,
        // as if the robot stood right there, so its own place is used instead.
        static Vector3 Closest(Robot robot, Vector3 center) => robot.gameObject.activeInHierarchy
            ? robot.GetComponent<Collider>().ClosestPoint(center) : robot.transform.position;

        /// <summary>Like Near, but only robots on the same floor. For grenades and puddles.</summary>
        public List<Robot> InBlast(Vector3 center, float distance) => Near(center, distance).Where(r =>
        {
            Vector3 feet = r.transform.position + Vector3.up * 0.3f;
            return !IsBlocked(feet, new Vector3(feet.x, center.y + 0.3f, feet.z));
        }).ToList();

        /// <summary>Enemies that are no robots, like the monsters in the Backrooms.</summary>
        public List<Health> OtherEnemies { get; } = new();

        /// <summary>
        /// Set while you are in another world, where the map of the mall is wrong: from, goal -> the next point to walk to.
        /// </summary>
        public Func<Vector3, Vector3, Vector3> OtherWay { get; set; }

        /// <summary>What your turret and your vacuums can attack: robots in the mall, monsters in the Backrooms.</summary>
        public IEnumerable<Health> EnemiesNear(Vector3 center, float distance) => OtherWay == null
            ? Near(center, distance).Select(r => r.GetComponent<Health>())
            : OtherEnemies.Where(e => e != null && !e.IsDead && (e.transform.position - center).sqrMagnitude <= distance * distance);

        /// <summary>Everything your grenades and puddles can hurt.</summary>
        public List<Health> EnemiesInBlast(Vector3 center, float distance) => InBlast(center, distance).Select(r => r.GetComponent<Health>())
            .Concat(OtherEnemies.Where(e => e != null && !e.IsDead && (e.GetComponent<Collider>().ClosestPoint(center) - center).magnitude <= distance
                && !IsBlocked(center + Vector3.up * 0.3f, e.transform.position + Vector3.up))).ToList();

        /// <summary>A picture of you that all robots fall for.</summary>
        public void ShowDecoy(Vector3 place, Quaternion turn, float seconds)
        {
            if (decoy != null) Destroy(decoy.gameObject);
            decoy = models.BuildFriend("decoy").transform;
            decoy.SetPositionAndRotation(place, turn);
            Destroy(decoy.gameObject, seconds);
        }

        /// <summary>A robot hits what it is after. A hologram doesn't mind.</summary>
        public void HitTarget(float damage, Vector3 from, HitEffect effect = null)
        {
            if (decoy != null) return;
            if (IsFirstFloor(player.transform.position)) damage *= (float)data.Combat.FirstFloor.damage;
            player.Hit(damage, from, effect);
        }

        public void Shot(Robot robot) => Fired?.Invoke(robot);

        /// <summary>A rocket exploded. Behind a wall you are safe, and farther away it hurts less.</summary>
        public void Burst(Vector3 place, float radius, float damage, Color color)
        {
            effects.ShowFlash(place, color);
            for (int i = 0; i < 6; i++) effects.ShowSmoke(place + UnityEngine.Random.insideUnitSphere * 0.5f, new Color(0.35f, 0.32f, 0.3f, 0.5f));
            Exploded?.Invoke(place);
            Vector3 chest = player.transform.position + Vector3.up * 1.1f;
            float far = (chest - place).magnitude;
            if (far < radius && !IsBlocked(Vector3.MoveTowards(place, chest, 0.15f), chest)) HitTarget(damage * Mathf.Lerp(1, 0.4f, far / radius), place);
        }

        /// <summary>One movement of its body, if it has one with this name.</summary>
        public void Act(Robot robot, string clip, float seconds) => Move(robot, clip, seconds);

        /// <summary>True if a wall or a shelf is in between. Other robots don't count.</summary>
        public bool IsBlocked(Vector3 from, Vector3 to) =>
            Physics.Linecast(from, to, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && hit.collider.GetComponentInParent<Health>() == null;

        public void Attacked(Robot robot)
        {
            Move(robot, UnityEngine.Random.value < 0.6f ? "Punch" : "Kick", 0.6f);
            AttackedPlayer?.Invoke(robot);
        }

        public void WindingUp(Mech mech)
        {
            Move(mech, "Pickup", (float)mech.Kind.charge.windup); // it bends down before it runs
            MechWindup?.Invoke(mech);
        }

        public void Crash(Mech mech)
        {
            Move(mech, "HitRecieve_1", (float)mech.Kind.charge.crashStun);
            MechCrash?.Invoke(mech);
        }

        static void Move(Robot robot, string clip, float seconds)
        {
            var look = robot.GetComponentInChildren<RobotLook>();
            if (look != null) look.Play(clip, seconds);
        }

        public void WasHurt(Robot robot, float amount) => Hurt?.Invoke(robot, amount);

        public void Died(Robot robot)
        {
            if (posts.Remove(robot, out var post)) waiting.Add((post, robot.Group, Time.time + (float)(robot.Kind.respawnSeconds * (IsFirstFloor(post.transform.position) ? data.Combat.FirstFloor.respawn : 1))));
            robots.Remove(robot);
            models.Forget(robot);

            Vector3 middle = robot.GetComponentInChildren<Collider>().bounds.center;
            effects.ShowFlash(middle, new Color(1, 0.6f, 0.2f));
            effects.ShowSparks(middle, Vector3.up * 1.5f, new Color(1, 0.6f, 0.2f), 35);
            DropLoot(robot);
            Broken?.Invoke(robot);
            var look = robot.GetComponentInChildren<RobotLook>();
            if (robot.TryGetComponent(out RobotSway sway)) sway.Fall();
            else if (look != null) look.Fall();
            Destroy(robot.gameObject);
        }

        void DropLoot(Robot robot)
        {
            var drops = robot.Kind.drops;
            if (random.NextDouble() >= drops.chance) return;
            int count = random.Next(drops.count[0], drops.count[1] + 1);
            for (int i = 0; i < count; i++)
            {
                int tier = drops.quantumChance is double best
                    ? random.NextDouble() < best ? drops.tier[1] : drops.tier[0]
                    : random.Next(drops.tier[0], drops.tier[1] + 1);
                var fitting = data.Catalog.Parts.Where(p => p.lootable && p.tierMin <= tier && p.tierMax >= tier).ToList();
                if (fitting.Count == 0) continue;
                Vector3 place = robot.transform.position + new Vector3(UnityEngine.Random.value - 0.5f, 0, UnityEngine.Random.value - 0.5f) * 0.6f;
                if (map.FindPlace(place, 2, map.TypeFor(0), out var free)) place = free;
                place = Ground.Below(place);
                parts.Drop(new PartInstance(fitting[random.Next(fitting.Count)], tier, random.Next(20, 101)), place);
            }
        }

        void OnDestroy() => models?.Dispose();
    }
}
