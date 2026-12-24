using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// The light around a blade: every fast cut leaves a trail in the air, and a light saber glows, hums and
    /// lights up what is around it.
    /// </summary>
    [RequireComponent(typeof(PlayerWeapon), typeof(ThirdPerson))]
    public class SwordLight : MonoBehaviour
    {
        const float TrailSeconds = 0.13f, GuardX = -0.03f;
        const int Fine = 4; // extra pieces between two frames, so the trail is round

        [SerializeField, Tooltip("Adds light, shows the colors of the mesh")] Material glow;
        [SerializeField] AudioSource hum;

        struct Slice { public Vector3 low, high; public float at; }

        readonly List<Slice> slices = new();
        readonly List<Vector3> points = new();
        readonly List<Color> colors = new();
        readonly List<Vector2> uvs = new();
        readonly List<int> triangles = new();
        PlayerWeapon weapon;
        ThirdPerson view;
        Mesh trail;
        LineRenderer shine, core;
        Light lamp;
        Vector3 lastTip;
        float fast, ignite, clock;
        FusedItem last;

        void Start()
        {
            (weapon, view) = (GetComponent<PlayerWeapon>(), GetComponent<ThirdPerson>());
            trail = new Mesh { name = "Sword Trail" };
            trail.MarkDynamic();
            shine = Line("Saber Shine", 0.13f);
            core = Line("Saber Core", 0.03f);
            lamp = new GameObject("Saber Light").AddComponent<Light>();
            lamp.transform.SetParent(transform, false);
            (lamp.type, lamp.range, lamp.enabled) = (LightType.Point, 6, false);
        }

        LineRenderer Line(string name, float width)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            (line.sharedMaterial, line.widthMultiplier, line.positionCount, line.numCapVertices, line.enabled) = (glow, width, 2, 6, false);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }

        /// <summary>Called by ThirdPerson when the sword is in its place for this frame.</summary>
        public void Show(Transform sword, Mesh mesh, bool isCutting, float hurry)
        {
            bool isSaber = weapon.Item?.Def.model.shape == "saber";
            float time = Time.deltaTime * hurry;
            if (weapon.Item != last) (last, ignite) = (weapon.Item, 0);
            ignite = Mathf.MoveTowards(ignite, 1, time * 3.2f); // a new saber grows out of its handle
            Vector3 low = sword.TransformPoint(new Vector3(GuardX, 0.03f, 0)), tip = sword.TransformPoint(new Vector3(mesh.bounds.max.x, mesh.bounds.center.y, 0));
            fast = Mathf.Lerp(fast, time > 0 ? (tip - lastTip).magnitude / time : 0, 0.4f);
            lastTip = tip;
            Color color = PartCatalog.ParseColor(isSaber ? weapon.Item.Def.model.accent : weapon.Color);

            shine.enabled = core.enabled = lamp.enabled = isSaber;
            if (isSaber)
            {
                float flicker = 1 + Mathf.PerlinNoise(Time.time * 19, 0) * 0.16f;
                Vector3 end = Vector3.Lerp(low, tip, ignite);
                Lay(shine, low, end, Faded(color, 0.75f * flicker), 0.15f * sword.lossyScale.x);
                Lay(core, low, end, Color.Lerp(color, Color.white, 0.8f), 0.042f * sword.lossyScale.x);
                lamp.transform.position = Vector3.Lerp(low, tip, 0.55f);
                (lamp.color, lamp.intensity) = (color, 5 * ignite * flicker);
            }
            Hum(isSaber);
            Trail(low, tip, isCutting, isSaber ? color : Faded(Color.Lerp(color, Color.white, 0.35f), 0.6f), hurry);
        }

        public void Hide()
        {
            shine.enabled = core.enabled = lamp.enabled = false;
            slices.Clear();
            last = null;
            Hum(false);
        }

        static Color Faded(Color color, float alpha) => new(color.r, color.g, color.b, alpha);

        static void Lay(LineRenderer line, Vector3 from, Vector3 to, Color color, float width)
        {
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            (line.startColor, line.endColor, line.widthMultiplier) = (color, color, width);
        }

        // It hums louder and higher when it is fast.
        void Hum(bool isOn)
        {
            if (hum == null || hum.clip == null) return;
            if (isOn != hum.isPlaying) { if (isOn) hum.Play(); else hum.Stop(); }
            if (!isOn) return;
            hum.volume = 0.1f + Mathf.Clamp01(fast / 16) * 0.3f;
            hum.pitch = 1 + Mathf.Clamp01(fast / 16) * 0.55f;
        }

        void Trail(Vector3 low, Vector3 tip, bool isCutting, Color color, float hurry)
        {
            float now = clock += Time.deltaTime * hurry, keep = TrailSeconds;
            slices.RemoveAll(s => now - s.at > keep);
            if (isCutting) slices.Add(new Slice { low = Vector3.Lerp(low, tip, 0.35f), high = tip, at = now });
            if (slices.Count < 2) return;

            points.Clear(); colors.Clear(); uvs.Clear(); triangles.Clear();
            for (int i = 0; i < slices.Count - 1; i++)
                for (int k = 0; k < Fine; k++) Add(i, k / (float)Fine);
            Add(slices.Count - 2, 1);
            for (int i = 0; i + 3 < points.Count; i += 2)
                triangles.AddRange(new[] { i, i + 1, i + 2, i + 2, i + 1, i + 3 });
            trail.Clear();
            trail.SetVertices(points);
            trail.SetColors(colors);
            trail.SetUVs(0, uvs);
            trail.SetTriangles(triangles, 0);
            trail.RecalculateBounds();
            Graphics.RenderMesh(new RenderParams(glow) { layer = gameObject.layer }, trail, 0, Matrix4x4.identity);

            void Add(int i, float t)
            {
                // A smooth curve through the last positions (Catmull-Rom).
                Slice a = slices[Mathf.Max(0, i - 1)], b = slices[i], c = slices[i + 1], d = slices[Mathf.Min(slices.Count - 1, i + 2)];
                points.Add(Curve(a.low, b.low, c.low, d.low, t));
                points.Add(Curve(a.high, b.high, c.high, d.high, t));
                float strong = Mathf.Clamp01(1 - (now - Mathf.Lerp(b.at, c.at, t)) / keep);
                colors.Add(Faded(color, 0));
                colors.Add(Faded(color, color.a * strong * strong));
                uvs.Add(Vector2.one / 2);
                uvs.Add(Vector2.one / 2);
            }
        }

        static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
            0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t));

        void OnDestroy() => Destroy(trail);
    }
}
