using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>The color of all menus. Choose it under CUSTOMIZE in the start menu.</summary>
    public static class Accent
    {
        public const string Red = "#e8001c"; // the menus are built in this color
        public static Color Now => CharacterLook.Now(LookPart.Menu).color;
    }

    /// <summary>Everything red below this object gets the menu color. Dark reds become a dark version of it.</summary>
    [DefaultExecutionOrder(-100)] // before other scripts copy something red
    public class AccentPaint : MonoBehaviour
    {
        readonly List<(Graphic graphic, float strength)> fronts = new();
        readonly List<(Thick thick, float strength)> sides = new();
        readonly List<(Text text, string original)> words = new();
        bool isReady;

        void Awake()
        {
            if (CharacterLook.Chosen(LookPart.Menu) > 0) Paint(); // red is there already
        }

        void Collect()
        {
            isReady = true;
            foreach (var graphic in GetComponentsInChildren<Graphic>(true))
            {
                if (IsRed(graphic.color)) fronts.Add((graphic, graphic.color.r / 0.91f));
                if (graphic is Text text && text.text.Contains(Accent.Red)) words.Add((text, text.text));
            }
            foreach (var thick in GetComponentsInChildren<Thick>(true))
                if (IsRed(thick.Side)) sides.Add((thick, thick.Side.r / 0.91f));
        }

        static bool IsRed(Color c) => c.r > 0.3f && c.g < c.r * 0.2f && c.b < c.r * 0.25f;

        /// <summary>Call this after another color was chosen.</summary>
        public void Paint()
        {
            if (!isReady) Collect();
            var accent = Accent.Now;
            Color Like(float strength, float alpha) => new(Mathf.Min(1, accent.r * strength), Mathf.Min(1, accent.g * strength), Mathf.Min(1, accent.b * strength), alpha);
            foreach (var (graphic, strength) in fronts) if (graphic != null) graphic.color = Like(strength, graphic.color.a);
            foreach (var (thick, strength) in sides) if (thick != null) thick.Side = Like(strength, thick.Side.a);
            foreach (var (text, original) in words) if (text != null) text.text = original.Replace(Accent.Red, "#" + ColorUtility.ToHtmlStringRGB(accent));
        }
    }
}
