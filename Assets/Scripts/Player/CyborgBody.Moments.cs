using UnityEngine;

namespace OverclockMall
{
    // Short movements that happen once: jumping off, landing, rolling, being hit, reloading, picking something up.
    public partial class CyborgBody
    {
        static readonly string[] UpperMoments = { "Hit_Chest", "Hit_Head", "PickUp_Table", "Pistol_Reload", "Spell_Simple_Shoot", "Interact", "Punch_Jab", "Punch_Cross", "Melee_Hook", "Melee_Hook_Rec",
            "Sword_Regular_A", "Sword_Regular_A_Rec", "Sword_Regular_B", "Sword_Regular_B_Rec", "Sword_Regular_C" };
        static readonly string[] WholeMoments = { "Jump_Start", "Jump_Land", "Roll" };

        Vector3 tilt, lastSpeed;
        float wholeUntil;

        /// <summary>True while a roll or a landing moves the whole body: then the arms belong to it.</summary>
        public bool IsBusy => Time.time < wholeUntil;

        void PrepareMoments(Transform spine)
        {
            foreach (string name in UpperMoments)
            {
                if (MoveOf(name) == null) continue;
                MoveOf(name).layer = 3;
                MoveOf(name).AddMixingTransform(spine, true);
                MoveOf(name).wrapMode = WrapMode.Once;
            }
            foreach (string name in WholeMoments)
            {
                if (MoveOf(name) == null) continue;
                MoveOf(name).layer = 4;
                MoveOf(name).wrapMode = WrapMode.Once;
            }
        }

        /// <param name="seconds">How long it takes, no matter how long the recording is</param>
        /// <param name="from">Where in the recording it starts, from 0 to 1</param>
        public void Play(string name, float seconds, float from = 0)
        {
            var move = MoveOf(name);
            if (move == null) return; // the movements are not there
            move.time = move.length * from;
            move.speed = move.length * (1 - from) / seconds * Hurry;
            moves.CrossFade(name, Mathf.Min(0.1f, seconds * 0.2f) / Hurry);
            if (move.layer == 4) wholeUntil = Time.time + seconds * 0.85f / Hurry;
        }

        public void StopWhole()
        {
            foreach (string name in WholeMoments) if (MoveOf(name) != null && moves.IsPlaying(name)) moves.Blend(name, 0, 0.1f);
            wholeUntil = 0;
        }

        /// <summary>The body leans into the way it speeds up and into turns, like a runner. Call it after the animation.</summary>
        public void Sway(Vector3 speed, float turn, Transform player)
        {
            float time = Mathf.Max(1e-4f, Time.deltaTime * Hurry);
            Vector3 push = Vector3.ClampMagnitude((speed - lastSpeed) / time, 25);
            lastSpeed = speed;
            push.y = 0;
            Vector3 goal = player.InverseTransformDirection(push) * 0.35f;
            goal.x += Mathf.Clamp(turn * speed.magnitude * 0.012f, -9, 9);
            tilt = Vector3.Lerp(tilt, goal, 1 - Mathf.Exp(-7 * time));
            transform.localRotation = Quaternion.identity;
            transform.Rotate(player.right, tilt.z, Space.World);
            transform.Rotate(player.forward, -tilt.x, Space.World);
        }

        public void Straighten()
        {
            tilt = lastSpeed = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }
    }
}
