using UnityEngine;

namespace OverclockMall
{
    // The katana, held like in the Japanese sword schools: the right hand at the guard, the left one at the end of the
    // handle and in front of the middle of the body. Every cut starts with the blade drawn back, goes through the enemy with
    // the edge ahead, and stops for a moment (zanshin) before the sword returns to the guard.
    public partial class CyborgBody
    {
        const float HandsApart = 0.14f;
        const float DrawnBack = 0.2f, Through = 0.42f, Stopped = 0.68f; // parts of the whole cut

        /// <summary>True for a katana. Other blades keep their own cuts.</summary>
        public bool IsSamurai { get; set; }

        // Chudan no kamae, the middle guard: the point looks at the throat of the enemy, the edge down.
        static readonly Pose Chudan = new(1, new(0.09f, -0.33f, 0.47f), new(-0.2f, 0.95f, 0.85f), new(0, -0.85f, 0.95f));

        static readonly Pose[][] Forms =
        {
            // Kesa giri: down across the body, from the shoulder to the hip
            new Pose[]
            {
                new(DrawnBack, new(0.17f, 0.03f, 0.31f), new(0.35f, 0.8f, -0.5f), new(-0.35f, 0.5f, 0.8f)),
                new(0.31f, new(0.07f, -0.07f, 0.52f), new(0.2f, 0.6f, 0.8f), new(-0.6f, -0.6f, 0.5f)),
                new(Through, new(-0.09f, -0.25f, 0.52f), new(-0.45f, -0.2f, 0.85f), new(-0.65f, -0.7f, -0.3f)),
                new(0.52f, new(-0.2f, -0.35f, 0.43f), new(-0.75f, -0.45f, 0.45f), new(-0.45f, -0.5f, -0.75f))
            },
            // Kiri age: the same way back, up from the hip, with the edge turned up
            new Pose[]
            {
                new(DrawnBack, new(-0.2f, -0.34f, 0.41f), new(-0.8f, -0.45f, 0.3f), new(0.35f, 0.2f, 1)),
                new(0.31f, new(-0.04f, -0.22f, 0.54f), new(-0.3f, -0.1f, 1), new(0.75f, 0.65f, 0.25f)),
                new(Through, new(0.12f, -0.05f, 0.52f), new(0.4f, 0.5f, 0.75f), new(0.65f, 0.6f, -0.7f)),
                new(0.52f, new(0.21f, 0.03f, 0.4f), new(0.65f, 0.75f, 0.15f), new(0.4f, 0.1f, -1))
            },
            // Yoko giri: level, from right to left
            new Pose[]
            {
                new(DrawnBack, new(0.24f, -0.12f, 0.34f), new(0.95f, 0.12f, -0.25f), new(0.25f, 0, 1)),
                new(0.31f, new(0.11f, -0.13f, 0.54f), new(0.6f, 0.04f, 0.8f), new(-0.8f, 0, 0.6f)),
                new(Through, new(-0.1f, -0.15f, 0.53f), new(-0.55f, 0, 0.85f), new(-0.85f, 0, -0.55f)),
                new(0.52f, new(-0.23f, -0.17f, 0.38f), new(-0.95f, -0.05f, 0.2f), new(-0.2f, 0, -1))
            },
            // Tsuki: a thrust to the throat
            new Pose[]
            {
                new(DrawnBack, new(0.15f, -0.27f, 0.3f), new(-0.16f, 0.35f, 1), new(-0.3f, -1, 0)),
                new(0.31f, new(0.09f, -0.23f, 0.54f), new(-0.12f, 0.36f, 1), new(-0.3f, -1, 0)),
                new(Through, new(0.05f, -0.21f, 0.66f), new(-0.08f, 0.33f, 1), new(-0.3f, -1, 0)),
                new(0.52f, new(0.05f, -0.22f, 0.64f), new(-0.08f, 0.33f, 1), new(-0.3f, -1, 0))
            },
            // Kiri oroshi: from above the head straight down
            new Pose[]
            {
                new(DrawnBack, new(0.02f, 0.13f, 0.3f), new(0.02f, 0.6f, -0.8f), new(0, 0.8f, 0.6f)),
                new(0.31f, new(0.01f, 0, 0.53f), new(0.01f, 0.8f, 0.6f), new(0, -0.6f, 0.8f)),
                new(Through, new(0.02f, -0.25f, 0.56f), new(-0.02f, 0.3f, 1), new(0, -1, 0.3f)),
                new(0.52f, new(0.03f, -0.34f, 0.5f), new(-0.03f, 0.05f, 1), new(0, -1, 0.05f))
            }
        };

        // In a flowing order: each cut starts about where the last one ended.
        Pose Samurai(float part)
        {
            if (cut < 0 || part >= 1) return Chudan;
            var form = Forms[cut % Forms.Length];
            if (part < DrawnBack) return Pose.Mix(from, form[0], Mathf.SmoothStep(0, 1, part / DrawnBack));
            for (int i = 1; i < form.Length; i++)
                if (part < form[i].at) return Pose.Mix(form[i - 1], form[i], Mathf.InverseLerp(form[i - 1].at, form[i].at, part));
            return Pose.Mix(form[^1], Chudan, Mathf.SmoothStep(0, 1, (part - Stopped) / (1 - Stopped)));
        }

        // The cut comes out of the hips and the back, not out of the arms.
        void TurnWithBlade(Vector3 up, Vector3 right)
        {
            Vector3 point = now.blade * Vector3.forward;
            float busy = Mathf.Clamp01((1 - cutAge / cutSeconds) / (1 - Stopped));
            chest.Rotate(up, 6 + point.x * 34 * busy, Space.World);
            chest.Rotate(right, 3 + CutForce * 13 - Mathf.Max(0, now.fist.y + 0.05f) * 45 * busy, Space.World);
        }
    }
}
