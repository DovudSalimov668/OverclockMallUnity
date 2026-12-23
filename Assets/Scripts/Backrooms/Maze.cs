using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall.Backrooms
{
    /// <summary>
    /// A maze of square cells. Every cell can be reached. The more "open" it is, the more walls are
    /// missing, so you get rooms and circles in which you can run away.
    /// </summary>
    public class Maze
    {
        public const float Cell = 4;

        static readonly Vector2Int[] ways = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        public int Width { get; }
        public int Depth { get; }

        readonly bool[,] wallNorth, wallEast; // the wall on the north and east side of each cell
        readonly int[,] steps; // how far each cell is from the goal of the last search
        readonly Queue<Vector2Int> queue = new();
        Vector2Int searched = new(-1, -1);

        public Maze(int width, int depth, float open, System.Random random)
        {
            (Width, Depth) = (width, depth);
            wallNorth = new bool[width, depth];
            wallEast = new bool[width, depth];
            steps = new int[width, depth];
            foreach (var cell in Cells()) wallNorth[cell.x, cell.y] = wallEast[cell.x, cell.y] = true;
            Dig(random);
            foreach (var cell in Cells())
            {
                if (cell.y < depth - 1 && random.NextDouble() < open) wallNorth[cell.x, cell.y] = false;
                if (cell.x < width - 1 && random.NextDouble() < open) wallEast[cell.x, cell.y] = false;
            }
        }

        // Walks around at random and breaks a wall whenever the next cell is new. In a dead end it goes back.
        void Dig(System.Random random)
        {
            var seen = new bool[Width, Depth];
            var path = new Stack<Vector2Int>();
            path.Push(Vector2Int.zero);
            seen[0, 0] = true;
            var free = new List<Vector2Int>();
            while (path.Count > 0)
            {
                var here = path.Peek();
                free.Clear();
                foreach (var way in ways)
                    if (Contains(here + way) && !seen[here.x + way.x, here.y + way.y]) free.Add(way);
                if (free.Count == 0)
                {
                    path.Pop();
                    continue;
                }
                var next = free[random.Next(free.Count)];
                Break(here, next);
                here += next;
                seen[here.x, here.y] = true;
                path.Push(here);
            }
        }

        void Break(Vector2Int cell, Vector2Int way)
        {
            if (way == Vector2Int.up) wallNorth[cell.x, cell.y] = false;
            else if (way == Vector2Int.right) wallEast[cell.x, cell.y] = false;
            else if (way == Vector2Int.down) wallNorth[cell.x, cell.y - 1] = false;
            else wallEast[cell.x - 1, cell.y] = false;
        }

        public IEnumerable<Vector2Int> Cells()
        {
            for (int y = 0; y < Depth; y++)
                for (int x = 0; x < Width; x++) yield return new Vector2Int(x, y);
        }

        public bool Contains(Vector2Int cell) => cell.x >= 0 && cell.y >= 0 && cell.x < Width && cell.y < Depth;

        public bool HasWall(Vector2Int cell, Vector2Int way)
        {
            if (!Contains(cell) || !Contains(cell + way)) return true;
            if (way == Vector2Int.up) return wallNorth[cell.x, cell.y];
            if (way == Vector2Int.right) return wallEast[cell.x, cell.y];
            if (way == Vector2Int.down) return wallNorth[cell.x, cell.y - 1];
            return wallEast[cell.x - 1, cell.y];
        }

        public static Vector3 Middle(Vector2Int cell) => new((cell.x + 0.5f) * Cell, 0, (cell.y + 0.5f) * Cell);

        public Vector2Int CellAt(Vector3 place) => new(
            Mathf.Clamp(Mathf.FloorToInt(place.x / Cell), 0, Width - 1), Mathf.Clamp(Mathf.FloorToInt(place.z / Cell), 0, Depth - 1));

        /// <summary>How many cells you have to walk. The search is only done again for a new goal.</summary>
        public int Distance(Vector2Int from, Vector2Int goal)
        {
            if (goal != searched) Search(goal);
            return steps[from.x, from.y];
        }

        /// <summary>The next cell on the shortest way.</summary>
        public Vector2Int Next(Vector2Int from, Vector2Int goal)
        {
            int best = Distance(from, goal);
            var next = from;
            foreach (var way in ways)
                if (!HasWall(from, way) && steps[from.x + way.x, from.y + way.y] < best)
                {
                    next = from + way;
                    best = steps[next.x, next.y];
                }
            return next;
        }

        // Like water that spreads from the goal: first all cells next to it, then their neighbors.
        void Search(Vector2Int goal)
        {
            searched = goal;
            foreach (var cell in Cells()) steps[cell.x, cell.y] = int.MaxValue;
            steps[goal.x, goal.y] = 0;
            queue.Clear();
            queue.Enqueue(goal);
            while (queue.Count > 0)
            {
                var here = queue.Dequeue();
                foreach (var way in ways)
                {
                    var next = here + way;
                    if (HasWall(here, way) || steps[next.x, next.y] != int.MaxValue) continue;
                    steps[next.x, next.y] = steps[here.x, here.y] + 1;
                    queue.Enqueue(next);
                }
            }
        }

        /// <summary>Can you see from one place to the other, without a wall in between?</summary>
        public bool IsClear(Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            way.y = 0;
            int count = Mathf.CeilToInt(way.magnitude / 0.4f);
            var cell = CellAt(from);
            for (int i = 1; i <= count; i++)
            {
                var next = CellAt(from + way * ((float)i / count));
                if (next == cell) continue;
                var step = next - cell;
                // Across a corner: one of both ways around it must be free.
                if (step.x != 0 && step.y != 0)
                {
                    Vector2Int a = new(step.x, 0), b = new(0, step.y);
                    if ((HasWall(cell, a) || HasWall(cell + a, b)) && (HasWall(cell, b) || HasWall(cell + b, a))) return false;
                }
                else if (HasWall(cell, step)) return false;
                cell = next;
            }
            return true;
        }
    }
}
