using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    /// <summary>
    /// The Terminator model came without movements, and its bones have other names than the ones of
    /// your own character. This copies the movements from one skeleton to the other, once, in the
    /// Editor. The game only plays the result.
    /// </summary>
    [NoAutoStaticsCleanup] // the lists never change
    public static class TerminatorMaker
    {
        /// <summary>One robot without movements of its own: its files, the movements it learns, and what its bones are called.</summary>
        class Pupil
        {
            public string name, folder;
            public (string name, string from)[] moves; // the name in the game, and the movement it comes from
            public System.Func<string, string> bone = name => name;
            public string ModelPath => folder + name + ".fbx";
            public string PrefabPath => folder + name + ".prefab";
            public string movesFile;
            public string MovesPath => movesFile ?? folder + "Moves.asset";
        }

        const float FramesPerSecond = 30;

        static readonly Pupil terminator = new()
        {
            name = "Terminator", folder = CyborgImporter.TerminatorFolder,
            moves = new[] { ("Idle", "Idle_Loop"), ("Walk", "Walk_Loop"), ("Run", "Jog_Fwd_Loop"), ("Punch", "Punch_Cross"), ("Death", "Death01") }
        };

        static readonly Pupil warden = new()
        {
            name = "ShockBot", folder = CyborgImporter.BossFolder,
            moves = new[]
            {
                ("Idle", "Pistol_Idle_Loop"), ("Walk", "Walk_Loop"), ("Run", "Jog_Fwd_Loop"), ("Punch", "Punch_Cross"), ("Kick", "Sword_Attack"), ("Death", "Death01"),
                ("Shoot", "Pistol_Shoot"), ("Cast", "Spell_Simple_Shoot"), ("Pickup", "Crouch_Idle_Loop"), ("HitRecieve_1", "Hit_Chest")
            },
            bone = name => name switch
            {
                "Spine1" => null, // it has one bone less
                "Spine2" => "Chest",
                _ => name.Replace("Left", "Left ").Replace("Right", "Right ").Replace("ForeArm", "elbow").Replace("Leg2", "knee")
                    .Replace("Hand", "wrist").Replace("Foot", "ankle").Replace("Shoulder", "shoulder").Replace("Arm", "arm").Replace("Leg", "leg")
            }
        };

        // Parents come before children. "next" is the bone at the other end: it tells where the bone points.
        static readonly (string to, string from, string nextTo, string nextFrom)[] Bones = new (string to, string from, string nextTo, string nextFrom)[]
        {
            ("Hips", "pelvis", null, null), ("Spine", "spine_01", null, null), ("Spine1", "spine_02", null, null), ("Spine2", "spine_03", null, null),
            ("Neck", "neck_01", null, null), ("Head", "Head", null, null)
        }.Concat(new[] { ("Left", "_l"), ("Right", "_r") }.SelectMany(side => new (string, string, string, string)[]
        {
            (side.Item1 + "Shoulder", "clavicle" + side.Item2, null, null),
            (side.Item1 + "Arm", "upperarm" + side.Item2, side.Item1 + "ForeArm", "lowerarm" + side.Item2),
            (side.Item1 + "ForeArm", "lowerarm" + side.Item2, side.Item1 + "Hand", "hand" + side.Item2),
            (side.Item1 + "Hand", "hand" + side.Item2, null, null),
            (side.Item1 + "Leg", "thigh" + side.Item2, side.Item1 + "Leg2", "calf" + side.Item2),
            (side.Item1 + "Leg2", "calf" + side.Item2, side.Item1 + "Foot", "foot" + side.Item2),
            (side.Item1 + "Foot", "foot" + side.Item2, null, null)
        })).ToArray();

        /// <summary>The finished robot with its movements, or null without the downloaded files.</summary>
        public static GameObject Build(Material skin, Material eyes) => Build(terminator, robot =>
        {
            foreach (var extra in robot.transform.Cast<Transform>().Where(t => t.name is "Empty" or "Camera" || t.name.StartsWith("Point")).ToArray())
                Object.DestroyImmediate(extra.gameObject);
        }, robot =>
        {
            AddEyes(robot, eyes);
            Dress(robot, _ => skin);
        });

        /// <summary>One of the people. They all have the same skeleton, so men share their movements, and women too.</summary>
        public static GameObject BuildPerson(string file, System.Func<string, Material> look)
        {
            string folder = PeopleImporter.Folder + file + "/", moves = PeopleImporter.Folder + (file.Contains("Female") && !file.StartsWith("Police") ? "Women" : "Men") + ".asset";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(folder + file + ".fbx");
            var body = AssetDatabase.LoadAssetAtPath<GameObject>(CyborgImporter.Folder + "Body.fbx");
            if (model == null || body == null) return null;

            GameObject person = Object.Instantiate(model), actor = Object.Instantiate(body);
            try
            {
                person.name = file;
                var clips = AssetDatabase.LoadAllAssetsAtPath(moves).OfType<AnimationClip>().ToArray();
                if (clips.Length < personMoves.Length)
                    clips = CopyMoves(new Pupil { name = file, folder = folder, movesFile = moves, moves = personMoves, bone = PersonBone }, person, actor).ToArray();
                foreach (var skin in person.GetComponentsInChildren<SkinnedMeshRenderer>())
                    skin.sharedMaterials = skin.sharedMaterials.Select(m => look(m.name)).ToArray();
                // Hands that are not flat like a board.
                foreach (var bone in person.GetComponentsInChildren<Transform>())
                    if (bone.name.Contains("Finger") && !bone.name.Contains("Finger0") && !bone.name.EndsWith("Nub")) bone.localRotation *= Quaternion.Euler(0, 0, -32);
                var player = person.TryGetComponent<Animation>(out var found) ? found : person.AddComponent<Animation>();
                player.playAutomatically = false;
                foreach (var clip in clips) player.AddClip(clip, clip.name);
                return PrefabUtility.SaveAsPrefabAsset(person, folder + file + ".prefab");
            }
            finally
            {
                Object.DestroyImmediate(person);
                Object.DestroyImmediate(actor);
            }
        }

        static readonly (string, string)[] personMoves =
        {
            ("Idle", "Idle_Loop"), ("Walk", "Walk_Loop"), ("Run", "Jog_Fwd_Loop"), ("Punch", "Punch_Cross"), ("Swing", "Sword_Attack"),
            ("Aim", "Pistol_Idle_Loop"), ("Shoot", "Pistol_Shoot"), ("Hit", "Hit_Chest"), ("Death", "Death01")
        };

        static string PersonBone(string name)
        {
            if (name == "Hips") return "Bip01 Pelvis";
            string side = name.StartsWith("Left") ? "L " : name.StartsWith("Right") ? "R " : "";
            string part = name.Replace("Left", "").Replace("Right", "") switch
            {
                "Shoulder" => "Clavicle", "Arm" => "UpperArm", "ForeArm" => "Forearm", "Leg" => "Thigh", "Leg2" => "Calf", var other => other
            };
            return "Bip01 " + side + part;
        }

        /// <summary>The armored boss. "look" tells which material a piece gets.</summary>
        public static GameObject BuildWarden(System.Func<Renderer, Material> look)
        {
            // In the file it stands with stretched arms, and the gun points forward. It should also do that when it aims.
            Vector3 place = default;
            Quaternion turn = default;
            return Build(warden, robot =>
            {
                var bones = Names(robot);
                (place, turn) = (bones["gun hand"].position - bones["Right wrist"].position, bones["gun hand"].rotation);
            }, robot =>
            {
                var bones = Names(robot);
                bones["gun hand"].SetPositionAndRotation(bones["Right wrist"].position + place, turn);
                Dress(robot, look);
            });
        }

        static void Dress(GameObject robot, System.Func<Renderer, Material> look)
        {
            foreach (var renderer in robot.GetComponentsInChildren<Renderer>())
                if (renderer.name != "Eyes") renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => look(renderer)).ToArray();
        }

        static GameObject Build(Pupil pupil, System.Action<GameObject> cleanUp, System.Action<GameObject> finish)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(pupil.ModelPath);
            var body = AssetDatabase.LoadAssetAtPath<GameObject>(CyborgImporter.Folder + "Body.fbx");
            if (model == null || body == null) return null;

            var robot = Object.Instantiate(model);
            var actor = Object.Instantiate(body);
            GameObject stand = null;
            try
            {
                robot.name = pupil.name;
                cleanUp(robot);
                var clips = CopyMoves(pupil, robot, actor);
                finish(robot);
                var renderer = robot.GetComponentInChildren<SkinnedMeshRenderer>();

                var player = robot.GetComponent<Animation>();
                if (player == null) player = robot.AddComponent<Animation>();
                player.playAutomatically = false;
                foreach (var clip in clips) player.AddClip(clip, clip.name);
                // The model has its zero point in the middle of the body. In the game it should be between the feet.
                stand = new GameObject(pupil.name + " stand");
                bool isBoss = pupil == warden;
                if (isBoss) StoreSceneBuilder.FixBounds(robot);
                float low = isBoss ? StoreSceneBuilder.RealBounds(robot).min.y : renderer.bounds.min.y;
                robot.transform.SetParent(stand.transform, false);
                robot.transform.localPosition += Vector3.down * low;
                return PrefabUtility.SaveAsPrefabAsset(stand, pupil.PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(stand != null ? stand : robot);
                Object.DestroyImmediate(actor);
            }
        }

        static List<AnimationClip> CopyMoves(Pupil pupil, GameObject robot, GameObject actor)
        {
            actor.transform.rotation = Quaternion.Euler(0, 180, 0) * actor.transform.rotation; // now both look to +Z
            var to = Names(robot);
            var from = Names(actor);
            var wanted = Bones.Select(b => (to: pupil.bone(b.to), b.from, nextTo: b.nextTo == null ? null : pupil.bone(b.nextTo), b.nextFrom)).Where(b => b.to != null).ToArray();
            var pairs = wanted.Where(b => to.ContainsKey(b.to) && from.ContainsKey(b.from)).ToArray();
            if (pairs.Length < wanted.Length) Debug.LogWarning($"{pupil.name}: some bones were not found.");

            // First the robot's arms and legs get the directions of the other body. From then on every turn is the same for both.
            var restFrom = pairs.Select(b => from[b.from].rotation).ToArray();
            foreach (var b in pairs)
            {
                if (b.nextTo == null) continue;
                Vector3 now = to[b.nextTo].position - to[b.to].position, goal = from[b.nextFrom].position - from[b.from].position;
                to[b.to].rotation = Quaternion.FromToRotation(now, goal) * to[b.to].rotation;
            }
            var restTo = pairs.Select(b => to[b.to].rotation).ToArray();
            Transform hips = to[pupil.bone("Hips")], pelvis = from["pelvis"];
            Vector3 hipsRest = hips.position, pelvisRest = pelvis.position;
            float size = Leg(to, pupil.bone("LeftLeg"), pupil.bone("LeftFoot")) / Leg(from, "thigh_l", "foot_l");

            // The main thing in a file always gets the name of the file, so that can't be one of the movements.
            AssetDatabase.DeleteAsset(pupil.MovesPath);
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<MeshFile>(), pupil.MovesPath);
            var made = new List<AnimationClip>();
            var library = AssetDatabase.LoadAllAssetsAtPath(CyborgImporter.Folder + "Moves.fbx").OfType<AnimationClip>().ToArray();
            foreach (var (name, source) in pupil.moves)
            {
                var clip = library.First(c => c.name == source);
                var result = new AnimationClip { name = name, legacy = true, frameRate = FramesPerSecond, wrapMode = clip.wrapMode };
                var turns = pairs.Select(_ => new AnimationCurve[4].Select(_ => new AnimationCurve()).ToArray()).ToArray();
                var places = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
                var last = new Quaternion[pairs.Length];
                int frames = Mathf.CeilToInt(clip.length * FramesPerSecond);
                for (int f = 0; f <= frames; f++)
                {
                    float time = Mathf.Min(f / FramesPerSecond, clip.length);
                    clip.SampleAnimation(actor, time);
                    for (int i = 0; i < pairs.Length; i++)
                    {
                        var bone = to[pairs[i].to];
                        bone.rotation = from[pairs[i].from].rotation * Quaternion.Inverse(restFrom[i]) * restTo[i];
                        var turn = bone.localRotation;
                        if (f > 0 && Quaternion.Dot(turn, last[i]) < 0) turn = new(-turn.x, -turn.y, -turn.z, -turn.w); // the short way around
                        last[i] = turn;
                        for (int axis = 0; axis < 4; axis++) turns[i][axis].AddKey(time, turn[axis]);
                    }
                    hips.position = hipsRest + (pelvis.position - pelvisRest) * size;
                    for (int axis = 0; axis < 3; axis++) places[axis].AddKey(time, hips.localPosition[axis]);
                }
                for (int i = 0; i < pairs.Length; i++)
                    for (int axis = 0; axis < 4; axis++)
                        result.SetCurve(PathOf(to[pairs[i].to], robot.transform), typeof(Transform), "localRotation." + "xyzw"[axis], turns[i][axis]);
                for (int axis = 0; axis < 3; axis++)
                    result.SetCurve(PathOf(hips, robot.transform), typeof(Transform), "localPosition." + "xyz"[axis], places[axis]);

                AssetDatabase.AddObjectToAsset(result, pupil.MovesPath);
                made.Add(result);
            }
            made[0].SampleAnimation(robot, 0);
            return made;
        }

        // Two small glowing balls in the eye sockets of the skull.
        static void AddEyes(GameObject robot, Material material)
        {
            var head = Names(robot)["Head"];
            var sketch = new MeshSketch();
            float height = robot.GetComponentInChildren<SkinnedMeshRenderer>().bounds.size.y;
            foreach (int side in new[] { -1, 1 })
            {
                sketch.Place(EyePlace(side) * height, Quaternion.identity, Vector3.one, Color.white, Surface.Plastic);
                sketch.Sphere(0.0065f * height);
            }
            var mesh = sketch.Build("Terminator eyes");
            AssetDatabase.AddObjectToAsset(mesh, terminator.MovesPath);
            var eyes = new GameObject("Eyes", typeof(MeshFilter), typeof(MeshRenderer));
            eyes.GetComponent<MeshFilter>().sharedMesh = mesh;
            eyes.GetComponent<MeshRenderer>().sharedMaterial = material;
            eyes.transform.position = head.position;
            eyes.transform.SetParent(head, true);
        }

        // From the head bone, in parts of the whole height.
        static Vector3 EyePlace(int side) => new(side * 0.0215f, 0.0145f, 0.0605f);

        static float Leg(Dictionary<string, Transform> bones, string top, string bottom) => Vector3.Distance(bones[top].position, bones[bottom].position);
        static Dictionary<string, Transform> Names(GameObject model) =>
            model.GetComponentsInChildren<Transform>().GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
        static string PathOf(Transform bone, Transform root) => AnimationUtility.CalculateTransformPath(bone, root);
    }
}
