using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>Slanted sheets race across the screen. While they cover everything, the next screen is made ready.</summary>
    public class ScreenWipe : MonoBehaviour
    {
        const float In = 0.32f, Out = 0.38f, Between = 0.07f, Width = 3400;

        [SerializeField, Tooltip("The first one arrives first, the last one covers the screen")] RectTransform[] sheets;
        [SerializeField] Text words;

        public bool IsBusy { get; private set; }

        void Awake() => Show(false);

        void Show(bool on)
        {
            foreach (var sheet in sheets) sheet.gameObject.SetActive(on);
            words.gameObject.SetActive(false);
        }

        /// <param name="middle">Runs while the screen is covered</param>
        /// <param name="stay">Text, if the screen stays covered, for example while the mall is loading</param>
        public void Run(Action middle, string stay = null)
        {
            if (!IsBusy) StartCoroutine(Wipe(middle, stay));
        }

        IEnumerator Wipe(Action middle, string stay)
        {
            IsBusy = true;
            Show(true);
            float whole = In + Between * (sheets.Length - 1);
            for (float t = 0; t < whole; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                for (int i = 0; i < sheets.Length; i++) Place(i, -Width * (1 - Ease((t - i * Between) / In)));
                yield return null;
            }
            for (int i = 0; i < sheets.Length; i++) Place(i, 0);
            if (stay != null)
            {
                words.text = stay;
                words.gameObject.SetActive(true);
            }
            yield return null;
            yield return null; // two frames, so that the covered screen is really visible before something slow starts
            middle();
            if (stay != null) yield break;
            yield return null;
            whole = Out + Between * (sheets.Length - 1);
            for (float t = 0; t < whole; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                for (int i = 0; i < sheets.Length; i++) Place(i, Width * Ease((t - (sheets.Length - 1 - i) * Between) / Out));
                yield return null;
            }
            Show(false);
            IsBusy = false;
        }

        void Place(int i, float x) => sheets[i].anchoredPosition = new Vector2(x, 0);

        static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3 - 2 * t);
        }
    }
}
