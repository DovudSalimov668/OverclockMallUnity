using UnityEngine;

namespace OverclockMall
{
    public enum FrameLimit { Screen, VSync, Sixty, Hundred20, None }

    /// <summary>
    /// How many frames per second the game shows. Even frames feel smoother than many: with VSync the frames were ready
    /// in time, but shown unevenly (see PERFORMANCE_PLAN.md). So fast screens get a limit instead.
    /// </summary>
    public static class FramePace
    {
        const string Key = "frameLimit";
        const int FastScreen = 100; // Hz. On a slower one, a picture torn in two would be easy to see

        static int Hertz => Mathf.Max(30, Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value));

        public static FrameLimit Chosen
        {
            get => (FrameLimit)Mathf.Clamp(PlayerPrefs.GetInt(Key, 0), 0, 4);
            set
            {
                PlayerPrefs.SetInt(Key, (int)value);
                Apply();
            }
        }


        public static string NameOf(FrameLimit limit) => limit switch
        {
            FrameLimit.Screen => $"AUTO ({(VideoSettings.IsWeak ? 30 : Hertz)})", FrameLimit.VSync => "VSYNC", FrameLimit.Sixty => "60", FrameLimit.Hundred20 => "120", _ => "NO LIMIT"
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply()
        {
            var limit = Chosen;
            if (limit == FrameLimit.Screen && VideoSettings.IsWeak)
            {
                // Even 30 look better than 40 that jump, and the phone stays cooler
                (QualitySettings.vSyncCount, Application.targetFrameRate) = (0, 30);
                return;
            }
            bool waits = limit == FrameLimit.VSync || limit == FrameLimit.Screen && Hertz < FastScreen;
            QualitySettings.vSyncCount = waits ? 1 : 0;
            Application.targetFrameRate = limit switch { FrameLimit.Sixty => 60, FrameLimit.Hundred20 => 120, FrameLimit.Screen when !waits => Hertz, _ => -1 };
        }
    }
}
