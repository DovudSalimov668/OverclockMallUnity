using UnityEngine;

namespace OverclockMall
{
    // Fencing. The cuts are recorded, see CyborgBody.Punches.cs. The next cut starts where the last one ended,
    // so quick clicks make one flowing combo out of three different cuts.
    public partial class CyborgBody
    {
        /// <summary>One moment of a cut, seen from the eyes.</summary>
        readonly struct Pose
        {
            public readonly float at; // 0 = start of the cut, 1 = its end
            public readonly Vector3 fist;
            public readonly Quaternion blade;

            /// <param name="point">Where the blade points</param>
            /// <param name="edge">Where its sharp side looks: the way it cuts</param>
            public Pose(float at, Vector3 fist, Vector3 point, Vector3 edge) => (this.at, this.fist, blade) = (at, fist, Quaternion.LookRotation(point, edge));
            public Pose(float at, Vector3 fist, Quaternion blade) => (this.at, this.fist, this.blade) = (at, fist, blade);

            public static Pose Mix(Pose a, Pose b, float t) => new(0, Vector3.LerpUnclamped(a.fist, b.fist, t), Quaternion.Slerp(a.blade, b.blade, t));
        }

        static readonly Pose Ready = new(1, new(0.17f, -0.3f, 0.45f), new(-0.3f, 0.9f, 0.5f), new(-0.35f, -0.45f, 1));
        const float HardMoment = 0.16f; // when the recorded cuts are fastest
        const int FirstSword = 3, SwordCuts = 3, FromAbove = 2; // in the list of blows

        Pose now = Ready, from = Ready;
        float cutAge = 9, cutSeconds = 0.5f, frozen, bladeWalk;
        int cut = -1;
        readonly Quaternion[] armTurns = new Quaternion[6];
        Vector3 eyeShift;
        Vector3[] homes; // where the shoulders belong
        Quaternion lag = Quaternion.identity;
        Quaternion lastLook = Quaternion.identity;

        /// <summary>1 is normal. With the Sandevistan you move faster than the world around you.</summary>
        public float Hurry { get; set; } = 1;
        /// <summary>True while the blade is fast: then it leaves a trail.</summary>
        public bool IsCutting => IsSamurai ? cutAge < cutSeconds * 0.55f && cutAge > cutSeconds * DrawnBack : cutAge < cutSeconds * 0.4f && cutAge > cutSeconds * 0.07f;
        /// <summary>0 to 1: how far into the hard part of the cut you are. The camera and the body go along.</summary>
        public float CutForce { get; private set; }
        /// <summary>Where the last cut goes to: -1 left, 1 right.</summary>
        public float CutSide => cut switch { 0 => -1, 1 => 1, _ => -0.5f };

        /// <summary>The next cut of the combo. After a break it starts again with the first. Heavy weapons only strike down from above.</summary>
        public void Slice(float seconds, bool isBehind, bool isHeavy = false)
        {
            if (IsSamurai)
            {
                cut = cutAge > cutSeconds + 0.35f ? 0 : (cut + 1) % Forms.Length;
                gesture = null;
                (from, cutAge, cutSeconds, blow) = (now, 0, Mathf.Clamp(seconds * 1.15f, 0.42f, 0.85f), null);
                return;
            }
            cut = isHeavy ? FromAbove : cutAge > cutSeconds + 0.35f ? 0 : (cut + 1) % SwordCuts;
            (from, cutAge, cutSeconds) = (now, 0, Mathf.Clamp(seconds * 1.15f, 0.35f, isHeavy ? 1.2f : 0.8f));
            var next = blows[FirstSword + cut];
            if (next.places == null) return; // a scene without the new movements
            next.seconds = cutSeconds;
            Strike(next, isBehind);
        }

        /// <summary>You hit something: the blade gets stuck for a blink, so you feel it.</summary>
        public void StopBlade(float seconds) => (frozen, stainedFor) = (seconds, CalmSeconds);

        /// <summary>Holds the sword with both hands. Call it after the animation.</summary>
        /// <param name="stretch">How far a shoulder may come forward to reach the handle, in meters</param>
        public void Fence(Transform eyes, float speed, bool bothHands, float stretch)
        {
            arms ??= new[] { FindArm("_l"), FindArm("_r") };
            float time = Time.deltaTime * Hurry;
            if (frozen > 0) (frozen, time) = (frozen - time, 0);
            cutAge += time;
            now = At(cutAge / cutSeconds, time);
            float part = cutAge / cutSeconds;
            CutForce = Mathf.Clamp01(1 - Mathf.Abs(part - (IsSamurai ? 0.33f : HardMoment)) / 0.16f);

            // The sword is heavy: when you look around it comes a little later. And it sways when you walk.
            lag = Quaternion.Slerp(lag * (Quaternion.Inverse(eyes.rotation) * lastLook), Quaternion.identity, 1 - Mathf.Exp(-13 * Time.deltaTime));
            lastLook = eyes.rotation;
            bladeWalk += speed * time;
            float swing = Mathf.Clamp01(speed / 5) * 0.02f, breath = Mathf.Sin(Time.time * 1.6f) * 0.005f;
            var place = now.fist + new Vector3(Mathf.Sin(bladeWalk * 1.1f) * swing, breath - Mathf.Abs(Mathf.Cos(bladeWalk * 1.1f)) * swing, 0);
            var soft = Quaternion.SlerpUnclamped(Quaternion.identity, lag, 0.35f);
            var blade = eyes.rotation * soft * now.blade * Quaternion.Euler(Mathf.Sin(bladeWalk * 1.1f) * swing * 90, breath * 160, 0);

            Vector3 fist = eyeShift + eyes.TransformPoint(soft * place);
            Grip(1, fist, blade, eyes, stretch);
            if (bothHands)
            {
                // The sword lies in the right hand as that hand really is, so the left one takes that line.
                Vector3 handle = Vector3.Lerp(hand.position, middle.position, 0.75f) - FistUp * (IsSamurai ? HandsApart : 0.1f);
                var turn = Quaternion.LookRotation(FistUp, FistForward);
                float share = IsSamurai ? LeftOnHandle() : 1;
                if (share < 1)
                {
                    handle = Vector3.Lerp(eyeShift + eyes.TransformPoint(AtTheHip), handle, share);
                    turn = Quaternion.Slerp(eyes.rotation * Quaternion.LookRotation(new Vector3(0.35f, 0.3f, 0.9f), new Vector3(0.5f, -0.6f, 0.4f)), turn, share);
                }
                Grip(0, handle, turn, eyes, stretch);
                return;
            }
            // The free hand keeps the balance.
            Vector3 free = new Vector3(-0.27f, -0.33f - CutForce * 0.05f + breath, 0.4f - CutForce * 0.12f);
            Bend(arms[0], eyeShift + eyes.TransformPoint(free), eyes.TransformDirection(new Vector3(-0.75f, -1, -0.2f)));
        }

        Pose At(float part, float time)
        {
            if (IsSamurai) return Samurai(part, time);
            var b = cut < 0 || cut >= SwordCuts ? null : blows[FirstSword + cut];
            if (b?.places == null || part >= 1) return Ready;
            // The hard part is over in a blink. Here it takes longer than in the recording, so your eyes can follow.
            float moment = part < 0.36f ? Mathf.Lerp(0.05f, 0.27f, part / 0.36f) : Mathf.Lerp(0.27f, 1, (part - 0.36f) / 0.64f);
            float at = Mathf.Lerp(b.start, 1, moment) * Moments;
            int i = Mathf.Min(Moments - 1, (int)at);
            Vector3 place = Vector3.Lerp(b.places[i, 1], b.places[i + 1, 1], at - i);
            var turn = Quaternion.Slerp(b.turns[i, 1], b.turns[i + 1, 1], at - i);
            // The recorded arm swings far around the body. This keeps the fist where you can see it.
            Vector3 fist = new(place.x * 0.55f, Mathf.Clamp(place.y - 0.1f, -0.4f, 0.06f), Mathf.Clamp(place.z + 0.3f, 0.36f, 0.66f));
            Pose recorded = new(part, fist, turn * Vector3.up, turn * Vector3.forward);
            return part < 0.06f ? Pose.Mix(from, recorded, part / 0.06f) : Pose.Mix(recorded, Ready, Mathf.SmoothStep(0, 1, (part - 0.4f) / 0.5f));
        }

        /// <summary>The same, seen from behind: during a cut the arms do exactly what was recorded.</summary>
        public void FenceBehind(Transform eyes, float speed, bool bothHands, Vector3 up)
        {
            arms ??= new[] { FindArm("_l"), FindArm("_r") };
            float recorded = blow is { isSword: true, places: not null } ? Mathf.Clamp01(Mathf.Min(blowAge / 0.05f, (blow.seconds - blowAge) / 0.2f)) : 0;
            if (IsSamurai) TurnWithBlade(up, eyes.right);
            else chest.Rotate(up, (14 + CutForce * CutSide * 34) * (1 - recorded), Space.World);
            for (int i = 0; i < 2; i++) (armTurns[i * 3], armTurns[i * 3 + 1], armTurns[i * 3 + 2]) = (arms[i].upper.rotation, arms[i].lower.rotation, arms[i].hand.rotation);
            // On a small or tall body the sword has to be lower or higher than your eyes in first person.
            eyeShift = up * (Vector3.Dot(skull.position - eyes.position, up) + 0.09f * transform.lossyScale.y) + lunge;
            Fence(eyes, speed, bothHands, 0.07f);
            eyeShift = Vector3.zero;
            if (recorded <= 0) return;
            for (int i = 0; i < 2; i++)
            {
                arms[i].upper.rotation = Quaternion.Slerp(arms[i].upper.rotation, armTurns[i * 3], recorded);
                arms[i].lower.rotation = Quaternion.Slerp(arms[i].lower.rotation, armTurns[i * 3 + 1], recorded);
                arms[i].hand.rotation = Quaternion.Slerp(arms[i].hand.rotation, armTurns[i * 3 + 2], recorded);
            }
        }

        // One hand around the handle: the thumb toward the blade, the knuckles toward the edge.
        void Grip(int side, Vector3 goal, Quaternion blade, Transform eyes, float stretch)
        {
            int out_ = side * 2 - 1;
            var arm = arms[side];
            Vector3 knuckles = blade * new Vector3(-out_ * 0.35f, 1, 0), thumb = blade * Vector3.forward;
            // First the wrist, a palm's length behind the handle, then the turn of the hand.
            float palm = (arm.middle.position - arm.hand.position).magnitude * 0.75f;
            homes ??= new[] { arms[0].upper.localPosition, arms[1].upper.localPosition };
            arm.upper.localPosition = homes[side];
            Vector3 wrist = goal - knuckles.normalized * palm, reach = wrist - arm.upper.position;
            float missing = reach.magnitude - 0.97f * ((arm.lower.position - arm.upper.position).magnitude + (arm.hand.position - arm.lower.position).magnitude);
            if (missing > 0) arm.upper.position += reach.normalized * Mathf.Min(missing, stretch);
            Bend(arm, wrist, eyes.TransformDirection(new Vector3(out_ * 0.8f, -1, -0.25f)));
            var held = Quaternion.LookRotation(arm.middle.position - arm.hand.position, arm.index.position - arm.pinky.position);
            arm.hand.rotation = Quaternion.LookRotation(knuckles, thumb) * Quaternion.Inverse(held) * arm.hand.rotation;
        }
    }
}
