using System.Collections.Generic;
using System.Linq;
using OverclockMall.Backrooms;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Floor B2: a yellow maze under the basement, with ten black doors to the levels of the Backrooms.
    public static partial class StoreSceneBuilder
    {
        const int MazeWidth = 16, MazeDepth = 12;
        const float MazeX = -42, MazeZ = -24, MazeCell = 4, MazeFloor = -10;

        static LevelLook yellow;
        static readonly List<(Vector3 place, float turn)> levelDoors = new();

        static void DigBackrooms()
        {
            yellow = BackroomsLevels.All(materials)[0];
            dice = new System.Random(1999);
            float right = MazeX + MazeWidth * MazeCell, back = MazeZ + MazeDepth * MazeCell;

            // The basement floor gets two holes for the elevators.
            var ground = plan.Boxes.First(b => b.kind == "slab" && b.min.y < -5.2f);
            plan.Boxes.Remove(ground);
            var (first, second) = (plan.elevators[0], plan.elevators[1]);
            void Floor(float x0, float z0, float x1, float z1, float y) => plan.Boxes.Add(new() { kind = "slab", material = "concrete", color = "#ffffff", use = "solid", min = new(x0, y - 0.3f, z0), max = new(x1, y, z1) });
            float left = ground.min.x, end = ground.max.x;
            Floor(left, ground.min.z, end, first.minZ, -5);
            Floor(left, first.minZ, first.minX, first.maxZ, -5);
            Floor(first.maxX, first.minZ, end, first.maxZ, -5);
            Floor(left, first.maxZ, end, second.minZ, -5);
            Floor(left, second.minZ, second.minX, second.maxZ, -5);
            Floor(second.maxX, second.minZ, end, second.maxZ, -5);
            Floor(left, second.maxZ, end, ground.max.z, -5);
            Floor(MazeX, MazeZ, right, back, MazeFloor);

            // The shafts reach one floor deeper.
            foreach (var box in plan.Boxes.Where(b => b.kind == "shaft" && b.min.y < 0 && b.min.y > -5.5f).ToList())
            {
                if (box.min.y < -4) box.min.y = MazeFloor;
                else plan.Boxes.Add(new() { kind = box.kind, material = box.material, color = box.color, use = box.use, min = box.min + Vector3.down * 5, max = box.max + Vector3.down * 5 });
            }
            foreach (var lift in plan.elevators) lift.minFloor = -2;

            var (north, east) = DigMaze();
            void Wall(float x0, float z0, float x1, float z1) => plan.Boxes.Add(new() { kind = "wall", material = "plaster", color = "#ffffff", use = "solid", min = new(x0 - 0.1f, MazeFloor, z0 - 0.1f), max = new(x1 + 0.1f, MazeFloor + 4.7f, z1 + 0.1f) });
            Wall(MazeX, MazeZ, right, MazeZ);
            Wall(MazeX, MazeZ, MazeX, back);
            // Neighbors in one line become one long wall.
            for (int z = 0; z < MazeDepth; z++)
                for (int x = 0, from = 0; x <= MazeWidth; x++)
                    if (x == MazeWidth || !north[x, z]) { if (x > from) Wall(MazeX + from * MazeCell, MazeZ + (z + 1) * MazeCell, MazeX + x * MazeCell, MazeZ + (z + 1) * MazeCell); from = x + 1; }
            for (int x = 0; x < MazeWidth; x++)
                for (int z = 0, from = 0; z <= MazeDepth; z++)
                    if (z == MazeDepth || !east[x, z]) { if (z > from) Wall(MazeX + (x + 1) * MazeCell, MazeZ + from * MazeCell, MazeX + (x + 1) * MazeCell, MazeZ + z * MazeCell); from = z + 1; }

            for (int x = 0; x < MazeWidth; x++)
                for (int z = 0; z < MazeDepth; z++)
                {
                    if ((x + z) % 2 == 1 || IsShaft(x, z)) continue;
                    Vector3 middle = new(MazeX + (x + 0.5f) * MazeCell, MazeFloor + 4.64f, MazeZ + (z + 0.5f) * MazeCell);
                    plan.Boxes.Add(new() { kind = "decor", material = "light", color = "#fff0b0", use = "decor", min = middle - new Vector3(0.9f, 0.02f, 0.45f), max = middle + new Vector3(0.9f, 0.04f, 0.45f) });
                }

            // Ten doors, five on the front wall and five on the back wall.
            levelDoors.Clear();
            for (int i = 0; i < 10; i++)
            {
                float x = MazeX + (i % 5 * 3 + 2) * MazeCell - MazeCell / 2;
                levelDoors.Add(i < 5 ? (new(x, MazeFloor, MazeZ + 0.1f), 0) : (new(x, MazeFloor, back - 0.1f), 180));
            }
        }

        static bool IsShaft(int x, int z) => (x, z) is (5, 4) or (12, 7);

        // Every cell can be reached without going through an elevator.
        static (bool[,] north, bool[,] east) DigMaze()
        {
            bool[,] north = new bool[MazeWidth, MazeDepth], east = new bool[MazeWidth, MazeDepth], seen = new bool[MazeWidth, MazeDepth];
            for (int x = 0; x < MazeWidth; x++) for (int z = 0; z < MazeDepth; z++) (north[x, z], east[x, z], seen[x, z]) = (true, true, IsShaft(x, z));
            void Open(Vector2Int a, Vector2Int b)
            {
                if (a.x != b.x) east[Mathf.Min(a.x, b.x), a.y] = false;
                else north[a.x, Mathf.Min(a.y, b.y)] = false;
            }
            var path = new Stack<Vector2Int>();
            path.Push(Vector2Int.zero);
            seen[0, 0] = true;
            while (path.Count > 0)
            {
                var here = path.Peek();
                var free = new[] { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left }.Select(w => here + w)
                    .Where(c => c.x >= 0 && c.y >= 0 && c.x < MazeWidth && c.y < MazeDepth && !seen[c.x, c.y]).ToList();
                if (free.Count == 0) { path.Pop(); continue; }
                var next = free[dice.Next(free.Count)];
                Open(here, next);
                seen[next.x, next.y] = true;
                path.Push(next);
            }
            for (int x = 0; x < MazeWidth; x++)
                for (int z = 0; z < MazeDepth; z++)
                {
                    if (z < MazeDepth - 1 && dice.NextDouble() < 0.4) north[x, z] = false;
                    if (x < MazeWidth - 1 && dice.NextDouble() < 0.4) east[x, z] = false;
                }
            Open(new(5, 4), new(5, 3)); // in front of the elevator doors
            Open(new(12, 7), new(12, 8));
            return (north, east);
        }

        // Frames of light around pure black. What is behind them is another scene.
        static void BuildGate()
        {
            var gate = new GameObject("Backrooms Gate").AddComponent<BackroomsGate>(); // not in the mall: it stays awake while the mall sleeps
            Set(gate, "player", Object.FindAnyObjectByType<PlayerMovement>());
            Set(gate, "hud", Object.FindAnyObjectByType<Hud>());
            var fall = Loudspeaker("Fall", gate.transform);
            fall.clip = Real("vhs_boom", Clip("click_001"));
            Set(gate, "fall", fall);

            var holder = new GameObject("Level Doors").transform;
            holder.SetParent(store);
            var canvas = Canvas("Level Signs", RenderMode.WorldSpace).transform;
            canvas.SetParent(holder);
            canvas.localScale = Vector3.one * 0.01f;
            var levels = BackroomsLevels.All(materials);
            Material black = materials.Plain("#000000", 0);
            var doors = new List<Object>();
            for (int i = 0; i < levelDoors.Count; i++)
            {
                var (place, turn) = levelDoors[i];
                var door = new GameObject($"Door To Level {i}").transform;
                door.SetParent(holder);
                door.SetPositionAndRotation(place + Quaternion.Euler(0, turn, 0) * Vector3.forward * 0.35f, Quaternion.Euler(0, turn, 0));
                doors.Add(door);
                Material glow = materials.Shine("#" + ColorUtility.ToHtmlStringRGB(levels[i].lampColor));
                Moving("Black", door, black, new(0, 1.2f, -0.33f), new(1.5f, 2.4f, 0.02f), false);
                foreach (int side in new[] { -1, 1 }) Moving("Frame", door, glow, new(side * 0.8f, 1.22f, -0.31f), new(0.09f, 2.45f, 0.08f), false);
                Moving("Frame", door, glow, new(0, 2.45f, -0.31f), new(1.69f, 0.09f, 0.08f), false);
                var name = Label(canvas, $"Level {i}", $"LEVEL {levels[i].number}\n<size=20>{levels[i].title}</size>", 38, "#fff3c0", Vector2.one / 2, Vector2.zero, new(420, 110));
                name.transform.SetPositionAndRotation(place + Quaternion.Euler(0, turn, 0) * new Vector3(0, 3, 0.03f), Quaternion.Euler(0, turn + 180, 0));
            }
            Set(gate, "doors", doors.ToArray());
        }
    }
}
