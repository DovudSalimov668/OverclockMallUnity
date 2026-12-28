using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Your character: a human with clothes and machine parts, and all of its movements. The legs and
    /// the upper body move separately, so you can run and aim at the same time.
    /// </summary>
    [RequireComponent(typeof(Animation))]
    public partial class CyborgBody : MonoBehaviour
    {
        const float WalkPace = 1, JogPace = 6.2f, SprintPace = 9.3f; // how fast the recorded person moved, in meters per second
        const float WalkEarly = 0.08f, JogEarly = 0.06f, SprintEarly = 0.16f; // so the left foot lands at the same moment in all three
        const string Aim = "Pistol_Idle_Loop", Guard = "Sword_Idle";

        [SerializeField] SkinnedMeshRenderer skin, eyebrows;
        [SerializeField] Material jacket, trousers, boots, plate, machine;

        readonly List<Mesh> meshes = new();
        Animation moves;
        Transform chest, skull, hand, index, pinky, middle;
        float busyUntil;
        string held; // the pose of the arms, or null

        /// <summary>The middle of the right palm.</summary>
        public Vector3 Palm => GuestPalm() ?? Vector3.Lerp(hand.position, middle.position, 0.75f);
        /// <summary>Where a blade in the fist points.</summary>
        public Vector3 FistUp => (index.position - pinky.position).normalized;
        public Vector3 FistForward => (middle.position - hand.position).normalized;

        void Awake()
        {
            RememberRest();
            soft = gameObject.AddComponent<SoftBones>();
            SoftenHair();
            RememberShape();
            TakeShape();
            RememberRest();
            TakeCopies();
            BuildBody();
            ApplyLook();
            CutArms();
            Transform Bone(string name) => skin.bones.First(b => b.name == name);
            (chest, skull, hand, index, pinky, middle) = (Bone("spine_02"), Bone("Head"), Bone("hand_r"), Bone("index_01_r"), Bone("pinky_01_r"), Bone("middle_01_r"));
            moves = GetComponent<Animation>();
            PrepareMoments(Bone("spine_01"));
            foreach (string name in new[] { Aim, Guard, "Pistol_Shoot", "Sword_Attack" })
            {
                moves[name].layer = name is Aim or Guard ? 1 : 2;
                moves[name].AddMixingTransform(Bone("spine_01"), true);
            }
            LearnPunches();
            // Without this, the first moment shows the pose of the file: arms stretched out.
            moves.Play("Idle_Loop");
            moves.Sample();
        }

        void BuildBody()
        {
            firstJacketBone = skin.bones.Length;
            var reshape = MoveJoints();
            cutter = new BodyCutter(transform, skin, reshape, (jacketBones ??= JacketBones()).Concat(PlaceFat(reshape)).ToArray()) { Usual = Usual };
            cutter.Hang((p, bone, old) => HangOnFat(p, bone, old, firstJacketBone + jacketBones.Length));
            // "m" makes the piece smaller: skin under the clothes is only left at their edges.
            bool Jacket(Vector3 p, string bone, float m) => p.y > 0.915f + m && p.x > -0.235f + m && p.x < 0.665f - m
                && (bone == "pelvis" || bone.StartsWith("spine") || bone.StartsWith("clavicle") || bone.StartsWith("upperarm") || bone == "lowerarm_l" || bone == "neck_01" && p.y < 1.535f - m || bone.StartsWith("thigh") && p.y > 0.93f + m);
            float longer = shape != null ? 0.045f : 0; // her points are farther apart here, so skin would show above the boot
            bool Trousers(Vector3 p, string bone, float m) => p.y < 1.03f - m && p.y > (p.x > 0 ? 0.5f : 0.2f) - longer + m
                && (bone is "pelvis" or "spine_01" || bone.StartsWith("thigh") || bone.StartsWith("calf"));
            bool Boot(Vector3 p, string bone, float m) => p.x < 0 && p.y < 0.3f - m && (bone.StartsWith("calf") || bone.StartsWith("foot") || bone.StartsWith("ball"));
            bool Metal(Vector3 p, string bone) => p.x < -0.2f && p.y > 1.2f && bone.EndsWith("_r") && bone != "clavicle_r"
                || p.x > 0 && p.y < 0.5f && (bone.StartsWith("calf") || bone.StartsWith("foot") || bone.StartsWith("ball"));

            coat = cutter.Cut("Jacket", (p, b) => Jacket(p, b, 0), 0.021f, 5);
            SoftenJacket(coat); // before the seams, they take over its bones
            hems = Hem.Straighten(coat);
            Add(coat, jacket);
            Add(cutter.Cut("Trousers", (p, b) => Trousers(p, b, 0), 0.013f, 5), trousers);
            Add(cutter.Cut("Boot", (p, b) => Boot(p, b, 0), 0.017f, 6), boots);
            Add(cutter.Cut("Face Plate", (p, b) => b == "Head" && p.x < -0.01f && p.y is > 1.655f and < 1.79f && p.z < 0.03f, 0.0035f, 1), plate);
            var rest = cutter.Cut("Skin", (p, b) => !Metal(p, b) && (!Jacket(p, b, 0.035f) || b == "lowerarm_l" && p.x > 0.5f) && !Trousers(p, b, 0.035f) && !Boot(p, b, 0.035f));
            Add(rest, skinPaint);
            Add(new BodyCutter(transform, eyebrows, null).Cut("Eyebrow", (p, _) => p.x > 0), hairPaint); // the other one was on the metal side
            skin.enabled = eyebrows.enabled = false;

            void Add(Mesh mesh, Material material)
            {
                meshes.Add(mesh);
                worn.Add(cutter.Wear(mesh, material));
            }
        }

        /// <param name="speed">In meters per second; less than 0 when you walk backward</param>
        public void Move(float speed, bool isFlying, bool isDead)
        {
            MoveBlow();
            if (isDead) Only("Death01", Hurry, 0.15f);
            else if (isFlying) Only("Jump_Loop", Hurry, 0.2f);
            else Walk(speed);
            if (isDead) Hold(null);
        }

        /// <summary>How the arms hold the weapon. Null = they swing freely.</summary>
        public void Hold(bool? isGun)
        {
            string pose = isGun switch { true => Aim, false => Guard, _ => null };
            if (pose == held) return;
            if (held != null) moves.Blend(held, 0, 0.2f);
            if (pose != null) moves.CrossFade(pose, 0.2f);
            held = pose;
        }

        public void Attack(bool isGun)
        {
            string move = isGun ? "Pistol_Shoot" : "Sword_Attack";
            float speed = (isGun ? 1.6f : 2.4f) * Hurry;
            if (Time.time < busyUntil && isGun) return; // fast guns would shake the arms
            (moves[move].time, moves[move].speed) = (0, speed);
            moves.CrossFade(move, 0.05f);
            busyUntil = Time.time + moves[move].length / speed;
            moves[move].wrapMode = WrapMode.Once;
        }

        /// <summary>Bends the upper body up or down to where you look. Call it after the animation.</summary>
        public void Lean(float degrees, Vector3 right) => chest.Rotate(right, degrees, Space.World);

        // Unity doesn't throw away meshes from code by itself.
        void OnDestroy()
        {
            foreach (var mesh in meshes) Destroy(mesh);
            Destroy(machineMesh);
            foreach (var paint in own) Destroy(paint);
        }
    }
}
