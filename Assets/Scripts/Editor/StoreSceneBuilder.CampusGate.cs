using System.Linq;
using OverclockMall.Campus;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall.EditorTools
{
    // The way to the campus and back, and what waits there.
    public static partial class StoreSceneBuilder
    {
        // A glowing arch to walk through. Its blue arrow shows where you come out.
        static Transform Arch(Transform parent, Vector3 place, float turn, string text, string color)
        {
            var arch = new GameObject("Arch").transform;
            arch.SetParent(parent, false);
            arch.localPosition = place;
            arch.localRotation = Quaternion.Euler(0, turn, 0);
            Material glow = materials.Shine(color), dark = materials.Plain("#141722", 0.8f, 0.55f);
            foreach (int side in new[] { -1, 1 })
            {
                Moving("Post", arch, dark, new(side * 1.45f, 1.5f, 0), new(0.4f, 3, 0.6f), true);
                Moving("Light", arch, glow, new(side * 1.23f, 1.5f, 0), new(0.05f, 2.9f, 0.3f), false);
            }
            Moving("Top", arch, dark, new(0, 3.2f, 0), new(3.3f, 0.45f, 0.6f), true);
            Moving("Light", arch, glow, new(0, 2.95f, 0), new(2.45f, 0.05f, 0.3f), false);
            var canvas = Canvas("Sign", RenderMode.WorldSpace).transform;
            canvas.SetParent(arch, false);
            canvas.localScale = Vector3.one * 0.01f;
            foreach (int side in new[] { -1, 1 })
            {
                var label = Label(canvas, "Name", text, 28, "#ffffff", Vector2.one / 2, Vector2.zero, new(330, 44)).transform;
                label.SetPositionAndRotation(arch.TransformPoint(0, 3.2f, side * 0.31f), arch.rotation * Quaternion.Euler(0, side > 0 ? 180 : 0, 0));
            }
            return arch;
        }

        // In the middle of the ground floor, right behind the place where you start.
        static void BuildCampusGate()
        {
            var gate = new GameObject("Campus Gate").AddComponent<CampusGate>(); // not in the mall, because that is hidden while you are away
            Set(gate, "player", Object.FindAnyObjectByType<PlayerMovement>());
            Set(gate, "hud", Object.FindAnyObjectByType<Hud>());
            Set(gate, "robots", Object.FindAnyObjectByType<RobotSpawner>());
            Set(gate, "parts", Object.FindAnyObjectByType<PartSpawner>());
            Set(gate, "mall", store.gameObject);
            Set(gate, "arch", Arch(store, new(-46.5f, 0, 0), 90, "UNIVERSITY CAMPUS", "#ffd23f"));
            var sound = Loudspeaker("Whoosh", gate.transform);
            sound.clip = Real("steel_door", Clip("click_001"));
            Set(gate, "sound", sound);
        }

        static void BuildCampusFlags()
        {
            var material = materials.ForCampus("flags");
            for (int i = 0; i < 3; i++)
            {
                var mesh = new Mesh { name = "Campus flag " + i };
                mesh.SetVertices(new Vector3[] { new(0, 0, 0), new(2, 0, 0), new(2, 1.2f, 0), new(0, 1.2f, 0) });
                mesh.SetUVs(0, new Vector2[] { new(i / 3f, 0), new((i + 1) / 3f, 0), new((i + 1) / 3f, 1), new(i / 3f, 1) });
                mesh.SetColors(Enumerable.Repeat(Color.white, 4).ToArray());
                mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                var flag = new GameObject("Flag", typeof(MeshFilter), typeof(MeshRenderer));
                flag.transform.SetParent(campusRoot, false);
                flag.transform.localPosition = new(70.05f + i * 3, 6.8f, -52);
                flag.GetComponent<MeshFilter>().sharedMesh = SaveCampusMesh(mesh);
                flag.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
            // Water that jumps out of the fountains and falls back.
            foreach (var jet in campusFile.jets)
            {
                var water = new GameObject("Fountain").AddComponent<ParticleSystem>();
                water.transform.SetParent(campusRoot, false);
                water.transform.SetLocalPositionAndRotation(new(jet[0], 0.6f, jet[1]), Quaternion.Euler(-90, 0, 0));
                float speed = Mathf.Sqrt(2 * 9.81f * jet[2]);
                var main = water.main;
                (main.startSpeed, main.startLifetime, main.startSize, main.gravityModifier) = (new(speed * 0.9f, speed), 2 * speed / 9.81f, new(0.05f, 0.13f), 1);
                (main.startColor, main.maxParticles, main.prewarm) = (new Color(0.55f, 0.7f, 0.8f, 0.7f), 400, true);
                var emission = water.emission;
                emission.rateOverTime = 130;
                var shape = water.shape;
                (shape.shapeType, shape.angle, shape.radius) = (ParticleSystemShapeType.Cone, 5, 0.06f);
                water.GetComponent<ParticleSystemRenderer>().sharedMaterial = materials.Smoke;
            }
        }

        static void CampusRobots(CampusArea area)
        {
            var map = CampusHolder("Robot Posts").gameObject.AddComponent<WalkMap>();
            // The map is made after the campus has moved to its place.
            SetBounds(map, "all", new Bounds(campusPlace + new Vector3(0, 7.5f, 24), new(230, 18, 206)));
            SetBounds(map, "hall", new Bounds(campusPlace + new Vector3(0, 0.8f, 24), new(230, 3, 206)));
            void Put(string kind, int count, Vector3 place, float turn, float sight = 0, params Vector3[] route)
            {
                var post = new GameObject("Post " + kind).AddComponent<RobotPost>();
                post.transform.SetParent(map.transform, false);
                post.transform.SetLocalPositionAndRotation(place, Quaternion.Euler(0, turn, 0));
                (post.kind, post.count, post.sight, post.route) = (kind, count, sight, route.Select(r => campusPlace + r).ToArray());
            }
            void InRoom(string kind, int count, string name)
            {
                var room = campusFile.rooms.First(r => r.name == name);
                Put(kind, count, new(room.at[0], room.y, room.at[1]), room.turn);
            }
            Put("vacuum", 3, new(-22, 0, 52), 90);
            Put("crawler", 2, new(14, 0, 57), 180);
            Put("walker", 1, new(0, 0, 80), 180);
            Vector3 a = new(-40, 0, -30), b = new(40, 0, -30), c = new(40, 0, -60), d = new(-40, 0, -60);
            Put("drone", 1, b, 0, 0, c, d, a, b);
            Vector3 e = new(-14, 0, 54), f = new(14, 0, 54), g = new(14, 0, 82), h = new(-14, 0, 82);
            Put("eyedrone", 1, e, 0, 0, f, g, h, e);
            foreach (string room in new[] { "Cybersecurity laboratory", "Library", "Canteen", "Boardroom", "Assembly hall", "Computer laboratory", "Examination hall" }) InRoom("terminator", 1, room);
            InRoom("crawler", 2, "Sports hall");
            InRoom("vacuum", 3, "Arc gallery, centre");
            InRoom("mech", 1, "Outdoor court");
            // People: guards at the gate and the doors, soldiers in the yard, sport in the hall.
            Put("guard", 2, new(-8, 0, -34), 180);
            Put("officer", 2, new(24, 0, -44), -90);
            Put("soldier", 3, new(-10, 0, 70), 90);
            Put("sniper", 1, new(12, 0, 88), 180, 38);
            InRoom("runner", 3, "Sports hall");
            InRoom("director", 1, "Boardroom");
            InRoom("medic", 1, "Canteen");
            InRoom("guardess", 1, "Library");
            Set(area, "map", map);
        }

        // Computer parts lie on the teacher's desks and in the rooms where they belong.
        static void CampusLoot(CampusArea area)
        {
            var places = CampusHolder("Loot Spots");
            foreach (var things in campusFile.things.Where(t => t.type is "teacher" or "pcdesk" or "office" or "meeting" or "table4"))
            {
                string kind = things.type switch { "table4" => "foodcourt", "pcdesk" => things.zone[0] == 'F' ? "serverroom" : "pc", "meeting" => "mobile", "office" => "audio", _ => "pc" };
                int step = things.type is "teacher" or "meeting" ? 1 : 3;
                for (int i = 0; i < things.colors.Length; i += step)
                {
                    var place = new Vector3(things.at[i * 4], things.at[i * 4 + 1], things.at[i * 4 + 2]);
                    var spot = new GameObject(kind).transform;
                    spot.SetParent(places, false);
                    spot.localPosition = place + Quaternion.Euler(0, things.at[i * 4 + 3], 0) * new Vector3(things.type == "teacher" ? -0.4f : 0, 0, 0) + Vector3.up * 0.79f;
                }
            }
            Set(area, "places", places);
        }
    }
}
