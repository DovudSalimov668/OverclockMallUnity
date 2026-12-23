using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// The boss of the basement. The fight has three parts: the less health it has, the faster it
    /// gets, the more soap it throws, and the more vacuums it calls. The numbers are in robots.json.
    /// </summary>
    public class Janitor : Mech
    {
        const float ExtraSpread = 3.2f; // the second soap and all others land somewhere around you

        int phase;
        float nextSoap;

        public RobotDef.PhaseDef Phase => Def.phases[phase];
        public int PhaseNumber => phase + 1;
        public float HealthShare => Health.Current / Health.Max;

        protected override bool CanCharge => Phase.charge;
        protected override float RateFactor => (float)Phase.rate;

        protected override void Think(bool sees)
        {
            CheckPhase();
            base.Think(sees);
        }

        void CheckPhase()
        {
            int now = 0;
            while (now < Def.phases.Length - 1 && HealthShare <= Def.phases[now].above) now++;
            if (now == phase) return;
            bool worse = now > phase; // it can also heal, when you run away
            phase = now;
            if (!worse) return;
            Spawner.EnterPhase(this);
            Spawner.CallHelp(this, Phase.summon);
            Spawner.Effects.ShowSparks(transform.position + Vector3.up * 2.5f, Vector3.up * 2, new Color(1, 0.3f, 0.3f), 60);
        }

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

        protected override void GoTo(Vector3 goal, double speed) => base.GoTo(goal, speed * Phase.speed);
    }
}
