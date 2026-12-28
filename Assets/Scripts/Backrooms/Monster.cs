using System;
using UnityEngine;

namespace OverclockMall.Backrooms
{
    /// <summary>
    /// It wanders through the maze, listens and looks for you. When it sees you, it hunts you until
    /// it has not seen you for a while. It walks from cell to cell, so it never gets stuck.
    /// </summary>
    [RequireComponent(typeof(MonsterBody))]
    public partial class Monster : MonoBehaviour
    {
        const float Reach = 1.1f, SightAngle = 75, GiveUpSeconds = 7, WanderSpeed = 2.1f, CuriousSpeed = 3.6f;

        [SerializeField] AudioSource voice, steps;
        [SerializeField, Tooltip("One of them is picked when it sees you")] AudioClip[] screams;
        [SerializeField] AudioClip[] footsteps;

        public MonsterKind Kind { get; private set; }
        public bool IsHunting { get; private set; }
        /// <summary>For the statue: it can't move while you look at it.</summary>
        public bool IsSeen { get; private set; }
        public event Action<Monster> Noticed, Caught;

        Maze maze;
        PlayerBody player;
        MonsterBody body;
        Vector2Int goal;
        Vector3 way;
        float speed, sight, lostFor, stunnedUntil, nextStep, moved, suspicion;
        bool isEager, isCurious;

        public void Setup(Maze maze, PlayerBody player, LevelLook look, Vector2Int cell, float speedFactor)
        {
            (this.maze, this.player, Kind, goal) = (maze, player, look.monster, cell);
            speed = look.monsterSpeed * speedFactor * 0.9f; // a little slower than you when you run
            sight = Kind switch { MonsterKind.Smiler => 15, MonsterKind.Hound => 20, MonsterKind.Statue => 26, _ => 18 };
            isEager = look.isChase;
            transform.position = Maze.Middle(cell);
            body = GetComponent<MonsterBody>();
            body.Build(Kind, Mathf.Min(look.height - 0.15f, 2.75f));
        }

        public float Distance => Vector3.Distance(transform.position, player.transform.position);

        /// <summary>The flashlight can hold it back for a moment, but only from close by.</summary>
        public void Stun(float seconds) => stunnedUntil = Mathf.Max(stunnedUntil, Time.time + seconds);

        /// <summary>It forgets you, and goes on somewhere else.</summary>
        public void SendTo(Vector2Int cell)
        {
            transform.position = Maze.Middle(cell);
            goal = cell;
            IsHunting = isCurious = false;
            suspicion = 0;
        }

        /// <summary>A noise from far away. It comes to look, but it does not know who made it.</summary>
        public void Hear(Vector3 noise)
        {
            if (IsHunting) return;
            goal = maze.CellAt(noise);
            isCurious = true;
        }

        void Update()
        {
            if (diedAt >= 0) { LieDown(); return; }
            if (player == null || player.IsCaught) return;
            float distance = Distance;
            bool sees = Sees(distance);
            IsSeen = Kind == MonsterKind.Statue && player.CanSee(transform.position + Vector3.up * 1.4f) && maze.IsClear(player.transform.position, transform.position);
            // It needs a moment to understand what it sees. Close by it is quicker.
            suspicion = Mathf.Clamp01(suspicion + Time.deltaTime * (sees ? distance < 5 ? 2 : 0.8f : -0.4f));
            if ((sees && (IsHunting || suspicion >= 1)) || isEager) Notice();
            else if (IsHunting && (lostFor += Time.deltaTime) > GiveUpSeconds) IsHunting = false;

            Vector3 before = transform.position;
            bool canWalk = !IsFighter || !Health.IsStunned && strikesAt < 0 && (distance > StopAt || !IsHunting);
            if (canWalk && Time.time >= stunnedUntil && !IsSeen) Walk(sees && distance < 7);
            moved = Mathf.Lerp(moved, (transform.position - before).magnitude / Mathf.Max(Time.deltaTime, 0.001f), Time.deltaTime * 8);
            body.Animate(moved, IsHunting, player.Eyes.position);
            Step();
            if (IsFighter) Strike(distance);
            else if (distance < Reach && !player.IsSafe && Time.time >= stunnedUntil && !IsSeen) Caught?.Invoke(this);
        }

        bool Sees(float distance)
        {
            if (distance > sight || player.IsSafe) return false;
            // Behind its back it only hears you: running is loud, walking slowly is not.
            float hears = player.IsRunning ? 11 : player.IsMoving ? 4 : 1.5f;
            if (distance < hears && (distance < 5 || IsHunting)) return maze.IsClear(transform.position, player.transform.position) || distance < 3;
            if (!IsHunting && Vector3.Angle(transform.forward, player.transform.position - transform.position) > SightAngle) return false;
            // In the dark you are hard to find, unless your flashlight is on.
            if (!player.LightIsOn && !IsHunting && distance > sight * 0.45f) return false;
            return maze.IsClear(transform.position, player.transform.position);
        }

        void Notice()
        {
            lostFor = 0;
            if (IsHunting) return;
            IsHunting = true;
            Noticed?.Invoke(this);
            if (screams.Length > 0) voice.PlayOneShot(screams[UnityEngine.Random.Range(0, screams.Length)]);
        }

        void Walk(bool straight)
        {
            var here = maze.CellAt(transform.position);
            Vector3 target;
            if (straight) target = player.transform.position; // no corners between us
            else
            {
                if (IsHunting) goal = maze.CellAt(player.transform.position);
                else if (here == goal) (goal, isCurious) = (NewGoal(here), false);
                target = here == goal ? (IsHunting ? player.transform.position : Maze.Middle(here)) : Maze.Middle(maze.Next(here, goal));
                // First to the middle of this cell, or it would cut through the corner of a wall.
                Vector3 middle = Maze.Middle(here), next = target - middle, off = transform.position - middle;
                off.y = 0;
                if (here != goal && Mathf.Abs(Vector3.Dot(off, new Vector3(next.z, 0, -next.x).normalized)) > 1.1f) target = middle;
            }
            way = target - transform.position;
            way.y = 0;
            if (way.sqrMagnitude < 0.01f) return;
            float pace = (IsHunting ? speed : isCurious ? CuriousSpeed : WanderSpeed) * (IsFighter ? Health.SpeedFactor : 1);
            transform.position += Vector3.ClampMagnitude(way.normalized * (pace * Time.deltaTime), way.magnitude);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), 400 * Time.deltaTime);
        }

        // It knows roughly where you are. That keeps it near you, and the level exciting.
        Vector2Int NewGoal(Vector2Int here)
        {
            var near = maze.CellAt(player.transform.position) + new Vector2Int(UnityEngine.Random.Range(-4, 5), UnityEngine.Random.Range(-4, 5));
            return maze.Contains(near) && near != here ? near : new Vector2Int(UnityEngine.Random.Range(0, maze.Width), UnityEngine.Random.Range(0, maze.Depth));
        }

        void Step()
        {
            if (moved < 0.3f || Kind == MonsterKind.Smiler || Time.time < nextStep || footsteps.Length == 0) return;
            nextStep = Time.time + 1.3f / Mathf.Max(moved, 1.2f);
            steps.pitch = Kind == MonsterKind.Hound ? 1.2f : 0.6f;
            steps.PlayOneShot(footsteps[UnityEngine.Random.Range(0, footsteps.Length)]);
        }
    }
}
