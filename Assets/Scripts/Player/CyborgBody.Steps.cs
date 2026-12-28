using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    // Walking. Idle, walk, jog and sprint are mixed by speed and keep the same step, so the legs never jump.
    // The hips turn to where you go, while the chest keeps looking where you aim.
    public partial class CyborgBody
    {
        const float TurnLimit = 75, StepAt = 50;

        // Seconds for a left and a right step together, at each speed.
        static readonly AnimationCurve Beat = new(new(1, 1.33f), new(2.5f, 1), new(4.6f, 0.8f), new(7.2f, 0.72f), new(9.3f, 0.667f));

        readonly Dictionary<string, float> mix = new();
        readonly List<string> mixed = new(); // the names in it
        readonly Dictionary<string, AnimationState> known = new();
        Transform[] spine;
        float step, feetYaw;
        bool isStepping, hasFeet;

        // Unity makes a new object each time you ask for a movement by its name. So ask once and remember it.
        AnimationState MoveOf(string name)
        {
            if (!known.TryGetValue(name, out var move) || move == null) known[name] = move = moves[name];
            return move;
        }

        /// <summary>How far the hips are turned away from where you look, in degrees.</summary>
        public float HipTurn { get; private set; }

        /// <summary>The only movements of the whole body from now on, with how much of each. They fade in and out softly.</summary>
        void Mix(float seconds, (string name, float weight) a, (string name, float weight) b = default, (string name, float weight) c = default, (string name, float weight) d = default)
        {
            Know(a.name);
            Know(b.name);
            Know(c.name);
            Know(d.name);
            float part = 1 - Mathf.Exp(-3 * Time.deltaTime * Hurry / seconds), sum = 0;
            foreach (string name in mixed)
            {
                float goal = name == a.name ? a.weight : name == b.name ? b.weight : name == c.name ? c.weight : name == d.name ? d.weight : 0;
                sum += mix[name] = Mathf.Abs(goal - mix[name]) < 0.004f ? goal : Mathf.Lerp(mix[name], goal, part);
            }
            foreach (var (name, weight) in mix)
            {
                var state = MoveOf(name);
                if (weight > 0 && !state.enabled) state.time = 0;
                state.enabled = weight > 0;
                state.weight = sum > 0 ? weight / sum : 0;
            }

            void Know(string name)
            {
                if (name != null && mix.TryAdd(name, 0)) mixed.Add(name);
            }
        }

        /// <summary>One movement for the whole body.</summary>
        void Only(string name, float speed, float seconds)
        {
            MoveOf(name).speed = speed;
            Mix(seconds, (name, 1));
        }

        /// <param name="speed">In meters per second; less than 0 when you walk backward</param>
        void Walk(float speed)
        {
            float pace = Mathf.Abs(speed), idle = 0, walk = 0, jog = 0, sprint = 0, stride;
            if (isStepping && pace < 0.6f) (pace, speed) = (0.6f, 0.6f); // small steps while you turn on the spot
            float Length(string name, float natural) => natural * transform.lossyScale.y * MoveOf(name).length;
            float walkStep = Length("Walk_Loop", WalkPace), jogStep = Length("Jog_Fwd_Loop", JogPace), sprintStep = Length("Sprint_Loop", SprintPace);
            if (pace < WalkPace)
            {
                walk = Mathf.Clamp01(pace / (WalkPace * 0.6f));
                (idle, stride) = (1 - walk, walkStep * Mathf.Lerp(0.5f, 1, pace / WalkPace));
            }
            else
            {
                // The recorded jog has huge strides. At a lower speed they would look like slow motion, so some of the
                // walk is mixed in until both the length of the stride and the beat are those of a real runner.
                float fast = Mathf.InverseLerp(JogPace, SprintPace, pace);
                float runStep = Mathf.Lerp(jogStep, sprintStep, fast);
                stride = Mathf.Clamp(pace * Beat.Evaluate(pace), walkStep, runStep);
                float run = Mathf.InverseLerp(walkStep, runStep, stride);
                (walk, jog, sprint) = (1 - run, run * (1 - fast), run * fast);
            }
            step = Mathf.Repeat(step + speed * Time.deltaTime * Hurry / stride, 1);
            MoveOf("Idle_Loop").speed = Hurry;
            Mix(0.25f, ("Idle_Loop", idle), ("Walk_Loop", walk), ("Jog_Fwd_Loop", jog), ("Sprint_Loop", sprint));
            KeepStep("Walk_Loop", WalkEarly);
            KeepStep("Jog_Fwd_Loop", JogEarly);
            KeepStep("Sprint_Loop", SprintEarly);
        }

        void KeepStep(string name, float early)
        {
            var move = MoveOf(name);
            (move.speed, move.normalizedTime) = (0, Mathf.Repeat(step + early, 1));
        }

        /// <summary>Finds out where the hips look. Answers with the speed for the legs: less than 0 when they walk backward.</summary>
        /// <param name="way">Your speed, seen from yourself: x to the right, z to the front</param>
        public float TurnHips(Vector3 way, float lookYaw)
        {
            float time = Time.deltaTime * Hurry, pace = new Vector2(way.x, way.z).magnitude, legs = pace;
            if (!hasFeet) (feetYaw, hasFeet) = (lookYaw, true);
            if (pace > 0.3f)
            {
                float angle = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
                // A little room between both, or the hips would flip there and back on the way to the side.
                isBack = Mathf.Abs(angle) > (isBack ? 85 : 100);
                if (isBack) (angle, legs) = (Mathf.DeltaAngle(180, angle), -pace);
                feetYaw = Mathf.LerpAngle(feetYaw, lookYaw + Mathf.Clamp(angle, -TurnLimit, TurnLimit), 1 - Mathf.Exp(-11 * time));
                isStepping = false;
            }
            else
            {
                // On the spot the feet stay where they are until you turned far enough. Then they follow with small steps.
                float missing = Mathf.Abs(Mathf.DeltaAngle(feetYaw, lookYaw));
                if (missing > StepAt) isStepping = true;
                else if (missing < 4) isStepping = false;
                if (isStepping) feetYaw = Mathf.MoveTowardsAngle(feetYaw, lookYaw, Mathf.Max(200, missing * 5) * time);
            }
            HipTurn = Mathf.Clamp(Mathf.DeltaAngle(lookYaw, feetYaw), -TurnLimit - 5, TurnLimit + 5);
            feetYaw = lookYaw + HipTurn;
            return legs;
        }
        bool isBack;

        /// <summary>For stances that move the whole body: hips and chest look the same way again.</summary>
        public void ForgetHips() => (HipTurn, hasFeet, isStepping) = (0, false, false);

        /// <summary>Turns the chest back to where you look, a bit in every part of the spine. Call it after the animation.</summary>
        /// <param name="part">1 = all the way, to aim. Less looks more relaxed</param>
        public void TurnChest(Vector3 up, float part)
        {
            spine ??= new[] { "spine_01", "spine_02", "spine_03" }.Select(n => skin.bones.First(b => b.name == n)).ToArray();
            foreach (var bone in spine) bone.Rotate(up, -HipTurn * part / spine.Length, Space.World);
            FindLegs();
            head.Rotate(up, -HipTurn * (1 - part), Space.World); // the head always looks ahead
        }
    }
}
