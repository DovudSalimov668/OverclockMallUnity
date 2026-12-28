using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>
    /// Every key can be moved to another one. The scripts still ask for the key they were written with, for example E, and
    /// this class gives them the key you chose instead. So whatever E does (pick up, use, equip), it always stays together.
    /// </summary>
    public static class Keys
    {
        public class Entry
        {
            public string usual, label, job; // "<Keyboard>/e", "E", "Pick up, use, equip"
            public string path;
            public ButtonControl control;
            public string Name => path == usual ? label : NameOf(path);
        }

        const string Before = "key.", CreativeSign = "Creative Sign";

        public static readonly Entry[] All =
        {
            New("w", "W", "Walk forward"), New("s", "S", "Walk back"), New("a", "A", "Walk left"), New("d", "D", "Walk right"),
            New("leftShift", "Shift", "Run"), New("space", "Space", "Jump, fly up, hand brake"), New("leftCtrl", "Ctrl", "Crouch, slide"), New("c", "C", "Roll, fly down"),
            New("z", "Z", "Crawl"), New("j", "J", "Sit"), New("l", "L", "Lie down"), New("n", "N", "Kneel"), New("k", "K", "Dance"),
            New("<Mouse>/leftButton", "Mouse left", "Attack"), New("r", "R", "Cool your weapon"), New("g", "G", "Use your gadget"), New("x", "X", "Sandevistan: slow time"),
            New("e", "E", "Pick up, use, equip"), New("q", "Q", "Drop, elevator down"), New("tab", "Tab", "Backpack"), New("h", "H", "Eat what helps now"),
            New("f", "F", "Workbench, flashlight"), New("t", "T", "Get in or out of a car"), New("v", "V", "Next camera"), New("p", "P", "Photo mode"), New("b", "B", "All items (creative)"),
        };

        // These always keep their job: windows, quick slots, FPS display, and the second set of keys for walking and attacking
        static readonly string[] Fixed = { "escape", "f3", "enter", "numpadEnter", "upArrow", "downArrow", "leftArrow", "rightArrow", "leftMeta", "rightMeta", "1", "2", "3", "4", "5", "6", "7", "8", "9" };

        static readonly Dictionary<Text, string> labels = new();
        static bool isUsual = true;

        static Entry New(string key, string label, string job)
        {
            string path = key[0] == '<' ? key : "<Keyboard>/" + key;
            return new Entry { usual = path, path = path, label = label, job = job };
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            labels.Clear();
            foreach (var entry in All) entry.path = PlayerPrefs.GetString(Before + entry.usual, entry.usual);
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneLoaded += OnScene;
            Apply();
        }

        static void Apply()
        {
            foreach (var entry in All) entry.control = null;
            isUsual = Array.TrueForAll(All, e => e.path == e.usual);
            foreach (var action in InputSystem.actions.FindActionMap("Player")) Follow(action);
            foreach (var action in InputSystem.ListEnabledActions()) if (action.actionMap?.name != "UI") Follow(action);
            WriteLabels();
        }

        /// <summary>Call this before you switch an action on. It then listens to the chosen keys.</summary>
        public static InputAction Follow(InputAction action)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                var binding = action.bindings[i];
                var entry = Array.Find(All, e => string.Equals(e.usual, binding.path, StringComparison.OrdinalIgnoreCase));
                if (entry == null) continue;
                string wanted = entry.path == entry.usual ? null : entry.path;
                if (binding.overridePath != wanted) action.ApplyBindingOverride(i, new InputBinding { overridePath = wanted });
            }
            return action;
        }

        static readonly Dictionary<string, Entry> byName = new();

        static ButtonControl Control(string usual)
        {
            // This runs many times per frame, so it must not make new objects.
            if (!byName.TryGetValue(usual, out var entry))
            {
                string path = usual[0] == '<' ? usual : "<Keyboard>/" + usual;
                byName[usual] = entry = Array.Find(All, e => e.usual == path);
            }
            if (entry.control == null || !entry.control.device.added) entry.control = InputSystem.FindControl(TouchControls.IsOn ? entry.path.Replace("<Keyboard>", "/Touch Keyboard").Replace("<Mouse>", "/Touch Mouse") : entry.path) as ButtonControl;
            return entry.control;
        }

        /// <param name="usual">The key as it was built, for example "p"</param>
        public static bool Pressed(string usual) => Control(usual)?.wasPressedThisFrame == true;
        public static bool Held(string usual) => Control(usual)?.isPressed == true;

        /// <summary>Moves a key. If another job already had the new key, the two change places.</summary>
        public static void Set(Entry entry, string path)
        {
            if (Array.Find(All, e => e != entry && e.path == path) is { } other) Save(other, entry.path);
            Save(entry, path);
            Apply();
        }

        static void Save(Entry entry, string path)
        {
            entry.path = path;
            if (path == entry.usual) PlayerPrefs.DeleteKey(Before + entry.usual);
            else PlayerPrefs.SetString(Before + entry.usual, path);
        }

        public static void Reset()
        {
            foreach (var entry in All) Save(entry, entry.usual);
            Apply();
        }

        /// <summary>The key or mouse button that went down in this frame and may be chosen. Null if there is none.</summary>
        public static string Caught()
        {
            if (Keyboard.current != null)
                foreach (var key in Keyboard.current.allKeys)
                    if (key != null && key.wasPressedThisFrame && !Fixed.Contains(key.name)) return "<Keyboard>/" + key.name;
            if (Mouse.current is { } mouse)
                foreach (var button in new[] { mouse.leftButton, mouse.rightButton, mouse.middleButton, mouse.backButton, mouse.forwardButton })
                    if (button.wasPressedThisFrame) return "<Mouse>/" + button.name;
            return null;
        }

        static string NameOf(string path)
        {
            if (Array.Find(All, e => e.usual == path) is { } known) return known.label;
            string name = Regex.Replace(path.Substring(path.IndexOf('/') + 1), "(?<=[a-z])(?=[A-Z0-9])", " ").Replace(" Button", "");
            if (path.StartsWith("<Mouse>")) name = "Mouse " + name;
            return char.ToUpper(name[0]) + name.Substring(1);
        }

        // --- Words on the screen ---

        static string Swap(string label) => Array.Find(All, e => e.label == label)?.Name ?? label;

        /// <summary>Puts the chosen keys into a text that has the usual ones in [E] or in bold.</summary>
        public static string Tell(string words) => isUsual ? words : Regex.Replace(words, @"(?<=\[|<b>)[A-Za-z]+(?=\]|</b>)", m => Swap(m.Value));

        // The signs in the scenes are drawn with the usual keys: caps with only a key on them, and texts with [E].
        static void OnScene(Scene scene, LoadSceneMode mode)
        {
            foreach (var gone in labels.Keys.Where(t => t == null).ToList()) labels.Remove(gone);
            foreach (var root in scene.GetRootGameObjects())
                foreach (var text in root.GetComponentsInChildren<Text>(true))
                    if (IsCap(text) || text.name == CreativeSign || IsFooter(text.text) || Regex.IsMatch(text.text, @"\[[A-Z]\]")) labels[text] = text.text;
            WriteLabels();
        }

        static bool IsCap(Text text) => text.transform.parent != null && text.transform.parent.name.StartsWith("Key ");

        // "Click or E equips or eats, Q drops, Tab or Esc closes this window"
        static bool IsFooter(string words) => words.Contains(" Esc ");

        static void WriteLabels()
        {
            foreach (var (text, words) in labels)
            {
                if (text == null) continue;
                string now = isUsual ? words : text.name == CreativeSign ? Regex.Replace(words, "(?<= )(B|Space|C|V)(?=  | twice)", m => Swap(m.Value)) : IsFooter(words) ? Regex.Replace(words, @"\b([A-Z]|Tab|Space)\b", m => Swap(m.Value)) : IsCap(text) ? Regex.Replace(words, @"\b[A-Za-z]+\b", m => Swap(m.Value)) : Tell(words);
                if (text.text == now) continue;
                text.text = now;
                if (IsCap(text)) (text.resizeTextForBestFit, text.resizeTextMinSize, text.resizeTextMaxSize) = (true, 8, text.fontSize);
            }
        }
    }
}
