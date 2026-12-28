using System;
using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>The pages SOUND and GAME of the settings. The first start plays exactly as before.</summary>
    public static class PlayOptions
    {
        const string Before = "play.";
        static readonly string[] OffOn = { "OFF", "ON" }, Percents = Names(0, 100, 10, " %");
        static readonly string[] Speeds = Enumerable.Range(1, 15).Select(i => $"{i * 0.2f:0.0} x").ToArray();

        static string[] Names(int from, int to, int step, string unit) => Enumerable.Range(0, (to - from) / step + 1).Select(i => from + i * step + unit).ToArray();

        // Read every frame, so they are kept here and not looked up again and again.
        static float music, effects, shake;

        /// <summary>The scripts that play music multiply their volume with this, see Prepare. 0 to 1.</summary>
        public static float Music => music * Master;
        /// <summary>For everything that is no music: 0 to 1.</summary>
        public static float Effects => effects;
        /// <summary>0 = the camera stays calm, 1 = as built.</summary>
        public static float Shake => shake;
        public static bool IsLookInverted { get; private set; }
        public static bool HasCross { get; private set; }
        public static bool HasNumbers { get; private set; }
        public static bool HasCompass { get; private set; }

        static float Master { get; set; }

        /// <summary>
        /// Music has its own volume. The volume of the listener (the ears) holds for all other sounds, so music must not
        /// listen to it: its scripts multiply with Music instead.
        /// </summary>
        public static void Prepare(params AudioSource[] pieces)
        {
            foreach (var piece in pieces) if (piece != null) piece.ignoreListenerVolume = true;
        }

        public static void SetMaster(float volume)
        {
            Master = volume;
            AudioListener.volume = volume * effects;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Read()
        {
            (music, effects, shake) = (Get("music", 10) / 10f, Get("effects", 10) / 10f, Get("shake", 2) / 2f);
            (IsLookInverted, HasCross, HasNumbers, HasCompass) = (Get("invert", 0) == 1, Get("cross", 1) == 1, Get("numbers", 1) == 1, Get("compass", 1) == 1);
            SetMaster(PlayerPrefs.GetFloat("volume", 0.8f));
        }

        static int Get(string key, int usual) => PlayerPrefs.GetInt(Before + key, usual);

        static SettingChoice Line(string key, int usual, string name, string hint, string[] choices, bool isScale = false) => new()
        {
            name = name, hint = hint, isScale = isScale, choices = () => choices, get = () => Get(key, usual),
            set = value =>
            {
                PlayerPrefs.SetInt(Before + key, value);
                Read();
            }
        };

        // These lines belong to the object GameSettings of the scene, like the sliders of the pause menu.
        static GameSettings Live => UnityEngine.Object.FindAnyObjectByType<GameSettings>();

        static SettingChoice Scale(string name, string hint, string[] choices, float from, float step, Func<GameSettings, float> get, Action<GameSettings, float> set) => new()
        {
            name = name, hint = hint, isScale = true, choices = () => choices,
            get = () => Mathf.RoundToInt((get(Live) - from) / step), set = value => set(Live, from + value * step)
        };

        static readonly SettingChoice[] SoundLines =
        {
            Scale("ALL SOUNDS", "The volume of the whole game", Percents, 0, 0.1f, s => s.Volume, (s, value) => s.Volume = value),
            Line("music", 10, "MUSIC", "Mall, basement, fights, menu and Backrooms", Percents, true),
            Line("effects", 10, "EFFECTS", "Steps, weapons, robots, doors, air and voices", Percents, true),
        };

        static readonly SettingChoice[] GameLines =
        {
            Scale("MOUSE SPEED", "How fast you turn", Speeds, 0.2f, 0.2f, s => s.Sensitivity, (s, value) => s.Sensitivity = value),
            Line("invert", 0, "MOUSE UP AND DOWN", "INVERTED: pull the mouse back to look up", new[] { "NORMAL", "INVERTED" }),
            Scale("FIELD OF VIEW", "How much you see at once", Names(60, 100, 5, "°"), 60, 5, s => s.ViewAngle, (s, value) => s.ViewAngle = value),
            Line("shake", 2, "CAMERA SHAKE", "Turn it down if moving pictures make you feel sick", new[] { "OFF", "HALF", "FULL" }),
            Line("cross", 1, "CROSSHAIR", "The cross in the middle", OffOn),
            Line("numbers", 1, "DAMAGE NUMBERS", "How hard each hit was", OffOn),
            Line("compass", 1, "COMPASS", "The strip at the top", OffOn),
            new() { name = "SEE-THROUGH DISPLAYS", hint = "Health, backpack, missions, slots and compass", isScale = true, choices = () => SeeThrough.Steps, get = () => SeeThrough.Displays, set = value => SeeThrough.Displays = value },
            new() { name = "SEE-THROUGH BUTTONS", hint = "The touch buttons on the screen", isScale = true, isShown = () => TouchControls.IsOn, choices = () => SeeThrough.Steps, get = () => SeeThrough.Buttons, set = value => SeeThrough.Buttons = value },
            new() { name = "MISSIONS", hint = "What to do next, for new players", choices = () => OffOn, get = () => Missions.AreOn ? 1 : 0, set = value => Missions.AreOn = value == 1 },
            new() { name = "KEEP MY BACKPACK", hint = "OFF: the next start begins with nothing", choices = () => OffOn, get = () => BackpackSave.IsOn ? 1 : 0, set = value => BackpackSave.IsOn = value == 1 },
            new() { name = "ROBOTS ATTACK", hint = "OFF: look around in peace", isShown = () => Live.HasRobots, choices = () => OffOn, get = () => Live.RobotsOn ? 1 : 0, set = value => Live.RobotsOn = value == 1 },
            new() { name = "CREATIVE MODE", hint = "Everything is free and nothing hurts", isShown = () => Live.HasCreative, choices = () => OffOn, get = () => Live.CreativeOn ? 1 : 0, set = value => Live.CreativeOn = value == 1 },
        };

        public static readonly SettingsTab Sound = new() { name = "SOUND", lines = SoundLines, reset = () =>
        {
            Forget("music", "effects");
            Live.Volume = 0.8f;
        } };

        /// <summary>Robots and creative mode stay as they are on a reset.</summary>
        public static readonly SettingsTab Game = new() { name = "GAME", lines = GameLines, reset = () =>
        {
            Forget("invert", "shake", "cross", "numbers", "compass");
            SeeThrough.Reset();
            (Live.Sensitivity, Live.ViewAngle) = (1, 75);
        } };

        static void Forget(params string[] keys)
        {
            foreach (string key in keys) PlayerPrefs.DeleteKey(Before + key);
            Read();
        }
    }
}
