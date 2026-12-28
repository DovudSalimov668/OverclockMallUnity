using System;
using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall.Backrooms
{
    /// <summary>The fuses and batteries that lie around, and the exit door that needs the fuses.</summary>
    public partial class Finds : MonoBehaviour
    {
        const float Reach = 1.25f;

        [SerializeField] Material metal, dark, fuseGlow, batteryGlow, tapeGlow, exitClosed, exitOpen;

        class Thing
        {
            public Transform Shape;
            public bool IsFuse, IsTape;
        }

        readonly List<Thing> things = new();
        Transform door, wing;
        MeshRenderer sign;
        Light doorLight;
        float opening;

        public int FusesLeft { get; private set; }
        public int FusesNeeded { get; private set; }
        public Vector3 Exit => door.position;
        public event Action FoundFuse, FoundBattery, FoundTape, Escaped;

        public void Place(LevelMaker level, int fuses, int batteries, int tapes)
        {
            foreach (var thing in things) Destroy(thing.Shape.gameObject);
            things.Clear();
            FusesLeft = FusesNeeded = fuses;
            opening = 0;
            var cells = level.FreeCells;
            for (int i = 0; i < Mathf.Min(fuses + batteries, cells.Count); i++) things.Add(Make(cells[i], i < fuses));
            for (int i = 0; i < tapes; i++) things.Add(MakeTape(cells[(fuses + batteries + i) % cells.Count]));
            BuildDoor(level);
            if (home != null) Destroy(home.gameObject);
            home = null;
        }

        public IEnumerable<Vector3> Fuses()
        {
            foreach (var thing in things)
                if (thing.IsFuse) yield return thing.Shape.position;
        }

        public IEnumerable<Vector3> Tapes()
        {
            foreach (var thing in things)
                if (thing.IsTape) yield return thing.Shape.position;
        }

        // A video cassette: a black box with two wheels and a label.
        Thing MakeTape(Vector2Int cell)
        {
            var shape = new GameObject("Tape").transform;
            shape.SetParent(transform, false);
            shape.position = Maze.Middle(cell) + new Vector3(0, 0.95f, 0);
            Shape(shape, PrimitiveType.Cube, dark, Vector3.zero, new(0.38f, 0.21f, 0.05f));
            foreach (int side in new[] { -1, 1 })
            {
                Shape(shape, PrimitiveType.Cube, tapeGlow, new(0, 0.055f, side * 0.026f), new(0.3f, 0.06f, 0.004f));
                foreach (int wheel in new[] { -1, 1 }) Shape(shape, PrimitiveType.Cylinder, metal, new(wheel * 0.09f, -0.035f, side * 0.026f), new(0.075f, 0.004f, 0.075f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
            }
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(shape, false);
            (light.range, light.intensity, light.color) = (3, 1.2f, new Color(1, 0.35f, 0.3f));
            return new Thing { Shape = shape, IsTape = true };
        }

        Thing Make(Vector2Int cell, bool isFuse)
        {
            var shape = new GameObject(isFuse ? "Fuse" : "Battery").transform;
            shape.SetParent(transform, false);
            shape.position = Maze.Middle(cell) + new Vector3(0, 0.85f, 0);
            var glow = isFuse ? fuseGlow : batteryGlow;
            Shape(shape, PrimitiveType.Cylinder, glow, Vector3.zero, new(0.13f, 0.14f, 0.13f));
            foreach (int side in new[] { -1, 1 }) Shape(shape, PrimitiveType.Cylinder, metal, new(0, side * 0.17f, 0), new(0.16f, 0.045f, 0.16f));
            if (!isFuse) Shape(shape, PrimitiveType.Cylinder, metal, new(0, 0.24f, 0), new(0.06f, 0.03f, 0.06f));
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(shape, false);
            (light.range, light.intensity, light.color) = (3.2f, 1.6f, glow.color.maxColorComponent > 0 ? glow.color / glow.color.maxColorComponent : Color.white);
            return new Thing { Shape = shape, IsFuse = isFuse };
        }

        static MeshRenderer Shape(Transform parent, PrimitiveType type, Material material, Vector3 place, Vector3 size)
        {
            var shape = GameObject.CreatePrimitive(type);
            Destroy(shape.GetComponent<Collider>());
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = place;
            shape.transform.localScale = size;
            var look = shape.GetComponent<MeshRenderer>();
            look.sharedMaterial = material;
            return look;
        }

        // In the middle of its cell, so you can see it from all sides.
        void BuildDoor(LevelMaker level)
        {
            if (door != null) Destroy(door.gameObject);
            door = new GameObject("Exit").transform;
            door.SetParent(transform, false);
            door.position = Maze.Middle(level.ExitCell);
            float high = Mathf.Min(2.3f, level.Look.height - 0.35f);
            // The door looks towards the way you come from.
            var way = Maze.Middle(level.Maze.Next(level.ExitCell, level.StartCell)) - door.position;
            if (way != Vector3.zero) door.rotation = Quaternion.LookRotation(way);
            foreach (int side in new[] { -1, 1 }) Shape(door, PrimitiveType.Cube, metal, new(side * 0.68f, high / 2, 0), new(0.16f, high, 0.35f));
            Shape(door, PrimitiveType.Cube, metal, new(0, high + 0.08f, 0), new(1.52f, 0.16f, 0.35f));
            wing = Shape(door, PrimitiveType.Cube, dark, new(0, high / 2, 0), new(1.2f, high, 0.12f)).transform;
            sign = Shape(door, PrimitiveType.Cube, exitClosed, new(0, high + 0.22f, 0), new(0.8f, 0.14f, 0.12f));
            doorLight = new GameObject("Light").AddComponent<Light>();
            doorLight.transform.SetParent(door, false);
            doorLight.transform.localPosition = new(0, high - 0.1f, 0.7f);
            (doorLight.range, doorLight.intensity, doorLight.color) = (6, 3, Color.red);
            if (FusesNeeded == 0) OpenDoor();
        }

        void OpenDoor()
        {
            sign.sharedMaterial = exitOpen;
            doorLight.color = new Color(0.3f, 1, 0.45f);
        }

        /// <summary>Called by the game while you play.</summary>
        public void Check(Vector3 player)
        {
            for (int i = things.Count - 1; i >= 0; i--)
            {
                var thing = things[i];
                thing.Shape.rotation = Quaternion.Euler(20, Time.time * 70, 0);
                if (Flat(thing.Shape.position - player) > Reach) continue;
                Destroy(thing.Shape.gameObject);
                things.RemoveAt(i);
                if (thing.IsTape) FoundTape?.Invoke();
                else if (!thing.IsFuse) FoundBattery?.Invoke();
                else
                {
                    FusesLeft--;
                    if (FusesLeft == 0) OpenDoor();
                    FoundFuse?.Invoke();
                }
            }
            if (CheckHome(player) || FusesLeft > 0) return;
            float distance = Flat(door.position - player);
            opening = Mathf.MoveTowards(opening, distance < 6 ? 1 : 0, Time.deltaTime * 1.3f);
            wing.localPosition = new Vector3(opening * 1.15f, wing.localPosition.y, 0);
            if (distance < 0.8f) Escaped?.Invoke();
        }

        static float Flat(Vector3 way) => new Vector2(way.x, way.z).magnitude;
    }
}
