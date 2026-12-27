using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Makes the bodies of the robots out of simple shapes. Every kind has a body, glowing eyes
    /// that show its mood, and sometimes a part that turns.
    /// </summary>
    public partial class RobotModels
    {
        const float FlashSeconds = 0.08f;

        readonly Material body, bodyHit, calm, angry, friendly;
        readonly Dictionary<string, (Mesh body, Mesh eyes, Mesh spinning)> meshes = new();
        readonly Dictionary<Robot, float> flashUntil = new();

        readonly Dictionary<string, AnimatedModel> animated = new();
        // The parts that change, so we only have to look for them once.
        readonly Dictionary<Robot, (MeshRenderer eyes, MeshRenderer body, Transform spinning, RobotLook look, bool isEvil)> views = new();

        MeshSketch sketch; // the mesh that is being made right now

        public RobotModels(Material body, Material calm, Material angry, AnimatedModel[] looks)
        {
            foreach (var look in looks)
                if (look.model != null) animated[look.kind] = look;
            this.body = body;
            this.calm = calm;
            this.angry = angry;
            friendly = new Material(calm) { name = "Robot on your side", color = new Color(0.35f, 1.1f, 0.45f) };
            bodyHit = new Material(body) { name = "Robot was hit" };
            bodyHit.SetColor("_EmissionColor", new Color(0.7f, 0.7f, 0.7f));
        }

        public GameObject Build(string kind, RobotDef def)
        {
            if (animated.TryGetValue(kind, out var moving)) return BuildAnimated(moving, def);
            if (!meshes.TryGetValue(kind, out var look))
                look = meshes[kind] = kind switch
                {
                    "drone" or "eyedrone" => (DroneBody(), DroneEyes(), DroneRotor()),
                    _ when Human.Is(kind) => (DecoyBody(), Beacon(), null),
                    "terminator" => (DecoyBody(), Beacon(), null), // only without the downloaded model
                    "mech" or "walker" or "warden" => (MechBody(), MechEyes(), null),
                    "janitor" => (JanitorBody(), MechEyes(), null),
                    _ => (VacuumBody(), VacuumEyes(), VacuumBrush())
                };

            var robot = Start(def);
            Show(robot, "Body", look.body, body);
            Show(robot, "Eyes", look.eyes, calm);
            if (look.spinning != null) Show(robot, "Spinning", look.spinning, body);
            if (kind is "drone" or "eyedrone") FourRotors(robot.transform.Find("Spinning"));
            if (kind is "drone" or "eyedrone" or "vacuum" or "crawler") robot.AddComponent<RobotSway>().Setup(def.flyHeight > 0);
            return robot;
        }

        // One rotor becomes four, one in every corner.
        static void FourRotors(Transform rotor)
        {
            var holder = new GameObject("Rotors").transform;
            holder.SetParent(rotor.parent, false);
            foreach (var corner in new[] { new Vector3(-1, 0, -1), new(-1, 0, 1), new(1, 0, -1), new(1, 0, 1) })
                Object.Instantiate(rotor, holder).localPosition = corner * 0.42f + Vector3.up * 0.245f;
            Object.DestroyImmediate(rotor.gameObject);
            holder.name = "Spinning";
        }

        static GameObject Start(RobotDef def)
        {
            var robot = new GameObject(def.name, typeof(Health), typeof(BoxCollider));
            var box = robot.GetComponent<BoxCollider>();
            float width = (float)def.radius * 2, height = (float)def.height;
            box.size = new Vector3(width, height, width);
            box.center = Vector3.up * height / 2;
            return robot;
        }

        // The model plays its animations. The light on its head shows its mood.
        GameObject BuildAnimated(AnimatedModel look, RobotDef def)
        {
            var robot = Start(def);
            var holder = new GameObject("Body").transform;
            holder.SetParent(robot.transform, false);
            var model = Object.Instantiate(look.model, holder);
            model.AddComponent<RobotLook>().Setup(look, (float)def.height);
            // The Terminator has eyes of its own.
            if (Human.Is(look.kind) || System.Array.Exists(model.GetComponentsInChildren<MeshRenderer>(), r => r.name == "Eyes")) return robot;
            if (look.hasLights)
            {
                if (def.flyHeight > 0) robot.AddComponent<RobotSway>().Setup(true);
                return robot;
            }
            if (!meshes.TryGetValue("beacon", out var light)) light = meshes["beacon"] = (null, Beacon(), null);
            Show(robot, "Eyes", light.eyes, calm);
            var head = System.Array.Find(model.GetComponentsInChildren<Transform>(), t => t.name == "Head_end");
            if (head != null)
            {
                var eyes = robot.transform.Find("Eyes");
                eyes.position = head.position;
                eyes.SetParent(head, true);
            }
            return robot;
        }

        Mesh Beacon()
        {
            Begin();
            At(0, 0, 0, "#ffffff", Surface.Plastic).Cylinder(0.09f, 0.12f, 0.12f, 14);
            return End("Beacon");
        }

        /// <summary>The same shapes without a brain: for your helpers and your hologram.</summary>
        public GameObject BuildFriend(string kind)
        {
            if (!meshes.TryGetValue(kind, out var look))
                look = meshes[kind] = kind switch
                {
                    "turret" => (TurretBody(), TurretEyes(), null),
                    "decoy" => (null, DecoyBody(), null),
                    _ => (VacuumBody(), VacuumEyes(), VacuumBrush())
                };
            var friend = new GameObject(kind);
            if (look.body != null) Show(friend, "Body", look.body, body);
            Show(friend, "Eyes", look.eyes, friendly);
            if (look.spinning != null) Show(friend, "Spinning", look.spinning, body);
            return friend;
        }

        static void Show(GameObject robot, string name, Mesh mesh, Material material)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(robot.transform, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        public void Flash(Robot robot)
        {
            flashUntil[robot] = Time.time + FlashSeconds;
            if (views.TryGetValue(robot, out var view) && view.look != null) view.look.Flinch();
        }

        /// <summary>Red eyes: it is after you. The whole robot lights up for a moment when you hit it.</summary>
        public void ShowMood(Robot robot)
        {
            if (!views.TryGetValue(robot, out var view))
            {
                view.eyes = System.Array.Find(robot.GetComponentsInChildren<MeshRenderer>(), r => r.name == "Eyes");
                view.look = robot.GetComponentInChildren<RobotLook>();
                view.body = robot.transform.Find("Body").GetComponent<MeshRenderer>();
                view.spinning = robot.transform.Find("Spinning");
                view.isEvil = view.look != null && view.look.HasRedEyes;
                views[robot] = view;
            }
            if (view.eyes != null) view.eyes.sharedMaterial = robot.IsAngry || view.isEvil ? angry : calm;
            bool hit = flashUntil.TryGetValue(robot, out float until);
            if (hit && Time.time >= until)
            {
                flashUntil.Remove(robot);
                hit = false;
            }
            if (view.look != null) view.look.Show(hit, robot.IsAngry);
            else view.body.sharedMaterial = hit ? bodyHit : body;
            if (view.spinning == null) return;
            float turn = (robot.IsAngry ? 1400 : 700) * Time.deltaTime;
            if (view.spinning.childCount == 0) view.spinning.Rotate(0, turn, 0);
            else foreach (Transform rotor in view.spinning) rotor.Rotate(0, turn, 0);
        }

        public void Forget(Robot robot)
        {
            flashUntil.Remove(robot);
            views.Remove(robot);
        }

        // ---------------------------------------------------------------- shapes

        void Begin() => sketch = new MeshSketch();
        Mesh End(string name) => sketch.Build(name);

        MeshSketch At(float x, float y, float z, string color, Surface surface, float turnX = 0, float turnY = 0, float turnZ = 0)
        {
            sketch.Place(new Vector3(x, y, z), Quaternion.Euler(turnX, turnY, turnZ), Vector3.one, PartCatalog.ParseColor(color), surface);
            return sketch;
        }

        public void Dispose()
        {
            foreach (var (a, b, c) in meshes.Values)
                foreach (var mesh in new[] { a, b, c })
                    if (mesh != null) Object.Destroy(mesh);
            Object.Destroy(bodyHit);
            Object.Destroy(friendly);
        }
    }
}
