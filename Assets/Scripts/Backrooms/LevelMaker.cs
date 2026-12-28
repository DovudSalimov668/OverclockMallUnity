using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall.Backrooms
{
    /// <summary>Builds a level from its LevelLook: floor, walls, ceiling, lamps and all the things that stand around.</summary>
    public partial class LevelMaker : MonoBehaviour
    {
        const float WallHalf = 0.12f, Cell = Maze.Cell;

        [Header("Shared materials")]
        [SerializeField] Material metal;
        [SerializeField] Material dark, wood, cardboard, fabric, lampOff, lampOn, screen, water, warning, plastic, blood;

        public Maze Maze { get; private set; }
        public LevelLook Look { get; private set; }
        public Vector2Int StartCell { get; private set; }
        public Vector2Int ExitCell { get; private set; }
        /// <summary>Cells with nothing important in them yet, in a random order.</summary>
        public List<Vector2Int> FreeCells { get; } = new();
        public List<Lamp> Lamps { get; } = new();

        public class Lamp
        {
            public Vector3 Place;
            public bool Flickers;
        }

        MeshPile pile;
        Transform level;
        System.Random random;
        float zoneStart;
        Material steadyLamp, flickerLamp;

        float Chance => (float)random.NextDouble();
        float Between(float low, float high) => Mathf.Lerp(low, high, Chance);
        static Vector3 At(Vector2Int cell, float x = 0, float y = 0, float z = 0) => Maze.Middle(cell) + new Vector3(x, y, z);

        public void Build(LevelLook look, int seed)
        {
            Clear();
            (Look, random, pile) = (look, new System.Random(seed), new MeshPile());
            zoneStart = random.Next(1000) + 0.37f;
            level = new GameObject("Level").transform;
            level.SetParent(transform, false);
            Maze = new Maze(look.width, look.depth, look.open, random);
            ChooseCells();
            // Each level gets lamps in its own color.
            steadyLamp = new Material(lampOn) { name = "Lamp", color = look.lampColor * 1.8f };
            flickerLamp = new Material(steadyLamp) { name = "Flickering lamp" };

            BuildShell();
            foreach (var cell in Maze.Cells()) BuildLamp(cell);
            foreach (var cell in Maze.Cells())
                if (cell != StartCell && cell != ExitCell) Decorate(cell);
            pile.Finish(level);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = look.fog;
            RenderSettings.fogDensity = look.fogDensity;
            RenderSettings.ambientLight = look.ambient;
        }

        public void Clear()
        {
            Lamps.Clear();
            FreeCells.Clear();
            if (level == null) return;
            foreach (var piece in level.GetComponentsInChildren<MeshFilter>()) Destroy(piece.sharedMesh);
            Destroy(steadyLamp);
            Destroy(flickerLamp);
            level.gameObject.SetActive(false); // Destroy waits until the end of the frame
            Destroy(level.gameObject);
        }

        // You begin in one corner. The exit is as far away as possible.
        void ChooseCells()
        {
            StartCell = Look.isChase ? new Vector2Int(Look.width / 2, 0) : new Vector2Int(random.Next(2), random.Next(2));
            int farthest = -1;
            foreach (var cell in Maze.Cells())
            {
                int steps = Maze.Distance(cell, StartCell);
                if (steps > farthest) (farthest, ExitCell) = (steps, cell);
                if (cell != StartCell) FreeCells.Add(cell);
            }
            FreeCells.Remove(ExitCell);
            for (int i = FreeCells.Count - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                (FreeCells[i], FreeCells[other]) = (FreeCells[other], FreeCells[i]);
            }
        }

        void BuildShell()
        {
            float wide = Look.width * Cell, deep = Look.depth * Cell, high = Look.height;
            BuildFloor(wide, deep);
            pile.Box(Look.ceiling, new(0, high, 0), new(wide, high + 0.2f, deep));
            pile.Box(Look.wall, new(-0.3f, 0, 0), new(0, high, deep));
            pile.Box(Look.wall, new(wide, 0, 0), new(wide + 0.3f, high, deep));
            pile.Box(Look.wall, new(0, 0, -0.3f), new(wide, high, 0));
            pile.Box(Look.wall, new(0, 0, deep), new(wide, high, deep + 0.3f));
            foreach (var cell in Maze.Cells())
            {
                float x = cell.x * Cell, z = cell.y * Cell;
                if (cell.y < Maze.Depth - 1 && Maze.HasWall(cell, Vector2Int.up)) Wall(cell, new(x - WallHalf, 0, z + Cell - WallHalf), new(x + Cell + WallHalf, high, z + Cell + WallHalf));
                if (cell.x < Maze.Width - 1 && Maze.HasWall(cell, Vector2Int.right)) Wall(cell, new(x + Cell - WallHalf, 0, z - WallHalf), new(x + Cell + WallHalf, high, z + Cell + WallHalf));
            }
        }

        // One slab, or in the random levels rows of cells with the same surface.
        void BuildFloor(float wide, float deep)
        {
            if (Look.floors == null)
            {
                pile.Box(Look.floor, new(0, -0.3f, 0), new(wide, 0, deep));
                return;
            }
            for (int y = 0; y < Maze.Depth; y++)
                for (int x = 0, from = 0; x < Maze.Width; x++)
                {
                    var here = Zone(Look.floors, new(x, y));
                    if (x < Maze.Width - 1 && Zone(Look.floors, new(x + 1, y)) == here) continue;
                    pile.Box(here, new(from * Cell, -0.3f, y * Cell), new((x + 1) * Cell, 0, (y + 1) * Cell));
                    from = x + 1;
                }
        }

        // Smooth noise makes regions of a few cells that belong together.
        Material Zone(Material[] all, Vector2Int cell) =>
            all[Mathf.Clamp((int)(Mathf.PerlinNoise(cell.x * 0.23f + zoneStart, cell.y * 0.23f + zoneStart) * 1.1f * all.Length), 0, all.Length - 1)];

        // With a skirting board, or you wouldn't see where the wall ends and the floor begins.
        void Wall(Vector2Int cell, Vector3 min, Vector3 max)
        {
            pile.Box(Look.walls == null ? Look.wall : Zone(Look.walls, cell), min, max);
            if (Look.decor is Decor.Pools or Decor.Pipes) return;
            var edge = new Vector3(0.02f, 0, 0.02f);
            pile.Box(Look.decor == Decor.Hotel ? wood : dark, min - edge, new Vector3(max.x, 0.12f, max.z) + edge, false);
        }

        void BuildLamp(Vector2Int cell)
        {
            if ((cell.x + cell.y) % 2 == 1 && Look.decor != Decor.Hotel) return;
            bool works = Chance < Look.lampsOn, flickers = works && Chance < Look.flicker;
            float y = Look.height;
            var material = !works ? lampOff : flickers ? flickerLamp : steadyLamp;
            if (Look.decor == Decor.Pipes) // bare bulbs in a cage
            {
                pile.Tube(dark, At(cell, 0, y), At(cell, 0, y - 0.3f), 0.07f);
                pile.Tube(material, At(cell, 0, y - 0.3f), At(cell, 0, y - 0.48f), 0.06f);
            }
            else
            {
                pile.Box(metal, At(cell, -0.68f, y - 0.05f, -0.36f), At(cell, 0.68f, y, 0.36f), false);
                pile.Box(material, At(cell, -0.62f, y - 0.06f, -0.3f), At(cell, 0.62f, y - 0.049f, 0.3f), false);
            }
            if (works) Lamps.Add(new Lamp { Place = At(cell, 0, y - 0.55f), Flickers = flickers });
        }

        /// <summary>From 0 (dark) to 1. All flickering lamps follow the same bad cable.</summary>
        public void SetFlicker(float light) => flickerLamp.color = Look.lampColor * (0.05f + 1.75f * light);

        /// <summary>Lets all lamps go out, or on again.</summary>
        public void SetPower(float light) => steadyLamp.color = Look.lampColor * (0.02f + 1.78f * light);
    }
}
