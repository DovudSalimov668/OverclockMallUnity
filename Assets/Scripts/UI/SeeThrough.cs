using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OverclockMall
{
    /// <summary>How see-through the UI is while you play, so it hides less of a small screen. Windows stay solid.</summary>
    public static class SeeThrough
    {
        public static readonly string[] Steps = { "SOLID", "25 %", "50 %", "75 %" };
        const string DisplaysKey = "displays", ButtonsKey = "touchButtons";

        // These parts of the HUD always stay on the screen.
        static readonly string[] Parts = { "Backpack Chip", "Mission Box", "Combat Bars", "Implant", "Quick Bar", "Compass" };

        public static int Displays
        {
            get => Get(DisplaysKey, Application.isMobilePlatform ? 1 : 0);
            set => Set(DisplaysKey, value);
        }

        /// <summary>The buttons on the screen of a phone.</summary>
        public static int Buttons
        {
            get => Get(ButtonsKey, 2);
            set => Set(ButtonsKey, value);
        }

        public static float ButtonAlpha => 1 - Buttons * 0.25f;
        public static event Action Changed;

        public static void Reset()
        {
            PlayerPrefs.DeleteKey("play." + DisplaysKey);
            PlayerPrefs.DeleteKey("play." + ButtonsKey);
            Apply();
        }

        static int Get(string key, int usual) => Mathf.Clamp(PlayerPrefs.GetInt("play." + key, usual), 0, Steps.Length - 1);

        static void Set(string key, int value)
        {
            PlayerPrefs.SetInt("play." + key, value);
            Apply();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            Changed = null;
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneLoaded += OnScene;
        }

        static void OnScene(Scene scene, LoadSceneMode mode) => Apply();

        static void Apply()
        {
            foreach (var hud in UnityEngine.Object.FindObjectsByType<Hud>(FindObjectsInactive.Include))
                foreach (string name in Parts)
                {
                    var part = hud.transform.Find(name);
                    if (part == null) continue;
                    if (!part.TryGetComponent<CanvasGroup>(out var group))
                    {
                        if (Displays == 0) continue; // as built
                        group = part.gameObject.AddComponent<CanvasGroup>();
                    }
                    group.alpha = 1 - Displays * 0.25f;
                    // The thick side would shine through and change the color.
                    foreach (var thick in part.GetComponentsInChildren<Thick>(true)) thick.enabled = Displays == 0;
                }
            Changed?.Invoke();
        }
    }
}
