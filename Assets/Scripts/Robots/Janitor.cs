using UnityEngine;

namespace OverclockMall
{
    /// <summary>The boss of the basement. It throws soap that hurts you and slows you down, and it calls vacuums.</summary>
    public class Janitor : Boss
    {
        const float ExtraSpread = 3.2f; // the second soap and all others land somewhere around you

        float nextSoap;

        protected override string Helper => "vacuum";

        protected override void Chase(bool sees)
        {
            base.Chase(sees);
            if (Now != State.Chase || !sees || Time.time < nextSoap || DistanceToPlayer > Def.soap.range || IsCharging) return;
            nextSoap = Time.time + (float)(Def.soap.cooldown / Phase.rate);
            for (int i = 0; i < Phase.soapThrows; i++)
            {
                Vector2 aside = i == 0 ? Vector2.zero : Random.insideUnitCircle.normalized * Random.Range(1.6f, ExtraSpread);
                Vector3 goal = Player.position + new Vector3(aside.x, 0, aside.y);
                SoapBall.Throw(Spawner, transform.position + Vector3.up * 2.4f + transform.forward, goal, Def.soap);
            }
            Spawner.Attacked(this);
        }
    }
}
