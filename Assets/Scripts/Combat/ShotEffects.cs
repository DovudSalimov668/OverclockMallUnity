using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Light beams, sparks and flashes. The same few beams are used again and again: making and
    /// destroying one for every shot would cost much more.
    /// </summary>
    public class ShotEffects : MonoBehaviour
    {
        [SerializeField, Tooltip("A material that shows the colors of lines and sparks")] Material material;
        [SerializeField, Tooltip("For puddles on the floor")] Material puddleMaterial;
        [SerializeField, Tooltip("For the Janitor's soap, and for the ring where it lands")] Material soapMaterial, warningMaterial;
        [SerializeField] ParticleSystem sparks, smoke;
        [SerializeField, Tooltip("Lights up for a moment with every shot")] Light flash;

        const float BeamSeconds = 0.09f, FlashSeconds = 0.06f, FlashBrightness = 3;

        class Beam
        {
            public LineRenderer line;
            public float until, width;
        }

        readonly List<Beam> beams = new();
        readonly Dictionary<(string, Color), Mesh> shapes = new();
        float flashUntil;

        public Material PuddleMaterial => puddleMaterial;
        public Material SoapMaterial => soapMaterial;
        public Material WarningMaterial => warningMaterial;

        /// <summary>A flat circle with a radius of one meter.</summary>
        public Mesh Disk => Shape("flat", sketch => sketch.Cylinder(1, 1, 0.01f, 40));
        /// <summary>A flat ring of the same size.</summary>
        public Mesh Ring => Shape("ring", sketch => sketch.Torus(0.96f, 0.04f));
        /// <summary>A circle of burning signs, one meter in radius.</summary>
        public Mesh Runes => Shape("runes", RuneShape.Draw);
        /// <summary>Shows the colors of a mesh, brighter than white.</summary>
        public Material GlowMaterial => material;
        public Mesh Ball => Shape("ball", sketch => sketch.Sphere(0.09f));

        // Every shape is made once and then reused.
        Mesh Shape(string name, System.Action<MeshSketch> draw)
        {
            if (shapes.TryGetValue((name, Color.white), out var mesh)) return mesh;
            var sketch = new MeshSketch();
            sketch.Place(Vector3.zero, Quaternion.identity, Vector3.one, Color.white, Surface.Plastic);
            draw(sketch);
            return shapes[(name, Color.white)] = sketch.Build(name);
        }

        public void ShowSmoke(Vector3 position, Color color) => smoke.Emit(new ParticleSystem.EmitParams
        {
            position = position,
            velocity = Random.insideUnitSphere * 0.3f,
            rotation = Random.Range(0, 360),
            startColor = color
        }, 1);

        void Awake() => flash.enabled = false;

        public void ShowBeam(Vector3 from, Vector3 to, Color color, float width = 0.025f)
        {
            var beam = beams.Find(b => !b.line.enabled) ?? AddBeam();
            beam.line.SetPosition(0, from);
            beam.line.SetPosition(1, to);
            beam.line.startColor = beam.line.endColor = color;
            beam.width = beam.line.widthMultiplier = width; // at once: a new line is one meter wide
            beam.until = Time.time + BeamSeconds;
            beam.line.enabled = true;
        }

        public void ShowSparks(Vector3 position, Vector3 direction, Color color, int count = 8)
        {
            for (int i = 0; i < count; i++)
                sparks.Emit(new ParticleSystem.EmitParams
                {
                    position = position,
                    velocity = (direction + Random.insideUnitSphere) * Random.Range(1f, 3.5f),
                    startColor = color
                }, 1);
        }

        public void ShowFlash(Vector3 position, Color color)
        {
            flash.transform.position = position;
            flash.color = color;
            flash.enabled = true;
            flashUntil = Time.time + FlashSeconds;
        }

        /// <summary>Something that flies. It looks a little different for every weapon.</summary>
        public Projectile MakeShot(string shape, Color color, Vector3 position)
        {
            var shot = new GameObject("Shot", typeof(MeshFilter), typeof(MeshRenderer), typeof(TrailRenderer)).AddComponent<Projectile>();
            shot.transform.position = position;
            if (!shapes.TryGetValue((shape, color), out var mesh))
            {
                var sketch = new MeshSketch();
                sketch.Place(Vector3.zero, shape == "arrow" ? Quaternion.Euler(90, 0, 0) : Quaternion.identity, Vector3.one, color, Surface.Plastic);
                if (shape == "disk") sketch.Cylinder(0.11f, 0.11f, 0.02f, 20);
                else if (shape == "arrow") sketch.Cylinder(0.008f, 0.008f, 0.5f, 6);
                else if (shape == "drone") sketch.Box(new Vector3(0.16f, 0.05f, 0.16f));
                else if (shape == "star") DetailedModels.Star(new ModelKit(sketch, color, color), Vector3.zero, 0.085f, 0);
                else sketch.Sphere(0.09f);
                mesh = shapes[(shape, color)] = sketch.Build("Shot " + shape);
            }
            if (shape == "star") shot.Spin = 1700;
            var real = RealWeapons.Mesh(shape); // a stick grenade looks like one in the air too
            if (real != null) shot.Tumble = 700;
            shot.GetComponent<MeshFilter>().sharedMesh = real != null ? real : mesh;
            shot.GetComponent<MeshRenderer>().sharedMaterial = real != null ? RealWeapons.Material(shape) : material;

            var trail = shot.GetComponent<TrailRenderer>();
            trail.sharedMaterial = material;
            trail.time = 0.12f;
            trail.startWidth = 0.05f;
            trail.endWidth = 0;
            trail.startColor = color;
            trail.endColor = new Color(color.r, color.g, color.b, 0);
            return shot;
        }

        void OnDestroy()
        {
            foreach (var mesh in shapes.Values) Destroy(mesh);
        }

        void Update()
        {
            if (flash.enabled)
            {
                flash.intensity = FlashBrightness * Mathf.Clamp01((flashUntil - Time.time) / FlashSeconds);
                if (Time.time >= flashUntil) flash.enabled = false;
            }
            foreach (var beam in beams)
            {
                if (!beam.line.enabled) continue;
                beam.line.widthMultiplier = beam.width * Mathf.Clamp01((beam.until - Time.time) / BeamSeconds); // gets thinner
                if (Time.time >= beam.until) beam.line.enabled = false;
            }
        }

        Beam AddBeam()
        {
            var line = new GameObject("Beam").AddComponent<LineRenderer>();
            line.transform.SetParent(transform);
            line.sharedMaterial = material;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.enabled = false;
            var beam = new Beam { line = line };
            beams.Add(beam);
            return beam;
        }
    }
}
