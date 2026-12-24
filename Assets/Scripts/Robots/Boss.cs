using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// A robot with a health bar at the top of the screen. The fight has several parts: the less
    /// health it has left, the faster it gets and the more it does. The numbers are in robots.json.
    /// </summary>
    public abstract class Boss : Mech
    {
        int phase;

        public RobotDef.PhaseDef Phase => Def.phases[phase];
        public int PhaseNumber => phase + 1;
        public int PhaseCount => Def.phases.Length;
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
            Spawner.CallHelp(this, Helper, Phase.summon);
            Spawner.Effects.ShowSparks(transform.position + Vector3.up * 2.5f, Vector3.up * 2, new Color(1, 0.3f, 0.3f), 60);
            GotWorse();
        }

        /// <summary>Which robots it calls.</summary>
        protected abstract string Helper { get; }
        protected virtual void GotWorse() { }

        protected override void GoTo(Vector3 goal, double speed) => base.GoTo(goal, speed * Phase.speed);
    }
}
