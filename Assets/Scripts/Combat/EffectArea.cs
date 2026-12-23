using UnityEngine;

namespace OverclockMall
{
    /// <summary>Something that stays on the floor for a while: a leaking puddle or a cloud of smoke.</summary>
    public class EffectArea : MonoBehaviour
    {
        const float StepSeconds = 0.5f;

        ShotEffects effects;
        RobotSpawner robots;
        Color color;
        float startRadius, endRadius, startTime, seconds, damage, nextStep, nextPuff;
        bool isSmoke, isSoap;
        double slowness;

        float Radius => Mathf.Lerp(startRadius, endRadius, (Time.time - startTime) / seconds);

        /// <summary>Hurts and slows every robot in it.</summary>
        public static EffectArea Puddle(ShotEffects effects, RobotSpawner robots, Vector3 place, float startRadius, float endRadius, float seconds, float damage)
        {
            var area = Make("Puddle", effects, robots, place, seconds, new Color(0.35f, 0.95f, 0.45f));
            (area.startRadius, area.endRadius, area.damage) = (startRadius, endRadius, damage);
            area.gameObject.AddComponent<MeshFilter>().sharedMesh = effects.Disk;
            area.gameObject.AddComponent<MeshRenderer>().sharedMaterial = effects.PuddleMaterial;
            area.Update();
            return area;
        }

        /// <summary>Hurts and slows you, not the robots.</summary>
        public static void Soap(ShotEffects effects, RobotSpawner robots, Vector3 place, RobotDef.SoapDef soap)
        {
            float radius = (float)soap.radius;
            var area = Puddle(effects, robots, place, radius * 0.7f, radius, (float)soap.seconds, (float)soap.damage);
            (area.isSoap, area.slowness) = (true, soap.slow);
            area.GetComponent<MeshRenderer>().sharedMaterial = effects.SoapMaterial;
        }

        /// <summary>Robots can't see through it.</summary>
        public static void Smoke(ShotEffects effects, RobotSpawner robots, Vector3 place, float radius, float seconds)
        {
            var area = Make("Smoke", effects, robots, place, seconds, new Color(0.7f, 0.74f, 0.82f, 0.75f));
            (area.startRadius, area.endRadius, area.isSmoke) = (radius * 0.6f, radius, true);
            robots.Smoke.Add(area);
        }

        static EffectArea Make(string name, ShotEffects effects, RobotSpawner robots, Vector3 place, float seconds, Color color)
        {
            var area = new GameObject(name).AddComponent<EffectArea>();
            area.transform.position = Ground.Below(place) + Vector3.up * 0.02f;
            (area.effects, area.robots, area.seconds, area.color, area.startTime) = (effects, robots, seconds, color, Time.time);
            return area;
        }

        void Update()
        {
            if (Time.time > startTime + seconds)
            {
                Destroy(gameObject);
                return;
            }
            if (isSmoke)
            {
                if (Time.time < nextPuff) return;
                nextPuff = Time.time + 0.035f;
                Vector2 aside = Random.insideUnitCircle * Radius;
                effects.ShowSmoke(transform.position + new Vector3(aside.x, Random.Range(0.3f, 1.9f), aside.y), color);
                return;
            }
            transform.localScale = new Vector3(Radius, 1, Radius);
            if (Time.time < nextStep) return;
            nextStep = Time.time + StepSeconds;
            var slow = new HitEffect { type = "slow", amount = 0.4, seconds = StepSeconds * 1.5 };
            if (isSoap)
            {
                Vector3 way = robots.Player.transform.position - transform.position;
                if (Mathf.Abs(way.y) < 0.5f && new Vector2(way.x, way.z).magnitude < Radius) // jump over it!
                    robots.Player.Hit(damage * StepSeconds, transform.position, new HitEffect { type = "slow", amount = slowness, seconds = StepSeconds * 1.5 });
                return;
            }
            foreach (var robot in robots.InBlast(transform.position, Radius))
                robot.GetComponent<Health>().Hit(damage * StepSeconds, transform.position, slow);
        }

        /// <summary>True if the line from a to b goes through this cloud.</summary>
        public bool Hides(Vector3 a, Vector3 b)
        {
            Vector3 way = b - a, middle = transform.position + Vector3.up;
            float along = Mathf.Clamp01(Vector3.Dot(middle - a, way) / Mathf.Max(0.001f, way.sqrMagnitude));
            return (a + way * along - middle).magnitude < Radius;
        }

        void OnDestroy()
        {
            if (isSmoke) robots.Smoke.Remove(this);
        }
    }
}
