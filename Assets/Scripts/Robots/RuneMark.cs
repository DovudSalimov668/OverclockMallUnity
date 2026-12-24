using UnityEngine;

namespace OverclockMall
{
    /// <summary>A circle of burning signs on the floor. A moment later, fire shoots up from it. Leave the circle, or jump.</summary>
    public class RuneMark : MonoBehaviour
    {
        const float SafeHeight = 1.1f, FadeSeconds = 0.25f, ColumnHeight = 5;
        static readonly Color fire = new(1, 0.4f, 0.1f);

        RobotSpawner robots;
        RobotDef.RuneDef def;
        float startTime;
        bool isOver;

        public static void Draw(RobotSpawner robots, Vector3 place, RobotDef.RuneDef def, float wait)
        {
            var mark = new GameObject("Rune Mark", typeof(MeshFilter), typeof(MeshRenderer)).AddComponent<RuneMark>();
            (mark.robots, mark.def, mark.startTime) = (robots, def, Time.time + wait);
            mark.transform.position = Ground.Below(place) + Vector3.up * 0.05f;
            mark.transform.localScale = Vector3.zero;
            mark.GetComponent<MeshFilter>().sharedMesh = robots.Effects.Runes;
            mark.GetComponent<MeshRenderer>().sharedMaterial = robots.Effects.GlowMaterial;
        }

        void Update()
        {
            float seconds = Time.time - startTime, way = seconds / (float)def.delay, size = (float)def.radius;
            if (seconds < 0) return;
            transform.Rotate(0, (60 + way * 260) * Time.deltaTime, 0); // faster and faster
            if (isOver)
            {
                float fade = 1 - (way - 1) * (float)def.delay / FadeSeconds;
                if (fade <= 0) Destroy(gameObject);
                else transform.localScale = new Vector3(size * fade, 1, size * fade);
                return;
            }
            float grown = size * Mathf.SmoothStep(0, 1, way * 3);
            transform.localScale = new Vector3(grown, 1, grown);
            if (way >= 1) Burn();
        }

        void Burn()
        {
            isOver = true;
            Vector3 middle = transform.position;
            float radius = (float)def.radius;
            for (int i = 0; i < 9; i++)
            {
                Vector2 aside = i == 0 ? Vector2.zero : Random.insideUnitCircle * radius * 0.8f;
                Vector3 foot = middle + new Vector3(aside.x, 0, aside.y);
                robots.Effects.ShowBeam(foot, foot + Vector3.up * ColumnHeight * Random.Range(0.5f, 1), fire, i == 0 ? 0.7f : 0.25f);
            }
            robots.Effects.ShowSparks(middle + Vector3.up * 0.3f, Vector3.up * 2.5f, fire, 45);
            robots.Effects.ShowFlash(middle + Vector3.up, fire);

            Vector3 way = robots.Player.transform.position - middle;
            if (new Vector2(way.x, way.z).magnitude < radius && way.y is > -0.5f and < SafeHeight) robots.HitTarget((float)def.damage, middle);
        }
    }

    /// <summary>The picture of such a circle, one meter in radius: two rings, a star, and signs in between.</summary>
    static class RuneShape
    {
        const float Outer = 0.97f, Inner = 0.76f;
        static readonly Color bright = new(1, 0.27f, 0.05f), deep = new(1, 0.1f, 0.02f);

        public static void Draw(MeshSketch sketch)
        {
            void Line(Vector2 a, Vector2 b, float width, Color color)
            {
                Vector2 middle = (a + b) / 2, way = b - a;
                sketch.Place(new(middle.x, 0, middle.y), Quaternion.LookRotation(new(way.x, 0, way.y)), Vector3.one, color, Surface.Plastic);
                sketch.Box(new(width, 0.012f, way.magnitude));
            }
            Vector2 On(float radius, float degrees) => new(Mathf.Cos(degrees * Mathf.Deg2Rad) * radius, Mathf.Sin(degrees * Mathf.Deg2Rad) * radius);

            sketch.Place(Vector3.zero, Quaternion.identity, new(1, 0.4f, 1), bright, Surface.Plastic);
            sketch.Torus(Outer, 0.02f, 48);
            sketch.Torus(Inner, 0.012f, 40);
            const int points = 7;
            for (int i = 0; i < points; i++) Line(On(Inner, i * 360f / points), On(Inner, (i + 3) * 360f / points), 0.02f, deep);

            // Every sign is made of a few strokes. The same numbers every time, so the circle always looks the same.
            var random = new System.Random(77);
            const int signs = 16;
            for (int i = 0; i < signs; i++)
            {
                float at = i * 360f / signs, low = Inner + 0.045f, high = Outer - 0.045f, half = 5.5f;
                Line(On(low, at - half), On(high, at - half), 0.017f, bright);
                float Height() => Mathf.Lerp(low, high, random.Next(3) / 2f);
                for (int k = 0; k < 2 + random.Next(2); k++) Line(On(Height(), at - half), On(Height(), at + half), 0.015f, bright);
                if (random.Next(2) == 0) Line(On(low, at + half), On(high, at + half), 0.017f, bright);
            }
        }
    }
}
