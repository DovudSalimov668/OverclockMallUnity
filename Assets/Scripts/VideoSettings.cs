using System;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>One line of a settings page: a name and a few choices, saved under a key.</summary>
    public class SettingChoice
    {
        public string name, hint;
        public Func<string[]> choices;
        public Func<int> get;
        public Action<int> set;
        public bool isScale; // from little to much: it stops at both ends
        public Func<bool> isShown;

        public string Words => choices() is { Length: > 0 } all ? all[Mathf.Clamp(get(), 0, all.Length - 1)] : "";

        public void Step(int by)
        {
            int count = choices().Length;
            if (count == 0) return;
            if (isScale) set(Mathf.Clamp(get() + by, 0, count - 1));
            else set((Mathf.Clamp(get(), 0, count - 1) + by + count) % count);
        }
    }

    /// <summary>A page of the settings.</summary>
    public class SettingsTab
    {
        public string name;
        public SettingChoice[] lines;
        public Action reset;
    }

    /// <summary>
    /// Everything on the VIDEO page. The first start looks exactly like the project is set up: quality HIGH.
    /// The other half of this class gives the values to Unity.
    /// </summary>
    public static partial class VideoSettings
    {
        const string Before = "video.";
        static readonly string[] OffOn = { "OFF", "ON" }, Steps = { "LOW", "MEDIUM", "HIGH", "ULTRA" };
        static readonly int[] Scales = { 50, 60, 70, 80, 90, 100, 125, 150 };

        // What LOW, MEDIUM, HIGH and ULTRA stand for
        static readonly (string key, int[] values)[] Presets =
        {
            ("scale", new[] { 2, 3, 5, 5 }), ("shadows", new[] { 1, 2, 3, 4 }), ("textures", new[] { 1, 2, 2, 2 }),
            ("detail", new[] { 0, 1, 2, 3 }), ("corners", new[] { 0, 1, 1, 1 })
        };

        static int Usual(string key) => key switch
        {
            "scale" => 5, "shadows" => 3, "textures" or "detail" => 2, "corners" or "bloom" or "lens" => 1, "brightness" => 5, _ => 0
        };

        static int Get(string key) => PlayerPrefs.GetInt(Before + key, Usual(key));

        static void Save(string key, int value)
        {
            PlayerPrefs.SetInt(Before + key, value);
            Apply();
        }

        static SettingChoice Line(string key, string name, string hint, params string[] choices) =>
            new() { name = name, hint = hint, isScale = key is "brightness" or "scale", choices = () => choices, get = () => Get(key), set = value => Save(key, value) };

        /// <summary>0 to 3, or 4 when the values do not belong to one of them.</summary>
        public static int Quality
        {
            get
            {
                for (int i = 0; i < Steps.Length; i++) if (Array.TrueForAll(Presets, p => Get(p.key) == p.values[i])) return i;
                return Steps.Length;
            }
            set
            {
                if (value >= Steps.Length) return;
                foreach (var (key, values) in Presets) PlayerPrefs.SetInt(Before + key, values[value]);
                Apply();
            }
        }

        /// <summary>All lines of the page, from top to bottom.</summary>
        public static readonly SettingChoice[] Lines =
        {
            new() { name = "RESOLUTION", hint = "How many pixels the game fills", choices = SizeNames, get = () => SizeNow, set = value => SizeNow = value },
            new() { name = "WINDOW", hint = "Full screen or a window you can move", choices = () => WindowNames, get = () => WindowNow, set = value => WindowNow = value },
            new()
            {
                name = "FRAMES PER SECOND", hint = "AUTO fits your screen. VSYNC never tears the picture",
                choices = () => new[] { FramePace.NameOf(0), FramePace.NameOf((FrameLimit)1), FramePace.NameOf((FrameLimit)2), FramePace.NameOf((FrameLimit)3), FramePace.NameOf((FrameLimit)4) },
                get = () => (int)FramePace.Chosen, set = value => FramePace.Chosen = (FrameLimit)value
            },
            new()
            {
                name = "QUALITY", hint = "Sets the next five lines together",
                choices = () => Quality < Steps.Length ? Steps : new[] { "LOW", "MEDIUM", "HIGH", "ULTRA", "CUSTOM" }, get = () => Quality,
                set = value => Quality = Quality == Steps.Length && value == 3 ? 2 : value // from CUSTOM, one step left is HIGH
            },
            Line("scale", "SHARPNESS (3D SCALE)", "Under 100 % is faster, over 100 % is sharper", Array.ConvertAll(Scales, s => s + " %")),
            Line("shadows", "SHADOWS", "Sharper shadows, visible from farther away", "OFF", "LOW", "MEDIUM", "HIGH", "ULTRA"),
            Line("textures", "TEXTURES", "Less needs less graphics memory", "QUARTER", "HALF", "FULL"),
            Line("detail", "MODEL DETAIL", "How far away models stay fully detailed", Steps),
            Line("corners", "DARK CORNERS (SSAO)", "Soft shade where things touch", OffOn),
            Line("smooth", "SMOOTH EDGES", "AUTO is best for most. TAA is smoothest, but softer", "AUTO", "OFF", "FXAA", "SMAA", "TAA"),
            Line("bloom", "GLOW", "Light around lamps and signs", OffOn),
            Line("lens", "TAPE AND LENS EFFECTS", "Film grain, bent edges and color fringes", OffOn),
            Line("brightness", "BRIGHTNESS", "Makes dark places easier to see", "-5", "-4", "-3", "-2", "-1", "0", "+1", "+2", "+3", "+4", "+5"),
            new() { name = "FPS DISPLAY", hint = "Also with F3", choices = () => OffOn, get = () => FpsCounter.IsShown ? 1 : 0, set = value => FpsCounter.IsShown = value == 1 },
        };

        /// <summary>Back to the first start. Resolution and window stay.</summary>
        public static void Reset()
        {
            foreach (string key in new[] { "scale", "shadows", "textures", "detail", "corners", "smooth", "bloom", "lens", "brightness" }) PlayerPrefs.DeleteKey(Before + key);
            FramePace.Chosen = FrameLimit.Screen;
            FpsCounter.IsShown = true;
            Apply();
        }
    }
}
