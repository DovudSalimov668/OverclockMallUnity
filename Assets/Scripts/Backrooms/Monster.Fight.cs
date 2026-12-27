using System;
using UnityEngine;

namespace OverclockMall.Backrooms
{
    /// <summary>The part of the monster that fights: only when you come from the mall with your weapons.</summary>
    public partial class Monster
    {
        const float StrikeReach = 1.9f, StopAt = 1.25f, WindUp = 0.45f, Pause = 1.3f, FallSeconds = 0.6f, LieSeconds = 3;

        PlayerHealth prey;
        float strikesAt = -1, nextStrike, diedAt = -1, lunge, flinch;
        Quaternion stood;

        /// <summary>Null when it can't be hurt, as in the story of the main menu.</summary>
        public Health Health { get; private set; }
        public bool IsFighter => Health != null;
        public bool IsDead => IsFighter && Health.IsDead;
        /// <summary>How tall it is, for the numbers that fly out of it.</summary>
        public float Tall { get; private set; }
        public event Action<Monster, float> WasHurt;
        public event Action<Monster> Died, Raged;
        /// <summary>Below half of its life it gets faster and hits more often.</summary>
        public bool IsRaging { get; private set; }
        public string Title => (Kind switch
        {
            MonsterKind.Smiler => "THE SMILER",
            MonsterKind.Hound => "THE HOUND",
            MonsterKind.Guest => "THE LAST GUEST",
            MonsterKind.Statue => "THE PALE ONE",
            _ => "THE SKINLESS"
        }) + (IsRaging ? "   ·   2/2  RAGE" : "   ·   1/2  HUNT");

        /// <summary>How much life it has, and how hard it hits.</summary>
        static (float life, float damage) Strength(MonsterKind kind) => kind switch
        {
            MonsterKind.Smiler => (220, 14),
            MonsterKind.Hound => (240, 16),
            MonsterKind.Guest => (300, 18),
            MonsterKind.Statue => (420, 26),
            _ => (380, 22)
        };

        /// <summary>From now on every weapon hurts it, and it takes your health.</summary>
        public void Arm(PlayerHealth you, CombatData rules, int level)
        {
            prey = you;
            bool isLow = Kind == MonsterKind.Hound;
            Tall = isLow ? 1.1f : 1.9f;
            var shape = gameObject.AddComponent<CapsuleCollider>();
            (shape.radius, shape.height, shape.center) = (0.42f, Tall, Vector3.up * (Tall / 2));
            var solid = gameObject.AddComponent<Rigidbody>(); // it moves by itself, but shots and blades must find it
            solid.isKinematic = true;
            Health = gameObject.AddComponent<Health>();
            Health.Setup(rules, Strength(Kind).life * (1 + Mathf.Min(level, 9 + (level - 9) * 0.2f) * 0.12f), 0);
            Health.Hurt += (amount, _) =>
            {
                WasHurt?.Invoke(this, amount);
                if (amount > 3) flinch = 1; // not for every bit of fire
                if (!Health.IsDead && !IsRaging && Health.Current < Health.Max / 2) Rage();
                if (!Health.IsDead) (suspicion, lostFor, IsHunting) = (1, 0, true); // now it knows where you are
            };
            Health.Died += Fall;
        }

        void Rage()
        {
            IsRaging = true;
            speed *= 1.2f;
            nextStrike = Time.time + 0.8f; // it screams first, that is your chance
            if (screams.Length > 0) voice.PlayOneShot(screams[UnityEngine.Random.Range(0, screams.Length)]);
            Raged?.Invoke(this);
        }

        // Close enough: it stops, raises its claws and strikes. Step back in time, and it misses.
        void Strike(float distance)
        {
            bool isStunned = Health.IsStunned || IsSeen;
            flinch = Mathf.MoveTowards(flinch, 0, Time.deltaTime * 5);
            if (Kind != MonsterKind.Statue || !IsSeen) body.Lean(lunge - flinch * 0.7f);
            Vector3 toYou = player.transform.position - transform.position;
            toYou.y = 0;
            if (IsHunting && !isStunned && distance < StrikeReach && toYou.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toYou), 300 * Time.deltaTime);
            if (strikesAt >= 0)
            {
                lunge = Mathf.MoveTowards(lunge, 1, Time.deltaTime / WindUp);
                if (isStunned) strikesAt = -1;
                else if (Time.time >= strikesAt)
                {
                    strikesAt = -1;
                    nextStrike = Time.time + (IsRaging ? Pause * 0.6f : Pause);
                    if (distance < StrikeReach && !player.IsSafe && maze.IsClear(transform.position, player.transform.position))
                        prey.Hit(Strength(Kind).damage, transform.position);
                }
                return;
            }
            lunge = Mathf.MoveTowards(lunge, 0, Time.deltaTime * 4);
            if (isStunned || !IsHunting || player.IsSafe || distance > StrikeReach - 0.3f || Time.time < nextStrike) return;
            strikesAt = Time.time + WindUp;
            body.Strike();
        }

        void Fall()
        {
            diedAt = Time.time;
            stood = transform.rotation;
            IsHunting = false;
            GetComponent<Collider>().enabled = false;
            if (screams.Length > 0)
            {
                voice.pitch = 0.6f;
                voice.PlayOneShot(screams[UnityEngine.Random.Range(0, screams.Length)]);
            }
            Died?.Invoke(this);
        }

        // It falls on its back, lies there for a moment and sinks into the floor.
        void LieDown()
        {
            float time = Time.time - diedAt, fallen = Mathf.Clamp01(time / FallSeconds);
            body.Lean(0);
            transform.rotation = stood * Quaternion.Euler(-88 * fallen * fallen, 0, 0);
            body.Animate(0, false, player.Eyes.position);
            if (time > LieSeconds) transform.position += Vector3.down * (Time.deltaTime * 0.5f);
            if (time > LieSeconds + 2) Destroy(gameObject);
        }
    }
}
