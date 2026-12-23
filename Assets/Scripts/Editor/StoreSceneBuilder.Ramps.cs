using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Stairs and escalators. You walk on a smooth slope; the steps are only a picture on top of it.
    public static partial class StoreSceneBuilder
    {
        const float PanelHeight = 1, PanelWidth = 0.15f;
        static readonly List<Escalators.Belt> belts = new();

        static void BuildRamps()
        {
            var holder = new GameObject("Ramps") { isStatic = true }.transform;
            holder.SetParent(store);
            belts.Clear();
            Transform steps = null; // all escalators are alike, so they share one set of steps
            foreach (var ramp in plan.ramps)
            {
                bool alongX = ramp.axis == "x";
                float run = alongX ? ramp.Width : ramp.Depth, width = alongX ? ramp.Depth : ramp.Width;
                float rise = ramp.highY - ramp.lowY, length = Mathf.Sqrt(run * run + rise * rise);
                // Everything is built as if it goes up along z, then turned into place.
                var up = Quaternion.LookRotation((alongX ? Vector3.right : Vector3.forward) * ramp.ascending);
                Vector3 middle = ramp.Center((ramp.lowY + ramp.highY) / 2);
                var slope = up * Quaternion.Euler(-Mathf.Atan2(rise, run) * Mathf.Rad2Deg, 0, 0);

                Slope(holder, middle, slope, new(width, 0.3f, length), new(0, -0.15f, 0));
                bool escalator = ramp.kind == "escalator";
                if (!escalator) { DrawSteps(mesher, middle, up, run, rise, width, false); continue; }

                if (steps == null)
                {
                    var one = new BoxMesher("Escalator Steps");
                    DrawSteps(one, Vector3.zero, Quaternion.identity, run, rise, width - 0.02f, true);
                    steps = new GameObject("Steps").transform;
                    one.Build(steps, mesh => UnityEditor.AssetDatabase.AddObjectToAsset(mesh, MallMeshPath));
                }
                Material sides = materials.Plain("#1b1f2b", 0.75f, 0.6f);
                var mine = Object.Instantiate(steps, store);
                mine.name = "Escalator Steps";
                mine.SetPositionAndRotation(middle, up);
                // On the right you go up, on the left you come down.
                var offset = new Vector3(0, 0, middle.z) + (alongX ? Vector3.zero : new Vector3(middle.x, 0, 0));
                bool goesUp = Vector3.Dot(offset, Vector3.Cross(Vector3.up, up * Vector3.forward)) > 0;
                belts.Add(new Escalators.Belt
                {
                    steps = mine, way = slope * Vector3.forward * (goesUp ? 1 : -1), middle = middle, turn = slope,
                    size = new(width, 0, length), stepLength = length / StepCount(rise)
                });
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * (width + PanelWidth) / 2;
                    Slope(holder, middle, slope, new(PanelWidth, PanelHeight, length), new(x, PanelHeight / 2, 0));
                    mesher.Add(materials.Glass, middle + slope * new Vector3(x, 0.55f, 0), new(0.03f, 0.75f, length), slope);
                    mesher.Add(materials.PlasticDark, middle + slope * new Vector3(x, 0.96f, 0), new(0.1f, 0.08f, length), slope);
                    mesher.Add(sides, middle + slope * new Vector3(x, -0.05f, 0), new(PanelWidth, 0.5f, length), slope);
                }
                mesher.Add(sides, middle + slope * new Vector3(0, -0.36f, 0), new(width, 0.1f, length), slope);
                // Metal plates where the steps come out of the floor and go back into it.
                foreach (int end in new[] { -1, 1 })
                    mesher.Add(materials.Metal, middle + up * new Vector3(0, end * rise / 2 + 0.006f, end * (run / 2 + 0.2f)), new(width, 0.02f, 0.75f), up);
            }
            if (steps != null) Object.DestroyImmediate(steps.gameObject);
        }

        // A turned box that you can stand on.
        static void Slope(Transform holder, Vector3 middle, Quaternion slope, Vector3 size, Vector3 offset)
        {
            var piece = new GameObject("Slope", typeof(BoxCollider)) { isStatic = true };
            piece.transform.SetParent(holder);
            piece.transform.SetPositionAndRotation(middle + slope * offset, slope);
            piece.GetComponent<BoxCollider>().size = size;
        }

        static int StepCount(float rise) => Mathf.RoundToInt(rise / 0.19f);

        static void DrawSteps(BoxMesher into, Vector3 middle, Quaternion up, float run, float rise, float width, bool escalator)
        {
            int count = StepCount(rise);
            float deep = run / count, high = rise / count;
            var material = escalator ? materials.PlasticGrey : materials.ForMall("concrete", "#ffffff");
            for (int i = 0; i < count; i++)
            {
                // The slope runs through the middle of every step, so your feet are never far off.
                var center = new Vector3(0, (i + 0.5f) * high - rise / 2 - 0.13f, (i + 0.5f) * deep - run / 2);
                into.Add(material, middle + up * center, new(width, 0.26f, deep), up);
                if (escalator) // a yellow edge, as on real ones
                    into.Add(materials.Warning, middle + up * (center + new Vector3(0, 0.131f, -deep / 2 + 0.02f)), new(width, 0.004f, 0.03f), up);
            }
        }

        static Vector3 MallBench(MallPlan.Bench bench) => new(bench.minX, bench.y - BenchTop, bench.minZ);

        static void BuildMallPlayer()
        {
            var start = plan.spawns[0];
            var player = BuildPlayerAndParts(start.Position + Vector3.up * 0.05f, start.yaw, 130);
            BuildElevators(player, Object.FindAnyObjectByType<Hud>());
            var escalators = new GameObject("Escalators").AddComponent<Escalators>();
            Set(escalators, "player", player);
            escalators.Belts = belts.ToArray();
            BuildSecrets(Object.FindAnyObjectByType<GameData>(), player, Object.FindAnyObjectByType<PartSpawner>(),
                Object.FindAnyObjectByType<RobotSpawner>(), Object.FindAnyObjectByType<Hud>());
        }
    }
}
