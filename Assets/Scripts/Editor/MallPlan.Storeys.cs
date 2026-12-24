using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // The browser game has four floors. Here, the building grows: more floors on top, made of the same slabs, stairs and escalators.
    [NoAutoStaticsCleanup] // the lists never change
    public partial class MallPlan
    {
        static readonly HashSet<string> building = new() { "slab", "rail", "escalator", "stairs", "shaft" };
        static readonly HashSet<string> furniture = new() { "planter", "bench", "kiosk" };

        /// <summary>The floors above this one have no shops, but a world of their own.</summary>
        [Newtonsoft.Json.JsonIgnore] public int ShopFloors { get; private set; }

        /// <summary>Adds floors until there are "count" of them. The last one is a roof under the open sky.</summary>
        public void Grow(int count)
        {
            ShopFloors = floors;
            int top = floors - 1;
            float oldRoof = floors * floorHeight, roof = (count - 1) * floorHeight;
            var old = Boxes.ToList();
            int FloorAt(Box box) => Mathf.FloorToInt((box.min.y + 0.35f) / floorHeight);

            // The old roof goes away, and so does the end of the stairs that is there now.
            Boxes.RemoveAll(b => b.kind == "slab" && b.max.y > oldRoof - 0.1f);
            Boxes.RemoveAll(b => FloorAt(b) == top && b.kind is "stairs" or "shaft" && b.min.y > top * floorHeight);

            for (int from = top; from < count - 1; from++)
            {
                // Stairs and escalators take turns between two places, or they would stand in each other's way.
                int like = from % 2 == 1 ? 1 : 2;
                foreach (var box in old.Where(b => building.Contains(b.kind)))
                {
                    int floor = FloorAt(box);
                    bool isUpper = box.kind is "slab" or "rail";
                    if (floor == (isUpper ? like + 1 : like)) Boxes.Add(Raised(box, from - like));
                }
                foreach (var ramp in ramps.Where(r => r.lowY >= like * floorHeight - 0.1f && r.highY <= (like + 1) * floorHeight + 0.1f).ToList())
                {
                    float up = (from - like) * floorHeight;
                    ramps.Add(new Ramp { minX = ramp.minX, maxX = ramp.maxX, minZ = ramp.minZ, maxZ = ramp.maxZ, lowY = ramp.lowY + up, highY = ramp.highY + up, axis = ramp.axis, kind = ramp.kind, ascending = ramp.ascending });
                }
                foreach (var sign in wayfinding.Where(w => w.text == $"▲ FLOOR {like + 1}").ToList())
                    wayfinding.Add(new Sign { text = $"▲ FLOOR {from + 1}", color = sign.color, axis = sign.axis, facing = sign.facing, x = sign.x, y = sign.y + (from - like) * floorHeight, z = sign.z, width = sign.width, height = sign.height });
                foreach (var board in old.Where(b => b.kind == "infoboard" && FloorAt(b) == 2)) Boxes.Add(Raised(board, from + 1 - 2));
            }
            // The highest floor: its stairs only come up.
            foreach (var box in old.Where(b => FloorAt(b) == top && b.kind is "stairs" or "shaft" && b.min.y > top * floorHeight)) Boxes.Add(Raised(box, count - 1 - top));
            // Up there is no wall under the beams over the doors, so they would float in the sky.
            Boxes.RemoveAll(b => b.kind == "shaft" && b.min.y > roof + 1.5f);

            // The outer walls and the pillars of the atrium reach up to the roof. There, a low wall keeps you from falling down.
            foreach (var box in Boxes.Where(b => b.kind is "wall" or "pillar" && Mathf.Abs(b.max.y - oldRoof) < 0.1f && b.Size.y > floorHeight * 2))
                box.max.y = box.kind == "wall" ? roof + 1.15f : roof - 0.3f;

            ClearNewRamps(top);
            foreach (var lift in elevators) lift.maxFloor = count - 1;
            floors = count;
        }

        Box Raised(Box box, int storeys)
        {
            var up = Vector3.up * (storeys * floorHeight);
            return new Box { kind = box.kind, material = box.material, color = box.color, use = box.use, min = box.min + up, max = box.max + up };
        }

        // The old top floor gets escalators now, so benches and plants have to make room.
        void ClearNewRamps(int floor)
        {
            float y = floor * floorHeight;
            var places = ramps.Where(r => r.kind == "escalator" && Mathf.Abs(r.lowY - y) < 0.1f).ToList();
            Boxes.RemoveAll(b => furniture.Contains(b.kind) && Mathf.Abs(b.min.y - y) < 1.5f &&
                places.Any(p => b.max.x > p.minX - 3 && b.min.x < p.maxX + 3 && b.max.z > p.minZ - 1.2f && b.min.z < p.maxZ + 1.2f));
        }
    }
}
