using System;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>Everything that can be hurt has this: the player and the robots.</summary>
    public class Health : MonoBehaviour
    {
        CombatData data;
        float slowAmount, slowUntil, stunnedUntil, burnPerSecond, burnUntil;

        float normalMax;

        public float Max => normalMax + ExtraMax;
        /// <summary>From food, for a while.</summary>
        public float ExtraMax { get; set; }
        /// <summary>0.15 means every hit hurts 15% less. From food too.</summary>
        public float Resist { get; set; }
        public float Current { get; private set; }
        public float Armor { get; set; }
        public bool IsDead => Current <= 0;
        /// <summary>Nothing can hurt you, for example right after you come back.</summary>
        public bool IsProtected { get; set; }
        /// <summary>The next real hit does nothing.</summary>
        public bool HasShield { get; set; }
        public bool ShieldWasUsed { get; set; }
        public bool IsStunned => Time.time < stunnedUntil;
        /// <summary>1 is normal, 0.6 is 40% slower.</summary>
        public float SpeedFactor => Time.time < slowUntil ? 1 - slowAmount : 1;

        /// <summary>How much it hurt, and where it came from.</summary>
        public event Action<float, Vector3> Hurt;
        public event Action Died;
        /// <summary>Asked before the end. It may heal and return true, then life goes on.</summary>
        public Func<bool> LastChance { get; set; }

        public void Setup(CombatData data, double max, double armor)
        {
            this.data = data;
            Armor = (float)armor;
            normalMax = (float)max;
            Refill();
        }

        public void Refill()
        {
            Current = Max;
            slowUntil = stunnedUntil = burnUntil = 0;
        }

        public void Hit(float damage, Vector3 from, HitEffect effect = null)
        {
            if (IsDead || IsProtected) return;
            if (HasShield && damage >= 2)
            {
                (HasShield, ShieldWasUsed) = (false, true);
                return;
            }
            if (effect != null) Apply(effect);
            Lose(data.AfterArmor(damage, Armor) * (1 - Resist), from);
        }

        public void Heal(float amount)
        {
            if (!IsDead) Current = Mathf.Min(Max, Current + amount);
        }

        /// <summary>Puts out the fire and ends everything that slows you down.</summary>
        public void Cleanse() => slowUntil = stunnedUntil = burnUntil = 0;

        void Apply(HitEffect effect)
        {
            float until = Time.time + (float)effect.seconds;
            if (effect.type == "emp") stunnedUntil = until;
            if (effect.type == "burn") (burnPerSecond, burnUntil) = ((float)effect.dps, until);
            double slow = effect.type == "slow" ? effect.amount : effect.slow;
            if (slow > 0) (slowAmount, slowUntil) = ((float)slow, until);
        }

        void Update()
        {
            if (Current > Max) Current = Max; // the extra health from food is over
            // Armor doesn't help against fire.
            if (Time.time < burnUntil && !IsDead && !IsProtected) Lose(burnPerSecond * Time.deltaTime, transform.position);
        }

        void Lose(float amount, Vector3 from)
        {
            if (Current <= amount && LastChance != null)
            {
                Current = 0.1f; // healing works only while there is some life left
                if (LastChance()) return;
            }
            Current = Mathf.Max(0, Current - amount);
            Hurt?.Invoke(amount, from);
            if (IsDead) Died?.Invoke();
        }
    }
}
