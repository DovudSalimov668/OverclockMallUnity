using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// A box of small building pieces for the detailed models: screws, rails, vents, cables, LEDs.
    /// All sizes are in meters. Weapons point to the right (+X), Y is up, Z is to the side.
    /// </summary>
    public class ModelKit
    {
        public static readonly Quaternion AlongX = Quaternion.Euler(0, 0, -90), AlongZ = Quaternion.Euler(90, 0, 0);
        public static readonly Color Steel = PartCatalog.ParseColor("#b9c0c8"), Dark = PartCatalog.ParseColor("#4a5058"),
            Black = PartCatalog.ParseColor("#2b2f36"), Copper = PartCatalog.ParseColor("#d08a4a"), Wood = PartCatalog.ParseColor("#9a6238"), White = Color.white,
            Red = PartCatalog.ParseColor("#e8101c");

        readonly MeshSketch sketch;
        /// <summary>The two colors of the item. The accent is the bright one.</summary>
        public Color Base { get; }
        public Color Accent { get; }

        public ModelKit(MeshSketch sketch, Color main, Color accent)
        {
            this.sketch = sketch;
            (Base, Accent) = (main, accent);
        }

        public void Box(float x, float y, float z, float sizeX, float sizeY, float sizeZ, Color color, Surface surface, float tilt = 0, float glow = 0)
        {
            sketch.Place(new Vector3(x, y, z), Quaternion.Euler(0, 0, tilt), Vector3.one, color, surface, glow);
            sketch.Box(new Vector3(sizeX, sizeY, sizeZ));
        }

        /// <summary>A pipe between two points; with "end" it gets thinner or thicker.</summary>
        public void Pipe(Vector3 from, Vector3 to, float radius, Color color, Surface surface, float end = -1, int corners = 16, float glow = 0)
        {
            var way = to - from;
            sketch.Place((from + to) / 2, Quaternion.FromToRotation(Vector3.up, way), Vector3.one, color, surface, glow);
            sketch.Cylinder(end < 0 ? radius : end, radius, way.magnitude, corners);
        }

        /// <summary>A pipe that points forward, for example a barrel.</summary>
        public void Barrel(float fromX, float toX, float y, float z, float radius, Color color, Surface surface, float end = -1, float glow = 0) =>
            Pipe(new Vector3(fromX, y, z), new Vector3(toX, y, z), radius, color, surface, end, 16, glow);

        /// <summary>A ring around a barrel.</summary>
        public void Ring(float x, float y, float z, float radius, float tube, Color color, Surface surface, float glow = 0) =>
            Ring(new Vector3(x, y, z), AlongX, radius, tube, color, surface, glow);

        public void Ring(Vector3 place, Quaternion turn, float radius, float tube, Color color, Surface surface, float glow = 0)
        {
            sketch.Place(place, turn, Vector3.one, color, surface, glow);
            sketch.Torus(radius, tube);
        }

        public void Ball(Vector3 place, Vector3 radius, Color color, Surface surface, float glow = 0)
        {
            sketch.Place(place, Quaternion.identity, radius, color, surface, glow);
            sketch.Sphere(1);
        }

        /// <summary>A screw with six corners on both sides of the item, "z" away from its middle.</summary>
        public void Screws(float x, float y, float z, float radius = 0.0035f)
        {
            foreach (int side in new[] { -1, 1 })
            {
                Pipe(new Vector3(x, y, side * (z - 0.002f)), new Vector3(x, y, side * (z + 0.002f)), radius, Steel, Surface.Steel, -1, 6);
                Pipe(new Vector3(x, y, side * z), new Vector3(x, y, side * (z + 0.0023f)), radius * 0.45f, Color.black, Surface.Rubber, -1, 6);
            }
        }

        /// <summary>A row of small bars across the top, where scopes are mounted.</summary>
        public void Rail(float fromX, float toX, float y, float width)
        {
            Box((fromX + toX) / 2, y, 0, toX - fromX, 0.004f, width * 0.7f, Dark, Surface.Metal);
            for (float x = fromX + 0.004f; x < toX - 0.002f; x += 0.011f)
                Box(x, y + 0.004f, 0, 0.006f, 0.005f, width, Dark, Surface.Metal);
        }

        /// <summary>Dark slots on both sides, for hot air.</summary>
        public void Vents(float x, float y, float z, int count, float height, float step = 0.012f, float tilt = -20)
        {
            for (int i = 0; i < count; i++)
                foreach (int side in new[] { -1, 1 })
                    Box(x + (i - (count - 1) / 2f) * step, y, side * z, step * 0.42f, height, 0.003f, Color.black, Surface.Rubber, tilt);
        }

        /// <summary>A plate on both sides, screwed on.</summary>
        public void Plates(float x, float y, float z, float width, float height, Color color, Surface surface, float glow = 0)
        {
            foreach (int side in new[] { -1, 1 }) Box(x, y, side * z, width, height, 0.005f, color, surface, 0, glow);
        }

        /// <summary>A rubber grip with ribs, a trigger and the ring around it.</summary>
        public void Grip(float x, float top, float height, float width)
        {
            float middle = top - height / 2;
            Box(x, middle, 0, 0.042f, height, width, Black, Surface.Rubber, -14);
            for (int i = 0; i < 6; i++)
                Box(x - 0.002f - (i - 2.5f) * height * 0.03f, middle - (i - 2.5f) * height * 0.13f, 0, 0.044f, 0.004f, width + 0.004f, Black, Surface.Scuffed, -14);
            Box(x + 0.001f - height * 0.12f, top - height, 0, 0.05f, 0.006f, width + 0.003f, Dark, Surface.Metal, -14);
            // Trigger and guard.
            Box(x + 0.035f, top - 0.014f, 0, 0.006f, 0.022f, 0.008f, Accent, Surface.Paint, 12);
            Box(x + 0.043f, top - 0.031f, 0, 0.05f, 0.004f, 0.012f, Dark, Surface.Metal);
            Box(x + 0.067f, top - 0.016f, 0, 0.004f, 0.03f, 0.012f, Dark, Surface.Metal);
        }

        /// <summary>A telescope to aim with. The front lens shines a little.</summary>
        public void Scope(float x, float y, float length, float radius)
        {
            Barrel(x - length / 2, x + length / 2, y, 0, radius, Black, Surface.Scuffed);
            Barrel(x + length * 0.3f, x + length / 2 + 0.008f, y, 0, radius, Black, Surface.Scuffed, radius * 1.35f);
            Barrel(x + length / 2 + 0.005f, x + length / 2 + 0.009f, y, 0, radius * 1.15f, Accent, Surface.Plastic, -1, 0.6f);
            Barrel(x - length / 2 - 0.004f, x - length * 0.35f, y, 0, radius * 1.2f, Black, Surface.Rubber);
            Pipe(new Vector3(x, y, 0), new Vector3(x, y + radius * 1.6f, 0), radius * 0.5f, Dark, Surface.Metal);
            foreach (int side in new[] { -1, 1 })
            {
                Ring(x + side * length * 0.22f, y, 0, radius, 0.0025f, Steel, Surface.Steel);
                Box(x + side * length * 0.22f, y - radius - 0.004f, 0, 0.012f, 0.012f, radius * 1.2f, Dark, Surface.Metal);
            }
        }

        /// <summary>A cable that hangs down a little between two points.</summary>
        public void Cable(Vector3 from, Vector3 to, float hang, float radius, Color color)
        {
            const int steps = 8;
            var last = from;
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                var next = Vector3.Lerp(from, to, t) + Vector3.down * (hang * 4 * t * (1 - t));
                // A little longer than needed, so that there is no gap where it bends.
                Pipe(last, next + (next - last).normalized * (radius * 0.6f), radius, color, Surface.Rubber, -1, 8);
                last = next;
            }
            foreach (var end in new[] { from, to }) Ball(end, Vector3.one * (radius * 1.6f), Dark, Surface.Metal);
        }

        /// <summary>A small light in the bright color of the item.</summary>
        public void Led(float x, float y, float z, float size = 0.005f) => Ball(new Vector3(x, y, z), Vector3.one * size, Accent, Surface.Plastic, 1);

        /// <summary>A line of light on both sides.</summary>
        public void Strip(float x, float y, float z, float length, float height = 0.004f) =>
            Plates(x, y, z, length, height, Accent, Surface.Plastic, 1);
    }
}
