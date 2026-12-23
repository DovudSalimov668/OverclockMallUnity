using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    /// <summary>
    /// The mall of the browser game, read from mall.json. Tools/export-mall.mjs makes that file.
    /// Only the Editor needs it: the finished scene contains everything.
    /// </summary>
    public partial class MallPlan
    {
        public class Area
        {
            public float minX, minZ, maxX, maxZ;
            public float Width => maxX - minX;
            public float Depth => maxZ - minZ;
            public Vector3 Center(float y) => new((minX + maxX) / 2, y, (minZ + maxZ) / 2);
        }

        public class Shop : Area { public string id, name, zone; public int floor, facing; }
        public class Place : Area { public string kind, name; public int floor; }
        public class Bench : Area { public float y; }
        public class Ramp : Area { public float lowY, highY; public string axis, kind; public int ascending; }
        public class Lift : Area { public int doorSide, minFloor, maxFloor; public float doorMinX, doorMaxX, phase; }
        public class Sign { public string text, color, axis; public float x, y, z, width, height; public int facing; }
        public class Point { public float x, y, z, yaw; public int floor; public Vector3 Position => new(x, y, z); }
        public class Sealed { public float[] box; public string zone; }

        /// <summary>One box. "use" is solid, hidden (solid, but not drawn) or decor (drawn, but not solid).</summary>
        public class Box
        {
            public string kind, material, color, use;
            public Vector3 min, max;
            public Vector3 Size => max - min;
            public Vector3 Center => (min + max) / 2;
        }

        public string seed;
        public float width, depth, floorHeight;
        public int floors;
        public Area atrium;
        public List<Ramp> ramps;
        public List<Shop> stores;
        public List<Sign> signs, wayfinding;
        public List<Bench> benches;
        public List<Place> areas;
        public List<Lift> elevators;
        public List<Sealed> sealedBoxes;
        public List<Point> infoBoards, spawns;
        public float[] secretDoor;
        [JsonProperty("boxes")] public List<JArray> rawBoxes;
        [JsonProperty("loot")] public List<JArray> rawLoot;

        [JsonIgnore] public List<Box> Boxes { get; } = new();

        public static MallPlan Read(string json)
        {
            var plan = JsonConvert.DeserializeObject<MallPlan>(json);
            foreach (var b in plan.rawBoxes)
                plan.Boxes.Add(new Box
                {
                    kind = (string)b[0], material = (string)b[1], color = (string)b[2],
                    min = new((float)b[3], (float)b[4], (float)b[5]), max = new((float)b[6], (float)b[7], (float)b[8]),
                    use = (string)b[9]
                });
            return plan;
        }

        /// <summary>-2 are the Backrooms, -1 is the basement, 0 the ground floor.</summary>
        public int FloorOf(float y) => Mathf.Clamp(Mathf.FloorToInt((y + 0.4f) / floorHeight), -2, floors - 1);
    }
}
