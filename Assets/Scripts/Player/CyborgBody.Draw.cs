using UnityEngine;

namespace OverclockMall
{
    // What a swordsman does around the cuts: he draws the katana from the left hip (nukitsuke), and after the fight
    // he flicks the blade clean (chiburi). Both are only for the eye. A cut can start in the middle of them.
    public partial class CyborgBody
    {
        const float DrawSeconds = 0.6f, FlickSeconds = 1.15f, CalmSeconds = 2.5f;

        static readonly Pose[] DrawForm =
        {
            new(0, new(-0.2f, -0.46f, 0.24f), new(-0.3f, -0.3f, -0.9f), new(0, 0.95f, -0.3f)), // in the scabbard, the edge up
            new(0.32f, new(0.06f, -0.34f, 0.46f), new(-0.75f, -0.2f, -0.55f), new(-0.3f, 0.9f, 0.1f)),
            new(0.58f, new(0.2f, -0.2f, 0.52f), new(-0.55f, 0.3f, 0.8f), new(0.65f, 0.7f, 0.2f)),
            new(1, Chudan.fist, Chudan.blade)
        };

        static readonly Pose[] FlickForm =
        {
            new(0, Chudan.fist, Chudan.blade),
            new(0.3f, new(0.17f, -0.17f, 0.42f), new(0.1f, 1, 0.25f), new(0.5f, -0.2f, 0.9f)),
            new(0.42f, new(0.26f, -0.38f, 0.46f), new(0.45f, -0.35f, 0.85f), new(0.5f, -0.85f, -0.1f)),
            new(0.68f, new(0.26f, -0.4f, 0.45f), new(0.45f, -0.4f, 0.85f), new(0.5f, -0.85f, -0.1f)),
            new(1, Chudan.fist, Chudan.blade)
        };

        // Where the left hand holds the scabbard
        static readonly Vector3 AtTheHip = new(-0.25f, -0.5f, 0.12f);

        Pose[] gesture; // the draw, the flick, or null
        float gestureAge, stainedFor;
        bool isSamurai;

        /// <summary>The sword has just been drawn.</summary>
        public event System.Action Drawn;

        /// <summary>True for a katana. Other blades keep their own cuts.</summary>
        public bool IsSamurai
        {
            get => isSamurai;
            set
            {
                if (value == isSamurai) return;
                isSamurai = value;
                if (!value) return;
                (gesture, gestureAge, cut, stainedFor) = (DrawForm, 0, -1, 0);
                Drawn?.Invoke();
            }
        }

        // The guard, or what happens in it.
        Pose Calm(float time)
        {
            if (stainedFor > 0 && (stainedFor -= time) <= 0 && gesture == null) (gesture, gestureAge) = (FlickForm, 0);
            if (gesture == null) return Chudan;
            gestureAge += time / (gesture == DrawForm ? DrawSeconds : FlickSeconds);
            if (gestureAge >= 1)
            {
                gesture = null;
                return Chudan;
            }
            int i = 1;
            while (gesture[i].at < gestureAge) i++;
            float share = Mathf.InverseLerp(gesture[i - 1].at, gesture[i].at, gestureAge);
            return Pose.Mix(gesture[i - 1], gesture[i], i == gesture.Length - 1 ? Mathf.SmoothStep(0, 1, share) : share);
        }

        // 1 = the left hand is on the handle, 0 = at the scabbard
        float LeftOnHandle()
        {
            if (gesture == null) return 1;
            float back = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.7f, 1, gestureAge));
            return gesture == DrawForm ? back : Mathf.Max(back, 1 - Mathf.SmoothStep(0, 1, gestureAge / 0.25f));
        }
    }
}
