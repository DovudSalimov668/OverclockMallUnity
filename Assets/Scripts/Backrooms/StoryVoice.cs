using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall.Backrooms
{
    /// <summary>Shows what Mika and Daniel say, letter by letter, with a murmur that is almost a voice.</summary>
    public class StoryVoice : MonoBehaviour
    {
        const float LettersPerSecond = 32, ReadSeconds = 1.6f, SecondsPerLetter = 0.035f;

        [SerializeField] CanvasGroup box;
        [SerializeField] Text who, what;
        [SerializeField] AudioSource voice;

        readonly Queue<string> lines = new();
        [SerializeField, Tooltip("Short bits of a voice. Empty: SynthSounds computes them")] AudioClip[] murmurs;
        string line = "";
        float shown, until;
        int spoken;
        bool isTalking;

        public bool IsTalking => isTalking || lines.Count > 0;

        void Awake()
        {
            if (murmurs.Length == 0) murmurs = new[] { SynthSounds.Murmur(1), SynthSounds.Murmur(2), SynthSounds.Murmur(3) };
            box.alpha = 0;
        }

        /// <summary>One or more lines, with | between them.</summary>
        public void Say(string text)
        {
            foreach (string part in text.Split('|')) lines.Enqueue(part);
        }

        public void Silence()
        {
            lines.Clear();
            isTalking = false;
        }

        void Update()
        {
            box.alpha = Mathf.MoveTowards(box.alpha, isTalking ? 1 : 0, Time.deltaTime * 4);
            if (!isTalking)
            {
                if (lines.Count > 0) Begin(lines.Dequeue());
                return;
            }
            shown += Time.deltaTime * LettersPerSecond;
            int count = Mathf.Min((int)shown, line.Length);
            if (count < line.Length)
            {
                what.text = line[..count];
                if (count >= spoken && char.IsLetterOrDigit(line[count])) Murmur(count);
                until = Time.time + ReadSeconds + line.Length * SecondsPerLetter;
                return;
            }
            what.text = line;
            if (Time.time < until) return;
            isTalking = false;
            if (lines.Count > 0) Begin(lines.Dequeue());
        }

        void Begin(string text)
        {
            int cut = text.IndexOf(':');
            who.text = text[..cut];
            line = text[(cut + 1)..].Trim();
            who.color = who.text == "MIKA" ? new Color(1, 0.81f, 0.36f) : who.text == "DANIEL" ? new Color(0.45f, 0.85f, 1) : new Color(1, 0.25f, 0.25f);
            (shown, spoken, isTalking) = (0, 0, true);
        }

        void Murmur(int letter)
        {
            spoken = letter + 4;
            voice.pitch = (who.text == "MIKA" ? 1.45f : who.text == "DANIEL" ? 0.8f : 0.4f) * Random.Range(0.93f, 1.08f);
            voice.PlayOneShot(murmurs[line[letter] % murmurs.Length], who.text == "MIKA" ? 0.35f : 0.5f);
        }
    }
}
