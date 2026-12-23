using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall.Backrooms
{
    /// <summary>The picture of an old video camera: the date in the corner, and large titles that shake and tear.</summary>
    public class VhsScreen : MonoBehaviour
    {
        const float LetterSeconds = 0.055f;
        const string Rubbish = "#%&/=?$§*+";

        [SerializeField] Image tape;
        [SerializeField, Tooltip("The same text three times: red, blue and white. Shifted a little, like on a bad tape")] Text[] title;
        [SerializeField] Text[] subtitle;
        [SerializeField] Text corner, date, note;
        [SerializeField] AudioSource sounds;

        static readonly int strength = Shader.PropertyToID("_Strength"), noise = Shader.PropertyToID("_Static"), tapeTime = Shader.PropertyToID("_TapeTime");

        Material material;
        [SerializeField, Tooltip("Recordings. Empty: SynthSounds computes them")] AudioClip boom, snow;
        Vector2[] titlePlaces, subtitlePlaces;
        DateTime clock = new(1996, 10, 31, 23, 41, 7);
        float staticGoal, staticNow, shake, noteUntil;
        int shownSecond = -1;
        Coroutine showing;

        public string Corner { set => corner.text = value; }

        void Awake()
        {
            tape.material = material = new Material(tape.material);
            material.SetFloat(strength, 0.85f);
            titlePlaces = Array.ConvertAll(title, t => t.rectTransform.anchoredPosition);
            subtitlePlaces = Array.ConvertAll(subtitle, t => t.rectTransform.anchoredPosition);
            Write(title, "");
            Write(subtitle, "");
            note.text = "";
            if (boom == null) boom = SynthSounds.Boom();
            if (snow == null) snow = SynthSounds.Static();
        }

        void OnDestroy() => Destroy(material);

        static void Write(Text[] layers, string text)
        {
            foreach (var layer in layers) layer.text = text;
        }

        /// <summary>From 0 to 1 = only snow.</summary>
        public void SetStatic(float amount) => staticGoal = amount;

        public void Burst(float amount) => staticNow = Mathf.Max(staticNow, amount);

        public void Note(string text, float seconds = 3.5f)
        {
            note.text = text;
            noteUntil = Time.unscaledTime + seconds;
        }

        /// <summary>The name of a level, letter by letter.</summary>
        public void Announce(string first, string second, float seconds = 4.5f)
        {
            if (showing != null) StopCoroutine(showing);
            showing = StartCoroutine(Show(first, second, seconds));
        }

        IEnumerator Show(string first, string second, float seconds)
        {
            Burst(1);
            sounds.PlayOneShot(boom);
            sounds.PlayOneShot(snow, 0.25f);
            Write(subtitle, "");
            shake = 1;
            var text = new StringBuilder();
            for (int i = 0; i <= first.Length; i++)
            {
                // The letters that come next are still rubbish.
                text.Clear().Append(first, 0, i);
                for (int k = i; k < Mathf.Min(first.Length, i + 3); k++) text.Append(first[k] == ' ' ? ' ' : Rubbish[UnityEngine.Random.Range(0, Rubbish.Length)]);
                Write(title, text.ToString());
                yield return new WaitForSecondsRealtime(LetterSeconds);
            }
            for (int i = 0; i <= second.Length; i++)
            {
                Write(subtitle, second[..i] + (i % 2 == 0 ? "_" : ""));
                yield return new WaitForSecondsRealtime(0.03f);
            }
            Write(subtitle, second);
            yield return new WaitForSecondsRealtime(seconds);
            shake = 1.6f;
            Burst(0.55f);
            yield return new WaitForSecondsRealtime(0.12f);
            Write(title, "");
            Write(subtitle, "");
            showing = null;
        }

        void Update()
        {
            float step = Time.unscaledDeltaTime;
            staticNow = Mathf.MoveTowards(staticNow, staticGoal, step * 2.2f);
            material.SetFloat(noise, staticNow);
            material.SetFloat(tapeTime, Time.unscaledTime % 600);

            shake = Mathf.MoveTowards(shake, UnityEngine.Random.value < step * 0.9f ? 0.9f : 0.12f, step * 2.4f);
            Shift(title, titlePlaces, 9);
            Shift(subtitle, subtitlePlaces, 4);
            if (note.text != "" && Time.unscaledTime > noteUntil) note.text = "";

            clock = clock.AddSeconds(Time.deltaTime);
            if (clock.Second == shownSecond) return;
            shownSecond = clock.Second;
string now = clock.ToString("tt hh:mm:ss\nMMM. dd yyyy", System.Globalization.CultureInfo.InvariantCulture).ToUpperInvariant();
            date.text = (shownSecond % 2 == 0 ? "<color=#ff3b3b>●</color> REC\n" : "REC\n") + now;
        }

        // Red to the left, blue to the right, and all of it trembles.
        void Shift(Text[] layers, Vector2[] places, float far)
        {
            for (int i = 0; i < layers.Length; i++)
            {
                float side = i == 0 ? -1 : i == 1 ? 1 : 0;
                layers[i].rectTransform.anchoredPosition = places[i] + new Vector2(
                    side * (far * 0.45f + far * shake) + (UnityEngine.Random.value - 0.5f) * far * shake * 2, (UnityEngine.Random.value - 0.5f) * far * shake * 0.5f);
            }
        }
    }
}
