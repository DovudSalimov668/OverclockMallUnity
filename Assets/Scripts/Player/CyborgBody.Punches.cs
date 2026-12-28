using UnityEngine;

namespace OverclockMall
{
    // The fist combo: jab, cross, jab, hook. In first person the hands follow the paths of the recorded punches.
    public partial class CyborgBody
    {
        class Blow
        {
            public string clip, rest; // "rest" is the second half of a long recording
            public float start, seconds; // the slow beginning is left out, so the fist lands right after the click
            public bool isSword;
            public int side; // 0 = left, 1 = right
            public Vector3[,] places; // [moment, hand], as seen by the character, starting from its guard
            public Quaternion[,] turns;
            public Quaternion[] spines;
        }

        const int Moments = 40;

        static readonly int[] Combo = { 0, 1, 0, 2 };

        readonly Blow[] blows =
        {
            new() { clip = "Punch_Jab", start = 0.13f, seconds = 0.4f, side = 0 },
            new() { clip = "Punch_Cross", start = 0.12f, seconds = 0.46f, side = 1 },
            new() { clip = "Melee_Hook", rest = "Melee_Hook_Rec", start = 0.19f, seconds = 0.6f, side = 1 },
            new() { clip = "Sword_Regular_A", rest = "Sword_Regular_A_Rec", side = 1, isSword = true }, // up from the right
            new() { clip = "Sword_Regular_B", rest = "Sword_Regular_B_Rec", side = 1, isSword = true }, // back to the right
            new() { clip = "Sword_Regular_C", start = 0.24f, side = 1, isSword = true } // down from above
        };

        readonly Vector3[] lastPlace = new Vector3[2], fromPlace = new Vector3[2];
        Blow blow;
        Transform back;
        int comboStep = -1;
        float blowAge = 9, restAt = -1, blowPace = 1;

        // Plays every recording once, in one moment, and writes down where the hands are.
        void LearnPunches()
        {
            Transform neck = System.Array.Find(skin.bones, b => b.name == "neck_01");
            back = System.Array.Find(skin.bones, b => b.name == "spine_01");
            var both = new[] { FindArm("_l"), FindArm("_r") };
            foreach (var b in blows)
            {
                AnimationClip first = moves.GetClip(b.clip), second = b.rest == null ? null : moves.GetClip(b.rest);
                if (first == null || b.rest != null && second == null) continue; // a scene without the new movements
                float length = first.length + (second == null ? 0 : second.length);
                (b.places, b.turns) = (new Vector3[Moments + 1, 2], new Quaternion[Moments + 1, 2]);
                b.spines = new Quaternion[Moments + 1];
                for (int i = 0; i <= Moments; i++)
                {
                    float time = length * i / Moments;
                    if (time <= first.length || second == null) first.SampleAnimation(gameObject, time);
                    else second.SampleAnimation(gameObject, time - first.length);
                    b.spines[i] = Quaternion.Inverse(transform.rotation) * back.rotation;
                    for (int hand = 0; hand < 2; hand++)
                    {
                        // The person in the recording looks along -z.
                        Vector3 See(Vector3 way) => Quaternion.Euler(0, 180, 0) * transform.InverseTransformVector(way);
                        var arm = both[hand];
                        b.places[i, hand] = See(arm.hand.position - neck.position);
                        b.turns[i, hand] = Quaternion.LookRotation(See(arm.middle.position - arm.hand.position), See(arm.index.position - arm.pinky.position));
                    }
                }
                if (b.isSword) continue;
                // The last moment is the guard. All places are measured from there.
                Vector3 left = b.places[Moments, 0], right = b.places[Moments, 1];
                for (int i = 0; i <= Moments; i++) (b.places[i, 0], b.places[i, 1]) = (b.places[i, 0] - left, b.places[i, 1] - right);
            }
        }

        /// <summary>The next blow of the combo. After a break it starts again with the jab.</summary>
        public void Punch(bool isBehind)
        {
            comboStep = blow == null || blowAge > blow.seconds + 0.45f ? 0 : (comboStep + 1) % Combo.Length;
            var next = blows[Combo[comboStep]];
            if (next.places == null) next = blows[comboStep % 2];
            (fromPlace[0], fromPlace[1]) = (lastPlace[0], lastPlace[1]);
            Strike(next, isBehind);
        }

        void Strike(Blow next, bool isBehind)
        {
            (blow, blowAge, restAt) = (next, 0, -1);
            if (!isBehind) return;
            float all = MoveOf(next.clip).length + (next.rest == null ? 0 : MoveOf(next.rest).length), pace = all * (1 - next.start) / next.seconds;
            float skipped = all * next.start / MoveOf(next.clip).length;
            float seconds = MoveOf(next.clip).length * (1 - skipped) / pace;
            Play(next.clip, seconds, skipped);
            blowPace = MoveOf(next.clip).speed;
            if (next.rest != null) restAt = seconds;
        }

        // Call it once in every frame.
        void MoveBlow()
        {
            if (blow == null) return;
            var state = MoveOf(restAt < 0 && blow.rest != null ? blow.rest : blow.clip);
            if (frozen > 0 && blow.isSword) // the blade got stuck for a blink
            {
                if (state != null) state.speed = 0;
                return;
            }
            if (state != null && state.speed == 0) state.speed = blowPace;
            blowAge += Time.deltaTime * Hurry;
            if (restAt < 0 || blowAge < restAt) return;
            Play(blow.rest, blow.seconds - restAt);
            blowPace = MoveOf(blow.rest).speed;
            restAt = -1;
        }

        /// <summary>For the view from behind, after the animation. The legs stand in their own way, so the back has to be told where the blow goes.</summary>
        public void AimBlow(Vector3 up)
        {
            if (blow?.spines == null || blowAge >= blow.seconds) return;
            float at = Mathf.Lerp(blow.start, 1, blowAge / blow.seconds) * Moments;
            int i = Mathf.Min(Moments - 1, (int)at);
            var recorded = Quaternion.AngleAxis(-HipTurn * 0.63f, up) * transform.rotation * Quaternion.Slerp(blow.spines[i], blow.spines[i + 1], at - i);
            back.rotation = Quaternion.Slerp(back.rotation, recorded, Mathf.Clamp01(Mathf.Min(blowAge / 0.07f, (blow.seconds - blowAge) / 0.15f)));
        }

        /// <summary>How far a hand is away from its guard, and how it is turned.</summary>
        (Vector3 place, Quaternion turn, float weight) BlowOf(int hand)
        {
            Vector3 place = Vector3.zero;
            var turn = Quaternion.identity;
            if (blow?.places != null && blowAge < blow.seconds)
            {
                float at = Mathf.Lerp(blow.start, 1, blowAge / blow.seconds) * Moments;
                int i = Mathf.Min(Moments - 1, (int)at);
                place = Vector3.Lerp(blow.places[i, hand], blow.places[i + 1, hand], at - i);
                turn = Quaternion.Slerp(blow.turns[i, hand], blow.turns[i + 1, hand], at - i);
                if (hand != blow.side) place *= 0.35f; // the other hand stays in the picture
                else
                {
                    // A real blow goes to the chin of the enemy, and that is where the crosshair is.
                    float far = Mathf.Clamp01(place.z / 0.4f);
                    place += new Vector3((1 - 2 * hand) * 0.17f, 0.21f, 0) * far;
                }
            }
            place = Vector3.Lerp(fromPlace[hand], place, blowAge / 0.06f);
            lastPlace[hand] = place;
            return (place, turn, hand == blow?.side ? Mathf.Clamp01(place.magnitude / 0.25f) : 0);
        }
    }
}
