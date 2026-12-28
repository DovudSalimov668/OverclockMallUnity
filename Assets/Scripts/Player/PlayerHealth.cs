using System;
using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Your 100 health points. At zero you are knocked out, lose some parts, and come back at the
    /// door five seconds later. Without a fight for a while, you slowly recover.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(PlayerMovement), typeof(PlayerPickup))]
    public class PlayerHealth : MonoBehaviour
    {
        const float MaxHealth = 100;
        const float RestSeconds = 8, HealPerSecond = 4; // our own rule: the browser game heals with food

        [SerializeField] GameData data;
        [SerializeField] Hud hud;

        Health health;
        PlayerMovement movement;
        PlayerPickup pickup;
        PlayerWeapon weapon;
        Vector3 startPosition;
        Quaternion startRotation;
        float healAt, protectedUntil;

        public float Current => health.Current;
        public float Max => health.Max;
        public bool IsDead => health.IsDead;
        public bool IsProtected => health.IsProtected && !CantBeHurt;
        /// <summary>For creative mode. Robots still attack, but it does nothing.</summary>
        public bool CantBeHurt { get; set; }
        /// <summary>Inside the energy field of a workbench: robots can neither see nor hurt you.</summary>
        public bool IsSafe { get; set; }
        /// <summary>The energy field stopped a hit.</summary>
        public event Action Blocked;
        /// <summary>The camera. Mannequins want to know where you look.</summary>
        public Transform Eyes => movement.Eyes;
        public Vector3 Speed => GetComponent<CharacterController>().velocity;
        /// <summary>How many seconds until you are back.</summary>
        public float SecondsLeft { get; private set; }

        /// <summary>How much it hurt, and where it came from.</summary>
        public event Action<float, Vector3> Hurt;
        public event Action KnockedOut, CameBack;

        void Start()
        {
            health = GetComponent<Health>();
            movement = GetComponent<PlayerMovement>();
            pickup = GetComponent<PlayerPickup>();
            weapon = GetComponent<PlayerWeapon>();
            startPosition = transform.position;
            startRotation = transform.rotation;
            health.Setup(data.Combat, MaxHealth, health.Armor);
            health.Hurt += (amount, from) =>
            {
                healAt = Time.time + RestSeconds;
                Hurt?.Invoke(amount, from);
            };
            health.Died += KnockOut;
            weapon.Fired += _ => protectedUntil = 0; // if you attack, others may attack you
        }

        public void Hit(float damage, Vector3 from, HitEffect effect = null) 
        {
            if (IsSafe && !IsDead) Blocked?.Invoke();
            else health.Hit(damage, from, effect);
        }

        public void Push(Vector3 speed)
        {
            if (!IsDead && !IsSafe && !health.IsProtected) movement.Push(speed);
        }

        public void Heal(float amount) => health.Heal(amount);

        /// <summary>So that others can also ask for a last chance, one after the other.</summary>
        public void AddLastChance(Func<bool> chance)
        {
            var body = GetComponent<Health>();
            var before = body.LastChance;
            body.LastChance = () => before?.Invoke() == true || chance();
        }

        void Update()
        {
            health.IsProtected = CantBeHurt || movement.IsRolling || Time.time < protectedUntil;
            movement.SpeedFactor = health.SpeedFactor;
            if (IsDead)
            {
                SecondsLeft -= Time.deltaTime;
                if (SecondsLeft <= 0) ComeBack();
            }
            else if (Time.time > healAt) health.Heal(HealPerSecond * Time.deltaTime);
        }

        void KnockOut()
        {
            SecondsLeft = (float)data.Combat.Rules.respawnSeconds;
            movement.IsFrozen = pickup.IsFrozen = weapon.IsFrozen = true;

            // Almost a third of your parts fall on the floor. Finished items stay with you.
            var parts = pickup.Backpack.Items.OfType<PartInstance>().ToList();
            int lost = Mathf.CeilToInt(parts.Count * (float)data.Combat.Rules.lootDropFraction);
            foreach (var part in parts.OrderBy(_ => UnityEngine.Random.value).Take(lost)) pickup.Drop(part);
            hud.ShowMessage(lost == 0 ? "" : $"You dropped {lost} of your parts. They are still lying there.");
            KnockedOut?.Invoke();
        }

        void ComeBack()
        {
            transform.rotation = startRotation;
            movement.JumpTo(startPosition);
            health.Refill();
            weapon.Recover();
            protectedUntil = Time.time + (float)data.Combat.Rules.spawnProtectionSeconds;
            movement.IsFrozen = pickup.IsFrozen = weapon.IsFrozen = false;
            CameBack?.Invoke();
        }
    }
}
