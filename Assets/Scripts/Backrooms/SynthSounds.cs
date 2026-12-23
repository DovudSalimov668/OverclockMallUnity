using System;
using UnityEngine;

namespace OverclockMall.Backrooms
{
    /// <summary>
    /// Sounds that are calculated and not recorded. A sound is a list of numbers between -1 and 1,
    /// here 22050 of them for each second.
    /// </summary>
    public static class SynthSounds
    {
        const int Rate = 22050;
        const float Turn = Mathf.PI * 2;

        static AudioClip Make(string name, float seconds, Func<float, float> wave)
        {
            var data = new float[(int)(seconds * Rate)];
            for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(wave(i / (float)Rate), -1, 1);
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Tone(float time, float pitch) => Mathf.Sin(time * pitch * Turn);

        // The same noise for the same time, so a loop has no click at its end.
        static Func<float, float> Noise(int seed, float smooth)
        {
            var random = new System.Random(seed);
            float last = 0;
            return _ => last = Mathf.Lerp((float)random.NextDouble() * 2 - 1, last, smooth);
        }

        /// <summary>Old lamps: the power line has 50 waves per second, and you hear twice that and its multiples.</summary>
        public static AudioClip Hum() => Make("Hum", 4, t =>
            Tone(t, 100) * 0.3f + Tone(t, 200) * 0.17f + Tone(t, 300) * 0.1f + Tone(t, 700) * 0.03f * (1 + Tone(t, 3)) + Tone(t, 1500) * 0.012f);

        /// <summary>Very deep and slowly changing. You feel it more than you hear it.</summary>
        public static AudioClip Dread()
        {
            var rumble = Noise(3, 0.985f);
            return Make("Dread", 16, t =>
            {
                float swell = 0.55f + 0.45f * Mathf.Sin(t / 16 * Turn);
                return (Tone(t, 41.25f) * 0.35f + Tone(t, 43.75f) * 0.3f + Tone(t, 58.5f) * 0.12f * swell + rumble(t) * 1.6f) * swell * 0.8f;
            });
        }

        public static AudioClip Static()
        {
            var noise = Noise(8, 0.2f);
            return Make("Static", 2, t => noise(t) * (0.45f + 0.15f * Tone(t, 7.5f)));
        }

        public static AudioClip Heartbeat() => Make("Heartbeat", 1, t =>
        {
            float Beat(float from) => t < from ? 0 : Mathf.Sin((t - from) * 52 * Turn) * Mathf.Exp(-(t - from) * 17);
            return Beat(0.02f) + Beat(0.27f) * 0.7f;
        });

        /// <summary>Many voices that slide up and break.</summary>
        public static AudioClip Scream()
        {
            var noise = Noise(5, 0.35f);
            var phases = new float[7];
            return Make("Scream", 1.7f, t =>
            {
                float sum = 0, rise = Mathf.Clamp01(t * 9);
                for (int i = 0; i < phases.Length; i++)
                {
                    float pitch = (520 + i * 131) * (0.7f + 0.5f * rise) * (1 + 0.05f * Tone(t, 23 + i * 5)) * (1 - t * 0.14f);
                    phases[i] = (phases[i] + pitch / Rate) % 1;
                    sum += phases[i] * 2 - 1;
                }
                return (sum * 0.24f + noise(t) * 0.7f) * rise * Mathf.Exp(-Mathf.Max(0, t - 0.7f) * 4);
            });
        }

        /// <summary>Something far away, metal on metal.</summary>
        public static AudioClip Groan()
        {
            var noise = Noise(11, 0.93f);
            float phase = 0;
            return Make("Groan", 3.5f, t =>
            {
                float shape = Mathf.Sin(Mathf.Clamp01(t / 3.5f) * Mathf.PI);
                phase += (92 + 34 * Mathf.Sin(t * 1.9f) + 9 * Mathf.Sin(t * 13)) / Rate;
                return (Mathf.Sin(phase * Turn) * 0.4f + Mathf.Sin(phase * 2.76f * Turn) * 0.22f + noise(t) * 0.9f) * shape * 0.7f;
            });
        }


        /// <summary>One knock on a wooden door.</summary>
        public static AudioClip Knock()
        {
            var wood = Noise(31, 0.8f);
            return Make("Knock", 0.5f, t => (Tone(t, 96) * 0.9f + Tone(t, 171) * 0.4f + wood(t) * 0.9f * Mathf.Exp(-t * 90)) * Mathf.Exp(-t * 22));
        }

        /// <summary>Somebody whispers right behind you. There are no words in it.</summary>
        public static AudioClip Whisper()
        {
            Func<float, float> low = Noise(41, 0.55f), all = Noise(42, 0.1f);
            return Make("Whisper", 2.2f, t =>
            {
                float syllable = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 8.3f + Mathf.Sin(t * 5.1f) * 1.4f)), 1.6f);
                float ess = Mathf.Pow(Mathf.Clamp01(Mathf.Sin(t * 5.7f + 1)), 6);
                return (low(t) * syllable * 0.8f + (all(t) - low(t)) * ess * 0.35f) * Mathf.Sin(t / 2.2f * Mathf.PI);
            });
        }

        /// <summary>For the hunt: high violins that don't fit together, over a drum. It repeats without a gap.</summary>
        public static AudioClip Strings()
        {
            float[] notes = { 440, 466, 494, 659, 698 }; // full waves in 4 seconds, so there is no click
            return Make("Strings", 4, t =>
            {
                float sum = 0, bow = 0.65f + 0.35f * Tone(t, 6);
                foreach (float note in notes)
                    for (int i = 1; i <= 4; i++) sum += Tone(t, note * i) / (i * i) * (0.8f + 0.2f * Tone(t, i * 0.25f));
                float beat = t % 0.5f;
                return sum * 0.09f * bow + Mathf.Sin((62 - beat * 40) * beat * Turn) * Mathf.Exp(-beat * 9) * 0.75f;
            });
        }

        /// <summary>One syllable of a voice behind a wall: a buzzing throat, and a mouth that changes its shape.</summary>
        public static AudioClip Murmur(int kind)
        {
            var breath = Noise(20 + kind, 0.6f);
            float mouth = 380 + kind * 170;
            return Make("Murmur", 0.16f, t =>
            {
                float shape = Mathf.Sin(Mathf.Clamp01(t / 0.16f) * Mathf.PI), sum = 0;
                for (int i = 1; i < 14; i++)
                {
                    float pitch = 118 * i, off = (pitch - mouth * (1 + t * 2)) / 190;
                    sum += Tone(t, pitch) * (Mathf.Exp(-off * off) + 0.25f / i);
                }
                return (sum * 0.4f + breath(t) * 0.12f) * shape;
            });
        }

        /// <summary>For the title of a level: a deep hit with a long tail.</summary>
        public static AudioClip Boom()
        {
            var noise = Noise(2, 0.9f);
            return Make("Boom", 3, t => (Mathf.Sin(Turn * (70 * t - 9 * Mathf.Min(t, 1.5f) * t)) * 0.8f + noise(t) * 0.8f) * Mathf.Exp(-t * 1.7f));
        }
    }
}
