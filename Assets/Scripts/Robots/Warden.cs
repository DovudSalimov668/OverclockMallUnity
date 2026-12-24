using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// The boss on the roof: heavy armor, old signs and new weapons. It fires rows of energy shots,
    /// rockets that follow you, and circles of fire under your feet. While the rings turn around it,
    /// hits hardly do anything: use that time to hide and to let your weapon cool down.
    /// </summary>
    public class Warden : Boss
    {
        const float RingRadius = 1.35f, FirstWait = 3;
        static readonly Color energy = new(1, 0.75f, 0.15f), rocket = new(1, 0.25f, 0.1f);

        float nextVolley, nextShot, nextRockets, nextRunes, nextShield, shieldUntil;
        int shots, missiles;
        Transform rings;

        bool HasRings => Time.time < shieldUntil;
        protected override string Helper => "crawler";

        public override void StartChase()
        {
            bool isNew = !IsAngry;
            base.StartChase();
            if (!isNew) return;
            nextVolley = Time.time + 1;
            nextRunes = Time.time + FirstWait;
            nextRockets = nextShield = Time.time + FirstWait * 2;
        }

        protected override void Think(bool sees)
        {
            Health.Resist = HasRings ? (float)Def.shield.resist : 0;
            TurnRings();
            base.Think(sees);
        }

        // Every new part of the fight begins behind the rings.
        protected override void GotWorse() => RaiseRings();

        protected override void Chase(bool sees)
        {
            if (shots + missiles > 0)
            {
                Face(Player.position);
                if (Time.time >= nextShot) Fire();
                return;
            }
            base.Chase(sees);
            if (Now != State.Chase || !sees || IsCharging) return;

            float rate = (float)Phase.rate;
            if (Time.time >= nextShield)
            {
                RaiseRings();
                Spawner.Act(this, "Cast", 0.9f);
            }
            else if (Time.time >= nextRunes && Phase.runes > 0)
            {
                nextRunes = Time.time + (float)Def.runes.cooldown / rate;
                DrawRunes();
            }
            else if (Time.time >= nextRockets && Phase.rockets > 0) Aim(Def.rockets, rate, ref nextRockets, ref missiles, Phase.rockets, "Cast");
            else if (Time.time >= nextVolley && DistanceToPlayer > Def.attack.range) Aim(Def.bolts, rate, ref nextVolley, ref shots, Def.bolts.count, "Shoot");
        }

        // It stops and raises its arm. Then the shots come one after the other.
        void Aim(RobotDef.BoltDef what, float rate, ref float next, ref int left, int count, string move)
        {
            Stop();
            left = count;
            nextShot = Time.time + (float)what.windup;
            next = nextShot + (float)what.cooldown / rate;
            Spawner.Act(this, move, (float)what.windup + 0.3f);
        }

        void Fire()
        {
            bool isRocket = missiles > 0;
            var what = isRocket ? Def.rockets : Def.bolts;
            if (isRocket) missiles--;
            else shots--;
            nextShot = Time.time + (float)what.pause;
            // The rockets start from its back and first fly up. The gun is in its right hand.
            var from = isRocket ? new Vector3((missiles % 2 == 0 ? 1 : -1) * 0.4f, 2.7f, -0.3f) : new Vector3(0.55f, 1.75f, 1.2f);
            Vector3 muzzle = transform.position + transform.rotation * from, way = Player.position + Vector3.up * 1.1f - muzzle;
            if (isRocket) way = way.normalized + Vector3.up * 0.7f;
            Bolt.Fire(Spawner, muzzle, Spread(way, (float)what.spread), what, isRocket ? rocket : energy, isRocket ? 2.4f : 1.7f);
            Spawner.Shot(this);
        }

        // One circle under you, the others where you might run to.
        void DrawRunes()
        {
            Spawner.Act(this, "Cast", 0.9f);
            Vector3 ahead = Flat(Spawner.Player.Speed) * 0.7f;
            for (int i = 0; i < Phase.runes; i++)
            {
                Vector2 aside = i < 2 ? Vector2.zero : Random.insideUnitCircle.normalized * Random.Range(2.5f, 5);
                RuneMark.Draw(Spawner, Player.position + Vector3.up * 0.3f + (i == 1 ? ahead : Vector3.zero) + new Vector3(aside.x, 0, aside.y), Def.runes, i * 0.18f);
            }
        }

        void RaiseRings()
        {
            shieldUntil = Time.time + (float)Def.shield.seconds;
            nextShield = shieldUntil + (float)Def.shield.cooldown;
            Spawner.Effects.ShowFlash(transform.position + Vector3.up * 2, energy);
        }

        void TurnRings()
        {
            if (rings == null)
            {
                if (!HasRings) return;
                rings = new GameObject("Rings").transform;
                rings.SetParent(transform, false);
                rings.localScale = Vector3.zero;
                for (int i = 0; i < 3; i++)
                {
                    var ring = new GameObject("Ring", typeof(MeshFilter), typeof(MeshRenderer));
                    ring.transform.SetParent(rings, false);
                    ring.GetComponent<MeshFilter>().sharedMesh = Spawner.Effects.Runes;
                    ring.GetComponent<MeshRenderer>().sharedMaterial = Spawner.Effects.GlowMaterial;
                    ring.transform.localRotation = Quaternion.Euler(0, i * 120, 0) * Quaternion.Euler(90, 0, 0);
                    ring.transform.localPosition = Quaternion.Euler(0, i * 120, 0) * Vector3.forward * RingRadius + Vector3.up * 1.6f;
                }
            }
            rings.localScale = Vector3.MoveTowards(rings.localScale, HasRings ? Vector3.one : Vector3.zero, Time.deltaTime * 4);
            rings.gameObject.SetActive(HasRings || rings.localScale.x > 0.01f);
            rings.Rotate(0, 130 * Time.deltaTime, 0);
        }

        protected override void Search(Vector3 place)
        {
            shots = missiles = 0;
            base.Search(place);
        }
    }
}
