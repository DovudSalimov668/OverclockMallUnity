using UnityEngine;

namespace OverclockMall
{
    // What the special properties (affixes) of the weapon in your hand do.
    public partial class PlayerWeapon
    {
        readonly Color[] confettiColors = { new(1, 0.3f, 0.4f), new(1, 0.85f, 0.25f), new(0.3f, 0.9f, 0.5f), new(0.3f, 0.7f, 1), new(0.8f, 0.45f, 1) };

        bool Has(string effect) => Item != null && Item.Has(effect);

        // Bricked: sometimes it does nothing.
        bool Refuses()
        {
            if (!Has("refuses") || Random.value >= Rules.refuseChance) return false;
            hud.ShowMessage("Your weapon refused to work.");
            Empty?.Invoke();
            return true;
        }

        // It gets weaker with age, and some weapons are better in the dark.
        float ItemFactor()
        {
            if (Item == null || special == null) return 1;
            float factor = special.Wear(Item);
            if (Has("dark_bonus") && special.IsDark) factor *= 1 + (float)Rules.darkBonus;
            return factor;
        }

        void SideEffects()
        {
            if (Has("confetti") && Random.value < Rules.confettiChance)
                foreach (var color in confettiColors)
                    effects.ShowSparks(movement.Eyes.position + movement.Eyes.forward * 0.8f, movement.Eyes.forward + Vector3.up * 0.6f, color, 14);
            if (Has("random_blink") && Random.value < Rules.blinkChance) Blink();
        }

        // One meter to the side, but only if you fit there and there is a floor.
        void Blink()
        {
            Vector3 goal = transform.position + transform.right * ((Random.value < 0.5f ? -1 : 1) * (float)Rules.blinkDistance);
            if (Physics.CheckCapsule(goal + Vector3.up * 0.5f, goal + Vector3.up * 1.5f, 0.35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;
            if (!Physics.Raycast(goal + Vector3.up * 0.3f, Vector3.down, 0.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;
            effects.ShowSparks(transform.position + Vector3.up, Vector3.up, new Color(0.7f, 0.4f, 1), 20);
            movement.JumpTo(goal);
        }

        // Lag: it hits, but a little late.
        async void HurtLater(Health target, float damage, WeaponDef weapon)
        {
            await Awaitable.WaitForSecondsAsync((float)Rules.lagSeconds);
            if (this != null && target != null && !target.IsDead) HurtNow(target, damage, weapon);
        }

        void AfterHit(Health target, float damage)
        {
            // Robots have no screen that could freeze, so they get slow themselves.
            if (Has("freeze_hud")) target.Hit(0, transform.position, new HitEffect { type = "slow", amount = 0.6, seconds = Rules.hudFreezeSeconds });

            if (!Has("chain_hit")) return;
            Health next = null;
            float best = (float)Rules.chainRange;
            foreach (var (other, _) in Near(target.transform.position, best))
            {
                float way = (other.transform.position - target.transform.position).magnitude;
                if (other == target || other.IsDead || way >= best) continue;
                (next, best) = (other, way);
            }
            if (next == null) return;
            effects.ShowBeam(target.transform.position + Vector3.up, next.transform.position + Vector3.up, new Color(1, 0.88f, 0.3f));
            next.Hit(damage * (float)Rules.chainFactor, transform.position);
            HitTarget?.Invoke(next.IsDead);
        }
    }
}
